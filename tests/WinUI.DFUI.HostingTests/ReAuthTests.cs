#pragma warning disable CA2007 // Fixtures intentionally retain the simulated UI context.
using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class ReAuthTests
{
    private static DfuiUserSession Session(string account, DfuiRole role = DfuiRole.Engineer) => new(account, account, role, "test", DateTimeOffset.UtcNow);
    private static DfuiReAuthRequest Request() => new() { Title = "Review", Action = "Recipe.Apply", Target = "ST-01", RequiredPermission = "Recipe.Edit" };
    private static DfuiLoginRequest Credentials() => new(DfuiLoginKind.Password, "ENG-02", "fixture-secret-only");
    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [TestMethod]
    public void ReAuthRegistrationIsIdempotentAndHostLocal()
    {
        using var f = new Fixture(); using var other = new Fixture();
        Assert.AreEqual(1, f.Host.GetServices<IDfuiReAuthService>().Count());
        Assert.AreEqual(1, f.Host.GetServices<IDfuiReAuthAuditSink>().Count());
        Assert.AreNotSame(f.Service, other.Service);
    }

    [TestMethod]
    public async Task ApprovedReviewPreservesOperatorAndAuditsBothIdentities()
    {
        using var f = new Fixture(); var original = f.Auth.CurrentSession;
        var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next();
        var decision = await call.Verify(Credentials());
        Assert.IsFalse(task.IsCompleted, "Validation alone must not finish before native closure.");
        call.Close(decision); var result = await task;
        Assert.AreEqual(DfuiReAuthStatus.Approved, result.Status);
        Assert.AreSame(original, f.Auth.CurrentSession); Assert.AreEqual(0, f.Auth.SignIns);
        Assert.AreEqual("ENG-02", f.Policy.Checked?.Account); Assert.AreEqual("OP-01", result.Operator?.Account);
        var audit = f.Audit.Records.Single(); Assert.AreEqual("ENG-02", audit.Reviewer?.Account);
        Assert.AreEqual("Recipe.Apply", audit.Action); Assert.AreEqual("ST-01", audit.Target);
        Assert.IsFalse(System.Text.Json.JsonSerializer.Serialize(audit).Contains(Credentials().SecretOrCode));
        Assert.AreEqual(0, f.Auth.Subscribers); Assert.IsFalse(f.Validator.WasOnUi);
    }

    [TestMethod]
    public async Task InvalidCredentialsAndInvalidSuccessfulSessionNeverApprove()
    {
        foreach (var login in new[] { DfuiLoginResult.Failure("invalid"), new DfuiLoginResult(true) })
        {
            using var f = new Fixture(); f.Validator.Response = login;
            var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next(); call.Close(await call.Verify(Credentials()));
            Assert.AreEqual(DfuiReAuthStatus.Denied, (await task).Status); Assert.IsNull(f.Audit.Records.Single().Reviewer);
            Assert.AreEqual("ENG-02", f.Audit.Records.Single().ClaimedReviewer);
        }
    }

    [TestMethod]
    public async Task SameOperatorInsufficientRoleAndMissingPermissionAreDenied()
    {
        foreach (var reviewer in new[] { Session(" op-01 "), Session("ENG-02", DfuiRole.Operator), Session("ENG-02", (DfuiRole)99), Session("ENG-02") })
        {
            using var f = new Fixture(); f.Validator.Response = DfuiLoginResult.Success(reviewer);
            if (reviewer.Account == "ENG-02" && reviewer.Role == DfuiRole.Engineer) f.Policy.Allowed = false;
            var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next(); call.Close(await call.Verify(Credentials()));
            Assert.AreEqual(DfuiReAuthStatus.Denied, (await task).Status); Assert.AreEqual(DfuiReAuthStatus.Denied, f.Audit.Records.Single().Status);
        }
    }

    [TestMethod]
    public async Task ValidatorAndPermissionFailuresFailClosedWithoutLeakingTheirMessage()
    {
        for (int mode = 0; mode < 2; mode++)
        {
            using var f = new Fixture();
            if (mode == 0) f.Validator.Error = new InvalidOperationException(Credentials().SecretOrCode);
            else f.Policy.Error = new InvalidOperationException(Credentials().SecretOrCode);
            var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next(); call.Close(await call.Verify(Credentials()));
            Assert.AreEqual(DfuiReAuthStatus.Unavailable, (await task).Status);
            Assert.IsFalse(System.Text.Json.JsonSerializer.Serialize(f.Audit.Records).Contains(Credentials().SecretOrCode));
        }
    }

    [TestMethod]
    public async Task NetworkValidationCannotApproveAfterLockSignOutSwitchOrUndispatchedRevisionChange()
    {
        for (int mode = 0; mode < 4; mode++)
        {
            using var f = new Fixture(); var release = Signal(); f.Validator.Wait = release.Task;
            var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next(); var verification = call.Verify(Credentials());
            await f.Validator.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
            if (mode == 0) f.Auth.Lock();
            if (mode == 1) f.Auth.SignOut();
            if (mode == 2) f.Auth.Change(Session("OP-03", DfuiRole.Operator));
            if (mode == 3) f.Auth.Revision++;
            release.TrySetResult(); call.Close(await verification);
            Assert.AreEqual(DfuiReAuthStatus.SessionChanged, (await task).Status); Assert.AreEqual(0, f.Auth.Subscribers);
        }
    }

    [TestMethod]
    public async Task AuditCommitMustFinishAndSessionIsCheckedAgainAfterIo()
    {
        using var f = new Fixture(); var commit = Signal(); f.Audit.Wait = commit.Task;
        var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next(); call.Close(await call.Verify(Credentials()));
        await f.Audit.Started.Task.WaitAsync(TimeSpan.FromSeconds(5)); Assert.IsFalse(task.IsCompleted);
        f.Auth.Lock(); commit.TrySetResult(); Assert.AreEqual(DfuiReAuthStatus.SessionChanged, (await task).Status);
        CollectionAssert.AreEqual(new[] { DfuiReAuthStatus.Approved, DfuiReAuthStatus.SessionChanged }, f.Audit.Records.Select(r => r.Status).ToArray());
        Assert.AreEqual(1, f.Audit.Records.Select(r => r.AttemptId).Distinct().Count());
    }

    [TestMethod]
    public async Task AuditAdmissionOrCommitFailureCannotBecomeApproval()
    {
        for (int mode = 0; mode < 2; mode++)
        {
            using var f = new Fixture(); using var cancellation = new CancellationTokenSource();
            f.Audit.Error = new IOException("durable commit failed");
            if (mode == 1) f.Audit.OnRecord = cancellation.Cancel;
            var task = f.Service.VerifyAsync("main", Request(), cancellation.Token); var call = await f.Next(); call.Close(await call.Verify(Credentials()));
            if (mode == 0) Assert.AreEqual(DfuiReAuthStatus.AuditFailed, (await task).Status);
            else await Assert.ThrowsAsync<OperationCanceledException>(() => task);
            Assert.AreEqual(0, f.Auth.SignIns);
        }
    }

    [TestMethod]
    public async Task ReviewSharesConfirmationQueueAndWaitsForNativeClosure()
    {
        using var f = new Fixture(); var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next();
        var next = f.Window.ShowAsync(new() { Title = "After review" }); var result = await call.Verify(Credentials());
        Assert.IsFalse(f.Presenter.Calls.Reader.TryRead(out _)); Assert.IsFalse(next.IsCompleted);
        call.Close(result); await task; var confirmation = await f.Next(); Assert.IsTrue(confirmation.IsConfirmation);
        confirmation.Close(new(DfuiReAuthStatus.Dismissed)); await next; Assert.IsTrue(f.Presenter.AllOnUi);
    }

    [TestMethod]
    public async Task QueueOverflowAndCanceledWaiterDoNotValidateCredentials()
    {
        using var f = new Fixture(1); var first = f.Window.ShowAsync(new() { Title = "First" }); var active = await f.Next();
        using var cancellation = new CancellationTokenSource();
        var waiting = f.Service.VerifyAsync("main", Request(), cancellation.Token);
        Assert.AreEqual(DfuiReAuthStatus.QueueFull, (await f.Service.VerifyAsync("main", Request())).Status);
        cancellation.Cancel(); await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => waiting);
        active.Close(new(DfuiReAuthStatus.Dismissed)); await first;
        Assert.AreEqual(0, f.Validator.Calls); Assert.AreEqual(0, f.Auth.Subscribers);
    }

    [TestMethod]
    public async Task CallerCancellationWaitsForValidatorAndNativeClosureBeforeNextRequest()
    {
        using var f = new Fixture(); using var cancellation = new CancellationTokenSource();
        var finish = Signal(); f.Validator.Wait = finish.Task;
        var task = f.Service.VerifyAsync("main", Request(), cancellation.Token); var call = await f.Next();
        var verification = call.Verify(Credentials()); await f.Validator.Started.Task;
        cancellation.Cancel(); var next = f.Window.ShowAsync(new() { Title = "Next" });
        Assert.IsFalse(task.IsCompleted); Assert.IsFalse(next.IsCompleted);
        finish.TrySetResult(); await Assert.ThrowsAsync<OperationCanceledException>(() => verification);
        Assert.IsFalse(task.IsCompleted); call.Close(new(DfuiReAuthStatus.Dismissed));
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => task);
        (await f.Next()).Close(new(DfuiReAuthStatus.Dismissed)); await next;
        Assert.AreEqual(0, f.Auth.Subscribers);
    }

    [TestMethod]
    public async Task WindowClosureCancelsRequestsAndReleasesSessionObservers()
    {
        using var f = new Fixture(); var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next();
        f.Window.Dispose(); Assert.AreEqual(DfuiReAuthStatus.WindowClosed, (await task).Status);
        Assert.IsTrue(call.Token.IsCancellationRequested); Assert.AreEqual(0, f.Auth.Subscribers);
        call.Close(new(DfuiReAuthStatus.Dismissed));
    }

    [TestMethod]
    public async Task PresenterCannotForgeApprovalOrPromoteAnExplicitDismissal()
    {
        for (int mode = 0; mode < 2; mode++)
        {
            using var f = new Fixture(); var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next();
            if (mode == 0) call.Close(new(DfuiReAuthStatus.Approved, f.Auth.CurrentSession, Session("forged")));
            else { await call.Verify(Credentials()); call.Close(new(DfuiReAuthStatus.Dismissed)); }
            Assert.AreEqual(mode == 0 ? DfuiReAuthStatus.Unavailable : DfuiReAuthStatus.Dismissed, (await task).Status);
            Assert.AreNotEqual("forged", f.Audit.Records.Single().Reviewer?.Account);
        }
    }

    [TestMethod]
    public async Task EarlyPresenterReturnCancelsAndAwaitsAnUncooperativeValidator()
    {
        using var f = new Fixture(); var release = Signal(); f.Validator.Wait = release.Task;
        var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next(); var verification = call.Verify(Credentials());
        await f.Validator.Started.Task; call.Close(new(DfuiReAuthStatus.Dismissed));
        var next = f.Window.ShowAsync(new() { Title = "Next" });
        await Task.Delay(40); Assert.IsFalse(task.IsCompleted); Assert.IsFalse(f.Presenter.Calls.Reader.TryRead(out _));
        release.TrySetResult(); await Assert.ThrowsAsync<OperationCanceledException>(() => verification);
        Assert.AreEqual(DfuiReAuthStatus.Dismissed, (await task).Status);
        (await f.Next()).Close(new(DfuiReAuthStatus.Dismissed)); await next;
    }

    [TestMethod]
    public async Task MissingWindowAndMissingOperatorNeverOpenOrApprove()
    {
        using var f = new Fixture(); Assert.AreEqual(DfuiReAuthStatus.WindowClosed, (await f.Service.VerifyAsync("missing", Request())).Status);
        f.Auth.SignOut(); Assert.AreNotEqual(DfuiReAuthStatus.Approved, (await f.Service.VerifyAsync("main", Request())).Status);
        Assert.IsFalse(f.Presenter.Calls.Reader.TryRead(out _)); Assert.AreEqual(0, f.Auth.Subscribers);
    }

    [TestMethod]
    public async Task MalformedPolicyAndCredentialInputsCannotReachAuthenticator()
    {
        using var f = new Fixture();
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => f.Service.VerifyAsync("main", new() { Title = "Review", Action = "A", Target = "T", RequiredRole = DfuiRole.None }));
        var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next();
        call.Close(await call.Verify(new(DfuiLoginKind.QrScan, "ENG-02", "fixture")));
        Assert.AreEqual(DfuiReAuthStatus.Denied, (await task).Status); Assert.AreEqual(0, f.Validator.Calls);
    }

    [TestMethod]
    public async Task RepeatedReviewerFailuresAreThrottledWithoutLockingOrReplacingTheOperator()
    {
        using var f = new Fixture(maxFailures: 1); f.Validator.Response = DfuiLoginResult.Failure("rejected");
        var first = f.Service.VerifyAsync("main", Request()); var call = await f.Next(); call.Close(await call.Verify(Credentials()));
        Assert.AreEqual(DfuiReAuthStatus.Denied, (await first).Status);
        f.Validator.Response = DfuiLoginResult.Success(Session("ENG-02"));
        var blocked = f.Service.VerifyAsync("main", Request()); call = await f.Next(); call.Close(await call.Verify(Credentials()));
        Assert.AreEqual(DfuiReAuthStatus.LockedOut, (await blocked).Status); Assert.AreEqual(1, f.Validator.Calls);
        Assert.IsFalse(f.Auth.IsLocked); Assert.AreEqual("OP-01", f.Auth.CurrentSession?.Account);
    }

    [TestMethod]
    public async Task MissingConfirmingAuditSinkDoesNotSilentlyApprove()
    {
        using var f = new Fixture(registerAudit: false);
        var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next(); call.Close(await call.Verify(Credentials()));
        Assert.AreEqual(DfuiReAuthStatus.AuditFailed, (await task).Status);
    }

    [TestMethod]
    public async Task WindowClosedDuringAuditCommitInvalidatesAnOtherwiseApprovedReview()
    {
        using var f = new Fixture(); var commit = Signal(); f.Audit.Wait = commit.Task;
        var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next(); call.Close(await call.Verify(Credentials()));
        await f.Audit.Started.Task.WaitAsync(TimeSpan.FromSeconds(5)); f.Window.Dispose(); commit.TrySetResult();
        Assert.AreEqual(DfuiReAuthStatus.WindowClosed, (await task).Status);
        Assert.AreEqual(DfuiReAuthStatus.WindowClosed, f.Audit.Records.Last().Status); Assert.AreEqual(0, f.Auth.Subscribers);
    }

    [TestMethod]
    public async Task CompletedDenialIsAuditedEvenWhenPageCancelsBeforeNativeClose()
    {
        using var f = new Fixture(); using var cancellation = new CancellationTokenSource();
        f.Validator.Response = DfuiLoginResult.Failure("rejected");
        var task = f.Service.VerifyAsync("main", Request(), cancellation.Token); var call = await f.Next();
        var denied = await call.Verify(Credentials()); Assert.AreEqual(DfuiReAuthStatus.Denied, denied.Status);
        cancellation.Cancel(); call.Close(denied);
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => task);
        Assert.AreEqual(DfuiReAuthStatus.Denied, f.Audit.Records.Single().Status); Assert.AreEqual(0, f.Auth.Subscribers);
    }

    [TestMethod]
    public async Task AuditDeadlineNeverBecomesApproval()
    {
        using var f = new Fixture(auditTimeout: TimeSpan.FromMilliseconds(40)); f.Audit.Wait = Signal().Task;
        var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next(); call.Close(await call.Verify(Credentials()));
        Assert.AreEqual(DfuiReAuthStatus.AuditFailed, (await task.WaitAsync(TimeSpan.FromSeconds(5))).Status);
    }

    private sealed class Fixture : IDisposable
    {
        public readonly UiDispatcher Dispatcher = new();
        public readonly Auth Auth = new(); public readonly Policy Policy = new(); public readonly Audit Audit = new();
        public readonly Validator Validator; public readonly Presenter Presenter; public readonly ServiceProvider Host;
        public readonly IDfuiDialogWindow Window;
        public IDfuiReAuthService Service => Host.GetRequiredService<IDfuiReAuthService>();
        public Fixture(int capacity = 32, int maxFailures = 5, bool registerAudit = true, TimeSpan? auditTimeout = null)
        {
            Validator = new(Dispatcher); Presenter = new(Dispatcher);
            var services = new ServiceCollection();
            services.AddSingleton<IDfuiAuthService>(Auth); services.AddSingleton<IDfuiAuthenticator>(Validator);
            services.AddSingleton<IDfuiAuthorizationPolicy>(Policy);
            if (registerAudit) services.AddSingleton<IDfuiReAuthAuditSink>(Audit);
            services.AddDfuiDialogs(options => options.QueueCapacity = capacity); services.AddDfuiReAuth().AddDfuiReAuth();
            services.Configure<DfuiReAuthOptions>(options => options.MaxFailedAttempts = maxFailures);
            if (auditTimeout is { } deadline) services.Configure<DfuiReAuthOptions>(options => options.AuditTimeout = deadline);
            Host = services.BuildServiceProvider(); Window = Host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", Dispatcher, Presenter);
        }
        public async Task<Call> Next() => await Presenter.Calls.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        public void Dispose() { Window.Dispose(); Host.Dispose(); Dispatcher.Dispose(); }
    }
    private sealed class Auth : IDfuiAuthService, IDfuiSessionRevision
    {
        private EventHandler<DfuiUserSession?>? _sessions; private EventHandler<bool>? _locks;
        public int Subscribers => (_sessions?.GetInvocationList().Length ?? 0) + (_locks?.GetInvocationList().Length ?? 0);
        public int SignIns; public long Revision { get; set; }
        public DfuiUserSession? CurrentSession { get; private set; } = Session("OP-01", DfuiRole.Operator);
        public bool IsAuthenticated => CurrentSession is not null; public bool IsLocked { get; private set; }
        public event EventHandler<DfuiUserSession?>? SessionChanged { add => _sessions += value; remove => _sessions -= value; }
        public event EventHandler<bool>? LockStateChanged { add => _locks += value; remove => _locks -= value; }
        public bool HasRole(DfuiRole role) => !IsLocked && CurrentSession?.Role >= role;
        public Task<DfuiLoginResult> SignInAsync(DfuiLoginRequest request, CancellationToken cancellationToken = default) { SignIns++; throw new InvalidOperationException("Review must not sign in."); }
        public void Lock() { Revision++; IsLocked = true; _locks?.Invoke(this, true); }
        public void SignOut() => Change(null);
        public void Change(DfuiUserSession? session) { Revision++; CurrentSession = session; _sessions?.Invoke(this, session); }
    }
    private sealed class Validator(UiDispatcher dispatcher) : IDfuiAuthenticator
    {
        public int Calls; public bool WasOnUi; public readonly TaskCompletionSource Started = Signal();
        public Task? Wait; public Exception? Error; public DfuiLoginResult Response = DfuiLoginResult.Success(Session("ENG-02"));
        public async Task<DfuiLoginResult> AuthenticateAsync(DfuiLoginRequest request, CancellationToken cancellationToken = default)
        {
            Calls++; WasOnUi = dispatcher.HasThreadAccess; Started.TrySetResult();
            if (Wait is not null) await Wait; cancellationToken.ThrowIfCancellationRequested();
            if (Error is not null) throw Error; return Response;
        }
    }
    private sealed class Policy : IDfuiAuthorizationPolicy
    {
        public bool Allowed = true; public DfuiUserSession? Checked; public Exception? Error;
        public bool Allows(DfuiUserSession session, string permission) { Checked = session; if (Error is not null) throw Error; return Allowed; }
    }
    private sealed class Audit : IDfuiReAuthAuditSink
    {
        public readonly List<DfuiReAuthAuditRecord> Records = []; public readonly TaskCompletionSource Started = Signal(); public Task? Wait; public Exception? Error; public Action? OnRecord;
        public async Task RecordAsync(DfuiReAuthAuditRecord record, CancellationToken cancellationToken = default)
        { Records.Add(record); Started.TrySetResult(); OnRecord?.Invoke(); if (Wait is not null) await Wait.WaitAsync(cancellationToken); if (Error is not null) throw Error; }
    }
    private sealed class Call(Func<DfuiLoginRequest, CancellationToken, Task<DfuiReAuthResult>>? verify, CancellationToken token)
    {
        public readonly TaskCompletionSource<DfuiReAuthResult> Result = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public CancellationToken Token => token; public bool IsConfirmation => verify is null;
        public Task<DfuiReAuthResult> Verify(DfuiLoginRequest credentials) => verify!(credentials, token);
        public void Close(DfuiReAuthResult result) => Result.TrySetResult(result);
    }
    private sealed class Presenter(UiDispatcher dispatcher) : IDfuiReAuthPresenter
    {
        public readonly Channel<Call> Calls = Channel.CreateUnbounded<Call>(); public bool AllOnUi = true;
        public async Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken cancellationToken)
        { AllOnUi &= dispatcher.HasThreadAccess; var call = new Call(null, cancellationToken); Calls.Writer.TryWrite(call); await call.Result.Task; return new(DfuiDialogStatus.Dismissed); }
        public async Task<DfuiReAuthResult> ShowReAuthAsync(DfuiReAuthRequest request, Func<DfuiLoginRequest, CancellationToken, Task<DfuiReAuthResult>> verify, CancellationToken cancellationToken)
        { AllOnUi &= dispatcher.HasThreadAccess; var call = new Call(verify, cancellationToken); Calls.Writer.TryWrite(call); return await call.Result.Task; }
    }
    private sealed class UiContext(BlockingCollection<Action> queue) : SynchronizationContext
    {
        public override void Post(SendOrPostCallback callback, object? state)
        { try { queue.TryAdd(() => callback(state)); } catch (InvalidOperationException) { } }
    }
    private sealed class UiDispatcher : IDfuiDispatcher, IDisposable
    {
        private readonly BlockingCollection<Action> _queue = new(); private readonly Thread _thread;
        public UiDispatcher()
        { _thread = new Thread(() => { SynchronizationContext.SetSynchronizationContext(new UiContext(_queue)); foreach (var action in _queue.GetConsumingEnumerable()) action(); }) { IsBackground = true }; _thread.Start(); }
        public bool IsAttached => true; public bool HasThreadAccess => Environment.CurrentManagedThreadId == _thread.ManagedThreadId;
        public void Attach(DispatcherQueue queue) { }
        public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => EnqueueAsync(() => { action(); return Task.CompletedTask; }, priority);
        public async Task<T> EnqueueAsync<T>(Func<T> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        { T? result = default; await EnqueueAsync(() => { result = action(); }, priority); return result!; }
        public Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        { var completion = Signal(); _queue.Add(async () => { try { await action(); completion.TrySetResult(); } catch (Exception error) { completion.TrySetException(error); } }); return completion.Task; }
        public void Dispose() { _queue.CompleteAdding(); _thread.Join(TimeSpan.FromSeconds(5)); _queue.Dispose(); }
    }
}
