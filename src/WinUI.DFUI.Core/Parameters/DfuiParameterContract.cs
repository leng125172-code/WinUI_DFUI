using System.Collections.ObjectModel;
using Microsoft.UI.Xaml.Data;

namespace WinUI.DFUI.Parameters;

public enum DfuiParameterKind { Integer, Decimal, Boolean, Choice, Text }
public enum DfuiParameterValueKind { Number, Boolean, Choice, Text }
public enum DfuiParameterWriteStatus { Applied, Conflict, Rejected, Indeterminate }

/// <summary>Immutable transport value; no string-to-number guessing occurs at the adapter boundary.</summary>
[Bindable]
public sealed class DfuiParameterValue : IEquatable<DfuiParameterValue>
{
    private DfuiParameterValue(DfuiParameterValueKind kind, decimal? number, bool? flag, string? text)
    { Kind = kind; NumericValue = number; BooleanValue = flag; TextValue = text; }
    public DfuiParameterValueKind Kind { get; }
    public decimal? NumericValue { get; }
    public bool? BooleanValue { get; }
    public string? TextValue { get; }
    public static DfuiParameterValue Number(decimal value) => new(DfuiParameterValueKind.Number, value, null, null);
    public static DfuiParameterValue Boolean(bool value) => new(DfuiParameterValueKind.Boolean, null, value, null);
    public static DfuiParameterValue Text(string value) => String(DfuiParameterValueKind.Text, value);
    public static DfuiParameterValue Choice(string value) => String(DfuiParameterValueKind.Choice, value);
    private static DfuiParameterValue String(DfuiParameterValueKind kind, string value)
    { ArgumentNullException.ThrowIfNull(value); if (value.Length > 4096) throw new ArgumentOutOfRangeException(nameof(value)); return new(kind, null, null, value); }
    public bool Equals(DfuiParameterValue? other) => other is not null && Kind == other.Kind && NumericValue == other.NumericValue && BooleanValue == other.BooleanValue && TextValue == other.TextValue;
    public override bool Equals(object? obj) => obj is DfuiParameterValue other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Kind, NumericValue, BooleanValue, TextValue);
    public override string ToString() => NumericValue?.ToString("0.############################", System.Globalization.CultureInfo.InvariantCulture) ?? BooleanValue?.ToString() ?? TextValue ?? "";
}

[Bindable]
public sealed class DfuiParameterOption
{
    public DfuiParameterOption(string key, string label) { Key = ParameterGuard.Text(key, 128); Label = ParameterGuard.Text(label, 128); }
    public string Key { get; }
    public string Label { get; }
    public override string ToString() => Label;
}

[Bindable]
public sealed class DfuiParameterDefinition
{
    public DfuiParameterDefinition(string key, string label, DfuiParameterKind kind, string unit = "", decimal? minimum = null,
        decimal? maximum = null, decimal? step = null, IEnumerable<DfuiParameterOption>? options = null, bool isReadOnly = false, string readOnlyReason = "")
    {
        Key = ParameterGuard.Text(key, 128); Label = ParameterGuard.Text(label, 128);
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        Unit = ParameterGuard.Text(unit, 32, true); ReadOnlyReason = ParameterGuard.Text(readOnlyReason, 256, true);
        var choices = options?.ToArray() ?? [];
        if (choices.Length > 128 || choices.Any(x => x is null) || choices.Select(x => x.Key).Distinct(StringComparer.Ordinal).Count() != choices.Length)
            throw new ArgumentException("Parameter choices must be unique and bounded.", nameof(options));
        if (kind is DfuiParameterKind.Integer or DfuiParameterKind.Decimal)
        {
            if (minimum is null || maximum is null || step is null || minimum > maximum || step <= 0 || choices.Length != 0)
                throw new ArgumentException("Numeric parameters require ordered bounds and a positive step.");
            if (kind == DfuiParameterKind.Integer && new[] { minimum.Value, maximum.Value, step.Value }.Any(x => decimal.Truncate(x) != x))
                throw new ArgumentException("Integer bounds and steps must be integral.");
        }
        else if (minimum is not null || maximum is not null || step is not null || (kind == DfuiParameterKind.Choice ? choices.Length == 0 : choices.Length != 0))
            throw new ArgumentException("Bounds and choices must match the parameter kind.");
        Kind = kind; Minimum = minimum; Maximum = maximum; Step = step; IsReadOnly = isReadOnly;
        Options = Array.AsReadOnly(choices);
    }
    public string Key { get; }
    public string Label { get; }
    public DfuiParameterKind Kind { get; }
    public string Unit { get; }
    public decimal? Minimum { get; }
    public decimal? Maximum { get; }
    public decimal? Step { get; }
    public bool IsReadOnly { get; }
    public string ReadOnlyReason { get; }
    public IReadOnlyList<DfuiParameterOption> Options { get; }
    /// <summary>Returns an empty string for a valid value. Write authorization/read-only checks remain separate.</summary>
    public string Validate(DfuiParameterValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (Kind is DfuiParameterKind.Integer or DfuiParameterKind.Decimal)
        {
            if (value.Kind != DfuiParameterValueKind.Number || value.NumericValue is not { } n) return ParameterText.Get("NumberRequired");
            if (n < Minimum || n > Maximum) return ParameterText.Format("RangeRequired", Minimum, Maximum, Unit);
            if (Kind == DfuiParameterKind.Integer && decimal.Truncate(n) != n) return ParameterText.Get("IntegerRequired");
            static decimal Mod(decimal n, decimal step) { decimal r = n % step; return r < 0 ? r + step : r; }
            if (Mod(n, Step!.Value) != Mod(Minimum!.Value, Step.Value)) return ParameterText.Format("StepRequired", Step);
            return "";
        }
        return Kind switch
        {
            DfuiParameterKind.Boolean when value.Kind == DfuiParameterValueKind.Boolean => "",
            DfuiParameterKind.Text when value.Kind == DfuiParameterValueKind.Text => "",
            DfuiParameterKind.Choice when value.Kind == DfuiParameterValueKind.Choice && Options.Any(x => x.Key == value.TextValue) => "",
            _ => ParameterText.Get("InvalidValue")
        };
    }
}

[Bindable]
public sealed class DfuiParameterSnapshot
{
    public DfuiParameterSnapshot(string deviceId, long revision, IEnumerable<DfuiParameterDefinition> definitions, IReadOnlyDictionary<string, DfuiParameterValue> values)
    {
        DeviceId = ParameterGuard.Text(deviceId, 128); if (revision < 0) throw new ArgumentOutOfRangeException(nameof(revision));
        ArgumentNullException.ThrowIfNull(definitions); ArgumentNullException.ThrowIfNull(values);
        var catalog = definitions.ToArray();
        if (catalog.Length is < 1 or > 128 || catalog.Any(d => d is null) || catalog.Select(d => d.Key).Distinct(StringComparer.Ordinal).Count() != catalog.Length)
            throw new ArgumentException("Parameter definitions must be unique and bounded.", nameof(definitions));
        var copy = new Dictionary<string, DfuiParameterValue>(StringComparer.Ordinal);
        foreach (var definition in catalog)
        {
            if (!values.TryGetValue(definition.Key, out var value) || value is null || definition.Validate(value).Length != 0)
                throw new ArgumentException("Snapshot values must match every definition.", nameof(values));
            copy.Add(definition.Key, value);
        }
        if (values.Count != copy.Count) throw new ArgumentException("Snapshot contains unknown keys.", nameof(values));
        Revision = revision; Definitions = Array.AsReadOnly(catalog); Values = new ReadOnlyDictionary<string, DfuiParameterValue>(copy);
    }
    public string DeviceId { get; }
    public long Revision { get; }
    public IReadOnlyList<DfuiParameterDefinition> Definitions { get; }
    public IReadOnlyDictionary<string, DfuiParameterValue> Values { get; }
}

public sealed class DfuiParameterWriteRequest
{
    public DfuiParameterWriteRequest(string deviceId, long expectedRevision, Guid operationId, string actor, IReadOnlyDictionary<string, DfuiParameterValue> changes)
    {
        DeviceId = ParameterGuard.Text(deviceId, 128); Actor = ParameterGuard.Text(actor, 128);
        if (expectedRevision < 0 || operationId == Guid.Empty) throw new ArgumentException("A source revision and operation identity are required.");
        ArgumentNullException.ThrowIfNull(changes);
        if (changes.Count is < 1 or > 128) throw new ArgumentOutOfRangeException(nameof(changes));
        var copy = new Dictionary<string, DfuiParameterValue>(StringComparer.Ordinal);
        foreach (var pair in changes) { ParameterGuard.Text(pair.Key, 128); ArgumentNullException.ThrowIfNull(pair.Value); copy.Add(pair.Key, pair.Value); }
        ExpectedRevision = expectedRevision; OperationId = operationId; Changes = new ReadOnlyDictionary<string, DfuiParameterValue>(copy);
    }
    public string DeviceId { get; }
    public long ExpectedRevision { get; }
    public Guid OperationId { get; }
    public string Actor { get; }
    public IReadOnlyDictionary<string, DfuiParameterValue> Changes { get; }
}

public sealed class DfuiParameterWriteResult
{
    public DfuiParameterWriteResult(DfuiParameterWriteStatus status, DfuiParameterSnapshot? snapshot = null, string message = "")
    {
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        if (status == DfuiParameterWriteStatus.Applied && snapshot is null) throw new ArgumentException("Applied requires authoritative readback.", nameof(snapshot));
        Status = status; Snapshot = snapshot; Message = ParameterGuard.Text(message, 1024, true);
    }
    public DfuiParameterWriteStatus Status { get; }
    public DfuiParameterSnapshot? Snapshot { get; }
    public string Message { get; }
}

/// <summary>Application-owned device boundary. Implement authorization and atomic revision checks at the actual commit point.</summary>
public interface IDfuiParameterAdapter
{
    /// <summary>Reconciliation must fence prior queued writes. If their final ordering is unknown, fail the read rather than claim synchronization.</summary>
    Task<DfuiParameterSnapshot> ReadAsync(string deviceId, CancellationToken cancellationToken);
    Task<DfuiParameterWriteResult> WriteAsync(DfuiParameterWriteRequest request, CancellationToken cancellationToken);
}

internal static class ParameterGuard
{
    internal static string Text(string value, int maximum, bool empty = false)
    { ArgumentNullException.ThrowIfNull(value); if (value.Length > maximum || (!empty && (string.IsNullOrWhiteSpace(value) || value.Trim() != value))) throw new ArgumentException("Invalid parameter text length or whitespace."); return value; }
}
