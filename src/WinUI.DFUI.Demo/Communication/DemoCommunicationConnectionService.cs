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

internal sealed record DemoCommunicationSnapshot(
    int Generation,
    bool Connected,
    bool Transitioning,
    string SupervisorState,
    string DeviceState,
    double? Temperature,
    ulong? CycleCount,
    long SamplesObserved,
    int TrendPoints,
    int ActiveAlarms,
    string Status,
    DateTimeOffset UpdatedAt);

internal sealed class DemoCommunicationState
{
    private DemoCommunicationSnapshot _current = new(0, false, false, "Disabled", "Not created", null, null,
        0, 0, 0, "No connection is created until the operator explicitly selects Connect.", DateTimeOffset.UtcNow);

    internal DemoCommunicationSnapshot Current => Volatile.Read(ref _current);

    internal void BeginTransition(int generation, string status) => Set(Current with
    {
        Generation = generation,
        Transitioning = true,
        Status = status,
        UpdatedAt = DateTimeOffset.UtcNow
    });

    internal void SetObservation(int generation, CommunicationSupervisorSnapshot supervisor,
        DfuiCommunicationObservabilitySnapshot observation, double? temperature, ulong? cycles,
        int trendPoints, int activeAlarms)
    {
        var device = supervisor.Devices.SingleOrDefault(item => item.DeviceId == DemoCommunicationConnectionService.DeviceId);
        Set(new(generation, true, false, supervisor.State.ToString(), device?.State.ToString() ?? "Unavailable",
            temperature, cycles, observation.SamplesObserved, trendPoints, activeAlarms,
            "Connected to the managed-memory demonstration profile; this is not field-device evidence.", DateTimeOffset.UtcNow));
    }

    internal void SetDisconnected(int generation, string status) => Set(Current with
    {
        Generation = generation,
        Connected = false,
        Transitioning = false,
        SupervisorState = "Stopped",
        DeviceState = "Stopped",
        Status = status,
        UpdatedAt = DateTimeOffset.UtcNow
    });

    internal void SetStartFailed(int generation) => Set(Current with
    {
        Generation = generation,
        Connected = false,
        Transitioning = false,
        SupervisorState = "Faulted",
        DeviceState = "Faulted",
        Status = "The optional communication profile could not start; no endpoint or write was admitted.",
        UpdatedAt = DateTimeOffset.UtcNow
    });

    internal void SetRuntimeFailed(int generation) => Set(Current with
    {
        Generation = generation,
        Connected = true,
        Transitioning = false,
        SupervisorState = "Faulted",
        DeviceState = "Faulted",
        Status = "The observation pump faulted; disconnect or reconnect remains available to release the owned Host.",
        UpdatedAt = DateTimeOffset.UtcNow
    });

    private void Set(DemoCommunicationSnapshot value) => Volatile.Write(ref _current, value);
}

public sealed class DemoCommunicationConnectionService : IAsyncDisposable
{
    internal const string DeviceId = "demo-optional-simulated-line";
    internal const string TemperaturePoint = "temperature";
    internal const string CyclePoint = "cycle-count";
    internal const string TemperatureTrend = "demo.communication.temperature";

    private readonly SemaphoreSlim _transition = new(1, 1);
    private readonly DemoCommunicationState _state = new();
    private readonly ILogger<DemoCommunicationConnectionService> _logger;
    private IHost? _host;
    private int _generation;

    public DemoCommunicationConnectionService(ILogger<DemoCommunicationConnectionService> logger) => _logger = logger;

    internal DemoCommunicationSnapshot Snapshot => _state.Current;

    internal async Task ConnectAsync(CancellationToken cancellationToken)
    {
        await _transition.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_host is not null) return;
            await StartCoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally { _transition.Release(); }
    }

    internal async Task DisconnectAsync(CancellationToken cancellationToken)
    {
        await _transition.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { await StopCoreAsync(cancellationToken, "Disconnected by the operator; background collection has stopped.").ConfigureAwait(false); }
        finally { _transition.Release(); }
    }

    internal async Task ReconnectAsync(CancellationToken cancellationToken)
    {
        await _transition.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await StopCoreAsync(cancellationToken, "Previous managed-memory session released before reconnect.").ConfigureAwait(false);
            await StartCoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally { _transition.Release(); }
    }

    private async Task StartCoreAsync(CancellationToken cancellationToken)
    {
        int generation = checked(++_generation);
        _state.BeginTransition(generation, "Starting only after the explicit operator action; writes remain disabled.");
        var host = BuildHost();
        try
        {
            await host.StartAsync(cancellationToken).ConfigureAwait(false);
            await host.Services.GetRequiredService<CommunicationSupervisor>().Ready.WaitAsync(cancellationToken).ConfigureAwait(false);
            _host = host;
        }
        catch (Exception error)
        {
            _logger.LogWarning(error, "The optional managed-memory communication profile failed to start");
            try { await host.StopAsync(CancellationToken.None).ConfigureAwait(false); }
            catch (Exception stopError) { _logger.LogWarning(stopError, "The failed optional communication profile did not stop cleanly"); }
            try { host.Dispose(); }
            catch (Exception disposeError) { _logger.LogWarning(disposeError, "The failed optional communication profile reported a disposal failure"); }
            _state.SetStartFailed(generation);
            throw;
        }
    }

    private async Task StopCoreAsync(CancellationToken cancellationToken, string status)
    {
        if (_host is not { } host)
        {
            _state.SetDisconnected(_generation, status);
            return;
        }

        _state.BeginTransition(_generation, "Stopping the current session and draining its owned resources.");
        Exception? failure = null;
        try { await host.StopAsync(cancellationToken).ConfigureAwait(false); }
        catch (Exception error)
        {
            failure = error;
            _logger.LogWarning(error, "The optional managed-memory communication profile reported a stop failure");
        }
        try { host.Dispose(); }
        catch (Exception error)
        {
            failure ??= error;
            _logger.LogWarning(error, "The optional managed-memory communication profile reported a disposal failure");
        }
        finally
        {
            _host = null;
            _state.SetDisconnected(_generation, failure is null ? status :
                "The owned Host was released after a cleanup failure; no endpoint or write remains admitted.");
        }
        if (failure is not null)
            throw new InvalidOperationException("The optional communication Host did not stop cleanly.");
    }

    private IHost BuildHost()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ApplicationName = "WinUI.DFUI.Demo.OptionalCommunication",
            EnvironmentName = Environments.Production
        });
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Services.AddSingleton(_state);

        var temperature = new SimulatorPoint(TemperaturePoint, CommunicationValue.FromFloat64(20.5),
            signal: SimulatorSignal.Counter, step: 1, cycleLength: 20);
        var cycles = new SimulatorPoint(CyclePoint, CommunicationValue.FromUInt64(100),
            signal: SimulatorSignal.Counter, step: 1, cycleLength: 1000);
        builder.Services.AddSingleton(new SimulatorCatalog([
            new SimulatorDevice(DeviceId, [temperature, cycles], allowWrites: false)
        ]));
        builder.Services.AddDfuiCommunicationSessionFactory<SimulatorSessionFactory>(SimulatorSessionFactory.CapabilityId,
            "explicit-demo-simulation", "managed-memory", CommunicationIoKind.Asynchronous, CommunicationIoKind.Asynchronous);
        builder.Services.AddDfuiCommunication(options =>
        {
            options.EnableConnections = true;
            options.EnablePolling = true;
            options.EnableWrites = false;
            options.Reconnect = new(true, maximumRetries: 4, initialDelay: TimeSpan.FromMilliseconds(250),
                maximumDelay: TimeSpan.FromSeconds(1), jitterFraction: 0);
            options.AddDevice(new CommunicationDeviceDefinition(DeviceId, "Demo optional simulated line",
                SimulatorSessionFactory.CapabilityId, null,
                CommunicationResourceIdentity.Named("simulator", DeviceId)));
            options.AddPolling(new CommunicationPollingDefinition(DeviceId,
                new CommunicationReadPlan([temperature.Schema, cycles.Schema]),
                new CommunicationPollingOptions(TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(2))));
        });
        builder.Services.AddDfuiCommunicationObservability(options =>
        {
            options.QualityDebounceObservations = 1;
            options.AvailabilityDebounceSnapshots = 1;
            options.NotificationQueueCapacity = 16;
            options.Points.Add(new DfuiCommunicationPointObservationBinding(DeviceId, TemperaturePoint,
                CommunicationValueKind.Float64,
                new DfuiTrendDefinition(TemperatureTrend, "Demo simulated temperature", "°C"),
                [
                    new(CommunicationQuality.Uncertain,
                        new DfuiAlarmDefinition("demo.communication.temperature.uncertain", "Demo quality uncertain", "Optional communication", DfuiAlarmSeverity.Warning)),
                    new(CommunicationQuality.Bad,
                        new DfuiAlarmDefinition("demo.communication.temperature.bad", "Demo quality bad", "Optional communication", DfuiAlarmSeverity.Error)),
                    new(CommunicationQuality.Stale,
                        new DfuiAlarmDefinition("demo.communication.temperature.stale", "Demo quality stale", "Optional communication", DfuiAlarmSeverity.Warning))
                ]));
            options.Points.Add(new DfuiCommunicationPointObservationBinding(DeviceId, CyclePoint,
                CommunicationValueKind.UInt64));
            options.Devices.Add(new DfuiCommunicationDeviceObservationBinding(DeviceId,
                new DfuiAlarmDefinition("demo.communication.device.offline", "Demo device offline", "Optional communication", DfuiAlarmSeverity.Error),
                new DfuiAlarmDefinition("demo.communication.device.timeout", "Demo device timeout", "Optional communication", DfuiAlarmSeverity.Warning)));
        });
        builder.Services.AddHostedService<DemoCommunicationPump>();
        return builder.Build();
    }

    public async ValueTask DisposeAsync()
    {
        await _transition.WaitAsync().ConfigureAwait(false);
        try
        {
            try { await StopCoreAsync(CancellationToken.None, "Application shutdown released the optional communication session.").ConfigureAwait(false); }
            catch (Exception error) { _logger.LogWarning(error, "Application shutdown retained the optional communication cleanup failure"); }
        }
        finally { _transition.Release(); _transition.Dispose(); }
    }
}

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
