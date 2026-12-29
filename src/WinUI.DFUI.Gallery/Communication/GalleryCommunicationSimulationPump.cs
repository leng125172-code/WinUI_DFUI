// ============================================================================
// 文件名称 / File Name   : GalleryCommunicationSimulationPump.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 GalleryCommunicationSimulation.cs 拆分 / Extracted from GalleryCommunicationSimulation.cs
//                          2026-12-29 Codex 协调监督和采样退出 / Coordinate supervision and sampling shutdown
//                          2026-12-29 Codex 关联宿主内的模拟设备读数 / Share session readings within one simulation Host
// 功能说明 / Description : 将 Gallery 模拟设备的会话状态和点位数据交给通讯桥接服务。
//                          Forward simulated device sessions and point readings to the Gallery bridge.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-11
// 核心职责 / Core Duty   : 采样与监督共享生命周期，任一任务故障时停止另一项并记录异常。
//                          Stop the companion worker on failure and log the error.
// 关键约束 / Constraints : 取消等待只影响本次调用，仍需等待两个任务退出才能确认停机。
//                          Cancelling one wait does not certify that both workers have stopped.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;

namespace WinUI.DFUI.Gallery.Communication;

internal sealed class GalleryCommunicationSimulationPump(
    CommunicationSupervisor supervisor,
    GallerySimulationReadings readings,
    IDfuiCommunicationObservabilityBridge bridge,
    ILogger<GalleryCommunicationSimulationPump> logger) : IHostedService
{
    private readonly CancellationTokenSource _stop = new();
    private Task _run = Task.CompletedTask;
    private long _observationRevision;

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
    /// <exception cref="OperationCanceledException">清理完成前调用方取消等待。 / The caller cancels the wait before cleanup completes.</exception>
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
            // [AI-Note] 监督失败时订阅仍可能持续收到样本，需主动取消另一项任务再汇合。
            // [AI-Note] Samples may keep arriving after supervision fails. Cancel the peer before joining both.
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
            readings.RecordFailure();
            logger.LogError(error, "Gallery communication simulation pump stopped unexpectedly");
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
                if (read.Samples.Count != 0)
                {
                    bridge.ApplySamples(new CommunicationSampleBatch(read.Session, read.Samples));
                    foreach (var sample in read.Samples) readings.RecordSample(sample);
                }
            }
        }
    }

    private async Task<CommunicationSampleSubscription> SubscribeAsync(CancellationToken token)
    {
        while (true)
        {
            token.ThrowIfCancellationRequested();
            var device = supervisor.GetSnapshot().Devices.Single(item => item.DeviceId == GalleryCommunicationSimulation.DeviceId);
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
            var snapshot = supervisor.GetSnapshot();
            bridge.ApplySupervisorSnapshot(Interlocked.Increment(ref _observationRevision), snapshot);
            readings.RecordSupervisor(snapshot);
        }
        while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false));
    }
}
