// ============================================================================
// 文件名称 / File Name   : CommunicationOwnedMessagesTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationOwnedMessages 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationOwnedMessages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 通过独立用例核对消息接收和投递。
//                          Checks message reception and delivery using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationOwnedMessages 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationOwnedMessages.</para>
/// </summary>
[TestClass]
public sealed class CommunicationOwnedMessagesTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static readonly DateTimeOffset Received = new(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);
    private static CommunicationSessionId Session() => new("message-device", 1, Guid.NewGuid());
    private static CommunicationDeviceDefinition Definition() => new("message-device", "Fixture", "fixture:message");
    private static CommunicationMessageEnvelope Message(CommunicationSessionId session, long sequence)
        => new(session, "events", sequence, [42], Received);

    private static CommunicationSessionOwner Owner(ICommunicationSessionLifetime driver, CommunicationSessionId session,
        CommunicationMessageInboxOptions? inboxOptions = null, TimeSpan? grace = null)
        => CommunicationSessionOwner.CreateWithMessages(new ControlledSessionFactory((_, _) => driver),
            Definition(), session, new(stopGracePeriod: grace ?? TimeSpan.FromSeconds(2)), null, null,
            null, null, new(inboxOptions));

    /// <summary>
    /// 验证 CommunicationOwnedMessagesTests 的场景 MessageReceiverIsColdUntilExplicitOpenCompletes，核对触发条件和可观察结果。
    /// <para>Checks that message Receiver Is Cold Until Explicit Open Completes.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task MessageReceiverIsColdUntilExplicitOpenCompletes()
    {
        var session = Session();
        var driver = new MessageDriver(new() { HoldOpen = true });
        var owner = Owner(driver, session);
        try
        {
            Assert.IsNull(owner.GetMessageSnapshot());
            await owner.StartAsync();
            await driver.Lifetime.OpenGate.Reached.WaitAsync(Deadline);
            Assert.IsFalse(driver.ReceiveStarted.IsCompleted);
            Assert.IsNull(owner.GetMessageSnapshot());
            driver.Lifetime.OpenGate.Release();
            await owner.Ready.WaitAsync(Deadline);
            await driver.ReceiveStarted.WaitAsync(Deadline);
            Assert.IsNotNull(owner.GetMessageSnapshot());
        }
        finally { driver.AllowReceive(); await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
    }

    /// <summary>
    /// 验证 CommunicationOwnedMessagesTests 拒绝不符合约束的输入，预期抛出 CommunicationSessionLifecycleException。
    /// <para>Checks that Explicit Message Opt In Requires An Actual Receiver And Releases The Session by requiring CommunicationSessionLifecycleException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ExplicitMessageOptInRequiresAnActualReceiverAndReleasesTheSession()
    {
        var driver = new ControlledSessionLifetime();
        var owner = Owner(driver, Session());
        await owner.StartAsync();
        await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.Ready.WaitAsync(Deadline));
        await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.Completion.WaitAsync(Deadline));
        Assert.IsTrue(owner.GetSnapshot().Failures.Contains(CommunicationSessionFailure.MessageNotSupported));
        Assert.AreEqual(CommunicationFailureKind.UnsupportedOperation, owner.GetSnapshot().Faults[0].Kind);
        Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
        Assert.AreEqual(1, driver.DisposeCalls);
        await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.DisposeAsync().AsTask());
    }

    /// <summary>
    /// 在 CommunicationOwnedMessages 场景下核对 <c>owner.GetMessageSnapshot()!.UndeliveredOnDispose</c>，期望结果为 <c>0L</c>。
    /// <para>Checks that Owned Receiver Delivers One Message And Rejects Another Generation by comparing <c>owner.GetMessageSnapshot()!.UndeliveredOnDispose</c> with <c>0L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OwnedReceiverDeliversOneMessageAndRejectsAnotherGeneration()
    {
        var session = Session();
        var driver = new MessageDriver();
        var owner = Owner(driver, session);
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Deadline);
            await driver.ReceiveStarted.WaitAsync(Deadline);
            driver.Send(Message(new(session.DeviceId, session.Generation + 1, Guid.NewGuid()), 0));
            driver.Send(Message(session, 0));
            var read = await owner.ReadMessagesAsync().WaitAsync(Deadline);
            Assert.AreEqual(session, read.Session);
            Assert.AreEqual(1, read.Messages.Count);
            Assert.AreEqual(0L, read.Messages[0].Sequence);
            Assert.AreEqual(1L, owner.GetMessageSnapshot()!.RejectedWrongSession);
            await owner.StopAsync().WaitAsync(Deadline);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(1, driver.Lifetime.StopCalls);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
            Assert.AreEqual(0L, owner.GetMessageSnapshot()!.UndeliveredOnDispose);
        }
        finally { await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
    }

    /// <summary>
    /// 检查 CommunicationOwnedMessages 场景结束时 <c>owner.GetMessageSnapshot()!.Disposed</c> 为真。
    /// <para>Checks that Stop Waits For Original Receive Enumerator Despite Cancellation And Abort. The final condition <c>owner.GetMessageSnapshot()!.Disposed</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StopWaitsForOriginalReceiveEnumeratorDespiteCancellationAndAbort()
    {
        var session = Session();
        var driver = new MessageDriver(holdReceive: true);
        var owner = Owner(driver, session, grace: TimeSpan.Zero);
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Deadline);
            await driver.ReceiveStarted.WaitAsync(Deadline);
            var stop = owner.StopAsync();
            await driver.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
            Assert.IsFalse(stop.IsCompleted);
            Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            Assert.AreEqual(0, driver.Lifetime.StopCalls);
            Assert.AreEqual(0, driver.Lifetime.DisposeCalls);
            driver.AllowReceive();
            await stop.WaitAsync(Deadline);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(1, driver.Lifetime.StopCalls);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
            Assert.IsTrue(owner.GetMessageSnapshot()!.Disposed);
        }
        finally { driver.AllowReceive(); await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
    }

    /// <summary>
    /// 在 CommunicationOwnedMessages 场景下核对 <c>driver.Lifetime.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Full Inbox Fails Session And Reports Undelivered Message Without Pretending Delivery by comparing <c>driver.Lifetime.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task FullInboxFailsSessionAndReportsUndeliveredMessageWithoutPretendingDelivery()
    {
        var session = Session();
        var driver = new MessageDriver();
        var owner = Owner(driver, session, new(maximumMessages: 1));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Deadline);
            await driver.ReceiveStarted.WaitAsync(Deadline);
            driver.Send(Message(session, 0));
            driver.Send(Message(session, 1));
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.Completion.WaitAsync(Deadline));
            Assert.IsTrue(owner.GetSnapshot().Failures.Contains(CommunicationSessionFailure.MessageBufferRejected));
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            var snapshot = owner.GetMessageSnapshot()!;
            Assert.AreEqual(1L, snapshot.Accepted);
            Assert.AreEqual(1L, snapshot.UndeliveredOnDispose);
            Assert.AreEqual(1L, snapshot.RejectedCapacity);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
        }
        finally
        {
            try { await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
            catch (CommunicationSessionLifecycleException) { }
        }
    }

    /// <summary>
    /// 检查 CommunicationOwnedMessages 场景结束时 <c>owner.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Stop Waits For Receiver Cancellation Callback Before Session Stop. The final condition <c>owner.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StopWaitsForReceiverCancellationCallbackBeforeSessionStop()
    {
        var session = Session();
        // Keep the enumerator alive after cancellation so the registered callback cannot
        // be removed before CancelAsync gets to run it on a busy Windows runner.
        var driver = new MessageDriver(holdReceive: true, holdCancellationCallback: true);
        var owner = Owner(driver, session, grace: TimeSpan.Zero);
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Deadline);
            await driver.ReceiveStarted.WaitAsync(Deadline);
            var stop = Task.Run(() => owner.StopAsync());
            await driver.CancellationCallbackEntered.WaitAsync(Deadline);
            Assert.IsFalse(stop.IsCompleted);
            Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            Assert.AreEqual(0, driver.Lifetime.StopCalls);
            driver.AllowReceive();
            driver.AllowCancellationCallback();
            await stop.WaitAsync(Deadline);
            Assert.AreEqual(1, driver.Lifetime.StopCalls);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { driver.AllowReceive(); driver.AllowCancellationCallback(); await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
    }

    /// <summary>
    /// 在 CommunicationOwnedMessages 场景下核对 <c>driver.Lifetime.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Unexpected Message Stream End Fails The Session Instead Of Claiming Healthy Stop by comparing <c>driver.Lifetime.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task UnexpectedMessageStreamEndFailsTheSessionInsteadOfClaimingHealthyStop()
    {
        var session = Session();
        var driver = new MessageDriver();
        var owner = Owner(driver, session);
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Deadline);
            await driver.ReceiveStarted.WaitAsync(Deadline);
            driver.EndStream();
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.Completion.WaitAsync(Deadline));
            Assert.IsTrue(owner.GetSnapshot().Failures.Contains(CommunicationSessionFailure.MessageStreamEndedUnexpectedly));
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
        }
        finally
        {
            try { await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
            catch (CommunicationSessionLifecycleException) { }
        }
    }

    private sealed class MessageDriver : ICommunicationSessionLifetime, ICommunicationMessageReceiver
    {
        private readonly Channel<CommunicationMessageEnvelope> _incoming = Channel.CreateBounded<CommunicationMessageEnvelope>(8);
        private readonly TaskCompletionSource _receiveGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _receiveStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _cancellationCallbackEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _cancellationCallbackGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly bool _holdCancellationCallback;

        /// <summary>
        /// 为 MessageDriver 绑定本次使用的依赖与初始条件（settings, holdReceive, holdCancellationCallback）。
        /// <para>Initializes MessageDriver with the supplied settings, holdReceive, holdCancellationCallback context.</para>
        /// </summary>
        /// <param name="settings">传给 MessageDriver 的 ControlledSessionSettings? 输入。省略时为 <c>null</c>。 / ControlledSessionSettings? input to MessageDriver. Defaults to <c>null</c>.</param>
        /// <param name="holdReceive">传给 MessageDriver 的 bool 输入。省略时为 <c>false</c>。 / bool input to MessageDriver. Defaults to <c>false</c>.</param>
        /// <param name="holdCancellationCallback">本次调用的 holdCancellationCallback 输入，按 bool 约定处理。省略时为 <c>false</c>。 / bool input for hold cancellation callback in this operation. Defaults to <c>false</c>.</param>
        public MessageDriver(ControlledSessionSettings? settings = null, bool holdReceive = false,
            bool holdCancellationCallback = false)
        {
            Lifetime = new(settings);
            _holdCancellationCallback = holdCancellationCallback;
            if (!holdReceive) AllowReceive();
            if (!holdCancellationCallback) AllowCancellationCallback();
        }

        /// <summary>
        /// 记录 MessageDriver 场景中的 Lifetime，用于核对预期和实际行为。
        /// <para>Captures lifetime for comparing expected and observed behavior in MessageDriver.</para>
        /// </summary>
        public ControlledSessionLifetime Lifetime { get; }
        /// <summary>
        /// 供等待方观察 MessageDriver 的 Receive Started 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Receive Started milestone in MessageDriver without relying on fixed delays.</para>
        /// </summary>
        public Task ReceiveStarted => _receiveStarted.Task;
        /// <summary>
        /// 供等待方观察 MessageDriver 的 Cancellation Callback Entered 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Cancellation Callback Entered milestone in MessageDriver without relying on fixed delays.</para>
        /// </summary>
        public Task CancellationCallbackEntered => _cancellationCallbackEntered.Task;
        /// <summary>
        /// 仅当所属工作真正退出后才可将此信号作为完成依据。
        /// <para>Use this signal as a shutdown barrier only once owned work has actually drained.</para>
        /// </summary>
        public Task Stopped => Lifetime.Stopped;
        /// <summary>
        /// 在 MessageDriver 中核对 Allow Receive 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the allow receive scenario in MessageDriver within the supplied test conditions.</para>
        /// </summary>
        public void AllowReceive() => _receiveGate.TrySetResult();
        /// <summary>
        /// 在 MessageDriver 中核对 Allow Cancellation Callback 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the allow cancellation callback scenario in MessageDriver within the supplied test conditions.</para>
        /// </summary>
        public void AllowCancellationCallback() => _cancellationCallbackGate.TrySetResult();
        /// <summary>
        /// 在 MessageDriver 中核对 End Stream 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the end stream scenario in MessageDriver within the supplied test conditions.</para>
        /// </summary>
        public void EndStream() => _incoming.Writer.TryComplete();
        /// <summary>
        /// 在 MessageDriver 中核对 Send 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the send scenario in MessageDriver within the supplied test conditions.</para>
        /// </summary>
        /// <param name="message">本次投递或记录的消息。 / Message to deliver or record.</param>
        public void Send(CommunicationMessageEnvelope message)
            => Assert.IsTrue(_incoming.Writer.TryWrite(message));
        /// <inheritdoc />
        /// <remarks>
        /// 按当前配置建立会话，打开任务完成前不能假定通道已就绪。
        /// <para>Opens the configured session. Wait for the open result before assuming readiness.</para>
        /// </remarks>
        public Task OpenAsync(CancellationToken cancellationToken) => Lifetime.OpenAsync(cancellationToken);
        /// <inheritdoc />
        /// <remarks>
        /// 请求中断在途调用，完成状态仍以原始操作的退出为准。
        /// <para>Requests interruption without treating the request itself as completion of the underlying operation.</para>
        /// </remarks>
        public void RequestAbort() => Lifetime.RequestAbort();
        /// <inheritdoc />
        /// <remarks>
        /// 发起有序停机，取消等待不表示后台工作已经结束。
        /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
        /// </remarks>
        public Task StopAsync(CancellationToken cancellationToken) => Lifetime.StopAsync(cancellationToken);
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public ValueTask DisposeAsync() => Lifetime.DisposeAsync();

        /// <summary>
        /// 在 MessageDriver 中核对 Receive 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the receive scenario in MessageDriver within the supplied test conditions.</para>
        /// </summary>
        /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>供调用方继续处理的 IAsyncEnumerable&lt;CommunicationMessageEnvelope&gt; 结果。 / IAsyncEnumerable&lt;CommunicationMessageEnvelope&gt; result for the caller of receive.</returns>
        public async IAsyncEnumerable<CommunicationMessageEnvelope> ReceiveAsync(CommunicationSessionId session,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            using var registration = _holdCancellationCallback
                ? cancellationToken.UnsafeRegister(_ =>
                {
                    _cancellationCallbackEntered.TrySetResult();
                    _cancellationCallbackGate.Task.GetAwaiter().GetResult();
                }, null)
                : default;
            _receiveStarted.TrySetResult();
            await _receiveGate.Task.ConfigureAwait(false); // Deliberately ignores cancellation in the held case.
            await foreach (var message in _incoming.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
                yield return message;
        }
    }
}
