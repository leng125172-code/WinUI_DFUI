// ============================================================================
// 文件名称 / File Name   : DemoCommunicationPump.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DemoCommunicationConnectionService.cs 拆分 / Extracted from DemoCommunicationConnectionService.cs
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Communication.Simulator;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Demo.Communication;

internal sealed class DemoCommunicationPump(
    CommunicationSupervisor supervisor,
    IDfuiCommunicationObservabilityBridge bridge,
    IDfuiTrendStore trends,
    IDfuiAlarmService alarms,
    DemoCommunicationState state,
    ILogger<DemoCommunicationPump> logger) : IHostedService
{
    private readonly CancellationTokenSource _stop = new();
    private Task _run = Task.CompletedTask;
    private long _observationRevision;
    private double? _temperature;
    private ulong? _cycles;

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
        try { await _run.WaitAsync(cancellationToken).ConfigureAwait(false); }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested || cancellationToken.IsCancellationRequested) { }
    }

    private async Task RunAsync(CancellationToken token)
    {
        try
        {
            await supervisor.Ready.WaitAsync(token).ConfigureAwait(false);
            // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
            // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
            using var supervisorStop = CancellationTokenSource.CreateLinkedTokenSource(token);
            var supervisorPump = PumpSupervisorAsync(supervisorStop.Token);
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await using var subscription = await SubscribeAsync(token).ConfigureAwait(false);
                    while (!token.IsCancellationRequested)
                    {
                        var read = await subscription.ReadAsync(16, token).ConfigureAwait(false);
                        if (read.Completed) break;
                        if (read.Samples.Count == 0) continue;
                        foreach (var sample in read.Samples)
                        {
                            if (sample.Quality != CommunicationQuality.Good || sample.Value is null) continue;
                            if (sample.PointId == DemoCommunicationConnectionService.TemperaturePoint &&
                                sample.Value.Kind == CommunicationValueKind.Float64)
                                _temperature = (double)sample.Value.ToObject();
                            else if (sample.PointId == DemoCommunicationConnectionService.CyclePoint &&
                                sample.Value.Kind == CommunicationValueKind.UInt64)
                                _cycles = (ulong)sample.Value.ToObject();
                        }
                        bridge.ApplySamples(new CommunicationSampleBatch(read.Session, read.Samples));
                    }
                }
            }
            finally
            {
                supervisorStop.Cancel();
                try { await supervisorPump.ConfigureAwait(false); }
                catch (OperationCanceledException) when (supervisorStop.IsCancellationRequested) { }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception error)
        {
            logger.LogError(error, "The optional Demo communication pump stopped unexpectedly");
            state.SetRuntimeFailed(state.Current.Generation);
        }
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
            bridge.ApplySupervisorSnapshot(Interlocked.Increment(ref _observationRevision), supervisorSnapshot);
            var observation = bridge.GetSnapshot();
            var trend = trends.ReadRecent(DemoCommunicationConnectionService.TemperatureTrend, TimeSpan.FromMinutes(10));
            int activeAlarms = alarms.Read().Entries.Count(item => item.IsActive);
            state.SetObservation(state.Current.Generation, supervisorSnapshot, observation, _temperature, _cycles,
                trend.Points.Count, activeAlarms);
        }
        while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false));
    }
}
