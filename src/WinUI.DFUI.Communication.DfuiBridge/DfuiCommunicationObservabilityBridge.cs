using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Communication.DfuiBridge;

internal sealed class DfuiCommunicationObservabilityBridge : IDfuiCommunicationObservabilityBridge, IDfuiDiagnosticsSource
{
    private sealed class AlarmState
    {
        public bool Candidate;
        public int Consecutive;
        public bool? Applied;
    }

    private readonly record struct DeviceObservation(DfuiCommunicationDeviceObservationBinding Binding,
        CommunicationSessionId Session, bool Online, bool TimedOut);

    private readonly object _gate = new();
    private readonly IDfuiAlarmService _alarms;
    private readonly IDfuiTrendStore _trends;
    private readonly IDfuiNotificationService _notifications;
    private readonly IReadOnlyDictionary<(string DeviceId, string PointId), DfuiCommunicationPointObservationBinding> _points;
    private readonly IReadOnlyDictionary<string, DfuiCommunicationDeviceObservationBinding> _devices;
    private readonly IReadOnlyDictionary<string, DfuiAlarmDefinition> _alarmDefinitions;
    private readonly Dictionary<string, AlarmState> _alarmStates = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CommunicationSessionId> _deviceSessions = new(StringComparer.Ordinal);
    private readonly Dictionary<(string DeviceId, string PointId), (CommunicationSessionId Session, long Sequence, DateTimeOffset ReceivedAt)> _sampleFences = new();
    private readonly Queue<(DfuiAlarmDefinition Definition, bool Active)> _pendingNotifications = new();
    private readonly int _qualityDebounce;
    private readonly int _availabilityDebounce;
    private readonly int _notificationCapacity;
    private long _alarmRevision;
    private long _sampleBatches, _samplesObserved, _samplesIgnored, _invalidSamples;
    private long _trendAccepted, _trendGaps, _trendStale, _trendRejected;
    private long _alarmApplied, _alarmUnchanged, _alarmRejected, _notificationsAccepted, _notificationsRejected;
    private long _supervisorSnapshots, _supervisorSnapshotsRejected, _lastSupervisorRevision;
    private CommunicationSupervisorState _supervisorState = CommunicationSupervisorState.Created;
    private int _onlineDevices, _offlineDevices, _timedOutDevices;
    private bool _notificationDraining;

    public DfuiCommunicationObservabilityBridge(IOptions<DfuiCommunicationObservabilityOptions> options,
        IDfuiAlarmService alarms, IDfuiTrendStore trends, IDfuiNotificationService notifications)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(alarms);
        ArgumentNullException.ThrowIfNull(trends);
        ArgumentNullException.ThrowIfNull(notifications);
        var value = options.Value;
        DfuiCommunicationObservabilityValidation.Validate(value);
        _alarms = alarms;
        _trends = trends;
        _notifications = notifications;
        _qualityDebounce = value.QualityDebounceObservations;
        _availabilityDebounce = value.AvailabilityDebounceSnapshots;
        _notificationCapacity = value.NotificationQueueCapacity;
        _points = value.Points.ToDictionary(item => (item.DeviceId, item.PointId));
        _devices = value.Devices.ToDictionary(item => item.DeviceId, StringComparer.Ordinal);
        _alarmDefinitions = value.Points.SelectMany(item => item.QualityAlarms.Select(alarm => alarm.Definition))
            .Concat(value.Devices.SelectMany(item => new[] { item.OfflineAlarm, item.TimeoutAlarm }))
            .ToDictionary(item => item.Key, StringComparer.Ordinal);
    }

    public string Name => "communication-bridge";

    public void ApplySamples(CommunicationSampleBatch batch)
    {
        ArgumentNullException.ThrowIfNull(batch);
        lock (_gate)
        {
            _sampleBatches++;
            foreach (var sample in batch.Samples)
            {
                _samplesObserved++;
                var pointKey = (batch.Session.DeviceId, sample.PointId);
                if (!_points.TryGetValue(pointKey, out var binding) || !TryAdvanceSampleFence(pointKey, sample))
                {
                    _samplesIgnored++;
                    continue;
                }

                var effectiveQuality = sample.Quality;
                var canObserveQuality = true;
                double? trendValue = null;
                if (sample.Quality == CommunicationQuality.Good &&
                    (sample.Value is null || sample.Value.Kind != binding.ValueKind ||
                     (binding.Trend is not null && !TryNumeric(sample.Value, out trendValue))))
                {
                    canObserveQuality = false;
                    _invalidSamples++;
                    trendValue = null;
                }

                if (binding.Trend is not null)
                {
                    if (effectiveQuality != CommunicationQuality.Good) trendValue = null;
                    var status = _trends.Write(binding.Trend.Key, sample.ReceivedAt, trendValue);
                    switch (status)
                    {
                        case DfuiTrendWriteStatus.Accepted:
                            _trendAccepted++;
                            if (trendValue is null) _trendGaps++;
                            break;
                        case DfuiTrendWriteStatus.Stale:
                            _trendStale++;
                            break;
                        default:
                            _trendRejected++;
                            break;
                    }
                }

                if (canObserveQuality)
                    foreach (var alarm in binding.QualityAlarms)
                        ObserveAlarm(alarm.Definition.Key, effectiveQuality == alarm.Quality, _qualityDebounce);
            }
        }
    }

    public void ApplySupervisorSnapshot(long observationRevision, CommunicationSupervisorSnapshot snapshot)
    {
        if (observationRevision <= 0) throw new ArgumentOutOfRangeException(nameof(observationRevision));
        ArgumentNullException.ThrowIfNull(snapshot);
        lock (_gate)
        {
            if (observationRevision <= _lastSupervisorRevision)
            {
                _supervisorSnapshotsRejected++;
                return;
            }
            _lastSupervisorRevision = observationRevision;
            if (!TryPrepareSupervisorEvidence(snapshot, out var observations))
            {
                _supervisorSnapshotsRejected++;
                return;
            }
            _supervisorSnapshots++;
            _supervisorState = snapshot.State;
            var online = 0;
            var timedOut = 0;
            foreach (var observation in observations)
            {
                _deviceSessions[observation.Binding.DeviceId] = observation.Session;
                if (observation.Online) online++;
                if (observation.TimedOut) timedOut++;
                ObserveAlarm(observation.Binding.OfflineAlarm.Key, !observation.Online, _availabilityDebounce);
                ObserveAlarm(observation.Binding.TimeoutAlarm.Key, observation.TimedOut, _availabilityDebounce);
            }
            _onlineDevices = online;
            _offlineDevices = observations.Length - online;
            _timedOutDevices = timedOut;
        }
    }

    public DfuiCommunicationObservabilitySnapshot GetSnapshot()
    {
        lock (_gate) return new(_sampleBatches, _samplesObserved, _samplesIgnored, _invalidSamples,
            _trendAccepted, _trendGaps, _trendStale, _trendRejected, _alarmApplied, _alarmUnchanged,
            _alarmRejected, _notificationsAccepted, _notificationsRejected, _supervisorSnapshots,
            _supervisorSnapshotsRejected, _supervisorState, _onlineDevices, _offlineDevices, _timedOutDevices);
    }

    public Task<JsonElement> CaptureAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var snapshot = GetSnapshot();
        return Task.FromResult(JsonSerializer.SerializeToElement(new
        {
            status = "collected",
            supervisorState = snapshot.SupervisorState.ToString(),
            devices = new { online = snapshot.OnlineDevices, offline = snapshot.OfflineDevices, timedOut = snapshot.TimedOutDevices },
            samples = new
            {
                batches = snapshot.SampleBatches,
                observed = snapshot.SamplesObserved,
                ignored = snapshot.SamplesIgnored,
                invalid = snapshot.InvalidSamples
            },
            trends = new
            {
                accepted = snapshot.TrendAccepted,
                gaps = snapshot.TrendGaps,
                stale = snapshot.TrendStale,
                rejected = snapshot.TrendRejected
            },
            alarms = new
            {
                applied = snapshot.AlarmApplied,
                unchanged = snapshot.AlarmUnchanged,
                rejected = snapshot.AlarmRejected
            },
            notifications = new { accepted = snapshot.NotificationsAccepted, rejected = snapshot.NotificationsRejected },
            supervisorSnapshots = new { applied = snapshot.SupervisorSnapshots, rejected = snapshot.SupervisorSnapshotsRejected }
        }));
    }

    private bool TryPrepareSupervisorEvidence(CommunicationSupervisorSnapshot snapshot,
        out DeviceObservation[] observations)
    {
        observations = [];
        if (!Enum.IsDefined(snapshot.State) || snapshot.ActiveStarts < 0 || snapshot.PeakConcurrentStarts < 0 ||
            snapshot.ActiveStarts > snapshot.PeakConcurrentStarts || snapshot.Devices is null || snapshot.Failures is null ||
            snapshot.Devices.Count > 4096 || snapshot.Failures.Count > 1024 || snapshot.Failures.Any(failure => !Enum.IsDefined(failure)))
            return false;
        var devices = new Dictionary<string, CommunicationManagedSessionSnapshot>(StringComparer.Ordinal);
        foreach (var device in snapshot.Devices)
        {
            if (device is null || string.IsNullOrWhiteSpace(device.DeviceId) || device.Session is null ||
                device.DeviceId != device.Session.DeviceId || !Enum.IsDefined(device.State) || !Enum.IsDefined(device.Requirement) ||
                device.RetriesUsed < 0 || device.RememberedOperations < 0 || device.LastFaults is null ||
                device.LastFaults.Any(fault => fault is null || !Enum.IsDefined(fault.Failure) || !Enum.IsDefined(fault.Kind)) ||
                !devices.TryAdd(device.DeviceId, device))
                return false;
        }
        var prepared = new DeviceObservation[_devices.Count];
        var index = 0;
        foreach (var binding in _devices.Values)
        {
            if (!devices.TryGetValue(binding.DeviceId, out var device) ||
                _deviceSessions.TryGetValue(binding.DeviceId, out var current) && !IsSameOrNewerSession(device.Session, current))
                return false;
            var online = device.State == CommunicationManagedSessionState.Online;
            var timedOut = device.State is CommunicationManagedSessionState.Backoff or CommunicationManagedSessionState.Faulted &&
                device.LastFaults.Any(fault => fault.Kind == CommunicationFailureKind.Timeout);
            prepared[index++] = new(binding, device.Session, online, timedOut);
        }
        // A snapshot with an unbound device is not the complete configured device set.
        // Reject the whole snapshot before any alarm, session fence, or count changes.
        if (devices.Count != _devices.Count) return false;
        observations = prepared;
        return true;
    }

    private bool TryAdvanceSampleFence((string DeviceId, string PointId) key, CommunicationSample sample)
    {
        if (_deviceSessions.TryGetValue(key.DeviceId, out var deviceSession))
        {
            if (!IsSameOrNewerSession(sample.Session, deviceSession)) return false;
            if (sample.Session.Generation > deviceSession.Generation) _deviceSessions[key.DeviceId] = sample.Session;
        }
        else
        {
            _deviceSessions.Add(key.DeviceId, sample.Session);
        }
        if (!_sampleFences.TryGetValue(key, out var current))
        {
            _sampleFences.Add(key, (sample.Session, sample.Sequence, sample.ReceivedAt));
            return true;
        }
        if (sample.ReceivedAt <= current.ReceivedAt || sample.Session.Generation < current.Session.Generation) return false;
        if (sample.Session.Generation == current.Session.Generation &&
            (sample.Session.ConnectionId != current.Session.ConnectionId || sample.Sequence <= current.Sequence)) return false;
        _sampleFences[key] = (sample.Session, sample.Sequence, sample.ReceivedAt);
        return true;
    }

    private static bool IsSameOrNewerSession(CommunicationSessionId candidate, CommunicationSessionId current) =>
        candidate.Generation > current.Generation ||
        candidate.Generation == current.Generation && candidate.ConnectionId == current.ConnectionId;

    private void ObserveAlarm(string key, bool active, int threshold)
    {
        if (!_alarmStates.TryGetValue(key, out var state))
        {
            state = new();
            _alarmStates.Add(key, state);
        }
        if (state.Consecutive == 0 || state.Candidate != active)
        {
            state.Candidate = active;
            state.Consecutive = 1;
        }
        else if (state.Consecutive < threshold)
        {
            state.Consecutive++;
        }
        if (state.Consecutive < threshold || state.Applied == active) return;
        if (state.Applied is null && !active)
        {
            state.Applied = false;
            return;
        }

        var status = _alarms.SetActive(key, active, ++_alarmRevision);
        switch (status)
        {
            case DfuiAlarmUpdateStatus.Applied:
                state.Applied = active;
                _alarmApplied++;
                QueueNotification(_alarmDefinitions[key], active);
                break;
            case DfuiAlarmUpdateStatus.Unchanged:
                state.Applied = active;
                _alarmUnchanged++;
                break;
            default:
                _alarmRejected++;
                break;
        }
    }

    private void QueueNotification(DfuiAlarmDefinition definition, bool active)
    {
        if (_pendingNotifications.Count == _notificationCapacity)
        {
            _notificationsRejected++;
            return;
        }
        _pendingNotifications.Enqueue((definition, active));
        if (_notificationDraining) return;
        _notificationDraining = true;
        _ = Task.Run(DrainNotifications);
    }

    private void DrainNotifications()
    {
        while (true)
        {
            (DfuiAlarmDefinition Definition, bool Active) transition;
            lock (_gate)
            {
                if (_pendingNotifications.Count == 0)
                {
                    _notificationDraining = false;
                    return;
                }
                transition = _pendingNotifications.Dequeue();
            }
            NotifyAlarmTransition(transition.Definition, transition.Active);
        }
    }

    private void NotifyAlarmTransition(DfuiAlarmDefinition definition, bool active)
    {
        var accepted = false;
        try
        {
            accepted = _notifications.Show(new DfuiNotification
            {
                Title = active ? "Communication alarm" : "Communication recovered",
                Message = active ? "A communication condition requires attention." : "A communication condition has recovered.",
                Severity = active
                    ? definition.Severity == DfuiAlarmSeverity.Warning ? DfuiNotificationSeverity.Warning : DfuiNotificationSeverity.Error
                    : DfuiNotificationSeverity.Success
            }).Status == DfuiNotificationStatus.Accepted;
        }
        catch
        {
            // Alarm/trend ingestion remains available if a custom notification service fails.
        }
        lock (_gate)
        {
            if (accepted) _notificationsAccepted++;
            else _notificationsRejected++;
        }
    }

    private static bool TryNumeric(CommunicationValue value, out double? number)
    {
        number = value.Kind switch
        {
            CommunicationValueKind.Int64 => Convert.ToDouble((long)value.ToObject()),
            CommunicationValueKind.UInt64 => Convert.ToDouble((ulong)value.ToObject()),
            CommunicationValueKind.Float64 => (double)value.ToObject(),
            CommunicationValueKind.Decimal => Convert.ToDouble((decimal)value.ToObject()),
            _ => null
        };
        return number is { } result && double.IsFinite(result);
    }
}

internal sealed class DfuiCommunicationObservabilityDiagnosticsSource(DfuiCommunicationObservabilityBridge bridge)
    : IDfuiDiagnosticsSource
{
    public string Name => bridge.Name;

    public Task<JsonElement> CaptureAsync(CancellationToken cancellationToken = default) =>
        bridge.CaptureAsync(cancellationToken);
}

internal static class DfuiCommunicationObservabilityValidation
{
    public static void Validate(DfuiCommunicationObservabilityOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.QualityDebounceObservations is < 1 or > 100 ||
            options.AvailabilityDebounceSnapshots is < 1 or > 100 ||
            options.NotificationQueueCapacity is < 1 or > 1024 ||
            options.Points.Count > 4096 || options.Devices.Count > 1024)
            throw new ArgumentOutOfRangeException(nameof(options));
        if (options.Points.Any(item => item is null) || options.Devices.Any(item => item is null) ||
            options.Points.Select(item => (item.DeviceId, item.PointId)).Distinct().Count() != options.Points.Count ||
            options.Devices.Select(item => item.DeviceId).Distinct(StringComparer.Ordinal).Count() != options.Devices.Count)
            throw new InvalidOperationException("Communication observation bindings must be unique and bounded.");
        var alarmKeys = options.Points.SelectMany(item => item.QualityAlarms.Select(alarm => alarm.Definition.Key))
            .Concat(options.Devices.SelectMany(item => new[] { item.OfflineAlarm.Key, item.TimeoutAlarm.Key })).ToArray();
        if (alarmKeys.Distinct(StringComparer.Ordinal).Count() != alarmKeys.Length)
            throw new InvalidOperationException("Communication observation alarm keys must be globally unique.");
        var trendKeys = options.Points.Where(item => item.Trend is not null).Select(item => item.Trend!.Key).ToArray();
        if (trendKeys.Distinct(StringComparer.Ordinal).Count() != trendKeys.Length)
            throw new InvalidOperationException("Communication observation trend keys must be globally unique.");
    }
}

internal sealed class DfuiCommunicationAlarmOptionsConfiguration(IOptions<DfuiCommunicationObservabilityOptions> bridge)
    : IPostConfigureOptions<DfuiAlarmOptions>
{
    public void PostConfigure(string? name, DfuiAlarmOptions options)
    {
        var value = bridge.Value;
        DfuiCommunicationObservabilityValidation.Validate(value);
        var keys = options.Definitions.Select(item => item.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var definition in value.Points.SelectMany(item => item.QualityAlarms.Select(alarm => alarm.Definition))
            .Concat(value.Devices.SelectMany(item => new[] { item.OfflineAlarm, item.TimeoutAlarm })))
        {
            if (!keys.Add(definition.Key))
                throw new InvalidOperationException("Communication observation alarm keys must be exclusive.");
            options.Definitions.Add(definition);
        }
    }
}

internal sealed class DfuiCommunicationTrendOptionsConfiguration(IOptions<DfuiCommunicationObservabilityOptions> bridge)
    : IPostConfigureOptions<DfuiTrendOptions>
{
    public void PostConfigure(string? name, DfuiTrendOptions options)
    {
        var value = bridge.Value;
        DfuiCommunicationObservabilityValidation.Validate(value);
        var keys = options.Definitions.Select(item => item.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var definition in value.Points.Where(item => item.Trend is not null).Select(item => item.Trend!))
        {
            if (!keys.Add(definition.Key))
                throw new InvalidOperationException("Communication observation trend keys must be exclusive.");
            options.Definitions.Add(definition);
        }
    }
}

public static class DfuiCommunicationObservabilityRegistration
{
    public static IServiceCollection AddDfuiCommunicationObservability(this IServiceCollection services,
        Action<DfuiCommunicationObservabilityOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        services.AddOptions<DfuiCommunicationObservabilityOptions>().Configure(configure);
        services.AddDfuiAlarms();
        services.AddDfuiTrends();
        services.AddDfuiNotifications();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IPostConfigureOptions<DfuiAlarmOptions>, DfuiCommunicationAlarmOptionsConfiguration>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IPostConfigureOptions<DfuiTrendOptions>, DfuiCommunicationTrendOptionsConfiguration>());
        services.TryAddSingleton<DfuiCommunicationObservabilityBridge>();
        services.TryAddSingleton<IDfuiCommunicationObservabilityBridge>(provider =>
            provider.GetRequiredService<DfuiCommunicationObservabilityBridge>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiDiagnosticsSource,
            DfuiCommunicationObservabilityDiagnosticsSource>());
        return services;
    }
}
