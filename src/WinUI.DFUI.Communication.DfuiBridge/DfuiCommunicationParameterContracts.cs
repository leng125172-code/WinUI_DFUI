using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.Communication.DfuiBridge;

/// <summary>Maps one DFUI parameter identity to one vendor-independent communication point.</summary>
public sealed class DfuiCommunicationParameterBinding
{
    public DfuiCommunicationParameterBinding(DfuiParameterDefinition definition, string pointId, CommunicationValueKind valueKind)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentException.ThrowIfNullOrWhiteSpace(pointId);
        if (pointId.Length > 256 || pointId.Trim() != pointId) throw new ArgumentException("Invalid point identity.", nameof(pointId));
        if (!Enum.IsDefined(valueKind) || valueKind == CommunicationValueKind.Bytes) throw new ArgumentOutOfRangeException(nameof(valueKind));
        var compatible = definition.Kind switch
        {
            DfuiParameterKind.Boolean => valueKind == CommunicationValueKind.Boolean,
            DfuiParameterKind.Text or DfuiParameterKind.Choice => valueKind == CommunicationValueKind.Text,
            DfuiParameterKind.Integer or DfuiParameterKind.Decimal => valueKind is CommunicationValueKind.Int64 or CommunicationValueKind.UInt64 or CommunicationValueKind.Float64 or CommunicationValueKind.Decimal,
            _ => false
        };
        if (!compatible) throw new ArgumentException("Parameter and communication value kinds are incompatible.", nameof(valueKind));
        Definition = definition;
        PointId = pointId;
        ValueKind = valueKind;
    }

    public DfuiParameterDefinition Definition { get; }
    public string PointId { get; }
    public CommunicationValueKind ValueKind { get; }
}

/// <summary>
/// One authoritative device revision and its complete parameter samples. Construction performs no IO.
/// The source is responsible for ensuring the revision and samples belong to the same fenced read.
/// </summary>
public sealed class DfuiCommunicationParameterReadback
{
    public DfuiCommunicationParameterReadback(CommunicationSessionId session, long revision,
        IEnumerable<DfuiCommunicationParameterBinding> bindings, IEnumerable<CommunicationSample> samples)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (revision < 0) throw new ArgumentOutOfRangeException(nameof(revision));
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(samples);
        var bindingCopy = new Dictionary<string, DfuiCommunicationParameterBinding>(StringComparer.Ordinal);
        var points = new HashSet<string>(StringComparer.Ordinal);
        foreach (var binding in bindings)
        {
            ArgumentNullException.ThrowIfNull(binding);
            if (bindingCopy.Count == 128) throw new ArgumentException("Parameter binding budget exceeded.", nameof(bindings));
            if (!bindingCopy.TryAdd(binding.Definition.Key, binding) || !points.Add(binding.PointId))
                throw new ArgumentException("Parameter and point identities must be unique.", nameof(bindings));
        }
        if (bindingCopy.Count == 0) throw new ArgumentException("At least one parameter binding is required.", nameof(bindings));
        var sampleCopy = new Dictionary<string, CommunicationSample>(StringComparer.Ordinal);
        foreach (var sample in samples)
        {
            ArgumentNullException.ThrowIfNull(sample);
            if (sample.Session != session || !points.Contains(sample.PointId) || !sampleCopy.TryAdd(sample.PointId, sample))
                throw new ArgumentException("Readback samples must be unique and belong to the fenced session and catalog.", nameof(samples));
        }
        if (sampleCopy.Count != bindingCopy.Count) throw new ArgumentException("Readback must contain every bound point.", nameof(samples));
        Session = session;
        Revision = revision;
        Bindings = new ReadOnlyDictionary<string, DfuiCommunicationParameterBinding>(bindingCopy);
        Samples = new ReadOnlyDictionary<string, CommunicationSample>(sampleCopy);
    }

    public CommunicationSessionId Session { get; }
    public long Revision { get; }
    public IReadOnlyDictionary<string, DfuiCommunicationParameterBinding> Bindings { get; }
    public IReadOnlyDictionary<string, CommunicationSample> Samples { get; }
}

/// <summary>
/// Supplies authoritative readback. Every call must fence all previously admitted writes for the device;
/// if final ordering is unknown it must throw instead of returning a synchronized revision.
/// </summary>
public interface IDfuiCommunicationParameterReadbackSource
{
    Task<DfuiCommunicationParameterReadback> ReadFencedAsync(string deviceId, CancellationToken cancellationToken = default);
}

/// <summary>Application policy evaluated immediately before any command is admitted.</summary>
public interface IDfuiCommunicationParameterWriteAuthorization
{
    Task<bool> IsAuthorizedAsync(DfuiParameterWriteRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Admits one immutable command and observes its terminal point evidence without replay.</summary>
public interface IDfuiCommunicationParameterCommandGateway
{
    Task<CommunicationCommandResult> SubmitAsync(CommunicationWriteRequest request, CancellationToken cancellationToken = default);
}

public enum DfuiCommunicationParameterAuditOutcome { Authorized, Applied, Conflict, Rejected, Indeterminate }

/// <summary>Credential-free parameter write audit. Values are deliberately excluded.</summary>
public sealed class DfuiCommunicationParameterAuditRecord
{
    public DfuiCommunicationParameterAuditRecord(Guid operationId, string deviceId, string actor, long expectedRevision,
        IEnumerable<string> parameterKeys, DateTimeOffset timestampUtc, DfuiCommunicationParameterAuditOutcome outcome)
    {
        if (operationId == Guid.Empty) throw new ArgumentException("An operation identity is required.", nameof(operationId));
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentNullException.ThrowIfNull(parameterKeys);
        if (expectedRevision < 0 || !Enum.IsDefined(outcome)) throw new ArgumentOutOfRangeException(nameof(expectedRevision));
        var keys = parameterKeys.ToArray();
        if (keys.Length is < 1 or > 128 || keys.Any(string.IsNullOrWhiteSpace) || keys.Distinct(StringComparer.Ordinal).Count() != keys.Length)
            throw new ArgumentException("Audit parameter identities must be unique and bounded.", nameof(parameterKeys));
        OperationId = operationId;
        DeviceId = deviceId;
        Actor = actor;
        ExpectedRevision = expectedRevision;
        ParameterKeys = Array.AsReadOnly(keys);
        TimestampUtc = timestampUtc;
        Outcome = outcome;
    }

    public Guid OperationId { get; }
    public string DeviceId { get; }
    public string Actor { get; }
    public long ExpectedRevision { get; }
    public IReadOnlyList<string> ParameterKeys { get; }
    public DateTimeOffset TimestampUtc { get; }
    public DfuiCommunicationParameterAuditOutcome Outcome { get; }
}

/// <summary>A write is not admitted unless the mandatory audit sink accepts its authorized-intent record.</summary>
public interface IDfuiCommunicationParameterAuditSink
{
    Task RecordAsync(DfuiCommunicationParameterAuditRecord record, CancellationToken cancellationToken = default);
}
