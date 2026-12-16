using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Communication.Simulator;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Gallery.Communication;

internal static class GalleryCommunicationSimulation
{
    internal const string DeviceId = "gallery-simulated-line";
    internal const string TemperaturePoint = "temperature";
    internal const string CyclePoint = "cycle-count";
    internal const string TemperatureTrend = "gallery.communication.temperature";

    internal static IServiceCollection AddGalleryCommunicationSimulation(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        var temperature = new SimulatorPoint(TemperaturePoint, CommunicationValue.FromFloat64(21.5),
            signal: SimulatorSignal.Counter, step: 1, cycleLength: 12);
        var cycles = new SimulatorPoint(CyclePoint, CommunicationValue.FromUInt64(1000),
            signal: SimulatorSignal.Counter, step: 1, cycleLength: 1000);
        services.AddSingleton(new SimulatorCatalog([new SimulatorDevice(DeviceId, [temperature, cycles], allowWrites: false)]));
        services.AddDfuiCommunicationSessionFactory<SimulatorSessionFactory>(SimulatorSessionFactory.CapabilityId,
            "explicit-simulation", "managed-memory", CommunicationIoKind.Asynchronous, CommunicationIoKind.Asynchronous);
        services.AddDfuiCommunication(options =>
        {
            options.EnableConnections = true;
            options.EnablePolling = true;
            options.EnableWrites = false;
            options.Reconnect = new(true, maximumRetries: 8, initialDelay: TimeSpan.FromSeconds(1),
                maximumDelay: TimeSpan.FromSeconds(1), jitterFraction: 0);
            options.AddDevice(new CommunicationDeviceDefinition(DeviceId, "Gallery simulated line",
                SimulatorSessionFactory.CapabilityId, null,
                CommunicationResourceIdentity.Named("simulator", DeviceId)));
            options.AddPolling(new CommunicationPollingDefinition(DeviceId,
                new CommunicationReadPlan([temperature.Schema, cycles.Schema]),
                new CommunicationPollingOptions(TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(2))));
        });
        services.AddDfuiCommunicationObservability(options =>
        {
            options.QualityDebounceObservations = 1;
            options.AvailabilityDebounceSnapshots = 1;
            options.NotificationQueueCapacity = 16;
            options.Points.Add(new DfuiCommunicationPointObservationBinding(DeviceId, TemperaturePoint,
                CommunicationValueKind.Float64,
                new DfuiTrendDefinition(TemperatureTrend, "Simulated temperature", "°C"),
                [
                    new(CommunicationQuality.Uncertain,
                        new DfuiAlarmDefinition("gallery.communication.temperature.uncertain", "Simulated quality uncertain", "Gallery simulation", DfuiAlarmSeverity.Warning)),
                    new(CommunicationQuality.Bad,
                        new DfuiAlarmDefinition("gallery.communication.temperature.bad", "Simulated quality bad", "Gallery simulation", DfuiAlarmSeverity.Error)),
                    new(CommunicationQuality.Stale,
                        new DfuiAlarmDefinition("gallery.communication.temperature.stale", "Simulated quality stale", "Gallery simulation", DfuiAlarmSeverity.Warning))
                ]));
            options.Points.Add(new DfuiCommunicationPointObservationBinding(DeviceId, CyclePoint,
                CommunicationValueKind.UInt64));
            options.Devices.Add(new DfuiCommunicationDeviceObservationBinding(DeviceId,
                new DfuiAlarmDefinition("gallery.communication.device.offline", "Simulated device offline", "Gallery simulation", DfuiAlarmSeverity.Error),
                new DfuiAlarmDefinition("gallery.communication.device.timeout", "Simulated device timeout", "Gallery simulation", DfuiAlarmSeverity.Warning)));
        });
        services.AddHostedService<GalleryCommunicationSimulationPump>();
        return services;
    }
}

internal sealed class GalleryCommunicationSimulationPump(
    CommunicationSupervisor supervisor,
    IDfuiCommunicationObservabilityBridge bridge,
    ILogger<GalleryCommunicationSimulationPump> logger) : IHostedService
{
    private readonly CancellationTokenSource _stop = new();
    private Task _run = Task.CompletedTask;
    private long _observationRevision;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _run = RunAsync(_stop.Token);
        return Task.CompletedTask;
    }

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
                        if (read.Samples.Count != 0)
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
            logger.LogError(error, "Gallery communication simulation pump stopped unexpectedly");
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
            bridge.ApplySupervisorSnapshot(Interlocked.Increment(ref _observationRevision), supervisor.GetSnapshot());
        }
        while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false));
    }
}
