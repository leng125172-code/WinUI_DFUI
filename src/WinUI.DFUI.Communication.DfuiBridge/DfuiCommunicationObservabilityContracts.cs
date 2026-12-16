using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Communication.DfuiBridge;

/// <summary>Maps one non-good communication quality to one existing DFUI alarm definition.</summary>
public sealed class DfuiCommunicationQualityAlarmBinding
{
    public DfuiCommunicationQualityAlarmBinding(CommunicationQuality quality, DfuiAlarmDefinition definition)
    {
        if (quality == CommunicationQuality.Good || !Enum.IsDefined(quality))
            throw new ArgumentOutOfRangeException(nameof(quality));
        ArgumentNullException.ThrowIfNull(definition);
        Quality = quality;
        Definition = definition;
    }

    public CommunicationQuality Quality { get; }
    public DfuiAlarmDefinition Definition { get; }
}

/// <summary>Maps one device point to an optional trend and quality alarms without exposing a vendor address.</summary>
public sealed class DfuiCommunicationPointObservationBinding
{
    public DfuiCommunicationPointObservationBinding(string deviceId, string pointId, CommunicationValueKind valueKind,
        DfuiTrendDefinition? trend = null, IEnumerable<DfuiCommunicationQualityAlarmBinding>? qualityAlarms = null)
    {
        ValidateIdentity(deviceId, 128, nameof(deviceId));
        ValidateIdentity(pointId, 256, nameof(pointId));
        if (!Enum.IsDefined(valueKind) || valueKind == CommunicationValueKind.Bytes)
            throw new ArgumentOutOfRangeException(nameof(valueKind));
        if (trend is not null && valueKind is not (CommunicationValueKind.Int64 or CommunicationValueKind.UInt64 or
            CommunicationValueKind.Float64 or CommunicationValueKind.Decimal))
            throw new ArgumentException("Trend bindings require a numeric communication value kind.", nameof(valueKind));
        var alarms = qualityAlarms?.ToArray() ?? [];
        if (alarms.Length > 3 || alarms.Any(item => item is null) ||
            alarms.Select(item => item.Quality).Distinct().Count() != alarms.Length ||
            alarms.Select(item => item.Definition.Key).Distinct(StringComparer.Ordinal).Count() != alarms.Length)
            throw new ArgumentException("Quality alarm bindings must be unique and bounded.", nameof(qualityAlarms));
        DeviceId = deviceId;
        PointId = pointId;
        ValueKind = valueKind;
        Trend = trend;
        QualityAlarms = Array.AsReadOnly(alarms);
    }

    public string DeviceId { get; }
    public string PointId { get; }
    public CommunicationValueKind ValueKind { get; }
    public DfuiTrendDefinition? Trend { get; }
    public IReadOnlyList<DfuiCommunicationQualityAlarmBinding> QualityAlarms { get; }

    internal static void ValidateIdentity(string value, int maximum, string parameter)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameter);
        if (value.Length > maximum || value.Trim() != value) throw new ArgumentException("Invalid communication identity.", parameter);
    }
}

/// <summary>Maps sanitized supervisor state to separate offline and timeout alarms.</summary>
public sealed class DfuiCommunicationDeviceObservationBinding
{
    public DfuiCommunicationDeviceObservationBinding(string deviceId, DfuiAlarmDefinition offlineAlarm,
        DfuiAlarmDefinition timeoutAlarm)
    {
        DfuiCommunicationPointObservationBinding.ValidateIdentity(deviceId, 128, nameof(deviceId));
        ArgumentNullException.ThrowIfNull(offlineAlarm);
        ArgumentNullException.ThrowIfNull(timeoutAlarm);
        if (offlineAlarm.Key == timeoutAlarm.Key)
            throw new ArgumentException("Offline and timeout alarms require distinct keys.", nameof(timeoutAlarm));
        DeviceId = deviceId;
        OfflineAlarm = offlineAlarm;
        TimeoutAlarm = timeoutAlarm;
    }

    public string DeviceId { get; }
    public DfuiAlarmDefinition OfflineAlarm { get; }
    public DfuiAlarmDefinition TimeoutAlarm { get; }
}

public sealed class DfuiCommunicationObservabilityOptions
{
    public int QualityDebounceObservations { get; set; } = 2;
    public int AvailabilityDebounceSnapshots { get; set; } = 2;
    public int NotificationQueueCapacity { get; set; } = 64;
    public IList<DfuiCommunicationPointObservationBinding> Points { get; } = new List<DfuiCommunicationPointObservationBinding>();
    public IList<DfuiCommunicationDeviceObservationBinding> Devices { get; } = new List<DfuiCommunicationDeviceObservationBinding>();
}

public sealed record DfuiCommunicationObservabilitySnapshot(
    long SampleBatches,
    long SamplesObserved,
    long SamplesIgnored,
    long InvalidSamples,
    long TrendAccepted,
    long TrendGaps,
    long TrendStale,
    long TrendRejected,
    long AlarmApplied,
    long AlarmUnchanged,
    long AlarmRejected,
    long NotificationsAccepted,
    long NotificationsRejected,
    long SupervisorSnapshots,
    long SupervisorSnapshotsRejected,
    CommunicationSupervisorState SupervisorState,
    int OnlineDevices,
    int OfflineDevices,
    int TimedOutDevices);

/// <summary>Feeds existing DFUI alarm/trend/diagnostic services from vendor-independent communication evidence.</summary>
public interface IDfuiCommunicationObservabilityBridge
{
    void ApplySamples(CommunicationSampleBatch batch);
    /// <summary>Applies one complete supervisor snapshot under a strictly increasing process-local observation revision.</summary>
    void ApplySupervisorSnapshot(long observationRevision, CommunicationSupervisorSnapshot snapshot);
    DfuiCommunicationObservabilitySnapshot GetSnapshot();
}
