// ============================================================================
// 文件名称 / File Name   : ReAuthTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 ReAuth 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for ReAuth.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对身份验证和会话权限。
//                          Checks identity and session permissions using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

/// <summary>
/// 验证 ReAuth 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for ReAuth.</para>
/// </summary>
[TestClass]
public sealed class ReAuthTests
{
    private static DfuiUserSession Session(string account, DfuiRole role = DfuiRole.Engineer) => new(account, account, role, "test", DateTimeOffset.UtcNow);
    private static DfuiReAuthRequest Request() => new() { Title = "Review", Action = "Recipe.Apply", Target = "ST-01", RequiredPermission = "Recipe.Edit" };
    private static DfuiLoginRequest Credentials() => new(DfuiLoginKind.Password, "ENG-02", "fixture-secret-only");
    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// 验证 ReAuthTests 的场景 ReAuthRegistrationIsIdempotentAndHostLocal，核对触发条件和可观察结果。
    /// <para>Checks that re Auth Registration Is Idempotent And Host Local.</para>
    /// </summary>
    [TestMethod]
    public void ReAuthRegistrationIsIdempotentAndHostLocal()
    {
        using var f = new Fixture(); using var other = new Fixture();
        Assert.AreEqual(1, f.Host.GetServices<IDfuiReAuthService>().Count());
        Assert.AreEqual(1, f.Host.GetServices<IDfuiReAuthAuditSink>().Count());
        Assert.AreNotSame(f.Service, other.Service);
    }

    /// <summary>
    /// 检查 ReAuth 场景结束时 <c>f.Validator.WasOnUi</c> 为假。
    /// <para>Checks that Approved Review Preserves Operator And Audits Both Identities. The final condition <c>f.Validator.WasOnUi</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 ReAuthTests 的场景 InvalidCredentialsAndInvalidSuccessfulSessionNeverApprove，核对触发条件和可观察结果。
    /// <para>Checks that invalid Credentials And Invalid Successful Session Never Approve.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 ReAuth 场景下核对 <c>f.Audit.Records.Single().Status</c>，期望结果为 <c>DfuiReAuthStatus.Denied</c>。
    /// <para>Checks that Same Operator Insufficient Role And Missing Permission Are Denied by comparing <c>f.Audit.Records.Single().Status</c> with <c>DfuiReAuthStatus.Denied</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 ReAuthTests 的场景 ValidatorAndPermissionFailuresFailClosedWithoutLeakingTheirMessage，核对触发条件和可观察结果。
    /// <para>Checks that validator And Permission Failures Fail Closed Without Leaking Their Message.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 ReAuth 场景下核对 <c>f.Auth.Subscribers</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Network Validation Cannot Approve After Lock Sign Out Switch Or Undispatched Revision Change by comparing <c>f.Auth.Subscribers</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 ReAuth 场景下核对 <c>f.Audit.Records.Select(r =&gt; r.AttemptId).Distinct().Count()</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Audit Commit Must Finish And Session Is Checked Again After Io by comparing <c>f.Audit.Records.Select(r =&gt; r.AttemptId).Distinct().Count()</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 ReAuth 场景下核对 <c>f.Auth.SignIns</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Audit Admission Or Commit Failure Cannot Become Approval by comparing <c>f.Auth.SignIns</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 ReAuth 场景结束时 <c>f.Presenter.AllOnUi</c> 为真。
    /// <para>Checks that Review Shares Confirmation Queue And Waits For Native Closure. The final condition <c>f.Presenter.AllOnUi</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ReviewSharesConfirmationQueueAndWaitsForNativeClosure()
    {
        using var f = new Fixture(); var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next();
        var next = f.Window.ShowAsync(new() { Title = "After review" }); var result = await call.Verify(Credentials());
        Assert.IsFalse(f.Presenter.Calls.Reader.TryRead(out _)); Assert.IsFalse(next.IsCompleted);
        call.Close(result); await task; var confirmation = await f.Next(); Assert.IsTrue(confirmation.IsConfirmation);
        confirmation.Close(new(DfuiReAuthStatus.Dismissed)); await next; Assert.IsTrue(f.Presenter.AllOnUi);
    }

    /// <summary>
    /// 在 ReAuth 场景下核对 <c>f.Auth.Subscribers</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Queue Overflow And Canceled Waiter Do Not Validate Credentials by comparing <c>f.Auth.Subscribers</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 ReAuth 场景下核对 <c>f.Auth.Subscribers</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Caller Cancellation Waits For Validator And Native Closure Before Next Request by comparing <c>f.Auth.Subscribers</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 ReAuth 场景下核对 <c>f.Auth.Subscribers</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Window Closure Cancels Requests And Releases Session Observers by comparing <c>f.Auth.Subscribers</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WindowClosureCancelsRequestsAndReleasesSessionObservers()
    {
        using var f = new Fixture(); var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next();
        f.Window.Dispose(); Assert.AreEqual(DfuiReAuthStatus.WindowClosed, (await task).Status);
        Assert.IsTrue(call.Token.IsCancellationRequested); Assert.AreEqual(0, f.Auth.Subscribers);
        call.Close(new(DfuiReAuthStatus.Dismissed));
    }

    /// <summary>
    /// 验证 ReAuthTests 的场景 PresenterCannotForgeApprovalOrPromoteAnExplicitDismissal，核对触发条件和可观察结果。
    /// <para>Checks that presenter Cannot Forge Approval Or Promote An Explicit Dismissal.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 ReAuth 场景下核对 <c>(await task).Status</c>，期望结果为 <c>DfuiReAuthStatus.Dismissed</c>。
    /// <para>Checks that Early Presenter Return Cancels And Awaits An Uncooperative Validator by comparing <c>(await task).Status</c> with <c>DfuiReAuthStatus.Dismissed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 ReAuth 场景下核对 <c>f.Auth.Subscribers</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Missing Window And Missing Operator Never Open Or Approve by comparing <c>f.Auth.Subscribers</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task MissingWindowAndMissingOperatorNeverOpenOrApprove()
    {
        using var f = new Fixture(); Assert.AreEqual(DfuiReAuthStatus.WindowClosed, (await f.Service.VerifyAsync("missing", Request())).Status);
        f.Auth.SignOut(); Assert.AreNotEqual(DfuiReAuthStatus.Approved, (await f.Service.VerifyAsync("main", Request())).Status);
        Assert.IsFalse(f.Presenter.Calls.Reader.TryRead(out _)); Assert.AreEqual(0, f.Auth.Subscribers);
    }

    /// <summary>
    /// 在 ReAuth 场景下核对 <c>f.Validator.Calls</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Malformed Policy And Credential Inputs Cannot Reach Authenticator by comparing <c>f.Validator.Calls</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task MalformedPolicyAndCredentialInputsCannotReachAuthenticator()
    {
        using var f = new Fixture();
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => f.Service.VerifyAsync("main", new() { Title = "Review", Action = "A", Target = "T", RequiredRole = DfuiRole.None }));
        var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next();
        call.Close(await call.Verify(new(DfuiLoginKind.QrScan, "ENG-02", "fixture")));
        Assert.AreEqual(DfuiReAuthStatus.Denied, (await task).Status); Assert.AreEqual(0, f.Validator.Calls);
    }

    /// <summary>
    /// 验证 ReAuthTests 的场景 RepeatedReviewerFailuresAreThrottledWithoutLockingOrReplacingTheOperator，核对触发条件和可观察结果。
    /// <para>Checks that repeated Reviewer Failures Are Throttled Without Locking Or Replacing The Operator.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 ReAuth 场景下核对 <c>(await task).Status</c>，期望结果为 <c>DfuiReAuthStatus.AuditFailed</c>。
    /// <para>Checks that Missing Confirming Audit Sink Does Not Silently Approve by comparing <c>(await task).Status</c> with <c>DfuiReAuthStatus.AuditFailed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task MissingConfirmingAuditSinkDoesNotSilentlyApprove()
    {
        using var f = new Fixture(registerAudit: false);
        var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next(); call.Close(await call.Verify(Credentials()));
        Assert.AreEqual(DfuiReAuthStatus.AuditFailed, (await task).Status);
    }

    /// <summary>
    /// 在 ReAuth 场景下核对 <c>f.Auth.Subscribers</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Window Closed During Audit Commit Invalidates An Otherwise Approved Review by comparing <c>f.Auth.Subscribers</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WindowClosedDuringAuditCommitInvalidatesAnOtherwiseApprovedReview()
    {
        using var f = new Fixture(); var commit = Signal(); f.Audit.Wait = commit.Task;
        var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next(); call.Close(await call.Verify(Credentials()));
        await f.Audit.Started.Task.WaitAsync(TimeSpan.FromSeconds(5)); f.Window.Dispose(); commit.TrySetResult();
        Assert.AreEqual(DfuiReAuthStatus.WindowClosed, (await task).Status);
        Assert.AreEqual(DfuiReAuthStatus.WindowClosed, f.Audit.Records.Last().Status); Assert.AreEqual(0, f.Auth.Subscribers);
    }

    /// <summary>
    /// 在 ReAuth 场景下核对 <c>f.Auth.Subscribers</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Completed Denial Is Audited Even When Page Cancels Before Native Close by comparing <c>f.Auth.Subscribers</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 ReAuth 场景下核对 <c>(await task.WaitAsync(TimeSpan.FromSeconds(5))).Status</c>，期望结果为 <c>DfuiReAuthStatus.AuditFailed</c>。
    /// <para>Checks that Audit Deadline Never Becomes Approval by comparing <c>(await task.WaitAsync(TimeSpan.FromSeconds(5))).Status</c> with <c>DfuiReAuthStatus.AuditFailed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task AuditDeadlineNeverBecomesApproval()
    {
        using var f = new Fixture(auditTimeout: TimeSpan.FromMilliseconds(40)); f.Audit.Wait = Signal().Task;
        var task = f.Service.VerifyAsync("main", Request()); var call = await f.Next(); call.Close(await call.Verify(Credentials()));
        Assert.AreEqual(DfuiReAuthStatus.AuditFailed, (await task.WaitAsync(TimeSpan.FromSeconds(5))).Status);
    }

    private sealed class Fixture : IDisposable
    {
        /// <summary>
        /// 记录 Fixture 场景中的 Dispatcher，用于核对预期和实际行为。
        /// <para>Captures dispatcher for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public readonly UiDispatcher Dispatcher = new();
        /// <summary>
        /// 记录 Fixture 场景中的 Auth，用于核对预期和实际行为。
        /// <para>Captures auth for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public readonly Auth Auth = new();
        /// <summary>
        /// 记录 Fixture 场景中的 Policy，用于核对预期和实际行为。
        /// <para>Captures policy for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public readonly Policy Policy = new();
        /// <summary>
        /// 记录 Fixture 场景中的 Audit，用于核对预期和实际行为。
        /// <para>Captures audit for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public readonly Audit Audit = new();
        /// <summary>
        /// 记录 Fixture 场景中的 Validator，用于核对预期和实际行为。
        /// <para>Captures validator for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public readonly Validator Validator;
        /// <summary>
        /// 记录 Fixture 场景中的 Presenter，用于核对预期和实际行为。
        /// <para>Captures presenter for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public readonly Presenter Presenter;
        /// <summary>
        /// 记录 Fixture 场景中的 Host，用于核对预期和实际行为。
        /// <para>Captures host for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public readonly ServiceProvider Host;
        /// <summary>
        /// 记录 Fixture 场景中的 Window，用于核对预期和实际行为。
        /// <para>Captures window for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public readonly IDfuiDialogWindow Window;
        /// <summary>
        /// 由当前实例的 <c>Host.GetRequiredService&lt;IDfuiReAuthService&gt;()</c> 计算，读取时以 Fixture 的状态为准。
        /// <para>Derived from <c>Host.GetRequiredService&lt;IDfuiReAuthService&gt;()</c> in the current Fixture context.</para>
        /// </summary>
        public IDfuiReAuthService Service => Host.GetRequiredService<IDfuiReAuthService>();
        /// <summary>
        /// 为 Fixture 绑定本次使用的依赖与初始条件（capacity, maxFailures, registerAudit, auditTimeout）。
        /// <para>Initializes Fixture with the supplied capacity, maxFailures, registerAudit, auditTimeout context.</para>
        /// </summary>
        /// <param name="capacity">用于初始化 QueueCapacity 的 int 值。省略时为 <c>32</c>。 / int value used to initialize QueueCapacity. Defaults to <c>32</c>.</param>
        /// <param name="maxFailures">用于初始化 MaxFailedAttempts 的 int 值。省略时为 <c>5</c>。 / int value used to initialize MaxFailedAttempts. Defaults to <c>5</c>.</param>
        /// <param name="registerAudit">传给 Fixture 的 bool 输入。省略时为 <c>true</c>。 / bool input to Fixture. Defaults to <c>true</c>.</param>
        /// <param name="auditTimeout">本次处理的 auditTimeout 字节区间，不得超出可用长度。省略时为 <c>null</c>。 / Byte range for audit timeout, bounded by the available length. Defaults to <c>null</c>.</param>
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
        /// <summary>
        /// 在 Fixture 中核对 Next 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the next scenario in Fixture within the supplied test conditions.</para>
        /// </summary>
        /// <returns>异步完成后提供 Next 的处理结果。 / Await for the result of next.</returns>
        public async Task<Call> Next() => await Presenter.Calls.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose() { Window.Dispose(); Host.Dispose(); Dispatcher.Dispose(); }
    }
    private sealed class Auth : IDfuiAuthService, IDfuiSessionRevision
    {
        private EventHandler<DfuiUserSession?>? _sessions; private EventHandler<bool>? _locks;
        /// <summary>
        /// 由当前实例的 <c>(_sessions?.GetInvocationList().Length ?? 0) + (_locks?.GetInvocationList().Length ?? 0)</c> 计算，读取时以 Auth 的状态为准。
        /// <para>Derived from <c>(_sessions?.GetInvocationList().Length ?? 0) + (_locks?.GetInvocationList().Length ?? 0)</c> in the current Auth context.</para>
        /// </summary>
        public int Subscribers => (_sessions?.GetInvocationList().Length ?? 0) + (_locks?.GetInvocationList().Length ?? 0);
        /// <summary>
        /// 记录 Auth 场景中的 SignIns，用于核对预期和实际行为。
        /// <para>Captures sign ins for comparing expected and observed behavior in Auth.</para>
        /// </summary>
        public int SignIns;
        /// <summary>
        /// 供提交方检测并发修改，使用前应与当前版本核对。
        /// <para>Lets a submitter detect concurrent changes by comparing revisions.</para>
        /// </summary>
        public long Revision { get; set; }
        /// <summary>
        /// 记录 Auth 场景中的 CurrentSession，用于核对预期和实际行为。
        /// <para>Captures current session for comparing expected and observed behavior in Auth.</para>
        /// </summary>
        public DfuiUserSession? CurrentSession { get; private set; } = Session("OP-01", DfuiRole.Operator);
        /// <summary>
        /// 当前身份是否已通过认证，具体操作仍须授权。
        /// <para>Whether identity has been verified independently of authorization.</para>
        /// </summary>
        public bool IsAuthenticated => CurrentSession is not null;
        /// <summary>
        /// 当前交互受到锁定限制，恢复前须重新确认状态。
        /// <para>Interaction remains locked pending state verification.</para>
        /// </summary>
        public bool IsLocked { get; private set; }
        /// <summary>
        /// 在 Auth 的 Session Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies Auth subscribers of Session Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler<DfuiUserSession?>? SessionChanged { add => _sessions += value; remove => _sessions -= value; }
        /// <summary>
        /// 在 Auth 的 Lock State Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies Auth subscribers of Lock State Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler<bool>? LockStateChanged { add => _locks += value; remove => _locks -= value; }
        /// <summary>
        /// 在 Auth 中核对 Has Role 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the has role scenario in Auth within the supplied test conditions.</para>
        /// </summary>
        /// <param name="role">传给 HasRole 的 DfuiRole 输入。 / DfuiRole input to HasRole.</param>
        /// <returns>满足 HasRole 判定条件时为真。 / True when the has role condition holds.</returns>
        public bool HasRole(DfuiRole role) => !IsLocked && CurrentSession?.Role >= role;
        /// <summary>
        /// 在 Auth 中核对 Sign In 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the sign in scenario in Auth within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 SignInAsync 的处理结果。 / Await for the result of sign in.</returns>
        /// <exception cref="InvalidOperationException">当前状态无法完成 SignInAsync 所要求的操作。 / The current state prevents completion of sign in async.</exception>
        public Task<DfuiLoginResult> SignInAsync(DfuiLoginRequest request, CancellationToken cancellationToken = default) { SignIns++; throw new InvalidOperationException("Review must not sign in."); }
        /// <summary>
        /// 在 Auth 中核对 Lock 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the lock scenario in Auth within the supplied test conditions.</para>
        /// </summary>
        public void Lock() { Revision++; IsLocked = true; _locks?.Invoke(this, true); }
        /// <summary>
        /// 在 Auth 中核对 Sign Out 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the sign out scenario in Auth within the supplied test conditions.</para>
        /// </summary>
        public void SignOut() => Change(null);
        /// <summary>
        /// 在 Auth 中核对 Change 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the change scenario in Auth within the supplied test conditions.</para>
        /// </summary>
        /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
        public void Change(DfuiUserSession? session) { Revision++; CurrentSession = session; _sessions?.Invoke(this, session); }
    }
    private sealed class Validator(UiDispatcher dispatcher) : IDfuiAuthenticator
    {
        /// <summary>
        /// 记录 Validator 场景中的 Calls，用于核对预期和实际行为。
        /// <para>Captures calls for comparing expected and observed behavior in Validator.</para>
        /// </summary>
        public int Calls;
        /// <summary>
        /// 供 Validator 在处理 Was On Ui 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for was on ui in Validator. Re-evaluate after a state change.</para>
        /// </summary>
        public bool WasOnUi;
        /// <summary>
        /// 供等待方观察 Validator 的 Started 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Started milestone in Validator without relying on fixed delays.</para>
        /// </summary>
        public readonly TaskCompletionSource Started = Signal();
        /// <summary>
        /// 记录 Validator 场景中的 Wait，用于核对预期和实际行为。
        /// <para>Captures wait for comparing expected and observed behavior in Validator.</para>
        /// </summary>
        public Task? Wait;
        /// <summary>
        /// 记录 Validator 场景中的 Error，用于核对预期和实际行为。
        /// <para>Captures error for comparing expected and observed behavior in Validator.</para>
        /// </summary>
        public Exception? Error;
        /// <summary>
        /// 记录 Validator 场景中的 Response，用于核对预期和实际行为。
        /// <para>Captures response for comparing expected and observed behavior in Validator.</para>
        /// </summary>
        public DfuiLoginResult Response = DfuiLoginResult.Success(Session("ENG-02"));
        /// <summary>
        /// 根据本次身份验证输入判断会话能否建立，不得在诊断中记录凭据。
        /// <para>Evaluates sign-in for the current attempt without logging credentials.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 AuthenticateAsync 的处理结果。 / Await for the result of authenticate.</returns>
        public async Task<DfuiLoginResult> AuthenticateAsync(DfuiLoginRequest request, CancellationToken cancellationToken = default)
        {
            Calls++; WasOnUi = dispatcher.HasThreadAccess; Started.TrySetResult();
            if (Wait is not null) await Wait; cancellationToken.ThrowIfCancellationRequested();
            if (Error is not null) throw Error; return Response;
        }
    }
    private sealed class Policy : IDfuiAuthorizationPolicy
    {
        /// <summary>
        /// 供 Policy 在处理 Allowed 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for allowed in Policy. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Allowed = true;
        /// <summary>
        /// 记录 Policy 场景中的 Checked，用于核对预期和实际行为。
        /// <para>Captures checked for comparing expected and observed behavior in Policy.</para>
        /// </summary>
        public DfuiUserSession? Checked;
        /// <summary>
        /// 记录 Policy 场景中的 Error，用于核对预期和实际行为。
        /// <para>Captures error for comparing expected and observed behavior in Policy.</para>
        /// </summary>
        public Exception? Error;
        /// <summary>
        /// 在 Policy 中核对 Allows 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the allows scenario in Policy within the supplied test conditions.</para>
        /// </summary>
        /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
        /// <param name="permission">传给 Allows 的 string 输入。 / string input to Allows.</param>
        /// <returns>满足 Allows 判定条件时为真。 / True when the allows condition holds.</returns>
        public bool Allows(DfuiUserSession session, string permission) { Checked = session; if (Error is not null) throw Error; return Allowed; }
    }
    private sealed class Audit : IDfuiReAuthAuditSink
    {
        /// <summary>
        /// 记录 Audit 场景中的 Records，用于核对预期和实际行为。
        /// <para>Captures records for comparing expected and observed behavior in Audit.</para>
        /// </summary>
        public readonly List<DfuiReAuthAuditRecord> Records = [];
        /// <summary>
        /// 供等待方观察 Audit 的 Started 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Started milestone in Audit without relying on fixed delays.</para>
        /// </summary>
        public readonly TaskCompletionSource Started = Signal();
        /// <summary>
        /// 记录 Audit 场景中的 Wait，用于核对预期和实际行为。
        /// <para>Captures wait for comparing expected and observed behavior in Audit.</para>
        /// </summary>
        public Task? Wait;
        /// <summary>
        /// 记录 Audit 场景中的 Error，用于核对预期和实际行为。
        /// <para>Captures error for comparing expected and observed behavior in Audit.</para>
        /// </summary>
        public Exception? Error;
        /// <summary>
        /// 记录 Audit 场景中的 OnRecord，用于核对预期和实际行为。
        /// <para>Captures on record for comparing expected and observed behavior in Audit.</para>
        /// </summary>
        public Action? OnRecord;
        /// <summary>
        /// 在 Audit 中核对 Record 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the record scenario in Audit within the supplied test conditions.</para>
        /// </summary>
        /// <param name="record">传给 Add 的 DfuiReAuthAuditRecord 输入。 / DfuiReAuthAuditRecord input to Add.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task RecordAsync(DfuiReAuthAuditRecord record, CancellationToken cancellationToken = default)
        { Records.Add(record); Started.TrySetResult(); OnRecord?.Invoke(); if (Wait is not null) await Wait.WaitAsync(cancellationToken); if (Error is not null) throw Error; }
    }
    private sealed class Call(Func<DfuiLoginRequest, CancellationToken, Task<DfuiReAuthResult>>? verify, CancellationToken token)
    {
        /// <summary>
        /// 供等待方观察 Call 的 Result 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Result milestone in Call without relying on fixed delays.</para>
        /// </summary>
        public readonly TaskCompletionSource<DfuiReAuthResult> Result = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 向本次操作传播取消请求，不能替代资源释放确认。
        /// <para>Propagates cancellation for the operation without certifying resource release.</para>
        /// </summary>
        public CancellationToken Token => token;
        /// <summary>
        /// 供 Call 在处理 Is Confirmation 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for is confirmation in Call. Re-evaluate after a state change.</para>
        /// </summary>
        public bool IsConfirmation => verify is null;
        /// <summary>
        /// 在 Call 中核对 Verify 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the verify scenario in Call within the supplied test conditions.</para>
        /// </summary>
        /// <param name="credentials">传给 Verify 的 DfuiLoginRequest 输入。 / DfuiLoginRequest input to Verify.</param>
        /// <returns>异步完成后提供 Verify 的处理结果。 / Await for the result of verify.</returns>
        public Task<DfuiReAuthResult> Verify(DfuiLoginRequest credentials) => verify!(credentials, token);
        /// <summary>
        /// 在 Call 中核对 Close 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the close scenario in Call within the supplied test conditions.</para>
        /// </summary>
        /// <param name="result">传给 TrySetResult 的 DfuiReAuthResult 输入。 / DfuiReAuthResult input to TrySetResult.</param>
        public void Close(DfuiReAuthResult result) => Result.TrySetResult(result);
    }
    private sealed class Presenter(UiDispatcher dispatcher) : IDfuiReAuthPresenter
    {
        /// <summary>
        /// 记录 Presenter 场景中的 Calls，用于核对预期和实际行为。
        /// <para>Captures calls for comparing expected and observed behavior in Presenter.</para>
        /// </summary>
        public readonly Channel<Call> Calls = Channel.CreateUnbounded<Call>();
        /// <summary>
        /// 供 Presenter 在处理 All On Ui 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for all on ui in Presenter. Re-evaluate after a state change.</para>
        /// </summary>
        public bool AllOnUi = true;
        /// <summary>
        /// 在 Presenter 中核对 Show 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the show scenario in Presenter within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 ShowAsync 的处理结果。 / Await for the result of show.</returns>
        public async Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken cancellationToken)
        { AllOnUi &= dispatcher.HasThreadAccess; var call = new Call(null, cancellationToken); Calls.Writer.TryWrite(call); await call.Result.Task; return new(DfuiDialogStatus.Dismissed); }
        /// <summary>
        /// 在 Presenter 中核对 Show Re Auth 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the show re auth scenario in Presenter within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="verify">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 ShowReAuthAsync 的处理结果。 / Await for the result of show re auth.</returns>
        public async Task<DfuiReAuthResult> ShowReAuthAsync(DfuiReAuthRequest request, Func<DfuiLoginRequest, CancellationToken, Task<DfuiReAuthResult>> verify, CancellationToken cancellationToken)
        { AllOnUi &= dispatcher.HasThreadAccess; var call = new Call(verify, cancellationToken); Calls.Writer.TryWrite(call); return await call.Result.Task; }
    }
    private sealed class UiContext(BlockingCollection<Action> queue) : SynchronizationContext
    {
        /// <inheritdoc />
        /// <remarks>
        /// 在 UiContext 中核对 Post 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the post scenario in UiContext within the supplied test conditions.</para>
        /// </remarks>
        public override void Post(SendOrPostCallback callback, object? state)
        { try { queue.TryAdd(() => callback(state)); } catch (InvalidOperationException) { } }
    }
    private sealed class UiDispatcher : IDfuiDispatcher, IDisposable
    {
        private readonly BlockingCollection<Action> _queue = new(); private readonly Thread _thread;
        /// <summary>
        /// 建立 UiDispatcher 的初始状态，供身份验证和会话权限使用。
        /// <para>Prepares the initial UiDispatcher state for identity and session permissions.</para>
        /// </summary>
        public UiDispatcher()
        { _thread = new Thread(() => { SynchronizationContext.SetSynchronizationContext(new UiContext(_queue)); foreach (var action in _queue.GetConsumingEnumerable()) action(); }) { IsBackground = true }; _thread.Start(); }
        /// <summary>
        /// 当前是否已建立绑定，用于避免重复挂接。
        /// <para>Whether an attachment exists, used to prevent duplicate registration.</para>
        /// </summary>
        public bool IsAttached => true;
        /// <summary>
        /// 判断能否直接更新所属线程的对象，否则应交给调度器。
        /// <para>Checks whether work can run inline or must return to the owning dispatcher.</para>
        /// </summary>
        public bool HasThreadAccess => Environment.CurrentManagedThreadId == _thread.ManagedThreadId;
        /// <summary>
        /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
        /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
        /// </summary>
        /// <param name="queue">传给 Attach 的 DispatcherQueue 输入。 / DispatcherQueue input to Attach.</param>
        public void Attach(DispatcherQueue queue) { }
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => EnqueueAsync(() => { action(); return Task.CompletedTask; }, priority);
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <typeparam name="T">约束 EnqueueAsync 所用的 T 类型。 / Type used for the T contract in EnqueueAsync.</typeparam>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>异步完成后提供 EnqueueAsync 的处理结果。 / Await for the result of enqueue.</returns>
        public async Task<T> EnqueueAsync<T>(Func<T> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        { T? result = default; await EnqueueAsync(() => { result = action(); }, priority); return result!; }
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        { var completion = Signal(); _queue.Add(async () => { try { await action(); completion.TrySetResult(); } catch (Exception error) { completion.TrySetException(error); } }); return completion.Task; }
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose() { _queue.CompleteAdding(); _thread.Join(TimeSpan.FromSeconds(5)); _queue.Dispose(); }
    }
}
