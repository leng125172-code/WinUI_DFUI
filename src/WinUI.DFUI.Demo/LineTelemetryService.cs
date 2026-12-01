using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Demo;

public sealed record LineHeartbeatMessage(long Count);

/// <summary>
/// Simulated industrial line telemetry <see cref="BackgroundService"/> managed by the .NET Generic Host (<see cref="IHost"/>).
/// Enqueues real-time telemetry into the SQLite WAL batch writer and dispatches UI updates via <see cref="IDfuiDispatcher"/>.
/// </summary>
public sealed class LineTelemetryService(
    IDfuiDispatcher dispatcher,
    IDfuiMessageBus messages,
    IDfuiTelemetryStore telemetryStore,
    IDfuiTrendStore trends,
    ILogger<LineTelemetryService> logger) : BackgroundService
{
    private long _heartbeatCount;

    public bool IsOnline { get; private set; }
    public long HeartbeatCount => Interlocked.Read(ref _heartbeatCount);
    public DateTimeOffset StartedAt { get; private set; }
    public event EventHandler<long>? HeartbeatUpdated;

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
