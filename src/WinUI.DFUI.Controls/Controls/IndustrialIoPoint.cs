using System.ComponentModel;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Controls;

public enum IndustrialIoState { Normal, Warning, Fault, Offline, Pulse }

/// <summary>Stable presentation identity with observable UI-thread updates. It does not acquire or write device data.</summary>
[Microsoft.UI.Xaml.Data.Bindable]
public sealed class IndustrialIoPoint : INotifyPropertyChanged
{
    private readonly IDfuiDispatcher? _dispatcher;
    private readonly int _ownerThread;
    private string _label;
    private IndustrialIoState _state;

    public IndustrialIoPoint(string id, string label = "", IndustrialIoState state = IndustrialIoState.Offline, IDfuiDispatcher? dispatcher = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (id.Length > 128) throw new ArgumentOutOfRangeException(nameof(id));
        ValidateState(state); ValidateLabel(label);
        Id = id; _label = label ?? ""; _state = state; _dispatcher = dispatcher; _ownerThread = Environment.CurrentManagedThreadId;
    }
    public string Id { get; }
    public string Label { get => _label; set => Apply(State, value ?? ""); }
    public IndustrialIoState State { get => _state; set => Apply(value, Label); }
    public string StateText => ControlsText.Get("LedState" + State);
    public string SymbolText => ControlsText.Get("LedSymbol" + State);
    public string AccessibleText => string.IsNullOrEmpty(Label)
        ? string.Format(System.Globalization.CultureInfo.CurrentCulture, ControlsText.Get("LedPointName"), Id, StateText)
        : string.Format(System.Globalization.CultureInfo.CurrentCulture, ControlsText.Get("LedPointLabelName"), Id, Label, StateText);
    public event PropertyChangedEventHandler? PropertyChanged;
    public override string ToString() => AccessibleText;

    /// <summary>Publishes on the supplied UI dispatcher. Without one it must be called on the construction thread. Null label keeps the latest label.</summary>
    public Task UpdateAsync(IndustrialIoState state, string? label = null)
    {
        ValidateState(state); if (label is not null) ValidateLabel(label);
        if (_dispatcher is not null && !_dispatcher.IsAttached) throw new InvalidOperationException("The IO presentation dispatcher is not attached.");
        if (_dispatcher is not null && !_dispatcher.HasThreadAccess) return _dispatcher.EnqueueAsync(() => Apply(state, label ?? Label));
        Apply(state, label ?? Label); return Task.CompletedTask;
    }
    private void Apply(IndustrialIoState state, string label)
    {
        ValidateState(state); ValidateLabel(label);
        bool access = _dispatcher is null ? Environment.CurrentManagedThreadId == _ownerThread : _dispatcher.IsAttached && _dispatcher.HasThreadAccess;
        if (!access) throw new InvalidOperationException("Update IO presentation on its UI thread, or await UpdateAsync with an attached dispatcher.");
        bool stateChanged = _state != state, labelChanged = _label != label;
        if (!stateChanged && !labelChanged) return;
        _state = state; _label = label;
        if (labelChanged) PropertyChanged?.Invoke(this, new(nameof(Label)));
        if (stateChanged)
        {
            PropertyChanged?.Invoke(this, new(nameof(State)));
            PropertyChanged?.Invoke(this, new(nameof(StateText)));
            PropertyChanged?.Invoke(this, new(nameof(SymbolText)));
        }
        PropertyChanged?.Invoke(this, new(nameof(AccessibleText)));
    }
    private static void ValidateState(IndustrialIoState state)
    { if (state is < IndustrialIoState.Normal or > IndustrialIoState.Pulse) throw new ArgumentOutOfRangeException(nameof(state)); }
    private static void ValidateLabel(string? label)
    { if (label?.Length > 512) throw new ArgumentOutOfRangeException(nameof(label)); }
}
