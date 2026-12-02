using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Localization;

namespace WinUI.DFUI.Security;

/// <summary>
/// Industrial workbench privilege levels ordered from lowest to highest.
/// </summary>
public enum DfuiRole
{
    None = 0,
    Operator = 1,
    Engineer = 2,
    Administrator = 3
}

/// <summary>
/// Supported login interaction modes.
/// </summary>
public enum DfuiLoginKind
{
    Password,
    VerificationCode,
    QrScan
}

/// <summary>
/// Credentials submitted from a DFUI login surface.
/// </summary>
public sealed record DfuiLoginRequest(DfuiLoginKind Kind, string Identifier, string SecretOrCode);

/// <summary>
/// Authenticated industrial operator session.
/// </summary>
public sealed record DfuiUserSession(
    string Account,
    string DisplayName,
    DfuiRole Role,
    string Shift,
    DateTimeOffset SignedInAt);

/// <summary>
/// Result of an authentication attempt.
/// </summary>
public sealed record DfuiLoginResult(bool Succeeded, DfuiUserSession? Session = null, string? ErrorMessage = null)
{
    public static DfuiLoginResult Success(DfuiUserSession session) => new(true, session);
    public static DfuiLoginResult Failure(string message) => new(false, null, message);
}

/// <summary>
/// Application-supplied credential validator registered via <c>AddDfuiAuthenticator&lt;T&gt;()</c>.
/// </summary>
public interface IDfuiAuthenticator
{
    Task<DfuiLoginResult> AuthenticateAsync(DfuiLoginRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Manages operator authentication, role checks, and workbench lock state inside <see cref="Microsoft.Extensions.Hosting.IHost"/>.
/// </summary>
public interface IDfuiAuthService
{
    DfuiUserSession? CurrentSession { get; }
    bool IsAuthenticated { get; }
    bool IsLocked { get; }
    bool HasRole(DfuiRole requiredRole);
    /// <summary>In the built-in implementation, reports the current session on the attached UI dispatcher, or on the calling thread without one.</summary>
    event EventHandler<DfuiUserSession?>? SessionChanged;
    /// <inheritdoc cref="SessionChanged"/>
    event EventHandler<bool>? LockStateChanged;

    Task<DfuiLoginResult> SignInAsync(DfuiLoginRequest request, CancellationToken cancellationToken = default);
    void Lock();
    void SignOut();
}

public enum DfuiSessionChangeReason { SignIn, SignOut, Expired }

/// <summary>Security policy for the terminal's built-in auth service.</summary>
public sealed class DfuiAuthOptions
{
    /// <summary>Rejected attempts across all login modes before the terminal pauses sign-in. Zero disables this policy.</summary>
    public int MaxFailedAttempts { get; set; } = 5;
    public TimeSpan LockoutDuration { get; set; } = TimeSpan.FromMinutes(1);
    /// <summary>Local input inactivity before locking. Use <see cref="Timeout.InfiniteTimeSpan"/> to disable.</summary>
    public TimeSpan IdleLockTimeout { get; set; } = TimeSpan.FromMinutes(15);
    /// <summary>Maximum time since successful sign-in. Use <see cref="Timeout.InfiniteTimeSpan"/> to disable.</summary>
    public TimeSpan SessionLifetime { get; set; } = TimeSpan.FromHours(12);
}

/// <summary>Reports deliberate operator input to the built-in inactivity policy.</summary>
public interface IDfuiSessionActivity
{
    void RecordActivity();
}

public sealed record DfuiSessionChangedEventArgs(
    DfuiUserSession? Previous, DfuiUserSession? Current, DfuiSessionChangeReason Reason);

/// <summary>Detailed session transitions delivered in the order in which changes were applied.</summary>
public interface IDfuiSessionTransitions
{
    event EventHandler<DfuiSessionChangedEventArgs>? SessionTransitioned;
}

internal sealed class DefaultDfuiAuthenticator(ILogger<DefaultDfuiAuthenticator> logger) : IDfuiAuthenticator
{
    public Task<DfuiLoginResult> AuthenticateAsync(DfuiLoginRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        logger.LogWarning("DFUI sign-in denied because no application IDfuiAuthenticator is registered.");
        return Task.FromResult(DfuiLoginResult.Failure(DfuiStringCatalog.Core.Get("AuthNotConfigured")));
    }
}

internal sealed class DfuiAuthService(
    IDfuiAuthenticator authenticator,
    IDfuiDispatcher dispatcher,
    IOptions<DfuiAuthOptions> options,
    TimeProvider clock,
    ILogger<DfuiAuthService> logger) : IDfuiAuthService, IDfuiSessionTransitions, IDfuiSessionActivity, IDfuiSessionRevision, IDisposable
{
    private sealed record AuthState(DfuiUserSession? Session, bool Locked, long Started, long LastActivity)
    {
        public static AuthState SignedOut { get; } = new(null, true, 0, 0);
    }

    private AuthState _state = AuthState.SignedOut;
    private readonly DfuiAuthOptions _policy = options.Value;
    private readonly object _transitionLock = new();
    private readonly SemaphoreSlim _authGate = new(1, 1);
    private readonly Queue<Action> _notifications = new();
    private bool _publishing;
    private ITimer? _policyTimer;
    private int _failedAttempts;
    private TimeSpan _lockoutDuration;
    private long _lockoutStart;
    private long _requestVersion;
    private long _sessionRevision;
    private bool _disposed;
    private bool _closing;

    public long Revision => Volatile.Read(ref _sessionRevision);

    public DfuiUserSession? CurrentSession
    {
        get
        {
            var state = Volatile.Read(ref _state);
            return HasExpired(state, clock.GetTimestamp()) ? null : state.Session;
        }
    }

    public bool IsAuthenticated => CurrentSession is not null;

    public bool IsLocked
    {
        get
        {
            var state = Volatile.Read(ref _state);
            long now = clock.GetTimestamp();
            return state.Locked || HasExpired(state, now) || IsIdle(state, now);
        }
    }

    public event EventHandler<DfuiUserSession?>? SessionChanged;
    public event EventHandler<DfuiSessionChangedEventArgs>? SessionTransitioned;
    public event EventHandler<bool>? LockStateChanged;

    public bool HasRole(DfuiRole requiredRole)
    {
        if (requiredRole == DfuiRole.None)
            return true;
        var state = Volatile.Read(ref _state);
        long now = clock.GetTimestamp();
        return !state.Locked && state.Session is { } session && session.Role >= requiredRole
            && !HasExpired(state, now) && !IsIdle(state, now);
    }

    public async Task<DfuiLoginResult> SignInAsync(DfuiLoginRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!await _authGate.WaitAsync(0, cancellationToken).ConfigureAwait(false))
            return DfuiLoginResult.Failure(DfuiStringCatalog.Core.Get("AuthInProgress"));

        try
        {
            long version;
            lock (_transitionLock)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (_closing)
                    return DfuiLoginResult.Failure(DfuiStringCatalog.Core.Get("AuthClosing"));
                if (_lockoutDuration > TimeSpan.Zero && clock.GetElapsedTime(_lockoutStart) < _lockoutDuration)
                    return DfuiLoginResult.Failure(DfuiStringCatalog.Core.Get("AuthLockedOut"));
                version = Interlocked.Increment(ref _requestVersion);
                Interlocked.Increment(ref _sessionRevision);
            }

            DfuiLoginResult result;
            try
            {
                result = await authenticator.AuthenticateAsync(request, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception error) when (error is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                logger.LogError("DFUI authenticator failed for mode {Kind} ({ExceptionType})", request.Kind, error.GetType().Name);
                return DfuiLoginResult.Failure(DfuiStringCatalog.Core.Get("AuthUnavailable"));
            }

            var applied = dispatcher.IsAttached && !dispatcher.HasThreadAccess
                ? await dispatcher.EnqueueAsync<Task<DfuiLoginResult>>(
                    () => ApplySignInAsync(request, result, version, cancellationToken)).ConfigureAwait(false)
                : ApplySignInAsync(request, result, version, cancellationToken);
            return await applied.ConfigureAwait(false);
        }
        finally
        {
            _authGate.Release();
        }
    }

    private Task<DfuiLoginResult> ApplySignInAsync(DfuiLoginRequest request, DfuiLoginResult result, long version, CancellationToken token)
    {
        var completion = new TaskCompletionSource<DfuiLoginResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_transitionLock)
        {
            Publish(() =>
            {
                try { completion.TrySetResult(ApplySignIn(request, result, version, token)); }
                catch (OperationCanceledException error) { completion.TrySetCanceled(error.CancellationToken); }
                catch (Exception error) { completion.TrySetException(error); }
            });
        }
        return completion.Task;
    }

    private DfuiLoginResult ApplySignIn(DfuiLoginRequest request, DfuiLoginResult result, long version, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!IsCurrentRequest(version))
            return RequestExpired();

        if (!result.Succeeded || result.Session is not { } session)
        {
            if (_policy.MaxFailedAttempts > 0 && ++_failedAttempts >= _policy.MaxFailedAttempts)
            {
                _failedAttempts = 0;
                _lockoutStart = clock.GetTimestamp();
                _lockoutDuration = _policy.LockoutDuration;
                logger.LogWarning("DFUI sign-in temporarily locked after repeated rejections");
            }
            logger.LogWarning("DFUI sign-in rejected for mode {Kind}", request.Kind);
            return result.Succeeded ? DfuiLoginResult.Failure(DfuiStringCatalog.Core.Get("AuthInvalidCredentials")) : result;
        }

        _failedAttempts = 0;
        var previous = _state;
        if (HasExpired(previous, clock.GetTimestamp()))
        {
            EndSession(DfuiSessionChangeReason.Expired)?.Invoke();
            token.ThrowIfCancellationRequested();
            if (!IsCurrentRequest(version))
                return RequestExpired();
            previous = _state;
        }

        long now = clock.GetTimestamp();
        Volatile.Write(ref _state, new AuthState(session, false, now, now));
        Interlocked.Increment(ref _sessionRevision);
        SchedulePolicyCheck(now);
        logger.LogInformation("DFUI user {Account} ({Role}) signed in via {Kind}", session.Account, session.Role, request.Kind);
        DeliverSessionChange(new(previous.Session, session, DfuiSessionChangeReason.SignIn), previous.Locked ? false : null);
        return IsCurrentRequest(version) && ReferenceEquals(CurrentSession, session) && !IsLocked ? result : RequestExpired();
    }

    private bool IsCurrentRequest(long version) => !_disposed && !_closing && version == Volatile.Read(ref _requestVersion);

    private static DfuiLoginResult RequestExpired() => DfuiLoginResult.Failure(DfuiStringCatalog.Core.Get("AuthRequestExpired"));

    public void Lock()
    {
        Interlocked.Increment(ref _requestVersion);
        Interlocked.Increment(ref _sessionRevision);
        DispatchCommand(() =>
        {
            lock (_transitionLock)
            {
                if (_disposed)
                    return;
                LockSession();
                SchedulePolicyCheck(clock.GetTimestamp());
            }
        });
    }

    public void SignOut()
    {
        Interlocked.Increment(ref _requestVersion);
        Interlocked.Increment(ref _sessionRevision);
        DispatchCommand(() =>
        {
            lock (_transitionLock)
            {
                if (_disposed)
                    return;
                Publish(EndSession(DfuiSessionChangeReason.SignOut));
                SchedulePolicyCheck(clock.GetTimestamp());
            }
        });
    }

    internal Task CloseSessionAsync()
    {
        if (dispatcher.IsAttached && !dispatcher.HasThreadAccess)
            return dispatcher.EnqueueAsync(CloseSessionAsync);
        lock (_transitionLock)
        {
            if (_disposed)
                return Task.CompletedTask;
            _closing = true;
            Interlocked.Increment(ref _requestVersion);
            Interlocked.Increment(ref _sessionRevision);
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Publish(EndSession(DfuiSessionChangeReason.SignOut));
            Publish(() => completion.TrySetResult());
            SchedulePolicyCheck(clock.GetTimestamp());
            return completion.Task;
        }
    }

    public void RecordActivity()
    {
        lock (_transitionLock)
        {
            var state = _state;
            long now = clock.GetTimestamp();
            if (_disposed || state.Locked || !Enabled(_policy.IdleLockTimeout) || HasExpired(state, now) || IsIdle(state, now))
                return;
            Volatile.Write(ref _state, state with { LastActivity = now });
        }
    }

    private void LockSession()
    {
        var previous = _state;
        if (previous.Locked)
            return;
        Volatile.Write(ref _state, previous with { Locked = true });
        Interlocked.Increment(ref _sessionRevision);
        logger.LogInformation("DFUI workbench locked for account {Account}", previous.Session?.Account);
        Publish(() => DeliverLockChange(true));
    }

    private Action? EndSession(DfuiSessionChangeReason reason)
    {
        var previous = _state;
        if (previous.Session is null)
            return null;
        Volatile.Write(ref _state, AuthState.SignedOut);
        Interlocked.Increment(ref _sessionRevision);
        logger.LogInformation("DFUI session ended for {Account}: {Reason}", previous.Session.Account, reason);
        return () => DeliverSessionChange(new(previous.Session, null, reason), previous.Locked ? null : true);
    }

    private void ApplySessionPolicy()
    {
        lock (_transitionLock)
        {
            if (_disposed)
                return;
            var current = _state;
            long now = clock.GetTimestamp();
            if (HasExpired(current, now))
                Publish(EndSession(DfuiSessionChangeReason.Expired));
            else if (IsIdle(current, now))
                LockSession();
            SchedulePolicyCheck(now);
        }
    }

    private static bool Enabled(TimeSpan timeout) => timeout > TimeSpan.Zero;
    private bool HasExpired(AuthState state, long now) => state.Session is not null && Enabled(_policy.SessionLifetime)
        && clock.GetElapsedTime(state.Started, now) >= _policy.SessionLifetime;
    private bool IsIdle(AuthState state, long now) => !state.Locked && Enabled(_policy.IdleLockTimeout)
        && clock.GetElapsedTime(state.LastActivity, now) >= _policy.IdleLockTimeout;

    private void SchedulePolicyCheck(long now)
    {
        var state = _state;
        var remaining = TimeSpan.MaxValue;
        if (state.Session is not null && Enabled(_policy.SessionLifetime))
            remaining = _policy.SessionLifetime - clock.GetElapsedTime(state.Started, now);
        if (!state.Locked && Enabled(_policy.IdleLockTimeout))
        {
            var idleRemaining = _policy.IdleLockTimeout - clock.GetElapsedTime(state.LastActivity, now);
            if (idleRemaining < remaining)
                remaining = idleRemaining;
        }

        if (remaining == TimeSpan.MaxValue)
        {
            _policyTimer?.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            return;
        }

        var due = TimeSpan.FromMilliseconds(Math.Clamp(remaining.TotalMilliseconds, 1d, TimeSpan.FromDays(1).TotalMilliseconds));
        _policyTimer ??= clock.CreateTimer(_ => DispatchCommand(ApplySessionPolicy), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _policyTimer.Change(due, Timeout.InfiniteTimeSpan);
    }

    private void DispatchCommand(Action command)
    {
        if (dispatcher.IsAttached && !dispatcher.HasThreadAccess)
            _ = ObserveDispatchedCommandAsync(command);
        else
            command();
    }

    private async Task ObserveDispatchedCommandAsync(Action command)
    {
        try
        {
            await dispatcher.EnqueueAsync(command).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "The DFUI dispatcher could not process a session command.");
        }
    }

    // Reentrant commands apply immediately. Their notifications follow the current transition.
    private void Publish(Action? notification)
    {
        if (notification is null)
            return;
        _notifications.Enqueue(notification);
        if (_publishing)
            return;
        _publishing = true;
        try
        {
            while (_notifications.TryDequeue(out var next))
                next();
        }
        finally { _publishing = false; }
    }

    private void DeliverSessionChange(DfuiSessionChangedEventArgs transition, bool? locked)
    {
        Notify(SessionTransitioned, transition);
        Notify(SessionChanged, transition.Current, () => !_disposed && ReferenceEquals(CurrentSession, transition.Current));
        if (locked is { } value)
            DeliverLockChange(value);
    }

    private void DeliverLockChange(bool locked) => Notify(LockStateChanged, locked, () => !_disposed && IsLocked == locked);

    private void Notify<T>(EventHandler<T>? handlers, T args, Func<bool>? isCurrent = null)
    {
        if (handlers is null)
            return;
        foreach (EventHandler<T> handler in handlers.GetInvocationList())
        {
            if (isCurrent is not null && !isCurrent())
                return;
            try { handler(this, args); }
            catch (Exception exception) { logger.LogError(exception, "DFUI session event subscriber failed"); }
        }
    }

    public void Dispose()
    {
        lock (_transitionLock)
        {
            _disposed = true;
            Interlocked.Increment(ref _sessionRevision);
            _policyTimer?.Dispose();
        }
    }
}
