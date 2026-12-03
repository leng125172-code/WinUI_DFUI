namespace WinUI.DFUI.Controls;

public enum IndustrialStepState { Waiting, Running, Completed, Fault }

/// <summary>An immutable presentation snapshot. Creating or changing snapshots does not execute a process action.</summary>
[Microsoft.UI.Xaml.Data.Bindable]
public sealed class IndustrialProcessStep
{
    public IndustrialProcessStep(string id, string label, IndustrialStepState state = IndustrialStepState.Waiting, string description = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id); ArgumentException.ThrowIfNullOrWhiteSpace(label);
        if (id.Length > 128) throw new ArgumentOutOfRangeException(nameof(id));
        if (label.Length > 512) throw new ArgumentOutOfRangeException(nameof(label));
        if (description?.Length > 1024) throw new ArgumentOutOfRangeException(nameof(description));
        ValidateState(state);
        Id = id; Label = label; State = state; Description = description ?? "";
    }
    public string Id { get; }
    public string Label { get; }
    public string Description { get; }
    public IndustrialStepState State { get; }
    public IndustrialProcessStep WithState(IndustrialStepState state)
    { ValidateState(state); return state == State ? this : new(Id, Label, state, Description); }
    private static void ValidateState(IndustrialStepState state)
    { if (state is < IndustrialStepState.Waiting or > IndustrialStepState.Fault) throw new ArgumentOutOfRangeException(nameof(state)); }
}

internal static class StepSequence
{
    internal const int MaximumCount = 128;
    internal static IndustrialProcessStep[] Capture(object? source)
    {
        if (source is null) return [];
        int count; Func<int, IndustrialProcessStep> get;
        if (source is IReadOnlyList<IndustrialProcessStep> readOnly) { count = readOnly.Count; get = index => readOnly[index]; }
        else if (source is IList<IndustrialProcessStep> list) { count = list.Count; get = index => list[index]; }
        else throw new ArgumentException("Use a finite indexed collection of process snapshots.", nameof(source));
        if (count < 0 || count > MaximumCount) throw new ArgumentOutOfRangeException(nameof(source));
        var result = new IndustrialProcessStep[count]; var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < count; i++)
        {
            var step = get(i);
            if (step is null || !ids.Add(step.Id)) throw new ArgumentException("Steps require non-null snapshots with unique IDs.", nameof(source));
            result[i] = step;
        }
        return result;
    }
    internal static (int Waiting, int Running, int Completed, int Fault) Count(IReadOnlyList<IndustrialProcessStep> steps)
    {
        int waiting = 0, running = 0, completed = 0, fault = 0;
        foreach (var step in steps) switch (step.State)
        { case IndustrialStepState.Waiting: waiting++; break; case IndustrialStepState.Running: running++; break; case IndustrialStepState.Completed: completed++; break; case IndustrialStepState.Fault: fault++; break; }
        return (waiting, running, completed, fault);
    }
    internal static bool UseVertical(bool explicitVertical, double width, double breakpoint) => explicitVertical || double.IsFinite(width) && width > 0 && double.IsFinite(breakpoint) && breakpoint >= 0 && width < breakpoint;
}
