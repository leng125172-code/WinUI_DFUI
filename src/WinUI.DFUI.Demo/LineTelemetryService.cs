// ============================================================================
// 文件名称 / File Name   : LineTelemetryService.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Demo 中组织 LineTelemetryService 的测量数据与时间序列。
//                          Coordinates telemetry and sample timing for LineTelemetryService in Demo.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 LineTelemetryService。
//                          Map view data and interaction results to LineTelemetryService.
// 关键约束 / Constraints : 缺失读数保留缺口，不能用零替代。
//                          Preserve missing readings as gaps instead of zeroes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 在 Demo 中组织 LineTelemetryService 的测量数据与时间序列。
/// <para>Simulated industrial line telemetry <see cref="BackgroundService"/> managed by the .NET Generic Host (<see cref="IHost"/>). Enqueues real-time telemetry into the SQLite WAL batch writer and dispatches UI updates via <see cref="IDfuiDispatcher"/>.</para>
/// </summary>
/// <param name="dispatcher">把界面更新投递到控件所属线程，关闭期间需处理投递失败。 / Dispatches UI updates to the owning thread. Handle rejection during shutdown.</param>
/// <param name="messages">本次调用的 messages 输入，按 IDfuiMessageBus 约定处理。 / IDfuiMessageBus input for messages in this operation.</param>
/// <param name="telemetryStore">按点位和时间记录运行数据的服务。 / Service recording operational observations by point and time.</param>
/// <param name="trends">接收按点位和时间组织的趋势数据。 / Trend store receiving samples indexed by point and time.</param>
/// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
public sealed class LineTelemetryService(
    IDfuiDispatcher dispatcher,
    IDfuiMessageBus messages,
    IDfuiTelemetryStore telemetryStore,
    IDfuiTrendStore trends,
    ILogger<LineTelemetryService> logger) : BackgroundService
{
    private long _heartbeatCount;

    /// <summary>
    /// 供 LineTelemetryService 在处理 Is Online 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is online in LineTelemetryService. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsOnline { get; private set; }
    /// <summary>
    /// 供 LineTelemetryService 核对 Heartbeat Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed heartbeat count in LineTelemetryService. Read again after concurrent updates.</para>
    /// </summary>
    public long HeartbeatCount => Interlocked.Read(ref _heartbeatCount);
    /// <summary>
    /// 实际开始处理的时刻，计算耗时时应与排队时间分开。
    /// <para>Execution start time, separate from time spent waiting in a queue.</para>
    /// </summary>
    public DateTimeOffset StartedAt { get; private set; }
    /// <summary>
    /// 在 LineTelemetryService 的 Heartbeat Updated 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies LineTelemetryService subscribers of Heartbeat Updated. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<long>? HeartbeatUpdated;

    /// <inheritdoc />
    /// <remarks>
    /// 在 LineTelemetryService 中执行 Execute，等待 PublishHeartbeatAsync 返回后再继续后续处理。
    /// <para>Coordinates execute in LineTelemetryService, awaiting PublishHeartbeatAsync before continuing.</para>
    /// </remarks>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        StartedAt = DateTimeOffset.Now;
        IsOnline = true;
        logger.LogInformation("LineTelemetryService started under IHost");

        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
            await PublishHeartbeatAsync(stoppingToken);
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await PublishHeartbeatAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            IsOnline = false;
            logger.LogInformation("LineTelemetryService stopped cleanly after {Beats} heartbeats", HeartbeatCount);
        }
    }

    private async Task PublishHeartbeatAsync(CancellationToken token)
    {
        long count = Interlocked.Increment(ref _heartbeatCount);
        double cycleSeconds = Math.Round(8.35 + (count % 5) * 0.03, 2);
        double airPressure = Math.Round(0.61 + (count % 4) * 0.02, 2);

        // Non-blocking enqueue to WAL batched SQLite background writer (zero UI stutter)
        telemetryStore.EnqueueTelemetry("ST-02", "cycle_time", cycleSeconds, "s", "Running");
        telemetryStore.EnqueueTelemetry("ST-05", "air_pressure", airPressure, "MPa", airPressure > 0.65 ? "Fault" : "Attention");

        var timestamp = DateTimeOffset.UtcNow;
        trends.Write("cycle", timestamp, cycleSeconds);
        trends.Write("pressure", timestamp, airPressure);

        if (!dispatcher.IsAttached || token.IsCancellationRequested)
            return;

        try
        {
            await messages.PublishAsync(new LineHeartbeatMessage(count), cancellationToken: token);
            await dispatcher.EnqueueAsync(() => HeartbeatUpdated?.Invoke(this, count));
        }
        catch (OperationCanceledException)
        {
        }
    }
}
