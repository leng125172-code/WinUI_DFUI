using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>Templated read-only IO point presentation. Pulse is a persistent waveform/double-outline state, not a per-cell timer.</summary>
public class IndustrialLedCell : Control
{
    public static readonly DependencyProperty PointProperty = DependencyProperty.Register(nameof(Point), typeof(IndustrialIoPoint), typeof(IndustrialLedCell), new PropertyMetadata(null, OnPointChanged));
    public static readonly DependencyProperty IdTextProperty = DependencyProperty.Register(nameof(IdText), typeof(string), typeof(IndustrialLedCell), new PropertyMetadata(""));
    public static readonly DependencyProperty LabelTextProperty = DependencyProperty.Register(nameof(LabelText), typeof(string), typeof(IndustrialLedCell), new PropertyMetadata(""));
    public static readonly DependencyProperty StateTextProperty = DependencyProperty.Register(nameof(StateText), typeof(string), typeof(IndustrialLedCell), new PropertyMetadata(""));
    public static readonly DependencyProperty SymbolTextProperty = DependencyProperty.Register(nameof(SymbolText), typeof(string), typeof(IndustrialLedCell), new PropertyMetadata(""));
    public static readonly DependencyProperty AccessibleTextProperty = DependencyProperty.Register(nameof(AccessibleText), typeof(string), typeof(IndustrialLedCell), new PropertyMetadata(""));
    private IndustrialIoPoint? _observed;
    private bool _refreshing, _refreshAgain, _attached;
    private int _lifetime, _queued;
    public IndustrialLedCell()
    {
        DefaultStyleKey = typeof(IndustrialLedCell);
        Loaded += (_, _) => { _attached = true; Observe(); Refresh(); };
        Unloaded += (_, _) => { _attached = false; _lifetime++; Interlocked.Exchange(ref _queued, 0); Observe(); };
        IsEnabledChanged += (_, _) => Refresh();
        Refresh();
    }
    public IndustrialIoPoint? Point { get => (IndustrialIoPoint?)GetValue(PointProperty); set => SetValue(PointProperty, value); }
    public string IdText => (string)GetValue(IdTextProperty);
    public string LabelText => (string)GetValue(LabelTextProperty);
    public string StateText => (string)GetValue(StateTextProperty);
    public string SymbolText => (string)GetValue(SymbolTextProperty);
    public string AccessibleText => (string)GetValue(AccessibleTextProperty);
    protected override void OnApplyTemplate() { base.OnApplyTemplate(); Refresh(); }
    private static void OnPointChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    { var cell = (IndustrialLedCell)owner; cell._lifetime++; Interlocked.Exchange(ref cell._queued, 0); cell.Observe(); cell.Refresh(); }
    private void Observe()
    {
        var point = _attached ? Point : null;
        if (ReferenceEquals(_observed, point)) return;
        if (_observed is not null) _observed.PropertyChanged -= OnPointPropertyChanged;
        _observed = point;
        if (_observed is not null) _observed.PropertyChanged += OnPointPropertyChanged;
    }
    private void OnPointPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (!ReferenceEquals(sender, _observed)) return;
        if (DispatcherQueue.HasThreadAccess) Refresh(); else QueueRefresh();
    }
    private void QueueRefresh()
    {
        if (Interlocked.Exchange(ref _queued, 1) != 0) return;
        int lifetime = Volatile.Read(ref _lifetime);
        if (!DispatcherQueue.TryEnqueue(() => { if (lifetime != _lifetime) return; Interlocked.Exchange(ref _queued, 0); Refresh(); })) Interlocked.Exchange(ref _queued, 0);
    }
    private void Refresh()
    {
        if (_refreshing) { _refreshAgain = true; return; }
        _refreshing = true;
        try
        {
            for (int pass = 0; pass < 2; pass++)
            {
                _refreshAgain = false;
                var point = Point;
                SetValue(IdTextProperty, point?.Id ?? ControlsText.Get("LedNoId"));
                SetValue(LabelTextProperty, point?.Label ?? "");
                SetValue(StateTextProperty, point?.StateText ?? ControlsText.Get("LedNoPoint"));
                SetValue(SymbolTextProperty, point?.SymbolText ?? ControlsText.Get("LedSymbolOffline"));
                SetValue(AccessibleTextProperty, point?.AccessibleText ?? ControlsText.Get("LedNoPoint"));
                VisualStateManager.GoToState(this, point is null ? "StateEmpty" : "State" + point.State, false);
                VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", false);
                if (!_refreshAgain) break;
            }
        }
        finally { _refreshing = false; }
        if (_refreshAgain) QueueRefresh();
        else if (FrameworkElementAutomationPeer.FromElement(this) is CellPeer peer) peer.Notify();
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new CellPeer(this);
    private sealed class CellPeer(IndustrialLedCell owner) : FrameworkElementAutomationPeer(owner)
    {
        private string _previous = owner.AccessibleText;
        private string _previousStatus = owner.StateText;
        protected override string GetClassNameCore() => nameof(IndustrialLedCell);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.AccessibleText : base.GetNameCore();
        protected override string GetItemStatusCore() => owner.StateText;
        protected override IList<AutomationPeer> GetChildrenCore() => [];
        internal void Notify()
        {
            string current = owner.AccessibleText, previous = _previous; _previous = current;
            if (current != previous && string.IsNullOrEmpty(AutomationProperties.GetName(owner))) RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, previous, current);
            string status = owner.StateText, previousStatus = _previousStatus; _previousStatus = status;
            if (status != previousStatus) RaisePropertyChangedEvent(AutomationElementIdentifiers.ItemStatusProperty, previousStatus, status);
        }
    }
}
