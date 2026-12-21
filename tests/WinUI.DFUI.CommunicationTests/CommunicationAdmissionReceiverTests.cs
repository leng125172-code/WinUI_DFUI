// ============================================================================
// 文件名称 / File Name   : CommunicationAdmissionReceiverTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-13
// 修改记录 / History     : 2026-12-13 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationAdmissionReceiver 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationAdmissionReceiver.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-13
// 核心职责 / Core Duty   : 将 CommunicationTests 的实际输出与场景预期比对。
//                          Compare the observed CommunicationTests output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Threading.Channels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationAdmissionReceiver 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationAdmissionReceiver.</para>
/// </summary>
[TestClass]
public sealed class CommunicationAdmissionReceiverTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    private static CommunicationSessionOwner Owner(AdmissionDriver driver, CommunicationSessionId session)
        => CommunicationSessionOwner.CreateWithMessages(new ControlledSessionFactory((_, _) => driver),
            new(session.DeviceId, "Fixture", "fixture:admission"), session,
            new(stopGracePeriod: TimeSpan.Zero), null, null, null, null,
            new(new(maximumMessages: 1)));

    private static CommunicationMessageEnvelope Message(CommunicationSessionId session, long sequence)
        => new(session, "events", sequence, [42], DateTimeOffset.UnixEpoch);

    /// <summary>
    /// 在 CommunicationAdmissionReceiver 场景下核对 <c>driver.Lifetime.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Driver Acknowledges Only Messages Admitted By Bounded Host Inbox by comparing <c>driver.Lifetime.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DriverAcknowledgesOnlyMessagesAdmittedByBoundedHostInbox()
    {
        var session = new CommunicationSessionId("mqtt-device", 1, Guid.NewGuid());
        var driver = new AdmissionDriver();
        var owner = Owner(driver, session);
        try
        {
            await owner.StartAsync();
            await owner.Ready.WaitAsync(Deadline);
            await driver.Started.WaitAsync(Deadline);
            driver.Send(Message(session, 1));
            await driver.FirstAdmitted.WaitAsync(Deadline);
            Assert.AreEqual(1, driver.Acknowledgements);
            driver.Send(Message(session, 2));
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.Completion.WaitAsync(Deadline));
            Assert.AreEqual(1, driver.Acknowledgements);
            Assert.AreEqual(1, driver.Rejections);
            Assert.IsTrue(owner.GetSnapshot().Failures.Contains(CommunicationSessionFailure.MessageBufferRejected));
            Assert.AreEqual(1L, owner.GetMessageSnapshot()!.UndeliveredOnDispose);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
        }
        finally
        {
            try { await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
            catch (CommunicationSessionLifecycleException) { }
        }
    }

    /// <summary>
    /// 在 CommunicationAdmissionReceiver 场景下核对 <c>owner.GetMessageSnapshot()!.RejectedWrongSession</c>，期望结果为 <c>1L</c>。
    /// <para>Checks that Old Generation Is Never Acknowledged by comparing <c>owner.GetMessageSnapshot()!.RejectedWrongSession</c> with <c>1L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OldGenerationIsNeverAcknowledged()
    {
        var session = new CommunicationSessionId("mqtt-device", 1, Guid.NewGuid());
        var driver = new AdmissionDriver();
        var owner = Owner(driver, session);
        try
        {
            await owner.StartAsync();
            await owner.Ready.WaitAsync(Deadline);
            await driver.Started.WaitAsync(Deadline);
            driver.Send(Message(new(session.DeviceId, 2, Guid.NewGuid()), 1));
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.Completion.WaitAsync(Deadline));
            Assert.AreEqual(0, driver.Acknowledgements);
            Assert.AreEqual(1, driver.Rejections);
            Assert.AreEqual(1L, owner.GetMessageSnapshot()!.RejectedWrongSession);
        }
        finally
        {
            try { await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
            catch (CommunicationSessionLifecycleException) { }
        }
    }

    /// <summary>
    /// 在 CommunicationAdmissionReceiver 场景下核对 <c>driver.Lifetime.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Stop Waits For Original Admission Callback Work by comparing <c>driver.Lifetime.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StopWaitsForOriginalAdmissionCallbackWork()
    {
        var session = new CommunicationSessionId("mqtt-device", 1, Guid.NewGuid());
        var driver = new AdmissionDriver(holdAfterAdmission: true);
        var owner = Owner(driver, session);
        try
        {
            await owner.StartAsync();
            await owner.Ready.WaitAsync(Deadline);
            await driver.Started.WaitAsync(Deadline);
            driver.Send(Message(session, 1));
            await driver.FirstAdmitted.WaitAsync(Deadline);
            var stop = owner.StopAsync();
            await driver.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
            Assert.IsFalse(stop.IsCompleted);
            Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            Assert.AreEqual(0, driver.Lifetime.DisposeCalls);
            driver.AllowCompletion();
            await stop.WaitAsync(Deadline);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(0, driver.Acknowledgements);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
        }
        finally { driver.AllowCompletion(); await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
    }

    private sealed class AdmissionDriver : ICommunicationSessionLifetime, ICommunicationMessageAdmissionReceiver
    {
        private readonly Channel<CommunicationMessageEnvelope> _incoming = Channel.CreateBounded<CommunicationMessageEnvelope>(2);
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _firstAdmitted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly bool _holdAfterAdmission;
        private int _acknowledgements, _rejections;

        /// <summary>
        /// 为 AdmissionDriver 绑定本次使用的依赖与初始条件（holdAfterAdmission）。
        /// <para>Initializes AdmissionDriver with the supplied holdAfterAdmission context.</para>
        /// </summary>
        /// <param name="holdAfterAdmission">传给 AdmissionDriver 的 bool 输入。省略时为 <c>false</c>。 / bool input to AdmissionDriver. Defaults to <c>false</c>.</param>
        public AdmissionDriver(bool holdAfterAdmission = false)
        {
            _holdAfterAdmission = holdAfterAdmission;
            Lifetime = new();
            if (!holdAfterAdmission) AllowCompletion();
        }

        /// <summary>
        /// 记录 AdmissionDriver 场景中的 Lifetime，用于核对预期和实际行为。
        /// <para>Captures lifetime for comparing expected and observed behavior in AdmissionDriver.</para>
        /// </summary>
        public ControlledSessionLifetime Lifetime { get; }
        /// <summary>
        /// 供等待方观察 AdmissionDriver 的 Started 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Started milestone in AdmissionDriver without relying on fixed delays.</para>
        /// </summary>
        public Task Started => _started.Task;
        /// <summary>
        /// 供等待方观察 AdmissionDriver 的 First Admitted 时点，避免依赖固定延时。
        /// <para>Lets callers observe the First Admitted milestone in AdmissionDriver without relying on fixed delays.</para>
        /// </summary>
        public Task FirstAdmitted => _firstAdmitted.Task;
        /// <summary>
        /// 供 AdmissionDriver 核对 Acknowledgements 的当前观测值，并发更新后应重新读取。
        /// <para>Observed acknowledgements in AdmissionDriver. Read again after concurrent updates.</para>
        /// </summary>
        public int Acknowledgements => Volatile.Read(ref _acknowledgements);
        /// <summary>
        /// 供 AdmissionDriver 核对 Rejections 的当前观测值，并发更新后应重新读取。
        /// <para>Observed rejections in AdmissionDriver. Read again after concurrent updates.</para>
        /// </summary>
        public int Rejections => Volatile.Read(ref _rejections);
        /// <summary>
        /// 仅当所属工作真正退出后才可将此信号作为完成依据。
        /// <para>Use this signal as a shutdown barrier only once owned work has actually drained.</para>
        /// </summary>
        public Task Stopped => Lifetime.Stopped;
        /// <summary>
        /// 在 AdmissionDriver 中核对 Allow Completion 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the allow completion scenario in AdmissionDriver within the supplied test conditions.</para>
        /// </summary>
        public void AllowCompletion() => _completion.TrySetResult();
        /// <summary>
        /// 在 AdmissionDriver 中核对 Send 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the send scenario in AdmissionDriver within the supplied test conditions.</para>
        /// </summary>
        /// <param name="message">本次投递或记录的消息。 / Message to deliver or record.</param>
        public void Send(CommunicationMessageEnvelope message) => Assert.IsTrue(_incoming.Writer.TryWrite(message));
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
        /// 在 AdmissionDriver 中核对 Receive With Admission 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the receive with admission scenario in AdmissionDriver within the supplied test conditions.</para>
        /// </summary>
        /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
        /// <param name="tryAdmit">本次调用使用的 tryAdmit 委托，由调用方提供。 / Caller-provided delegate for try admit.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task ReceiveWithAdmissionAsync(CommunicationSessionId session,
            Func<CommunicationMessageEnvelope, bool> tryAdmit, CancellationToken cancellationToken)
        {
            _started.TrySetResult();
            await foreach (var message in _incoming.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                if (!tryAdmit(message))
                {
                    Interlocked.Increment(ref _rejections);
                    return;
                }
                _firstAdmitted.TrySetResult();
                await _completion.Task.ConfigureAwait(false);
                if (!cancellationToken.IsCancellationRequested)
                    Interlocked.Increment(ref _acknowledgements);
            }
        }
    }
}
