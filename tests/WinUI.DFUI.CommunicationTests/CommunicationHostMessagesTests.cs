// ============================================================================
// 文件名称 / File Name   : CommunicationHostMessagesTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-27 Codex 核对停机时启动和接收的取消顺序 / Check startup and receive cancellation order
// 功能说明 / Description : 验证 CommunicationHostMessages 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationHostMessages.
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationHostMessages 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationHostMessages.</para>
/// </summary>
[TestClass]
public sealed class CommunicationHostMessagesTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static CommunicationMessageEnvelope Message(CommunicationSessionId session, long sequence)
        => new(session, "events", sequence, [42], DateTimeOffset.UnixEpoch);

    /// <summary>
    /// 验证 CommunicationHostMessagesTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Message Configuration Stays Cold Until Explicitly Enabled by requiring InvalidOperationException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task MessageConfigurationStaysColdUntilExplicitlyEnabled()
    {
        await using (var h = new Harness(new(), messages: false, connections: false))
        {
            await h.StartHost();
            Assert.AreEqual(CommunicationSupervisorState.Disabled, h.Runtime.GetSnapshot().State);
            Assert.AreEqual(0, h.Probe.Constructions);
            Assert.ThrowsExactly<InvalidOperationException>(() => h.Runtime.ReadMessagesAsync(new("D0", 1, Guid.NewGuid())));
        }
        await using (var h = new Harness(new(), messages: false))
        {
            await h.Start();
            Assert.AreEqual(1, h.Probe.Constructions);
            Assert.IsFalse(h.Driver.ReceiveStarted.IsCompleted);
            Assert.IsNull(h.Runtime.GetSnapshot().Devices[0].Messages);
            Assert.ThrowsExactly<InvalidOperationException>(() => h.Runtime.ReadMessagesAsync(h.Session));
        }
    }

    /// <summary>
    /// 在 CommunicationHostMessages 场景下核对 <c>h.Probe.Constructions</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Invalid Message Catalogue And Aggregate Capacity Fail Before Factory Construction by comparing <c>h.Probe.Constructions</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task InvalidMessageCatalogueAndAggregateCapacityFailBeforeFactoryConstruction()
    {
        foreach (var mode in new[] { "connections", "empty", "unknown", "duplicate", "budget" })
        {
            await using var h = new Harness(new(), messages: true, connections: mode != "connections",
                addDefinition: mode != "empty", extra: options =>
                {
                    if (mode == "unknown") options.AddMessageReceiver(new("unknown"));
                    if (mode == "duplicate") options.AddMessageReceiver(new("D0"));
                    if (mode == "budget") options.MaximumMessageReservedBytes = 1;
                });
            await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync());
            Assert.AreEqual(0, h.Probe.Constructions);
        }
    }

    /// <summary>
    /// 验证 CommunicationHostMessagesTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Message Configuration Enforces Fixed Count Valid Identity And Budget Bounds by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod]
    public void MessageConfigurationEnforcesFixedCountValidIdentityAndBudgetBounds()
    {
        var options = new CommunicationOptions();
        for (var index = 0; index < 4096; index++) options.AddMessageReceiver(new("D" + index));
        Assert.ThrowsExactly<ArgumentException>(() => options.AddMessageReceiver(new("overflow")));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationMessageDefinition(" D0"));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationMessageDefinition("D\n0"));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationMessageDefinition("\ud800"));
    }

    /// <summary>
    /// 验证 CommunicationHostMessagesTests 拒绝不符合约束的输入，预期抛出 NotSupportedException。
    /// <para>Checks that Supervisor Reads Only Current Ready Message Session And Preserves Snapshot by requiring NotSupportedException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SupervisorReadsOnlyCurrentReadyMessageSessionAndPreservesSnapshot()
    {
        await using var h = new Harness(new());
        var before = h.Session;
        Assert.ThrowsExactly<InvalidOperationException>(() => h.Runtime.ReadMessagesAsync(before));
        await h.Start();
        var session = h.Session;
        Assert.AreEqual(1, h.Probe.Constructions);
        await h.Driver.ReceiveStarted.WaitAsync(Deadline);
        Assert.ThrowsExactly<InvalidOperationException>(() => h.Runtime.ReadMessagesAsync(new(session.DeviceId, session.Generation + 1, Guid.NewGuid())));
        Assert.ThrowsExactly<InvalidOperationException>(() => h.Runtime.ReadMessagesAsync(new("unknown", 1, Guid.NewGuid())));
        h.Driver.Send(Message(new(session.DeviceId, session.Generation + 1, Guid.NewGuid()), 0));
        h.Driver.Send(Message(session, 0));
        var read = await h.Runtime.ReadMessagesAsync(session).WaitAsync(Deadline);
        Assert.AreEqual(session, read.Session);
        Assert.AreEqual(1, read.Messages.Count);
        Assert.AreEqual(0L, read.Messages[0].Sequence);
        Assert.AreEqual(1L, h.Runtime.GetSnapshot().Devices[0].Messages!.RejectedWrongSession);
        var configuration = h.Host.Services.GetRequiredService<CommunicationConfiguration>();
        Assert.IsTrue(configuration.EnableMessages);
        Assert.AreEqual(1, configuration.Messages.Count);
        Assert.AreEqual(67_108_864L, configuration.MaximumMessageReservedBytes);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IDictionary<string, CommunicationMessageDefinition>)configuration.Messages).Clear());
    }

    /// <summary>
    /// 检查 CommunicationHostMessages 场景结束时 <c>h.Runtime.GetSnapshot().Devices[0].Messages!.Disposed</c> 为真。
    /// <para>Checks that Host Stop Retains Scope And Lease Until Original Message Enumerator Returns. The final condition <c>h.Runtime.GetSnapshot().Devices[0].Messages!.Disposed</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task HostStopRetainsScopeAndLeaseUntilOriginalMessageEnumeratorReturns()
    {
        var driver = new MessageDriver(holdReceive: true);
        await using var h = new Harness(driver);
        await h.Start();
        await driver.ReceiveStarted.WaitAsync(Deadline);
        var session = h.Session;
        var stop = h.Host.StopAsync();
        await driver.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
        Assert.IsFalse(stop.IsCompleted);
        Assert.AreEqual(0, h.Probe.ScopeDisposals);
        Assert.AreEqual(1, h.Leases.Count);
        Assert.AreEqual(0, driver.Lifetime.StopCalls);
        Assert.AreEqual(0, driver.Lifetime.DisposeCalls);
        Assert.ThrowsExactly<InvalidOperationException>(() => h.Runtime.ReadMessagesAsync(session));
        driver.AllowReceive();
        await stop.WaitAsync(Deadline);
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
        Assert.AreEqual(0, h.Leases.Count);
        Assert.AreEqual(1, h.Probe.ScopeDisposals);
        Assert.AreEqual(1, driver.Lifetime.StopCalls);
        Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
        Assert.IsTrue(h.Probe.FactoryDisposedSafely);
        Assert.IsTrue(h.Runtime.GetSnapshot().Devices[0].Messages!.Disposed);
    }

    /// <summary>
    /// 在 CommunicationHostMessages 场景下核对 <c>read.Messages[0].Sequence</c>，期望结果为 <c>1L</c>。
    /// <para>Checks that Message Startup Gate Keeps Ready Pending While Early Delivery Enters Bounded Inbox by comparing <c>read.Messages[0].Sequence</c> with <c>1L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task MessageStartupGateKeepsReadyPendingWhileEarlyDeliveryEntersBoundedInbox()
    {
        var driver = new GatedMessageDriver();
        await using var h = new Harness(driver);
        await h.StartHost();
        await driver.ReceiveStarted.WaitAsync(Deadline);
        Assert.IsFalse(h.Runtime.Ready.IsCompleted);
        var session = h.Session;
        driver.Send(Message(session, 1));
        Assert.IsFalse(h.Runtime.Ready.IsCompleted);
        driver.AllowStartup();
        await h.Runtime.Ready.WaitAsync(Deadline);
        var read = await h.Runtime.ReadMessagesAsync(session).WaitAsync(Deadline);
        Assert.AreEqual(1, read.Messages.Count);
        Assert.AreEqual(1L, read.Messages[0].Sequence);
    }

    /// <summary>
    /// 在 CommunicationHostMessages 场景下核对 <c>driver.Lifetime.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Stop Before Message Startup Gate Completes Releases Original Receive Worker by comparing <c>driver.Lifetime.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StopBeforeMessageStartupGateCompletesReleasesOriginalReceiveWorker()
    {
        var driver = new GatedMessageDriver();
        await using var h = new Harness(driver);
        await h.StartHost();
        await driver.ReceiveStarted.WaitAsync(Deadline);
        var lifetime = await driver.StartupToken.Task.WaitAsync(Deadline);
        var observed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        // [AI-Note] 在接收取消回调内取样，停机结束后再读取令牌会掩盖顺序错误。
        // [AI-Note] Sample in the receive callback. Inspecting both tokens after shutdown hides ordering errors.
        using var registration = driver.ReceiveToken.Register(() => observed.TrySetResult(lifetime.IsCancellationRequested));
        Assert.IsFalse(h.Runtime.Ready.IsCompleted);
        await h.Host.StopAsync().WaitAsync(Deadline);
        Assert.IsTrue(await observed.Task.WaitAsync(Deadline));
        Assert.IsTrue(h.Runtime.Ready.IsCanceled);
        Assert.AreEqual(0, h.Runtime.GetSnapshot().Devices.Single().LastFaults.Count);
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
        Assert.AreEqual(0, h.Leases.Count);
        Assert.AreEqual(1, driver.Lifetime.StopCalls);
        Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
    }

    /// <summary>
    /// 在 CommunicationHostMessages 场景下核对 <c>driver.Lifetime.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Transport Failure While Message Gate Is Pending Cannot Publish Ready by comparing <c>driver.Lifetime.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task TransportFailureWhileMessageGateIsPendingCannotPublishReady()
    {
        var driver = new FaultingGatedMessageDriver();
        var session = new CommunicationSessionId("D0", 1, Guid.NewGuid());
        var definition = new CommunicationDeviceDefinition("D0", "message fixture", "fixture:message",
            null, CommunicationResourceIdentity.Named("memory", "gate-fault-D0"));
        var owner = CommunicationSessionOwner.CreateWithMessages(
            new DirectFactory(driver), definition, session, new(stopGracePeriod: TimeSpan.Zero),
            null, null, null, null, new(new(maximumMessages: 4)));
        try
        {
            await owner.StartAsync();
            await driver.ReceiveStarted.WaitAsync(Deadline);
            driver.ReportFailure(CommunicationFailureKind.Unknown);
            driver.AllowStartup();
            await Assert.ThrowsExactlyAsync<TaskCanceledException>(
                () => owner.Ready.WaitAsync(Deadline));
            await owner.ResourcesReleased.WaitAsync(Deadline);
            Assert.IsFalse(owner.Ready.IsCompletedSuccessfully);
            Assert.IsTrue(owner.GetSnapshot().Faults.Any(fault =>
                fault.Failure == CommunicationSessionFailure.TransportReportedFailure &&
                fault.Kind == CommunicationFailureKind.Unknown));
            Assert.AreEqual(1, driver.Lifetime.StopCalls);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
        }
        finally
        {
            try { await owner.DisposeAsync(); }
            catch (CommunicationSessionLifecycleException) { }
        }
    }

    private sealed class Harness : IAsyncDisposable
    {
        private bool _started;
        /// <summary>
        /// 为 Harness 绑定本次使用的依赖与初始条件（driver, messages, connections, addDefinition）。
        /// <para>Initializes Harness with the supplied driver, messages, connections, addDefinition context.</para>
        /// </summary>
        /// <param name="driver">用于初始化 Driver 的 MessageDriver 值。 / MessageDriver value used to initialize Driver.</param>
        /// <param name="messages">用于初始化 EnableMessages 的 bool 值。省略时为 <c>true</c>。 / bool value used to initialize EnableMessages. Defaults to <c>true</c>.</param>
        /// <param name="connections">用于初始化 EnableConnections 的 bool 值。省略时为 <c>true</c>。 / bool value used to initialize EnableConnections. Defaults to <c>true</c>.</param>
        /// <param name="addDefinition">本次调用的 addDefinition 输入，按 bool 约定处理。省略时为 <c>true</c>。 / bool input for add definition in this operation. Defaults to <c>true</c>.</param>
        /// <param name="extra">本次调用使用的 extra 委托，由调用方提供。省略时为 <c>null</c>。 / Caller-provided delegate for extra. Defaults to <c>null</c>.</param>
        public Harness(MessageDriver driver, bool messages = true, bool connections = true,
            bool addDefinition = true, Action<CommunicationOptions>? extra = null)
        {
            Driver = driver; Probe = new(driver);
            var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
            builder.Logging.ClearProviders();
            builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
            builder.Services.AddSingleton(Probe);
            builder.Services.AddScoped<Sentinel>();
            builder.Services.AddDfuiCommunicationSessionFactory<Factory>("fixture:message", "Client", "Memory");
            builder.Services.AddDfuiCommunication(options =>
            {
                options.EnableConnections = connections;
                options.EnableMessages = messages;
                options.SessionOptions = new(stopGracePeriod: TimeSpan.Zero);
                options.AddDevice(new("D0", "message fixture", "fixture:message", null, CommunicationResourceIdentity.Named("memory", "messages-D0")));
                if (addDefinition) options.AddMessageReceiver(new("D0"));
                extra?.Invoke(options);
            });
            Host = builder.Build();
        }
        /// <summary>
        /// 记录 Harness 场景中的 Host，用于核对预期和实际行为。
        /// <para>Captures host for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public IHost Host { get; }
        /// <summary>
        /// 记录 Harness 场景中的 Probe，用于核对预期和实际行为。
        /// <para>Captures probe for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public Probe Probe { get; }
        /// <summary>
        /// 记录 Harness 场景中的 Driver，用于核对预期和实际行为。
        /// <para>Captures driver for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public MessageDriver Driver { get; }
        /// <summary>
        /// 由当前实例的 <c>Host.Services.GetRequiredService&lt;CommunicationSupervisor&gt;()</c> 计算，读取时以 Harness 的状态为准。
        /// <para>Derived from <c>Host.Services.GetRequiredService&lt;CommunicationSupervisor&gt;()</c> in the current Harness context.</para>
        /// </summary>
        public CommunicationSupervisor Runtime => Host.Services.GetRequiredService<CommunicationSupervisor>();
        /// <summary>
        /// 由当前实例的 <c>Host.Services.GetRequiredService&lt;CommunicationResourceLeases&gt;()</c> 计算，读取时以 Harness 的状态为准。
        /// <para>Derived from <c>Host.Services.GetRequiredService&lt;CommunicationResourceLeases&gt;()</c> in the current Harness context.</para>
        /// </summary>
        public CommunicationResourceLeases Leases => Host.Services.GetRequiredService<CommunicationResourceLeases>();
        /// <summary>
        /// 由当前实例的 <c>Runtime.GetSnapshot().Devices[0].Session</c> 计算，读取时以 Harness 的状态为准。
        /// <para>Derived from <c>Runtime.GetSnapshot().Devices[0].Session</c> in the current Harness context.</para>
        /// </summary>
        public CommunicationSessionId Session => Runtime.GetSnapshot().Devices[0].Session;
        /// <summary>
        /// 在 Harness 中核对 Start Host 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the start host scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task StartHost() { await Host.StartAsync(); _started = true; }
        /// <summary>
        /// 在 Harness 中核对 Start 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the start scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task Start() { await StartHost(); await Runtime.Ready.WaitAsync(Deadline); }
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public async ValueTask DisposeAsync()
        {
            Driver.AllowReceive();
            if (_started || Probe.Constructions != 0)
                try { await Host.StopAsync().WaitAsync(Deadline); }
                catch (CommunicationSupervisorException) { }
            try { await ((IAsyncDisposable)Host).DisposeAsync().AsTask().WaitAsync(Deadline); }
            catch (CommunicationSupervisorException) { }
        }
    }

    /// <summary>
    /// 在 CommunicationHostMessagesTests 中隔离 Probe 的消息接收和投递。
    /// <para>Isolates message reception and delivery for Probe within CommunicationHostMessagesTests.</para>
    /// </summary>
    /// <param name="driver">本次调用的 driver 输入，按 MessageDriver 约定处理。 / MessageDriver input for driver in this operation.</param>
    public sealed class Probe(MessageDriver driver)
    {
        /// <summary>
        /// 记录 Probe 场景中的 Driver，用于核对预期和实际行为。
        /// <para>Captures driver for comparing expected and observed behavior in Probe.</para>
        /// </summary>
        public MessageDriver Driver { get; } = driver;
        /// <summary>
        /// 记录 Probe 场景中的 Constructions，用于核对预期和实际行为。
        /// <para>Captures constructions for comparing expected and observed behavior in Probe.</para>
        /// </summary>
        public int Constructions, ScopeDisposals;
        /// <summary>
        /// 供 Probe 在处理 Factory Disposed Safely 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for factory disposed safely in Probe. Re-evaluate after a state change.</para>
        /// </summary>
        public bool FactoryDisposedSafely = true;
    }
    /// <summary>
    /// 在 CommunicationHostMessagesTests 中隔离 Sentinel 的消息接收和投递。
    /// <para>Isolates message reception and delivery for Sentinel within CommunicationHostMessagesTests.</para>
    /// </summary>
    /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
    public sealed class Sentinel(Probe probe) : IDisposable
    {
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose() => Interlocked.Increment(ref probe.ScopeDisposals); }
    /// <summary>
    /// 在 CommunicationHostMessagesTests 中隔离 Factory 的消息接收和投递。
    /// <para>Isolates message reception and delivery for Factory within CommunicationHostMessagesTests.</para>
    /// </summary>
    public sealed class Factory : ICommunicationSessionFactory, IDisposable
    {
        private readonly Probe _probe;
        /// <summary>
        /// 为 Factory 绑定本次使用的依赖与初始条件（probe, sentinel）。
        /// <para>Initializes Factory with the supplied probe, sentinel context.</para>
        /// </summary>
        /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
        /// <param name="sentinel">传给 Factory 的 Sentinel 输入。 / Sentinel input to Factory.</param>
        public Factory(Probe probe, Sentinel sentinel)
        { _probe = probe; _ = sentinel; Interlocked.Increment(ref probe.Constructions); }
        /// <inheritdoc />
        /// <remarks>
        /// 校验配置并返回独立会话，创建时不得提前占用设备通道。
        /// <para>Validates configuration and returns an independent session without opening the device channel.</para>
        /// </remarks>
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
            => _probe.Driver;
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose()
        {
            if (_probe.Driver.Lifetime.DisposeCalls != 1) _probe.FactoryDisposedSafely = false;
        }
    }

    private sealed class DirectFactory(MessageDriver driver) : ICommunicationSessionFactory
    {
        /// <inheritdoc />
        /// <remarks>
        /// 校验配置并返回独立会话，创建时不得提前占用设备通道。
        /// <para>Validates configuration and returns an independent session without opening the device channel.</para>
        /// </remarks>
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition,
            CommunicationSessionId session) => driver;
    }

    /// <summary>
    /// 在 CommunicationHostMessagesTests 中隔离 GatedMessageDriver 的消息接收和投递。
    /// <para>Isolates message reception and delivery for GatedMessageDriver within CommunicationHostMessagesTests.</para>
    /// </summary>
    public class GatedMessageDriver : MessageDriver, ICommunicationMessageStartupGate
    {
        internal TaskCompletionSource<CancellationToken> StartupToken { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _startup = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 在 GatedMessageDriver 中核对 Allow Startup 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the allow startup scenario in GatedMessageDriver within the supplied test conditions.</para>
        /// </summary>
        public void AllowStartup() => _startup.TrySetResult();
        /// <summary>
        /// 在 GatedMessageDriver 中核对 Wait For Message Ready 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the wait for message ready scenario in GatedMessageDriver within the supplied test conditions.</para>
        /// </summary>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task WaitForMessageReadyAsync(CancellationToken cancellationToken)
        {
            StartupToken.TrySetResult(cancellationToken);
            return _startup.Task.WaitAsync(cancellationToken);
        }
    }

    /// <summary>
    /// 在 CommunicationHostMessagesTests 中隔离 FaultingGatedMessageDriver 的消息接收和投递。
    /// <para>Isolates message reception and delivery for FaultingGatedMessageDriver within CommunicationHostMessagesTests.</para>
    /// </summary>
    public sealed class FaultingGatedMessageDriver : GatedMessageDriver, ICommunicationSessionFaultSource
    {
        private readonly TaskCompletionSource<CommunicationFailureKind> _failure =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 由当前实例的 <c>_failure.Task</c> 计算，读取时以 FaultingGatedMessageDriver 的状态为准。
        /// <para>Derived from <c>_failure.Task</c> in the current FaultingGatedMessageDriver context.</para>
        /// </summary>
        public Task<CommunicationFailureKind> Failure => _failure.Task;
        /// <summary>
        /// 在 FaultingGatedMessageDriver 中核对 Report Failure 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the report failure scenario in FaultingGatedMessageDriver within the supplied test conditions.</para>
        /// </summary>
        /// <param name="kind">传给 TrySetResult 的 CommunicationFailureKind 输入。 / CommunicationFailureKind input to TrySetResult.</param>
        public void ReportFailure(CommunicationFailureKind kind) => _failure.TrySetResult(kind);
    }

    /// <summary>
    /// 在 CommunicationHostMessagesTests 中隔离 MessageDriver 的消息接收和投递。
    /// <para>Isolates message reception and delivery for MessageDriver within CommunicationHostMessagesTests.</para>
    /// </summary>
    public class MessageDriver : ICommunicationSessionLifetime, ICommunicationMessageReceiver
    {
        private readonly Channel<CommunicationMessageEnvelope> _incoming = Channel.CreateBounded<CommunicationMessageEnvelope>(8);
        private readonly TaskCompletionSource _receiveGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal CancellationToken ReceiveToken { get; private set; }
        private readonly TaskCompletionSource _receiveStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 为 MessageDriver 绑定本次使用的依赖与初始条件（holdReceive）。
        /// <para>Initializes MessageDriver with the supplied holdReceive context.</para>
        /// </summary>
        /// <param name="holdReceive">传给 MessageDriver 的 bool 输入。省略时为 <c>false</c>。 / bool input to MessageDriver. Defaults to <c>false</c>.</param>
        public MessageDriver(bool holdReceive = false)
        { if (!holdReceive) AllowReceive(); }
        /// <summary>
        /// 记录 MessageDriver 场景中的 Lifetime，用于核对预期和实际行为。
        /// <para>Captures lifetime for comparing expected and observed behavior in MessageDriver.</para>
        /// </summary>
        public ControlledSessionLifetime Lifetime { get; } = new();
        /// <summary>
        /// 供等待方观察 MessageDriver 的 Receive Started 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Receive Started milestone in MessageDriver without relying on fixed delays.</para>
        /// </summary>
        public Task ReceiveStarted => _receiveStarted.Task;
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
        /// 在 MessageDriver 中核对 Send 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the send scenario in MessageDriver within the supplied test conditions.</para>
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
        /// 在 MessageDriver 中核对 Receive 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the receive scenario in MessageDriver within the supplied test conditions.</para>
        /// </summary>
        /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>供调用方继续处理的 IAsyncEnumerable&lt;CommunicationMessageEnvelope&gt; 结果。 / IAsyncEnumerable&lt;CommunicationMessageEnvelope&gt; result for the caller of receive.</returns>
        public async IAsyncEnumerable<CommunicationMessageEnvelope> ReceiveAsync(CommunicationSessionId session,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            ReceiveToken = cancellationToken;
            _receiveStarted.TrySetResult();
            await _receiveGate.Task.ConfigureAwait(false);
            await foreach (var message in _incoming.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
                yield return message;
        }
    }
}
