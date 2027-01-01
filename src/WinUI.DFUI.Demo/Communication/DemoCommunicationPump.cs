// ============================================================================
// 文件名称 / File Name   : DemoCommunicationPump.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DemoCommunicationConnectionService.cs 拆分 / Extracted from DemoCommunicationConnectionService.cs
//                          2026-12-29 Codex 同步采样与趋势，任一任务故障时结束同组任务 / Publish samples with trends and stop both workers on either failure
//                          2026-12-29 Codex 按当前会话保存可导出的计数 / Capture exportable counters for the active session
//                          2026-12-29 Codex 将模拟告警与通知接入工作台，按连接隔离来源修订 / Route simulator transitions to the shell and isolate revisions by connection
//                          2027-01-02 Codex 按当前宿主的轮询时限显示读数 / Display readings using the active Host polling timeout
// 功能说明 / Description : 为 DemoCommunicationConnectionService 提供 StartAsync, StopAsync, RunAsync 操作，调用范围由 DemoCommunicationPump 限定。
//                          Provides StartAsync, StopAsync, RunAsync operations for DemoCommunicationConnectionService through DemoCommunicationPump.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-11
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DemoCommunicationConnectionService。
//                          Map view data and interaction results to DemoCommunicationConnectionService.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Demo.Communication;

internal sealed class DemoCommunicationPump(
    CommunicationSupervisor supervisor,
    CommunicationConfiguration configuration,
    IDfuiCommunicationObservabilityBridge bridge,
    IDfuiTrendStore trends,
    IDfuiAlarmService alarms,
    DemoCommunicationAlarmCatalog catalog,
    DemoCommunicationState state,
    ILogger<DemoCommunicationPump> logger) : IHostedService
{
    private readonly CancellationTokenSource _stop = new();
    private Task _run = Task.CompletedTask;
    private long _observationRevision;
    private readonly object _observationGate = new();
    private readonly int _generation = state.Current.Generation;
    private readonly TimeSpan _freshness =
        configuration.Polling[DemoCommunicationConnectionService.DeviceId].Options.ReadTimeout;
    private readonly DemoTemperatureTrend _temperature = new(trends);
    private CommunicationSample? _cycles;
    private CommunicationSessionId? _deliverySession;
    private DemoSubscriptionDiagnostics? _delivery;

    /// <inheritdoc />
    /// <remarks>
    /// 进入宿主启动流程，调用方应等待初始化结果后再使用服务。
    /// <para>Starts the hosted operation. Await initialization before consuming the service.</para>
    /// </remarks>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _run = RunAsync(_stop.Token);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    /// <remarks>
    /// 发起有序停机，取消等待不表示后台工作已经结束。
    /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
    /// </remarks>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _stop.Cancel();
        await _run.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task RunAsync(CancellationToken token)
    {
        try
        {
            await supervisor.Ready.WaitAsync(token).ConfigureAwait(false);
            // [AI-Note] 观察任务失败时也要唤醒订阅读取，不能等到下一次手动断开才报告故障。
            // [AI-Note] A failed observer must wake the subscription reader before the next manual disconnect.
            using var workers = CancellationTokenSource.CreateLinkedTokenSource(token);
            var observing = PumpSupervisorAsync(workers.Token);
            var sampling = PumpSamplesAsync(workers.Token);
            await Task.WhenAny(observing, sampling).ConfigureAwait(false);
            workers.Cancel();
            await Task.WhenAll(observing, sampling).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception error)
        {
            logger.LogError(error, "The optional Demo communication pump stopped unexpectedly");
            state.SetRuntimeFailed(_generation);
        }
    }

    private async Task PumpSamplesAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            await using var subscription = await SubscribeAsync(token).ConfigureAwait(false);
            while (!token.IsCancellationRequested)
            {
                var read = await subscription.ReadAsync(16, token).ConfigureAwait(false);
                if (read.Completed) break;
                if (read.Samples.Count == 0) continue;
                var delivered = DemoSubscriptionDiagnostics.From(read, DateTimeOffset.UtcNow);
                var batch = new CommunicationSampleBatch(read.Session, read.Samples);
                lock (_observationGate)
                {
                    bridge.ApplySamples(batch);
                    _deliverySession = read.Session;
                    _delivery = delivered;
                    foreach (var sample in batch.Samples)
                    {
                        // [AI-Note] 新的坏质量样本也会替换旧值，显示层据此清空读数。
                        // [AI-Note] A newer bad sample supersedes the old value so the display can clear it.
                        if (sample.PointId == DemoCommunicationConnectionService.TemperaturePoint)
                            _temperature.Observe(sample);
                        else if (sample.PointId == DemoCommunicationConnectionService.CyclePoint)
                            _cycles = Latest(_cycles, sample);
                    }
                }
            }
        }
    }

    internal static CommunicationSample? Latest(CommunicationSample? previous, CommunicationSample next)
    {
        if (next.Session.DeviceId != DemoCommunicationConnectionService.DeviceId) return previous;
        if (previous is null) return next;
        if (next.ReceivedAt <= previous.ReceivedAt) return previous;
        return next.Session.Generation > previous.Session.Generation ||
            (next.Session == previous.Session && next.Sequence > previous.Sequence) ? next : previous;
    }

    private async Task<CommunicationSampleSubscription> SubscribeAsync(CancellationToken token)
    {
        while (true)
        {
            token.ThrowIfCancellationRequested();
            var device = supervisor.GetSnapshot().Devices.Single(item => item.DeviceId == DemoCommunicationConnectionService.DeviceId);
            var registration = supervisor.TrySubscribe(device.Session,
                new CommunicationSampleSubscriptionOptions(maximumSamples: 32, maximumPayloadBytes: 16_384,
                    overflow: CommunicationSampleOverflow.LatestPerPoint));
            if (registration.Admission == CommunicationSampleSubscriptionAdmission.Created && registration.Subscription is not null)
                return registration.Subscription;
            await Task.Delay(100, token).ConfigureAwait(false);
        }
    }

    private async Task PumpSupervisorAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(250));
        do
        {
            var supervisorSnapshot = supervisor.GetSnapshot();
            lock (_observationGate)
            {
                bridge.ApplySupervisorSnapshot(++_observationRevision, supervisorSnapshot);
                var observation = bridge.GetSnapshot();
                int activeAlarms = catalog.ActiveCount(alarms.Read());
                state.SetObservation(_generation, supervisorSnapshot, observation, _temperature.Latest, _cycles,
                    _temperature.Read(), activeAlarms, DateTimeOffset.UtcNow, _deliverySession, _delivery, _freshness);
            }
        }
        while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false));
    }
}
