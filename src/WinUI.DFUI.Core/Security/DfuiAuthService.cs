// ============================================================================
// 文件名称 / File Name   : DfuiAuthService.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiAuthService.cs 拆分 / Extracted from IDfuiAuthService.cs
// 功能说明 / Description : 为 IDfuiAuthService 提供 AuthState, HasExpired, HasRole 操作，调用范围由 DfuiAuthService 限定。
//                          Provides AuthState, HasExpired, HasRole operations for IDfuiAuthService through DfuiAuthService.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Security 内协调调用方和 AuthService 的数据边界。
//                          Coordinates data exchanged with AuthService in Security.
// 关键约束 / Constraints : 身份验证与操作授权分开判定，界面可见性不能替代权限检查。
//                          Check authorization separately from sign-in and control visibility.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Localization;

namespace WinUI.DFUI.Security;

internal sealed class DfuiAuthService(
    IDfuiAuthenticator authenticator,
    IDfuiDispatcher dispatcher,
    IOptions<DfuiAuthOptions> options,
    TimeProvider clock,
    ILogger<DfuiAuthService> logger) : IDfuiAuthService, IDfuiSessionTransitions, IDfuiSessionActivity, IDfuiSessionRevision, IDisposable
{
    private sealed record AuthState(DfuiUserSession? Session, bool Locked, long Started, long LastActivity)
    {
        /// <summary>
        /// 供 AuthState 处理身份验证和会话权限时使用的 SignedOut，按 AuthState 契约传递。
        /// <para>Carries signed out as AuthState for identity and session permissions in AuthState.</para>
        /// </summary>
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

    /// <summary>
    /// 供提交方检测并发修改，使用前应与当前版本核对。
    /// <para>Lets a submitter detect concurrent changes by comparing revisions.</para>
    /// </summary>
    public long Revision => Volatile.Read(ref _sessionRevision);

    /// <summary>
    /// 供 DfuiAuthService 核对 Current Session 的当前观测值，并发更新后应重新读取。
    /// <para>Observed current session in DfuiAuthService. Read again after concurrent updates.</para>
    /// </summary>
    public DfuiUserSession? CurrentSession
    {
        get
        {
            var state = Volatile.Read(ref _state);
            return HasExpired(state, clock.GetTimestamp()) ? null : state.Session;
        }
    }

    /// <summary>
    /// 当前身份是否已通过认证，具体操作仍须授权。
    /// <para>Whether identity has been verified independently of authorization.</para>
    /// </summary>
    public bool IsAuthenticated => CurrentSession is not null;

    /// <summary>
    /// 当前交互受到锁定限制，恢复前须重新确认状态。
    /// <para>Interaction remains locked pending state verification.</para>
    /// </summary>
    public bool IsLocked
    {
        get
        {
            var state = Volatile.Read(ref _state);
            long now = clock.GetTimestamp();
            return state.Locked || HasExpired(state, now) || IsIdle(state, now);
        }
    }

    /// <summary>
    /// 在 DfuiAuthService 的 Session Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies DfuiAuthService subscribers of Session Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<DfuiUserSession?>? SessionChanged;
    /// <summary>
    /// 在 DfuiAuthService 的 Session Transitioned 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies DfuiAuthService subscribers of Session Transitioned. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<DfuiSessionChangedEventArgs>? SessionTransitioned;
    /// <summary>
    /// 在 DfuiAuthService 的 Lock State Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies DfuiAuthService subscribers of Lock State Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<bool>? LockStateChanged;

    /// <summary>
    /// DfuiAuthService 处理 Has Role 时使用 Read，结果受本次调用上下文约束。
    /// <para>Uses Read in the DfuiAuthService path for has role.</para>
    /// </summary>
    /// <param name="requiredRole">传给 HasRole 的 DfuiRole 输入。 / DfuiRole input to HasRole.</param>
    /// <returns>满足 HasRole 判定条件时为真。 / True when the has role condition holds.</returns>
    public bool HasRole(DfuiRole requiredRole)
    {
        if (requiredRole == DfuiRole.None)
            return true;
        var state = Volatile.Read(ref _state);
        long now = clock.GetTimestamp();
        return !state.Locked && state.Session is { } session && session.Role >= requiredRole
            && !HasExpired(state, now) && !IsIdle(state, now);
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 DfuiAuthService 中执行 Sign In，等待 WaitAsync 返回后再继续后续处理。
    /// <para>Coordinates sign in in DfuiAuthService, awaiting WaitAsync before continuing.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。不可为空。 / Request data and context for this invocation. Required.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 SignInAsync 的处理结果。 / Await for the result of sign in.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiAuthService 处理 Lock 时使用 Increment，结果受本次调用上下文约束。
    /// <para>Uses Increment in the DfuiAuthService path for lock.</para>
    /// </summary>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiAuthService 处理 Sign Out 时使用 Increment，结果受本次调用上下文约束。
    /// <para>Uses Increment in the DfuiAuthService path for sign out.</para>
    /// </summary>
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
        // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
        // [AI-Note] Check thread affinity before touching UI state from background work.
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiAuthService 处理 Record Activity 时使用 GetTimestamp，结果受本次调用上下文约束。
    /// <para>Uses GetTimestamp in the DfuiAuthService path for record activity.</para>
    /// </summary>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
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
