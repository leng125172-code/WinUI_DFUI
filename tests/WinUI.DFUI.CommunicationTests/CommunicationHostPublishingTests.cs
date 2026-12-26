// ============================================================================
// 文件名称 / File Name   : CommunicationHostPublishingTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-27 Codex 补充并发去重及拒绝后重试测试 / Cover concurrent deduplication and retries after refusal
// 功能说明 / Description : 验证 CommunicationHostPublishing 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationHostPublishing.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 通过独立用例核对消息发布与应答。
//                          Checks publication and acknowledgement using isolated cases.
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
/// 验证 CommunicationHostPublishing 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationHostPublishing.</para>
/// </summary>
[TestClass]
public sealed class CommunicationHostPublishingTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static CommunicationPublishRequest Request(CommunicationSessionId session, Guid? operation = null)
        => new(session, operation ?? Guid.NewGuid(), "fixture-actor", "events", [42]);

    /// <summary>
    /// 在 CommunicationHostPublishing 场景下核对 <c>h.Driver.Calls</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Publisher Configuration Remains Cold Until Explicitly Enabled by comparing <c>h.Driver.Calls</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task PublisherConfigurationRemainsColdUntilExplicitlyEnabled()
    {
        await using (var h = new Harness(new(), publishing: false, connections: false))
        {
            await h.StartHost();
            Assert.AreEqual(CommunicationSupervisorState.Disabled, h.Runtime.GetSnapshot().State);
            Assert.AreEqual(0, h.Probe.Constructions);
            Assert.AreEqual(CommunicationPublishAdmission.PublishingDisabled,
                h.Runtime.TryPublish(Request(h.Session)).Admission);
        }
        await using (var h = new Harness(new(), publishing: false))
        {
            await h.Start();
            Assert.AreEqual(1, h.Probe.Constructions);
            Assert.IsNull(h.Runtime.GetSnapshot().Devices[0].Publishing);
            Assert.AreEqual(CommunicationPublishAdmission.PublishingDisabled,
                h.Runtime.TryPublish(Request(h.Session)).Admission);
            Assert.AreEqual(0, h.Driver.Calls);
        }
    }

    /// <summary>
    /// 在 CommunicationHostPublishing 场景下核对 <c>h.Probe.Constructions</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Invalid Publisher Catalogue And Aggregate Capacity Fail Before Factory Construction by comparing <c>h.Probe.Constructions</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task InvalidPublisherCatalogueAndAggregateCapacityFailBeforeFactoryConstruction()
    {
        foreach (var mode in new[] { "connections", "empty", "unknown", "duplicate", "budget" })
        {
            await using var h = new Harness(new(), connections: mode != "connections", addDefinition: mode != "empty",
                extra: options =>
                {
                    if (mode == "unknown") options.AddPublisher(new("unknown"));
                    if (mode == "duplicate") options.AddPublisher(new("D0"));
                    if (mode == "budget") options.MaximumPublishReservedBytes = 1;
                });
            await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync());
            Assert.AreEqual(0, h.Probe.Constructions);
        }
    }

    /// <summary>
    /// 验证 CommunicationHostPublishingTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Publisher Configuration Enforces Finite Count Identity And Io Kind by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void PublisherConfigurationEnforcesFiniteCountIdentityAndIoKind()
    {
        var options = new CommunicationOptions();
        for (var index = 0; index < 4096; index++) options.AddPublisher(new("D" + index));
        Assert.ThrowsExactly<ArgumentException>(() => options.AddPublisher(new("overflow")));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationPublishDefinition(" D0"));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationPublishDefinition("D\n0"));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationPublishDefinition("\ud800"));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationPublishDefinition("D0", ioKind: (CommunicationIoKind)99));
    }

    /// <summary>
    /// 验证 CommunicationHostPublishingTests 拒绝不符合约束的输入，预期抛出 NotSupportedException。
    /// <para>Checks that Supervisor Publishes Only Current Ready Session And Remembers Accepted Operation by requiring NotSupportedException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SupervisorPublishesOnlyCurrentReadySessionAndRemembersAcceptedOperation()
    {
        await using var h = new Harness(new());
        Assert.AreEqual(CommunicationPublishAdmission.NotReady, h.Runtime.TryPublish(Request(h.Session)).Admission);
        await h.Start();
        var session = h.Session;
        var old = Request(new(session.DeviceId, session.Generation + 1, Guid.NewGuid()));
        Assert.AreEqual(CommunicationPublishAdmission.WrongSession, h.Runtime.TryPublish(old).Admission);
        var request = Request(session);
        var submission = h.Runtime.TryPublish(request);
        Assert.AreEqual(CommunicationPublishAdmission.Accepted, submission.Admission);
        await h.Driver.Entered.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Budget.GetSnapshot().Active);
        Assert.AreEqual(1, h.Budget.GetSnapshot().SynchronousActive); // Conservative default publisher IO kind.
        h.Driver.Release();
        var result = await submission.Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationPublishStage.ProtocolAcknowledged, result.Stage);
        Assert.AreEqual(CommunicationPublishAdmission.DuplicateOperation,
            h.Runtime.TryPublish(Request(session, request.OperationId)).Admission);
        Assert.AreEqual(1, h.Runtime.GetSnapshot().Devices[0].RememberedPublishedOperations);
        Assert.AreEqual(1L, h.Runtime.GetSnapshot().Devices[0].Publishing!.Completed);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Active);
        var configuration = h.Host.Services.GetRequiredService<CommunicationConfiguration>();
        Assert.IsTrue(configuration.EnablePublishing);
        Assert.AreEqual(67_108_864L, configuration.MaximumPublishReservedBytes);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IDictionary<string, CommunicationPublishDefinition>)configuration.Publishers).Clear());
    }

    /// <summary>
    /// 检查 CommunicationHostPublishing 场景结束时 <c>h.Probe.FactoryDisposedSafely</c> 为真。
    /// <para>Checks that Host Stop Keeps Scope Lease And Io Permit Until Original Publish Returns. The final condition <c>h.Probe.FactoryDisposedSafely</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task HostStopKeepsScopeLeaseAndIoPermitUntilOriginalPublishReturns()
    {
        await using var h = new Harness(new()); await h.Start();
        var session = h.Session;
        var submission = h.Runtime.TryPublish(Request(session));
        await h.Driver.Entered.WaitAsync(Deadline);
        var stop = h.Host.StopAsync();
        await h.Driver.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
        Assert.IsFalse(stop.IsCompleted);
        Assert.AreEqual(0, h.Probe.ScopeDisposals);
        Assert.AreEqual(1, h.Leases.Count);
        Assert.AreEqual(1, h.Budget.GetSnapshot().Active);
        Assert.AreEqual(0, h.Driver.Lifetime.StopCalls);
        Assert.AreEqual(0, h.Driver.Lifetime.DisposeCalls);
        Assert.AreEqual(CommunicationPublishAdmission.Stopping, h.Runtime.TryPublish(Request(session)).Admission);
        Assert.AreEqual(CommunicationPublishStage.Indeterminate, submission.Ticket.Attempt.GetSnapshot().Stage);
        h.Driver.Release(); await stop.WaitAsync(Deadline);
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
        Assert.AreEqual(0, h.Leases.Count);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Active);
        Assert.AreEqual(1, h.Probe.ScopeDisposals);
        Assert.AreEqual(1, h.Driver.Lifetime.StopCalls);
        Assert.AreEqual(1, h.Driver.Lifetime.DisposeCalls);
        Assert.IsTrue(h.Probe.FactoryDisposedSafely);
    }

    /// <summary>
    /// 在 CommunicationHostPublishing 场景下核对 <c>h.Probe.ScopeDisposals</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Explicit Publisher Opt In Rejects Session Without Publisher And Releases Its Scope by comparing <c>h.Probe.ScopeDisposals</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ExplicitPublisherOptInRejectsSessionWithoutPublisherAndReleasesItsScope()
    {
        await using var h = new Harness(new(), supportsPublisher: false);
        await h.StartHost();
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Ready.WaitAsync(Deadline));
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Completion.WaitAsync(Deadline));
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
        Assert.AreEqual(0, h.Leases.Count);
        Assert.AreEqual(1, h.Probe.ScopeDisposals);
        Assert.IsTrue(h.Runtime.GetSnapshot().Devices[0].LastFaults.Any(f => f.Failure == CommunicationSessionFailure.PublisherNotSupported));
    }

    /// <summary>
    /// 在 CommunicationHostPublishing 场景下核对 <c>h.Budget.GetSnapshot().Active</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Register Write And Publish Share One Device Serial Io Gate by comparing <c>h.Budget.GetSnapshot().Active</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RegisterWriteAndPublishShareOneDeviceSerialIoGate()
    {
        await using var h = new Harness(new(), extra: options => options.EnableWrites = true);
        await h.Start(); var session = h.Session;
        var publishRequest = Request(session);
        var publish = h.Runtime.TryPublish(publishRequest);
        await h.Driver.Entered.WaitAsync(Deadline);
        var write = new CommunicationWriteRequest(session, Guid.NewGuid(), "fixture-actor", null,
            [KeyValuePair.Create("P", CommunicationValue.FromInt64(42))]);
        Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation,
            h.Runtime.TryEnqueue(new CommunicationWriteRequest(session, publishRequest.OperationId,
                "fixture-actor", null, [KeyValuePair.Create("P", CommunicationValue.FromInt64(42))])).Admission);
        var command = h.Runtime.TryEnqueue(write);
        Assert.AreEqual(CommunicationCommandAdmission.Accepted, command.Admission);
        Assert.AreEqual(CommunicationPublishAdmission.DuplicateOperation,
            h.Runtime.TryPublish(Request(session, write.OperationId)).Admission);
        Assert.IsFalse(h.Driver.WriteEntered.IsCompleted);
        h.Driver.Release();
        await publish.Ticket.Completion.WaitAsync(Deadline);
        await h.Driver.WriteEntered.WaitAsync(Deadline);
        Assert.IsFalse(h.Driver.ReadWriteOverlap);
        h.Driver.ReleaseWrite();
        await command.Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Active);
    }

    /// <summary>
    /// 写命令和消息发布并发提交同一操作编号时，只允许一次接纳和一次驱动调用。
    /// <para>Concurrent submissions sharing an operation ID must yield one admission and one driver call.</para>
    /// </summary>
    /// <param name="writes">同时提交的写命令数。 / Number of concurrent write submissions.</param>
    /// <param name="publishes">同时提交的发布请求数。 / Number of concurrent publish submissions.</param>
    /// <returns>等待所有提交和票据结束。 / Awaits all submissions and tickets.</returns>
    [TestMethod]
    [DataRow(16, 0)]
    [DataRow(0, 16)]
    [DataRow(8, 8)]
    public async Task ConcurrentSubmissionsWithOneOperationIdReachTheDriverOnce(int writes, int publishes)
    {
        await using var h = new Harness(new(), extra: options => options.EnableWrites = true);
        await h.Start();
        var publish = Request(h.Session);
        var write = new CommunicationWriteRequest(h.Session, publish.OperationId, "fixture-actor", null,
            [KeyValuePair.Create("P", CommunicationValue.FromInt64(42))]);

        // [AI-Note] 先让两组提交等待同一信号，所有接纳结果返回前保持驱动阻塞。
        // [AI-Note] Start both groups from one signal and keep the driver blocked until every admission returns.
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var commands = Enumerable.Range(0, writes).Select(async _ =>
        {
            await start.Task.ConfigureAwait(false);
            return h.Runtime.TryEnqueue(write);
        }).ToArray();
        var messages = Enumerable.Range(0, publishes).Select(async _ =>
        {
            await start.Task.ConfigureAwait(false);
            return h.Runtime.TryPublish(publish);
        }).ToArray();
        start.SetResult();
        var submitted = await Task.WhenAll(commands).WaitAsync(Deadline);
        var published = await Task.WhenAll(messages).WaitAsync(Deadline);
        var admittedWrites = submitted.Count(item => item.Admission == CommunicationCommandAdmission.Accepted);
        var admittedPublishes = published.Count(item => item.Admission == CommunicationPublishAdmission.Accepted);
        Assert.AreEqual(1, admittedWrites + admittedPublishes);
        Assert.AreEqual(writes - admittedWrites,
            submitted.Count(item => item.Admission == CommunicationCommandAdmission.DuplicateOperation));
        Assert.AreEqual(publishes - admittedPublishes,
            published.Count(item => item.Admission == CommunicationPublishAdmission.DuplicateOperation));

        h.Driver.Release();
        h.Driver.ReleaseWrite();
        await Task.WhenAll(submitted.Select(item => item.Ticket.Completion)).WaitAsync(Deadline);
        await Task.WhenAll(published.Select(item => item.Ticket.Completion)).WaitAsync(Deadline);
        var snapshot = h.Runtime.GetSnapshot().Devices.Single();
        Assert.AreEqual(admittedWrites, snapshot.RememberedOperations);
        Assert.AreEqual(admittedWrites, snapshot.Commands!.RememberedOperations);
        Assert.AreEqual(admittedWrites, h.Driver.WriteCalls);
        Assert.AreEqual(admittedPublishes, snapshot.RememberedPublishedOperations);
        Assert.AreEqual(admittedPublishes, snapshot.Publishing!.RememberedOperations);
        Assert.AreEqual(admittedPublishes, h.Driver.Calls);
    }

    /// <summary>
    /// 入队前已取消或因队列已满被拒绝的请求可以沿用原编号重试，不占用设备或会话的去重名额。
    /// <para>Pre-cancelled and full-queue submissions leave both history counts unchanged and can reuse their IDs.</para>
    /// </summary>
    /// <returns>等待两个队列各自释放容量并完成重试。 / Awaits capacity release and a retry on each queue.</returns>
    [TestMethod]
    public async Task RefusedCommandsAndPublishesCanRetryWithoutLosingHistoryCapacity()
    {
        await using var h = new Harness(new(), addDefinition: false, extra: options =>
        {
            options.EnableWrites = true;
            options.CommandQueue = new(maximumOutstanding: 1, maximumRememberedOperations: 2);
            options.AddPublisher(new("D0", new CommunicationPublishQueueOptions(maximumOutstanding: 1, maximumRememberedOperations: 2)));
        });
        await h.Start();
        var cancelled = new CancellationToken(canceled: true);
        var firstWrite = new CommunicationWriteRequest(h.Session, Guid.NewGuid(), "fixture-actor", null,
            [KeyValuePair.Create("P", CommunicationValue.FromInt64(41))]);
        var nextWrite = new CommunicationWriteRequest(h.Session, Guid.NewGuid(), "fixture-actor", null,
            [KeyValuePair.Create("P", CommunicationValue.FromInt64(42))]);
        var activeWrite = h.Runtime.TryEnqueue(firstWrite);
        Assert.AreEqual(CommunicationCommandAdmission.Accepted, activeWrite.Admission);
        await h.Driver.WriteEntered.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationCommandAdmission.Cancelled, h.Runtime.TryEnqueue(nextWrite, cancelled).Admission);
        Assert.AreEqual(CommunicationCommandAdmission.QueueFull, h.Runtime.TryEnqueue(nextWrite).Admission);
        var writing = h.Runtime.GetSnapshot().Devices.Single();
        Assert.AreEqual(1, writing.RememberedOperations);
        Assert.AreEqual(1, writing.Commands!.RememberedOperations);
        h.Driver.ReleaseWrite();
        await activeWrite.Ticket.Completion.WaitAsync(Deadline);
        var retriedWrite = h.Runtime.TryEnqueue(nextWrite);
        Assert.AreEqual(CommunicationCommandAdmission.Accepted, retriedWrite.Admission);
        await retriedWrite.Ticket.Completion.WaitAsync(Deadline);

        // [AI-Note] 写命令历史已满，发布队列仍应拥有两个独立名额。
        // [AI-Note] A full write history must leave both publish slots available.
        var activePublish = h.Runtime.TryPublish(Request(h.Session));
        Assert.AreEqual(CommunicationPublishAdmission.Accepted, activePublish.Admission);
        await h.Driver.Entered.WaitAsync(Deadline);
        var nextPublish = Request(h.Session);
        Assert.AreEqual(CommunicationPublishAdmission.Cancelled, h.Runtime.TryPublish(nextPublish, cancelled).Admission);
        Assert.AreEqual(CommunicationPublishAdmission.QueueFull, h.Runtime.TryPublish(nextPublish).Admission);
        var publishing = h.Runtime.GetSnapshot().Devices.Single();
        Assert.AreEqual(1, publishing.RememberedPublishedOperations);
        Assert.AreEqual(1, publishing.Publishing!.RememberedOperations);
        h.Driver.Release();
        await activePublish.Ticket.Completion.WaitAsync(Deadline);
        var retriedPublish = h.Runtime.TryPublish(nextPublish);
        Assert.AreEqual(CommunicationPublishAdmission.Accepted, retriedPublish.Admission);
        Assert.AreEqual(CommunicationPublishStage.ProtocolAcknowledged,
            (await retriedPublish.Ticket.Completion.WaitAsync(Deadline)).Stage);
        var completed = h.Runtime.GetSnapshot().Devices.Single();
        Assert.AreEqual(2, completed.RememberedOperations);
        Assert.AreEqual(2, completed.Commands!.RememberedOperations);
        Assert.AreEqual(2, h.Driver.WriteCalls);
        Assert.AreEqual(2, completed.RememberedPublishedOperations);
        Assert.AreEqual(2, completed.Publishing!.RememberedOperations);
        Assert.AreEqual(2, h.Driver.Calls);
    }

    /// <summary>
    /// 在 CommunicationHostPublishing 场景下核对 <c>snapshot.Publishing.Completed</c>，期望结果为 <c>1L</c>。
    /// <para>Checks that One Opened Session Can Receive And Publish With Independent Bounded Roles by comparing <c>snapshot.Publishing.Completed</c> with <c>1L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OneOpenedSessionCanReceiveAndPublishWithIndependentBoundedRoles()
    {
        await using var h = new Harness(new(), extra: options =>
        {
            options.EnableMessages = true;
            options.AddMessageReceiver(new("D0"));
        });
        await h.Start(); var session = h.Session;
        h.Driver.Send(new(session, "events", 0, [7], DateTimeOffset.UnixEpoch));
        var received = await h.Runtime.ReadMessagesAsync(session).WaitAsync(Deadline);
        Assert.AreEqual(1, received.Messages.Count);
        Assert.AreEqual(session, received.Messages[0].Session);
        var publish = h.Runtime.TryPublish(Request(session));
        await h.Driver.Entered.WaitAsync(Deadline);
        h.Driver.Release();
        Assert.AreEqual(CommunicationPublishStage.ProtocolAcknowledged,
            (await publish.Ticket.Completion.WaitAsync(Deadline)).Stage);
        var snapshot = h.Runtime.GetSnapshot().Devices[0];
        Assert.IsNotNull(snapshot.Messages);
        Assert.IsNotNull(snapshot.Publishing);
        Assert.AreEqual(1L, snapshot.Messages.Delivered);
        Assert.AreEqual(1L, snapshot.Publishing.Completed);
    }

    private sealed class Harness : IAsyncDisposable
    {
        private bool _started;
        /// <summary>
        /// 为 Harness 绑定本次使用的依赖与初始条件（driver, publishing, connections, addDefinition）。
        /// <para>Initializes Harness with the supplied driver, publishing, connections, addDefinition context.</para>
        /// </summary>
        /// <param name="driver">用于初始化 Driver 的 PublisherDriver 值。 / PublisherDriver value used to initialize Driver.</param>
        /// <param name="publishing">用于初始化 EnablePublishing 的 bool 值。省略时为 <c>true</c>。 / bool value used to initialize EnablePublishing. Defaults to <c>true</c>.</param>
        /// <param name="connections">用于初始化 EnableConnections 的 bool 值。省略时为 <c>true</c>。 / bool value used to initialize EnableConnections. Defaults to <c>true</c>.</param>
        /// <param name="addDefinition">本次调用的 addDefinition 输入，按 bool 约定处理。省略时为 <c>true</c>。 / bool input for add definition in this operation. Defaults to <c>true</c>.</param>
        /// <param name="supportsPublisher">本次调用的 supportsPublisher 输入，按 bool 约定处理。省略时为 <c>true</c>。 / bool input for supports publisher in this operation. Defaults to <c>true</c>.</param>
        /// <param name="extra">本次调用使用的 extra 委托，由调用方提供。省略时为 <c>null</c>。 / Caller-provided delegate for extra. Defaults to <c>null</c>.</param>
        public Harness(PublisherDriver driver, bool publishing = true, bool connections = true,
            bool addDefinition = true, bool supportsPublisher = true, Action<CommunicationOptions>? extra = null)
        {
            Driver = driver; Probe = new(driver, supportsPublisher);
            var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
            builder.Logging.ClearProviders();
            builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
            builder.Services.AddSingleton(Probe);
            builder.Services.AddScoped<Sentinel>();
            builder.Services.AddDfuiCommunicationSessionFactory<Factory>("fixture:publisher", "Client", "Memory");
            builder.Services.AddDfuiCommunication(options =>
            {
                options.EnableConnections = connections;
                options.EnablePublishing = publishing;
                options.SessionOptions = new(stopGracePeriod: TimeSpan.Zero);
                options.AddDevice(new("D0", "publisher fixture", "fixture:publisher", null,
                    CommunicationResourceIdentity.Named("memory", "publisher-D0")));
                if (addDefinition) options.AddPublisher(new("D0"));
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
        public PublisherDriver Driver { get; }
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
        /// 由当前实例的 <c>Host.Services.GetRequiredService&lt;CommunicationIoBudget&gt;()</c> 计算，读取时以 Harness 的状态为准。
        /// <para>Derived from <c>Host.Services.GetRequiredService&lt;CommunicationIoBudget&gt;()</c> in the current Harness context.</para>
        /// </summary>
        public CommunicationIoBudget Budget => Host.Services.GetRequiredService<CommunicationIoBudget>();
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
            Driver.Release();
            Driver.ReleaseWrite();
            if (_started || Probe.Constructions != 0)
                try { await Host.StopAsync().WaitAsync(Deadline); } catch (CommunicationSupervisorException) { }
            try { await ((IAsyncDisposable)Host).DisposeAsync().AsTask().WaitAsync(Deadline); }
            catch (CommunicationSupervisorException) { }
        }
    }

    /// <summary>
    /// 在 CommunicationHostPublishingTests 中隔离 Probe 的消息发布与应答。
    /// <para>Isolates publication and acknowledgement for Probe within CommunicationHostPublishingTests.</para>
    /// </summary>
    /// <param name="driver">本次调用的 driver 输入，按 PublisherDriver 约定处理。 / PublisherDriver input for driver in this operation.</param>
    /// <param name="supportsPublisher">本次调用的 supportsPublisher 输入，按 bool 约定处理。 / bool input for supports publisher in this operation.</param>
    public sealed class Probe(PublisherDriver driver, bool supportsPublisher)
    {
        /// <summary>
        /// 记录 Probe 场景中的 Driver，用于核对预期和实际行为。
        /// <para>Captures driver for comparing expected and observed behavior in Probe.</para>
        /// </summary>
        public PublisherDriver Driver { get; } = driver;
        /// <summary>
        /// 供 Probe 在处理 Supports Publisher 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for supports publisher in Probe. Re-evaluate after a state change.</para>
        /// </summary>
        public bool SupportsPublisher { get; } = supportsPublisher;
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
    /// 在 CommunicationHostPublishingTests 中隔离 Sentinel 的消息发布与应答。
    /// <para>Isolates publication and acknowledgement for Sentinel within CommunicationHostPublishingTests.</para>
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
    /// 在 CommunicationHostPublishingTests 中隔离 Factory 的消息发布与应答。
    /// <para>Isolates publication and acknowledgement for Factory within CommunicationHostPublishingTests.</para>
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
            => _probe.SupportsPublisher ? _probe.Driver : _probe.Driver.Lifetime;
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
    /// <summary>
    /// 在 CommunicationHostPublishingTests 中隔离 PublisherDriver 的消息发布与应答。
    /// <para>Isolates publication and acknowledgement for PublisherDriver within CommunicationHostPublishingTests.</para>
    /// </summary>
    public sealed class PublisherDriver : ICommunicationSessionLifetime, ICommunicationMessagePublisher,
        ICommunicationWriteExecutor, ICommunicationMessageReceiver
    {
        private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _writeEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _writeGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly Channel<CommunicationMessageEnvelope> _incoming = Channel.CreateBounded<CommunicationMessageEnvelope>(8);
        private int _calls, _writeCalls;
        private int _activePublishes, _activeWrites;
        /// <summary>
        /// 记录 PublisherDriver 场景中的 Lifetime，用于核对预期和实际行为。
        /// <para>Captures lifetime for comparing expected and observed behavior in PublisherDriver.</para>
        /// </summary>
        public ControlledSessionLifetime Lifetime { get; } = new();
        /// <summary>
        /// 供 PublisherDriver 核对 Calls 的当前观测值，并发更新后应重新读取。
        /// <para>Observed calls in PublisherDriver. Read again after concurrent updates.</para>
        /// </summary>
        public int Calls => Volatile.Read(ref _calls);
        /// <summary>
        /// 已进入发送阶段的写命令总数，包括已完成的命令。
        /// <para>Total writes that started sending, including completed writes.</para>
        /// </summary>
        public int WriteCalls => Volatile.Read(ref _writeCalls);
        /// <summary>
        /// 标记测试调用已到达指定位置，供并发用例同步。
        /// <para>Signals arrival at the test checkpoint for concurrency coordination.</para>
        /// </summary>
        public Task Entered => _entered.Task;
        /// <summary>
        /// 供等待方观察 PublisherDriver 的 Write Entered 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Write Entered milestone in PublisherDriver without relying on fixed delays.</para>
        /// </summary>
        public Task WriteEntered => _writeEntered.Task;
        /// <summary>
        /// 供 PublisherDriver 在处理 Read Write Overlap 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for read write overlap in PublisherDriver. Re-evaluate after a state change.</para>
        /// </summary>
        public bool ReadWriteOverlap { get; private set; }
        /// <summary>
        /// 仅当所属工作真正退出后才可将此信号作为完成依据。
        /// <para>Use this signal as a shutdown barrier only once owned work has actually drained.</para>
        /// </summary>
        public Task Stopped => Lifetime.Stopped;
        /// <summary>
        /// 在 PublisherDriver 中核对 Release 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the release scenario in PublisherDriver within the supplied test conditions.</para>
        /// </summary>
        public void Release() => _gate.TrySetResult();
        /// <summary>
        /// 在 PublisherDriver 中核对 Release Write 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the release write scenario in PublisherDriver within the supplied test conditions.</para>
        /// </summary>
        public void ReleaseWrite() => _writeGate.TrySetResult();
        /// <summary>
        /// 在 PublisherDriver 中核对 Send 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the send scenario in PublisherDriver within the supplied test conditions.</para>
        /// </summary>
        /// <param name="message">本次投递或记录的消息。 / Message to deliver or record.</param>
        public void Send(CommunicationMessageEnvelope message) => Assert.IsTrue(_incoming.Writer.TryWrite(message));
        /// <inheritdoc />
        /// <remarks>
        /// 按当前配置建立会话，打开任务完成前不能假定通道已就绪。
        /// <para>Opens the configured session. Wait for the open result before assuming readiness.</para>
        /// </remarks>
        public Task OpenAsync(CancellationToken token) => Lifetime.OpenAsync(token);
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
        public Task StopAsync(CancellationToken token) => Lifetime.StopAsync(token);
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public ValueTask DisposeAsync() => Lifetime.DisposeAsync();
        /// <summary>
        /// 异步提交消息，按协议区分本地接纳和对端应答。
        /// <para>Submits a message asynchronously while distinguishing local admission from remote acknowledgement.</para>
        /// </summary>
        /// <param name="attempt">用于登记本次发送进度的对象。 / Tracks progress for this submission.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task PublishAsync(CommunicationPublishAttempt attempt, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _activePublishes);
            Interlocked.Increment(ref _calls); _entered.TrySetResult();
            try
            {
                ReadWriteOverlap |= Volatile.Read(ref _activeWrites) != 0;
                await _gate.Task.ConfigureAwait(false); // Simulate a transport that ignores cancellation.
                attempt.TryAcknowledgeProtocol(attempt.Request.Session);
            }
            finally { Interlocked.Decrement(ref _activePublishes); }
        }
        /// <inheritdoc />
        /// <remarks>
        /// 在 PublisherDriver 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the execute scenario in PublisherDriver within the supplied test conditions.</para>
        /// </remarks>
        public async Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken cancellationToken)
        {
            if (!attempt.TryBeginSend(attempt.Request.Session, attempt.Request.Changes.Keys)) return;
            Interlocked.Increment(ref _writeCalls);
            Interlocked.Increment(ref _activeWrites);
            try
            {
                ReadWriteOverlap |= Volatile.Read(ref _activePublishes) != 0;
                _writeEntered.TrySetResult();
                await _writeGate.Task.ConfigureAwait(false);
                foreach (var point in attempt.Request.Changes.Keys)
                    attempt.TryAcknowledge(attempt.Request.Session, point);
            }
            finally { Interlocked.Decrement(ref _activeWrites); }
        }
        /// <summary>
        /// 在 PublisherDriver 中核对 Receive 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the receive scenario in PublisherDriver within the supplied test conditions.</para>
        /// </summary>
        /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>供调用方继续处理的 IAsyncEnumerable&lt;CommunicationMessageEnvelope&gt; 结果。 / IAsyncEnumerable&lt;CommunicationMessageEnvelope&gt; result for the caller of receive.</returns>
        public async IAsyncEnumerable<CommunicationMessageEnvelope> ReceiveAsync(CommunicationSessionId session,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (var message in _incoming.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
                yield return message;
        }
    }
}
