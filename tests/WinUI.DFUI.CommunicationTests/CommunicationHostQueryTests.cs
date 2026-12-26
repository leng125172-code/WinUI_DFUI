// ============================================================================
// 文件名称 / File Name   : CommunicationHostQueryTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-27
// 修改记录 / History     : 2026-12-27 Codex 初始创建 / Initial creation
// 功能说明 / Description : 验证宿主只读查询的设备和名称限制、并发上限、响应归属及停机顺序。
//                          Check device and name restrictions, concurrency limits, response ownership and shutdown for Host queries.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-27
// 核心职责 / Core Duty   : 用可控的内存会话复现换代、排队、取消及驱动迟到应答。
//                          Use controlled in-memory sessions to reproduce reconnects, queuing, cancellation and late replies.
// 关键约束 / Constraints : 不连接现场设备。释放驱动前，查询必须保留会话租约和已取得的同步调用名额。
//                          No device I/O. Hold the session lease and acquired synchronous permit until the driver returns.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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
/// 检查只读查询从宿主接纳到驱动退出期间的资源归属。
/// <para>Check query ownership from Host admission until the driver exits.</para>
/// </summary>
[TestClass]
public sealed class CommunicationHostQueryTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>
    /// 仅登记查询名称不会开启查询。已有连接也不能越过开关。
    /// <para>Registering names alone must not enable queries on a connected device.</para>
    /// </summary>
    /// <returns>完成禁用状态检查的任务。 / Completes after checking the disabled state.</returns>
    [TestMethod]
    public async Task QueryDefinitionsStayInactiveUntilEnabled()
    {
        await using var h = new Harness(enabled: false);
        await h.Start();
        Assert.AreEqual(1, h.First.Lifetime.OpenCalls);
        await Reject(h.Query(), CommunicationQueryStatus.Disabled);
        Assert.AreEqual(0, h.First.Calls);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Active);
    }

    /// <summary>
    /// 查询配置缺失或与设备清单冲突时，先拒绝启动，避免构造工厂或打开通道。
    /// <para>Reject a missing or inconsistent query policy before constructing the factory or opening a session.</para>
    /// </summary>
    /// <param name="mode">本次注入的配置错误。 / Configuration error injected for this case.</param>
    /// <param name="reason">预期的校验提示。 / Expected validation diagnostic.</param>
    /// <returns>检查启动失败原因和资源占用的任务。 / Checks the startup failure and absence of resource acquisition.</returns>
    [TestMethod]
    [DataRow("mixed", "Mixed polling and queries require at least 1 IO waiters")]
    [DataRow("empty", "explicit allowlist")]
    [DataRow("connections", "EnableQueries requires EnableConnections")]
    [DataRow("duplicate", "Duplicate query device 'D0'")]
    [DataRow("unknown", "Query device 'missing' is not registered")]
    public async Task InvalidQueryCatalogueFailsBeforeFactoryConstruction(string mode, string reason)
    {
        await using var h = new Harness(second: mode == "mixed", addQueries: mode != "empty", configure: options =>
        {
            if (mode == "mixed")
            {
                options.EnablePolling = true;
                options.IoBudget = new(maximumConcurrent: 2, maximumSynchronous: 1, maximumWaiters: 0);
                options.AddPolling(new("D1", new([new CommunicationReadPoint("P", "A", CommunicationValueKind.Int64)])));
            }
            if (mode == "connections") options.EnableConnections = false;
            if (mode == "duplicate") options.AddQuery(new("D0", ["other"]));
            if (mode == "unknown") options.AddQuery(new("missing", ["status"]));
        });
        var error = await Assert.ThrowsExactlyAsync<OptionsValidationException>(
            () => h.Host.StartAsync().WaitAsync(Deadline));
        StringAssert.Contains(error.Message, reason);
        Assert.AreEqual(0, h.FactoryConstructions);
        Assert.AreEqual(0, h.First.Lifetime.OpenCalls);
    }

    /// <summary>
    /// 启动完成后，配置对象、设备映射及名称列表都不能再扩大查询权限。
    /// <para>After startup, neither the options, the device map nor the name list may expand query access.</para>
    /// </summary>
    /// <returns>确认修改被拒且原查询仍能使用的任务。 / Checks that mutations fail and the original query still works.</returns>
    [TestMethod]
    public async Task ValidatedOptionsAndSnapshotStayFrozen()
    {
        CommunicationOptions? source = null;
        await using var h = new Harness(configure: options => source = options);
        await h.Start();
        var frozen = h.Host.Services.GetRequiredService<CommunicationConfiguration>();
        var configured = source ?? throw new AssertFailedException("Host skipped query configuration.");
        Assert.IsTrue(frozen.EnableQueries);
        Assert.ThrowsExactly<InvalidOperationException>(() => configured.EnableQueries = false);
        Assert.ThrowsExactly<InvalidOperationException>(() => configured.AddQuery(new("D0", ["extra"])));
        Assert.ThrowsExactly<NotSupportedException>(() =>
            ((IDictionary<string, CommunicationQueryDefinition>)frozen.Queries).Clear());
        Assert.ThrowsExactly<NotSupportedException>(() =>
            ((IList<string>)frozen.Queries["D0"].Names)[0] = "extra");
        Assert.AreEqual("status", frozen.Queries["D0"].Names.Single());
        await Reject(h.Query(name: "extra"), CommunicationQueryStatus.NotAllowed);
        h.First.Release();
        await Complete(h.Query());
    }

    /// <summary>
    /// 已登记查询但驱动缺少执行接口时，宿主不能将该设备标为就绪。
    /// <para>A configured query on a driver without an executor must prevent readiness.</para>
    /// </summary>
    /// <returns>检查故障分类及失败后的会话释放。 / Checks failure classification and session cleanup.</returns>
    [TestMethod]
    public async Task DriverWithoutQueryExecutorFailsReadinessAndReleasesLease()
    {
        await using var h = new Harness(supportsQueries: false);
        await h.Host.StartAsync().WaitAsync(Deadline);
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Ready.WaitAsync(Deadline));
        await h.VerifyFaulted();
        Assert.IsTrue(h.Runtime.GetSnapshot().Devices.Single().LastFaults.Any(
            fault => fault.Failure == CommunicationSessionFailure.ReadNotSupported));
        Assert.AreEqual(0, h.First.Calls);
    }

    /// <summary>
    /// 限定当前设备的查询名称，拒绝未就绪、名称大小写不符和调用前已取消的请求。
    /// <para>Reject early, case-mismatched and pre-canceled queries and enforce the per-device list.</para>
    /// </summary>
    /// <returns>完成请求筛选和一次成功读取的任务。 / Completes after admission checks and one successful read.</returns>
    [TestMethod]
    public async Task OnlyCurrentReadyDeviceAndExactNameReachDriver()
    {
        await using var h = new Harness(second: true, allowSecond: false);
        await Reject(h.Query(), CommunicationQueryStatus.NotReady);
        await h.Start();
        await Reject(h.Query(name: "Status"), CommunicationQueryStatus.NotAllowed);
        await Reject(h.Query(name: "reset"), CommunicationQueryStatus.NotAllowed);
        await Reject(h.Query("D1"), CommunicationQueryStatus.NotAllowed);
        await Reject(h.Query(token: new CancellationToken(true)), CommunicationQueryStatus.Canceled);
        Assert.AreEqual(0, h.First.Calls);
        Assert.AreEqual(0, h.Second.Calls);

        h.First.Release();
        await Complete(h.Query());
        Assert.AreEqual(h.Session(), h.First.LastSession);
        Assert.AreEqual("status", h.First.LastName);
        Assert.AreEqual(1, h.First.Calls);
    }

    /// <summary>
    /// 第一次打开失败后，旧代标识和错误连接标识都不能访问新会话。
    /// <para>After an open failure, reject both the previous generation and an unrelated connection ID.</para>
    /// </summary>
    /// <returns>等重连成功后检查旧请求的任务。 / Checks stale calls after reconnecting.</returns>
    [TestMethod]
    public async Task ReconnectInvalidatesOriginalSessionAndConnection()
    {
        await using var h = new Harness(reconnect: true);
        var original = h.Session();
        await h.Start();
        var current = h.Session();
        Assert.AreEqual(original.Generation + 1, current.Generation);
        Assert.AreNotEqual(original.ConnectionId, current.ConnectionId);
        await Reject(h.Runtime.QueryAsync(original, "status"), CommunicationQueryStatus.WrongSession);
        await Reject(h.Runtime.QueryAsync(new("D0", original.Generation, current.ConnectionId), "status"),
            CommunicationQueryStatus.WrongSession);
        await Reject(h.Runtime.QueryAsync(new("D0", current.Generation, original.ConnectionId), "status"),
            CommunicationQueryStatus.WrongSession);
        Assert.AreEqual(0, h.First.Calls);
        h.First.Release();
        await Complete(h.Query());
        Assert.AreEqual(current, h.First.LastSession);
    }

    /// <summary>
    /// 驱动忽略取消并迟到返回时，不得交付数据或提前接纳同设备的第二次请求。
    /// <para>Suppress late data and retain exclusive access when the driver ignores cancellation.</para>
    /// </summary>
    /// <returns>等原调用退出并验证后续查询的任务。 / Waits for the original call and checks a subsequent query.</returns>
    [TestMethod]
    public async Task LateReplyAfterCancellationIsDiscardedWithoutEarlyReuse()
    {
        await using var h = new Harness();
        await h.Start();
        using var cancellation = new CancellationTokenSource();
        var pending = h.Query(token: cancellation.Token);
        await h.First.Entered.WaitAsync(Deadline);
        await Reject(h.Query(), CommunicationQueryStatus.Busy);
        await cancellation.CancelAsync().WaitAsync(Deadline);
        await h.First.Canceled.WaitAsync(Deadline);
        Assert.IsFalse(pending.IsCompleted);
        await Reject(h.Query(), CommunicationQueryStatus.Busy);
        Assert.AreEqual(1, h.First.Calls);
        Assert.AreEqual(1, h.Budget.GetSnapshot().SynchronousActive);
        Assert.AreEqual(1, h.Leases.Count);
        h.First.Release();
        await Reject(pending, CommunicationQueryStatus.Canceled);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Active);
        await Complete(h.Query());
        Assert.AreEqual(2, h.First.Calls);
    }

    /// <summary>
    /// 驱动已返回但取消回调仍在运行时，保持查询名额和设备租约。回调异常必须触发故障停机。
    /// <para>Keep the permit and lease after driver return until its cancellation callback exits. A callback error must fault the session.</para>
    /// </summary>
    /// <param name="throwOnExit">回调退出前是否抛出异常。 / Whether the callback throws before returning.</param>
    /// <returns>核对回调退出、应答丢弃及故障分类的任务。 / Checks callback drain, response suppression and fault classification.</returns>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task CallbackMustDrainAfterDriverReturnsBeforePermitRelease(bool throwOnExit)
    {
        await using var h = new Harness();
        await h.Start();
        using var cancellation = new CancellationTokenSource();
        var requestReady = new TaskCompletionSource<CommunicationQueryRequest>(TaskCreationOptions.RunContinuationsAsynchronously);
        var callbackStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var callbackRelease = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        // [AI-Note] 允许宿主在 SetResult 中继续执行，防止排队中的驱动延续掩盖提前归还名额的问题。
        // [AI-Note] Allow inline continuation at SetResult so a queued driver continuation cannot mask premature release.
        var driverReply = new TaskCompletionSource<CommunicationQueryResponse>();
        CancellationTokenRegistration registration = default;
        h.First.Execute = (request, token) =>
        {
            // [AI-Note] 将注册保留到驱动任务完成以后。若驱动自行等待回调，就无法验证宿主的等待责任。
            // [AI-Note] Keep registration alive past driver completion. A driver-side drain would hide missing Host synchronization.
            registration = token.Register(() =>
            {
                callbackStarted.TrySetResult();
                callbackRelease.Task.WaitAsync(Deadline).GetAwaiter().GetResult();
                if (throwOnExit) throw new InvalidOperationException("fixture query cancellation callback");
            });
            requestReady.TrySetResult(request);
            return new ValueTask<CommunicationQueryResponse>(driverReply.Task);
        };

        try
        {
            var pending = h.Query(token: cancellation.Token);
            var request = await requestReady.Task.WaitAsync(Deadline);
            await cancellation.CancelAsync().WaitAsync(Deadline);
            await callbackStarted.Task.WaitAsync(Deadline);
            driverReply.SetResult(new CommunicationQueryResponse(request, new byte[] { 42 }));
            await Reject(h.Query(), CommunicationQueryStatus.Busy);
            Assert.IsFalse(pending.IsCompleted);
            Assert.AreEqual(1, h.Leases.Count);
            Assert.AreEqual(1, h.Budget.GetSnapshot().SynchronousActive);
            Assert.AreEqual(0, h.First.Lifetime.DisposeCalls);

            callbackRelease.TrySetResult();
            if (throwOnExit)
            {
                await Reject(pending, CommunicationQueryStatus.Stopping);
                await h.VerifyFaulted();
                Assert.IsTrue(h.Runtime.GetSnapshot().Devices.Single().LastFaults.Any(
                    fault => fault.Failure == CommunicationSessionFailure.ReadCancellationCallbackFailed));
            }
            else
            {
                await Reject(pending, CommunicationQueryStatus.Canceled);
                Assert.AreEqual(0, h.Budget.GetSnapshot().Active);
                h.First.Execute = null;
                h.First.Release();
                await Complete(h.Query());
            }
        }
        finally
        {
            callbackRelease.TrySetResult();
            driverReply.TrySetCanceled();
            await registration.DisposeAsync().AsTask().WaitAsync(Deadline);
        }
    }

    /// <summary>
    /// 停机时即使已请求中断，也要等在途查询结束后才释放会话和设备租约。
    /// <para>Shutdown must drain the original query before releasing the session and lease, even after abort.</para>
    /// </summary>
    /// <returns>验证停机完成和资源回收的任务。 / Checks shutdown completion and resource release.</returns>
    [TestMethod]
    public async Task StopWaitsForOutstandingQueryAndSuppressesItsReply()
    {
        await using var h = new Harness();
        await h.Start();
        var pending = h.Query();
        await h.First.Entered.WaitAsync(Deadline);
        var stopping = h.Host.StopAsync();
        await h.First.Canceled.WaitAsync(Deadline);
        Assert.IsFalse(stopping.IsCompleted);
        Assert.IsFalse(pending.IsCompleted);
        Assert.IsFalse(h.Runtime.ResourcesReleased.IsCompleted);
        Assert.IsTrue(h.Runtime.GetSnapshot().Devices.Single().HasScope);
        Assert.AreEqual(1, h.Leases.Count);
        Assert.AreEqual(1, h.Budget.GetSnapshot().SynchronousActive);
        Assert.AreEqual(0, h.First.Lifetime.StopCalls);
        Assert.AreEqual(0, h.First.Lifetime.DisposeCalls);
        await Reject(h.Query(), CommunicationQueryStatus.Stopping);
        h.First.Release();
        await Reject(pending, CommunicationQueryStatus.Stopping);
        await stopping.WaitAsync(Deadline);
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
        Assert.AreEqual(0, h.Leases.Count);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Active);
        Assert.AreEqual(1, h.First.Lifetime.StopCalls);
        Assert.AreEqual(1, h.First.Lifetime.DisposeCalls);
    }

    /// <summary>
    /// 两台设备共享一个同步调用名额。排队中取消不应进入驱动或留下等待项。
    /// <para>Two devices share one synchronous slot. Canceling a waiter must neither call the driver nor strand a waiter.</para>
    /// </summary>
    /// <returns>验证全局排队、取消和名额移交的任务。 / Checks global queuing, cancellation and permit transfer.</returns>
    [TestMethod]
    public async Task SynchronousBudgetIsSharedAcrossDevicesAndQueuedCancellationDrains()
    {
        await using var h = new Harness(second: true);
        await h.Start();
        var first = h.Query();
        await h.First.Entered.WaitAsync(Deadline);
        using var cancellation = new CancellationTokenSource();
        var queued = h.Query("D1", token: cancellation.Token);
        await h.WaitForQueue();
        Assert.AreEqual(1, h.Budget.GetSnapshot().SynchronousActive);
        Assert.AreEqual(0, h.Second.Calls);
        await Reject(h.Query("D1"), CommunicationQueryStatus.Busy);
        await cancellation.CancelAsync().WaitAsync(Deadline);
        await Reject(queued, CommunicationQueryStatus.Canceled);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Waiting);
        Assert.AreEqual(0, h.Second.Calls);

        var second = h.Query("D1");
        await h.WaitForQueue();
        h.First.Release();
        await Complete(first);
        await h.Second.Entered.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Budget.GetSnapshot().PeakSynchronousActive);
        h.Second.Release();
        await Complete(second);
        Assert.AreEqual(1, h.Second.Calls);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Active);
    }

    /// <summary>
    /// 预算耗尽且不允许排队时，第二台设备应立即收到忙状态，释放名额后可再次查询。
    /// <para>When the budget has no queue, reject the second device as busy and allow it after permit release.</para>
    /// </summary>
    /// <returns>检查预算拒绝及恢复的任务。 / Checks budget rejection and recovery.</returns>
    [TestMethod]
    public async Task FullBudgetRejectsWithoutEnteringDriver()
    {
        await using var h = new Harness(second: true, waiters: 0);
        await h.Start();
        var first = h.Query();
        await h.First.Entered.WaitAsync(Deadline);
        await Reject(h.Query("D1"), CommunicationQueryStatus.Busy);
        Assert.AreEqual(0, h.Second.Calls);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Waiting);
        h.First.Release();
        await Complete(first);
        h.Second.Release();
        await Complete(h.Query("D1"));
    }

    /// <summary>
    /// 等待全局名额超时时，尚未调用驱动，原会话仍能处理后续查询。
    /// <para>A timeout before entering the driver leaves the existing session available for another query.</para>
    /// </summary>
    /// <returns>检查排队超时和会话复用的任务。 / Checks queue timeout and session reuse.</returns>
    [TestMethod]
    public async Task BudgetTimeoutDoesNotRetireAnUnusedSession()
    {
        await using var h = new Harness(second: true, timeoutDevice: "D1");
        await h.Start();
        var original = h.Session("D1");
        var first = h.Query();
        await h.First.Entered.WaitAsync(Deadline);
        await Reject(h.Query("D1"), CommunicationQueryStatus.TimedOut);
        Assert.AreEqual(0, h.Second.Calls);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Waiting);
        Assert.AreEqual(0, h.Second.Lifetime.StopCalls);
        h.First.Release();
        await Complete(first);
        h.Second.Release();
        await Complete(h.Query("D1"));
        Assert.AreEqual(original, h.Second.LastSession);
    }

    /// <summary>
    /// 已进入驱动的查询超时后，等驱动退出再释放名额并隔离可能收到迟到帧的会话。
    /// <para>Drain a timed-out driver before releasing its permit and retire a session at risk of receiving late replies.</para>
    /// </summary>
    /// <returns>检查超时和会话清理的任务。 / Checks timeout handling and session cleanup.</returns>
    [TestMethod]
    public async Task DriverTimeoutRetiresSessionAndDiscardsLateReply()
    {
        await using var h = new Harness(timeoutDevice: "D0");
        await h.Start();
        var pending = h.Query();
        await h.First.Entered.WaitAsync(Deadline);
        await h.First.Canceled.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Budget.GetSnapshot().SynchronousActive);
        Assert.AreEqual(1, h.Leases.Count);
        Assert.AreEqual(0, h.First.Lifetime.DisposeCalls);
        h.First.Release();
        await Reject(pending, CommunicationQueryStatus.TimedOut);
        await h.VerifyFaulted();
    }

    /// <summary>
    /// 同一会话和名称下，旧应答仍不属于当前请求。驱动异常也不得带出旧数据。
    /// <para>A previous reply for the same session and name must not satisfy another call or leak through an exception.</para>
    /// </summary>
    /// <param name="replay">为真时重放第一次的应答，否则抛出驱动异常。 / Replay the first response if true, otherwise throw a driver exception.</param>
    /// <returns>验证响应归属及故障停机的任务。 / Checks response ownership and fault shutdown.</returns>
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task ReplayedResponseAndDriverErrorRetireSessionWithoutPayload(bool replay)
    {
        await using var h = new Harness();
        await h.Start();
        h.First.Release();
        await Complete(h.Query());
        h.First.Replay = replay;
        h.First.Throw = !replay;
        await Reject(h.Query(), CommunicationQueryStatus.Failed);
        Assert.AreEqual(2, h.First.Calls);
        await h.VerifyFaulted();
    }

    /// <summary>
    /// 核对查询名称、白名单条数和等待时限的上下界，防止登记后被调用方篡改。
    /// <para>Check name, list and timeout bounds and prevent later edits to the caller's list from changing the policy.</para>
    /// </summary>
    [TestMethod]
    public void QueryDefinitionsBoundNamesCountsAndTimeouts()
    {
        string longest = new('x', 64);
        string[] keys = Enumerable.Range(1, 63).Select(i => "key_" + i).Append(longest).ToArray();
        var definition = new CommunicationQueryDefinition("D0", keys, TimeSpan.FromMilliseconds(1));
        keys[0] = "replacement";
        Assert.AreEqual(64, definition.Names.Count);
        Assert.IsTrue(definition.Names.Contains(longest));
        Assert.IsFalse(definition.Names.Contains("replacement"));
        Assert.AreEqual(TimeSpan.FromMinutes(10),
            new CommunicationQueryDefinition("D0", ["status"], TimeSpan.FromMinutes(10)).Timeout);
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationQueryDefinition("D0", []));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationQueryDefinition("D0", keys.Append("overflow")));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationQueryDefinition("D0", ["status", "status"]));
        foreach (string invalid in new[] { "", " status", "status ", "status/1", "status\n", longest + "x" })
            Assert.ThrowsExactly<ArgumentException>(() => new CommunicationQueryDefinition("D0", [invalid]));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationQueryDefinition("D0", ["status"], TimeSpan.Zero));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            new CommunicationQueryDefinition("D0", ["status"], TimeSpan.FromMinutes(10) + TimeSpan.FromTicks(1)));
    }

    /// <summary>
    /// 驱动发送前拒绝未知操作时，原会话仍可执行有效查询。
    /// <para>A driver refusal before transmission leaves the session available for valid queries.</para>
    /// </summary>
    /// <returns>核对拒绝结果和后续会话身份。 / Checks the refusal and subsequent session identity.</returns>
    [TestMethod]
    public async Task DriverRefusalBeforeSendPreservesSession()
    {
        await using var h = new Harness();
        await h.Start();
        var original = h.Session();
        h.First.Execute = (_, _) => throw new CommunicationTransportException(CommunicationFailureKind.UnsupportedOperation);
        await Reject(h.Query(), CommunicationQueryStatus.NotAllowed);
        h.First.Execute = null;
        h.First.Release();
        await Complete(h.Query());
        Assert.AreEqual(original, h.Session());
        Assert.AreEqual(0, h.First.Lifetime.StopCalls);
    }

    /// <summary>
    /// 应答只能携带最多 16 KiB 的独立副本，驱动重用数组不能改写已交付数据。
    /// <para>Require an independent response copy of at most 16 KiB, even when the driver reuses its buffer.</para>
    /// </summary>
    [TestMethod]
    public void ResponseCopiesMaximumPayloadAndRejectsAnExtraByte()
    {
        var request = new CommunicationQueryRequest(new("D0", 1, Guid.NewGuid()), "status");
        byte[] bytes = new byte[16_384];
        bytes[^1] = 42;
        var response = new CommunicationQueryResponse(request, bytes);
        bytes[^1] = 0;
        Assert.AreSame(request, response.Request);
        Assert.AreEqual(16_384, response.Payload.Count);
        Assert.AreEqual((byte)42, response.Payload[^1]);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<byte>)response.Payload)[0] = 1);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationQueryResponse(request, new byte[16_385]));
    }

    private static async Task Reject(Task<CommunicationQueryResult> call, CommunicationQueryStatus expected)
    {
        var result = await call.WaitAsync(Deadline);
        Assert.AreEqual(expected, result.Status);
        Assert.AreEqual(0, result.Payload.Count);
    }

    private static async Task Complete(Task<CommunicationQueryResult> call)
    {
        var result = await call.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationQueryStatus.Completed, result.Status);
        CollectionAssert.AreEqual(new byte[] { 42 }, result.Payload.ToArray());
    }

    private sealed class Harness : IAsyncDisposable
    {
        private readonly Drivers _drivers;
        private bool _expectedFailure;
        internal int FactoryConstructions => Volatile.Read(ref _drivers.Constructions);
        internal Driver First => _drivers.First;
        internal Driver Second => _drivers.Second;
        internal IHost Host { get; }
        internal CommunicationSupervisor Runtime => Host.Services.GetRequiredService<CommunicationSupervisor>();
        internal CommunicationIoBudget Budget => Host.Services.GetRequiredService<CommunicationIoBudget>();
        internal CommunicationResourceLeases Leases => Host.Services.GetRequiredService<CommunicationResourceLeases>();

        internal Harness(bool enabled = true, bool second = false, bool allowSecond = true, bool reconnect = false,
            int waiters = 1, string? timeoutDevice = null, bool addQueries = true, bool supportsQueries = true,
            Action<CommunicationOptions>? configure = null)
        {
            _drivers = new(reconnect, supportsQueries);
            var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
            builder.Logging.ClearProviders();
            builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions
                { ValidateOnBuild = true, ValidateScopes = true }));
            builder.Services.AddSingleton(_drivers);
            builder.Services.AddDfuiCommunicationSessionFactory<Factory>("fixture:readonly", "Client", "Memory");
            builder.Services.AddDfuiCommunication(options =>
            {
                options.EnableConnections = true;
                options.EnableQueries = enabled;
                options.SessionOptions = new(stopGracePeriod: TimeSpan.Zero);
                options.IoBudget = new(maximumConcurrent: 2, maximumSynchronous: 1, maximumWaiters: waiters);
                if (reconnect)
                    options.Reconnect = new(true, 1, initialDelay: TimeSpan.FromMilliseconds(10), jitterFraction: 0);
                foreach (var id in second ? new[] { "D0", "D1" } : new[] { "D0" })
                {
                    options.AddDevice(new(id, "query fixture", "fixture:readonly", null,
                        CommunicationResourceIdentity.Named("memory", "query-" + id)));
                    if (addQueries && (id == "D0" || allowSecond))
                        options.AddQuery(new CommunicationQueryDefinition(id, ["status"],
                            id == timeoutDevice ? TimeSpan.FromMilliseconds(500) : null));
                }
                configure?.Invoke(options);
            });
            Host = builder.Build();
        }

        internal CommunicationSessionId Session(string id = "D0")
            => Runtime.GetSnapshot().Devices.Single(device => device.DeviceId == id).Session;

        internal Task<CommunicationQueryResult> Query(string id = "D0", string name = "status",
            CancellationToken token = default) => Runtime.QueryAsync(Session(id), name, token);

        internal async Task Start()
        {
            await Host.StartAsync().WaitAsync(Deadline);
            await Runtime.Ready.WaitAsync(Deadline);
        }

        internal async Task WaitForQueue()
        {
            using var deadline = new CancellationTokenSource(Deadline);
            while (Budget.GetSnapshot().Waiting != 1) await Task.Delay(1, deadline.Token);
        }

        internal async Task VerifyFaulted()
        {
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => Runtime.Completion.WaitAsync(Deadline));
            _expectedFailure = true;
            Assert.IsTrue(Runtime.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(0, Leases.Count);
            Assert.AreEqual(0, Budget.GetSnapshot().Active);
            Assert.AreEqual(1, First.Lifetime.DisposeCalls);
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            // [AI-Note] 即使断言中断用例，也要让驱动真实退出，避免停机等待未释放的测试信号。
            // [AI-Note] Release the simulated drivers even after a failed assertion so shutdown can drain them.
            First.Release();
            Second.Release();
            try { if (FactoryConstructions > 0) await Host.StopAsync().WaitAsync(Deadline); }
            catch (CommunicationSupervisorException) when (_expectedFailure) { }
            finally
            {
                try { await ((IAsyncDisposable)Host).DisposeAsync().AsTask().WaitAsync(Deadline); }
                catch (CommunicationSupervisorException) when (_expectedFailure) { }
            }
        }
    }

    private sealed class Drivers(bool reconnect, bool supportsQueries)
    {
        internal int Constructions;
        internal bool SupportsQueries { get; } = supportsQueries;
        internal bool Reconnect { get; } = reconnect;
        internal Driver First { get; } = new();
        internal Driver Second { get; } = new();
    }

    private sealed class Factory : ICommunicationSessionFactory
    {
        private readonly Drivers _drivers;

        /// <summary>
        /// 用工厂构造次数检查无效配置是否在创建驱动之前被拦截。
        /// <para>Count factory construction to verify that invalid options fail before driver creation.</para>
        /// </summary>
        /// <param name="drivers">仅用于本次宿主的内存会话。 / In-memory sessions for this Host only.</param>
        public Factory(Drivers drivers)
        {
            _drivers = drivers;
            Interlocked.Increment(ref drivers.Constructions);
        }

        /// <inheritdoc />
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
        {
            if (_drivers.Reconnect && session.Generation == 1) return new Driver(failOpen: true);
            var driver = definition.DeviceId == "D0" ? _drivers.First : _drivers.Second;
            return _drivers.SupportsQueries ? driver : driver.Lifetime;
        }
    }

    private sealed class Driver(bool failOpen = false) : ICommunicationSessionLifetime, ICommunicationQueryExecutor
    {
        private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _canceled = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private CommunicationQueryResponse? _previous;
        private int _calls;
        internal ControlledSessionLifetime Lifetime { get; } = new();
        internal Task Entered => _entered.Task;
        internal Task Canceled => _canceled.Task;
        internal int Calls => Volatile.Read(ref _calls);
        internal CommunicationSessionId? LastSession { get; private set; }
        internal string? LastName { get; private set; }
        internal Func<CommunicationQueryRequest, CancellationToken, ValueTask<CommunicationQueryResponse>>? Execute { get; set; }
        internal bool Replay { get; set; }
        internal bool Throw { get; set; }
        internal void Release() => _release.TrySetResult();

        /// <inheritdoc />
        public Task Stopped => Lifetime.Stopped;

        /// <inheritdoc />
        public async Task OpenAsync(CancellationToken cancellationToken)
        {
            await Lifetime.OpenAsync(cancellationToken);
            if (failOpen) throw new CommunicationTransportException(CommunicationFailureKind.TransientTransport);
        }

        /// <inheritdoc />
        public void RequestAbort() => Lifetime.RequestAbort();

        /// <inheritdoc />
        public Task StopAsync(CancellationToken cancellationToken) => Lifetime.StopAsync(cancellationToken);

        /// <inheritdoc />
        public ValueTask DisposeAsync() => Lifetime.DisposeAsync();

        /// <inheritdoc />
        public ValueTask<CommunicationQueryResponse> QueryAsync(CommunicationQueryRequest request,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            LastSession = request.Session;
            LastName = request.Name;
            return Execute is { } custom
                ? custom(request, cancellationToken)
                : ReplyAsync(request, cancellationToken);
        }

        private async ValueTask<CommunicationQueryResponse> ReplyAsync(CommunicationQueryRequest request,
            CancellationToken cancellationToken)
        {
            // [AI-Note] 观察取消但不提前返回，用于检查驱动迟到应答时的资源占用和数据隔离。
            // [AI-Note] Observe cancellation without exiting early to test lease retention and late-response isolation.
            using var registration = cancellationToken.Register(() => _canceled.TrySetResult());
            _entered.TrySetResult();
            await _release.Task.ConfigureAwait(false);
            if (Throw) throw new InvalidOperationException("fixture query failure");
            if (Replay) return _previous!;
            _previous = new CommunicationQueryResponse(request, new byte[] { 42 });
            return _previous;
        }
    }
}
