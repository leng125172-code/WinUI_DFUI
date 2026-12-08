using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.Simulator;

public enum SimulatorSignal { Constant, Counter, Toggle }
public enum SimulatorOperation { Open, Read, Write }
public enum SimulatorDelayCancellation { Cooperative, UntilAbort, Uninterruptible }
public enum SimulatorWriteDelayPosition { BeforeSend, AfterSend, AfterApply }

/// <summary>Deterministic bounded point profile. This is simulated data, never device evidence.</summary>
public sealed class SimulatorPoint
{
    public SimulatorPoint(string id, CommunicationValue initialValue, bool writable = false, int maximumValueBytes = 1024,
        SimulatorSignal signal = SimulatorSignal.Constant, long step = 1, int cycleLength = 100,
        CommunicationQuality quality = CommunicationQuality.Good)
    {
        ArgumentNullException.ThrowIfNull(initialValue);
        if (!Enum.IsDefined(signal)) throw new ArgumentOutOfRangeException(nameof(signal));
        if (!Enum.IsDefined(quality)) throw new ArgumentOutOfRangeException(nameof(quality));
        if (cycleLength is < 2 or > 1_000_000) throw new ArgumentOutOfRangeException(nameof(cycleLength));
        Schema = new(id, "sim/" + id, initialValue.Kind, maximumValueBytes);
        if (initialValue.PayloadSizeBytes > maximumValueBytes) throw new ArgumentException("Initial value exceeds the point byte budget.", nameof(initialValue));
        if (signal == SimulatorSignal.Toggle && initialValue.Kind != CommunicationValueKind.Boolean ||
            signal == SimulatorSignal.Counter && initialValue.Kind is not (CommunicationValueKind.Int64 or CommunicationValueKind.UInt64 or CommunicationValueKind.Float64 or CommunicationValueKind.Decimal))
            throw new ArgumentException("Signal and value kind are incompatible.", nameof(signal));
        InitialValue = initialValue; Writable = writable; Signal = signal; Step = step; CycleLength = cycleLength; Quality = quality;
        try { _ = Generate(cycleLength - 1); }
        catch (OverflowException) { throw new ArgumentException("Signal range exceeds the configured numeric type.", nameof(step)); }
        catch (ArgumentOutOfRangeException) { throw new ArgumentException("Signal range must remain finite.", nameof(step)); }
    }
    public CommunicationReadPoint Schema { get; }
    public CommunicationValue InitialValue { get; }
    public bool Writable { get; }
    public SimulatorSignal Signal { get; }
    public long Step { get; }
    public int CycleLength { get; }
    public CommunicationQuality Quality { get; }

    internal CommunicationValue Generate(long position)
    {
        if (Signal == SimulatorSignal.Constant) return InitialValue;
        if (Signal == SimulatorSignal.Toggle) return CommunicationValue.FromBoolean((bool)InitialValue.ToObject() ^ (position % 2 != 0));
        var offset = (decimal)Step * position;
        return InitialValue.Kind switch
        {
            CommunicationValueKind.Int64 => CommunicationValue.FromInt64(checked((long)((long)InitialValue.ToObject() + offset))),
            CommunicationValueKind.UInt64 => CommunicationValue.FromUInt64(checked((ulong)((ulong)InitialValue.ToObject() + offset))),
            CommunicationValueKind.Decimal => CommunicationValue.FromDecimal(checked((decimal)InitialValue.ToObject() + offset)),
            CommunicationValueKind.Float64 => CommunicationValue.FromFloat64((double)InitialValue.ToObject() + (double)Step * position),
            _ => throw new InvalidOperationException("Invalid signal kind.")
        };
    }
}

/// <summary>One global device-call ordinal, across connection generations. No random timing.</summary>
public sealed class SimulatorFault
{
    public SimulatorFault(SimulatorOperation operation, long call, TimeSpan? delay = null,
        SimulatorDelayCancellation cancellation = SimulatorDelayCancellation.Cooperative,
        CommunicationFailureKind? failureBefore = null, CommunicationQuality? readQuality = null,
        int? applyPoints = null, int? acknowledgePoints = null, CommunicationFailureKind? disconnectAfterWrite = null,
        CommunicationWriteFailure? rejectWrite = null, SimulatorWriteDelayPosition writeDelayPosition = SimulatorWriteDelayPosition.BeforeSend)
    {
        if (!Enum.IsDefined(operation)) throw new ArgumentOutOfRangeException(nameof(operation));
        if (call < 1) throw new ArgumentOutOfRangeException(nameof(call));
        Delay = delay ?? TimeSpan.Zero;
        if (Delay < TimeSpan.Zero || Delay > TimeSpan.FromMinutes(1)) throw new ArgumentOutOfRangeException(nameof(delay));
        if (!Enum.IsDefined(cancellation)) throw new ArgumentOutOfRangeException(nameof(cancellation));
        if (failureBefore.HasValue && !Enum.IsDefined(failureBefore.Value) || disconnectAfterWrite.HasValue && !Enum.IsDefined(disconnectAfterWrite.Value))
            throw new ArgumentException("Invalid simulated failure kind.");
        if (readQuality.HasValue && !Enum.IsDefined(readQuality.Value)) throw new ArgumentOutOfRangeException(nameof(readQuality));
        if (applyPoints is < 0 or > 4096 || acknowledgePoints is < 0 or > 4096) throw new ArgumentException("Write prefix must be in [0,4096].");
        if (rejectWrite.HasValue && (!Enum.IsDefined(rejectWrite.Value) || rejectWrite == CommunicationWriteFailure.None)) throw new ArgumentOutOfRangeException(nameof(rejectWrite));
        if (!Enum.IsDefined(writeDelayPosition)) throw new ArgumentOutOfRangeException(nameof(writeDelayPosition));
        if (disconnectAfterWrite.HasValue && acknowledgePoints.HasValue)
            throw new ArgumentException("Disconnect-after-apply occurs before any ACK; do not also configure an ACK prefix.");
        if ((failureBefore.HasValue || rejectWrite.HasValue) &&
            (readQuality.HasValue || applyPoints.HasValue || acknowledgePoints.HasValue || disconnectAfterWrite.HasValue ||
             writeDelayPosition != SimulatorWriteDelayPosition.BeforeSend) || failureBefore.HasValue && rejectWrite.HasValue)
            throw new ArgumentException("Pre-send failure/rejection cannot also configure unreachable result or post-send effects.");
        if (operation != SimulatorOperation.Read && readQuality.HasValue || operation != SimulatorOperation.Write &&
            (applyPoints.HasValue || acknowledgePoints.HasValue || disconnectAfterWrite.HasValue || rejectWrite.HasValue || writeDelayPosition != SimulatorWriteDelayPosition.BeforeSend))
            throw new ArgumentException("Fault settings do not belong to this operation.");
        Operation = operation; Call = call; Cancellation = cancellation; FailureBefore = failureBefore; ReadQuality = readQuality;
        ApplyPoints = applyPoints; AcknowledgePoints = acknowledgePoints; DisconnectAfterWrite = disconnectAfterWrite;
        RejectWrite = rejectWrite; WriteDelayPosition = writeDelayPosition;
    }
    public SimulatorOperation Operation { get; }
    public long Call { get; }
    public TimeSpan Delay { get; }
    public SimulatorDelayCancellation Cancellation { get; }
    public CommunicationFailureKind? FailureBefore { get; }
    public CommunicationQuality? ReadQuality { get; }
    public int? ApplyPoints { get; }
    public int? AcknowledgePoints { get; }
    public CommunicationFailureKind? DisconnectAfterWrite { get; }
    public CommunicationWriteFailure? RejectWrite { get; }
    public SimulatorWriteDelayPosition WriteDelayPosition { get; }
}

public sealed class SimulatorDevice
{
    internal readonly IReadOnlyDictionary<(SimulatorOperation Operation, long Call), SimulatorFault> Script;
    public SimulatorDevice(string id, IEnumerable<SimulatorPoint> points, IEnumerable<SimulatorFault>? faults = null,
        bool allowWrites = false, bool supportsCompareAndSwap = false, ulong seed = 0,
        CommunicationSampleBatchLimits? limits = null)
    {
        _ = new CommunicationDeviceDefinition(id, id, SimulatorSessionFactory.CapabilityId);
        ArgumentNullException.ThrowIfNull(points); Limits = limits ?? new(); var copy = new Dictionary<string, SimulatorPoint>(StringComparer.Ordinal);
        long bytes = 0;
        foreach (var point in points)
        {
            if (copy.Count == Limits.MaximumSamples) throw new ArgumentException("Simulator point count budget exceeded.", nameof(points));
            ArgumentNullException.ThrowIfNull(point);
            if (!copy.TryAdd(point.Schema.PointId, point)) throw new ArgumentException("Duplicate simulator point.", nameof(points));
            bytes += System.Text.Encoding.UTF8.GetByteCount(id) + System.Text.Encoding.UTF8.GetByteCount(point.Schema.PointId) + point.InitialValue.PayloadSizeBytes;
            if (bytes > Limits.MaximumPayloadBytes) throw new ArgumentException("Simulator initial state byte budget exceeded.", nameof(points));
        }
        ReadPlan = new(copy.Values.Select(p => p.Schema), Limits); // Also rejects empty/schema byte overflow.
        var script = new Dictionary<(SimulatorOperation, long), SimulatorFault>();
        if (faults is not null) foreach (var fault in faults)
        {
            if (script.Count == 128) throw new ArgumentException("Simulator fault count budget exceeded.", nameof(faults));
            ArgumentNullException.ThrowIfNull(fault);
            if (!script.TryAdd((fault.Operation, fault.Call), fault)) throw new ArgumentException("Duplicate simulator fault ordinal.", nameof(faults));
        }
        Id = id; Points = new ReadOnlyDictionary<string, SimulatorPoint>(copy); Script = new ReadOnlyDictionary<(SimulatorOperation, long), SimulatorFault>(script);
        AllowWrites = allowWrites; SupportsCompareAndSwap = supportsCompareAndSwap; Seed = seed;
    }
    public string Id { get; }
    public IReadOnlyDictionary<string, SimulatorPoint> Points { get; }
    public CommunicationReadPlan ReadPlan { get; }
    public CommunicationSampleBatchLimits Limits { get; }
    public bool AllowWrites { get; }
    public bool SupportsCompareAndSwap { get; }
    public ulong Seed { get; }
}
