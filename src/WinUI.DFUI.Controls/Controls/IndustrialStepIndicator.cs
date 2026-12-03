using System.Collections.Specialized;
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>A read-only finite process sequence. Publish indexed collection updates on the view's UI dispatcher.</summary>
public class IndustrialStepIndicator : Control
{
    public const int MaximumStepCount = StepSequence.MaximumCount;
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(IndustrialStepIndicator), new PropertyMetadata(null, SourceChanged));
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(IndustrialStepIndicator), new PropertyMetadata(Orientation.Horizontal, Changed));
    public static readonly DependencyProperty CompactBreakpointProperty = DependencyProperty.Register(nameof(CompactBreakpoint), typeof(double), typeof(IndustrialStepIndicator), new PropertyMetadata(640d, Changed));
    public static readonly DependencyProperty StepWidthProperty = DependencyProperty.Register(nameof(StepWidth), typeof(double), typeof(IndustrialStepIndicator), new PropertyMetadata(220d, Changed));
    public static readonly DependencyProperty EffectiveOrientationProperty = DependencyProperty.Register(nameof(EffectiveOrientation), typeof(Orientation), typeof(IndustrialStepIndicator), new PropertyMetadata(Orientation.Horizontal));
    public static readonly DependencyProperty StepCountProperty = DependencyProperty.Register(nameof(StepCount), typeof(int), typeof(IndustrialStepIndicator), new PropertyMetadata(0));
    public static readonly DependencyProperty SummaryTextProperty = DependencyProperty.Register(nameof(SummaryText), typeof(string), typeof(IndustrialStepIndicator), new PropertyMetadata(""));
    public static readonly DependencyProperty StateDescriptionProperty = DependencyProperty.Register(nameof(StateDescription), typeof(string), typeof(IndustrialStepIndicator), new PropertyMetadata(""));
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(nameof(State), typeof(IndustrialViewState), typeof(IndustrialStepIndicator), new PropertyMetadata(IndustrialViewState.Empty));
    public static readonly DependencyProperty IsSourceValidProperty = DependencyProperty.Register(nameof(IsSourceValid), typeof(bool), typeof(IndustrialStepIndicator), new PropertyMetadata(true));
    private Grid? _track; private ScrollViewer? _scroll;
    private readonly List<IndustrialStepItem> _cells = [];
    private Dictionary<string, IndustrialStepItem> _byId = new(StringComparer.Ordinal);
    private INotifyCollectionChanged? _observed;
    private bool _attached, _refreshing, _again; private int _generation, _queued, _templateEpoch, _layoutCount = -1; private Orientation _layoutOrientation;
    public IndustrialStepIndicator()
    {
        DefaultStyleKey = typeof(IndustrialStepIndicator);
        Loaded += (_, _) => { _attached = true; Observe(); Refresh(); };
        Unloaded += (_, _) => { _attached = false; _generation++; _queued = 0; Observe(); ClearOwned(_track); };
        SizeChanged += (_, _) => Refresh(); Refresh();
    }
    public object? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty); set { if (value is not (Orientation.Horizontal or Orientation.Vertical)) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(OrientationProperty, value); } }
    public double CompactBreakpoint { get => (double)GetValue(CompactBreakpointProperty); set { if (!double.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(CompactBreakpointProperty, value); } }
    public double StepWidth { get => (double)GetValue(StepWidthProperty); set { if (!double.IsFinite(value) || value < 160 || value > 4096) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(StepWidthProperty, value); } }
    public Orientation EffectiveOrientation => (Orientation)GetValue(EffectiveOrientationProperty);
    public int StepCount => (int)GetValue(StepCountProperty);
    public string SummaryText => (string)GetValue(SummaryTextProperty);
    public string StateDescription => (string)GetValue(StateDescriptionProperty);
    public IndustrialViewState State => (IndustrialViewState)GetValue(StateProperty);
    public bool IsSourceValid => (bool)GetValue(IsSourceValidProperty);
    protected override void OnApplyTemplate()
    {
        int epoch = ++_templateEpoch; _generation++; _queued = 0; var previous = _track;
        base.OnApplyTemplate(); if (epoch != _templateEpoch) return;
        var next = GetTemplateChild("PART_Track") as Grid;
        if (!ReferenceEquals(previous, next)) { _track = null; ClearOwned(previous); if (epoch != _templateEpoch) return; }
        _track = next; _scroll = GetTemplateChild("PART_Scroll") as ScrollViewer; Observe(); Refresh();
    }
    private static void Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((IndustrialStepIndicator)owner).Refresh();
    private static void SourceChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    { var control = (IndustrialStepIndicator)owner; control._generation++; control._queued = 0; control.Observe(); control.Refresh(); }
    private void Observe()
    {
        var next = _attached ? ItemsSource as INotifyCollectionChanged : null;
        if (ReferenceEquals(next, _observed)) return;
        if (_observed is not null) _observed.CollectionChanged -= CollectionChanged;
        _observed = next; if (_observed is not null) _observed.CollectionChanged += CollectionChanged;
    }
    private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
    { if (!ReferenceEquals(sender, _observed)) return; if (DispatcherQueue.HasThreadAccess) Refresh(); else QueueRefresh(); }
    private void QueueRefresh()
    {
        if (Interlocked.Exchange(ref _queued, 1) != 0) return; int generation = Volatile.Read(ref _generation);
        if (!DispatcherQueue.TryEnqueue(() => { if (generation != _generation) return; Interlocked.Exchange(ref _queued, 0); Refresh(); })) Interlocked.Exchange(ref _queued, 0);
    }
    private void ClearOwned(Grid? track)
    {
        var cells = _cells.ToArray(); _cells.Clear(); _byId.Clear(); _layoutCount = -1;
        foreach (var cell in cells) { track?.Children.Remove(cell); cell.Step = null; }
    }
    private void Refresh()
    {
        if (_refreshing) { _again = true; return; } _refreshing = true;
        try { for (int pass = 0; pass < 2; pass++) { _again = false; Render(); if (!_again) break; } }
        finally { _refreshing = false; }
        if (_again) QueueRefresh();
    }
    private void Render()
    {
        int generation = _generation; var track = _track;
        bool Current() => _attached && generation == _generation && ReferenceEquals(track, _track);
        IndustrialProcessStep[] steps; bool valid = true;
        try { steps = StepSequence.Capture(ItemsSource); }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or IndexOutOfRangeException) { steps = []; valid = false; }
        var orientation = StepSequence.UseVertical(Orientation == Orientation.Vertical, ActualWidth, CompactBreakpoint) ? Orientation.Vertical : Orientation.Horizontal;
        SetValue(EffectiveOrientationProperty, orientation); SetValue(IsSourceValidProperty, valid); SetValue(StepCountProperty, steps.Length);
        var counts = StepSequence.Count(steps);
        SetValue(SummaryTextProperty, valid && steps.Length > 0 ? string.Format(CultureInfo.CurrentCulture, ControlsText.Get("StepSummary"), steps.Length, counts.Waiting, counts.Running, counts.Completed, counts.Fault) : "");
        SetValue(StateDescriptionProperty, valid ? ControlsText.Get("StepEmptyDescription") : string.Format(CultureInfo.CurrentCulture, ControlsText.Get("StepInvalidDescription"), MaximumStepCount));
        SetValue(StateProperty, !valid ? IndustrialViewState.Error : steps.Length == 0 ? IndustrialViewState.Empty : IndustrialViewState.Content);
        if (generation != _generation || !ReferenceEquals(track, _track)) return;
        VisualStateManager.GoToState(this, orientation == Orientation.Vertical ? "Vertical" : "Horizontal", false);
        if (_scroll is not null) { _scroll.HorizontalScrollMode = orientation == Orientation.Horizontal ? ScrollMode.Enabled : ScrollMode.Disabled; _scroll.HorizontalScrollBarVisibility = orientation == Orientation.Horizontal ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled; }
        if (!Current() || track is null) return;
        var previousCells = _cells.ToArray(); var existing = _byId;
        var next = new List<IndustrialStepItem>(steps.Length);
        foreach (var step in steps) next.Add(existing.TryGetValue(step.Id, out var cell) ? cell : new IndustrialStepItem());
        _byId = steps.Select((step, index) => (step.Id, Cell: next[index])).ToDictionary(pair => pair.Id, pair => pair.Cell, StringComparer.Ordinal);
        bool changed = _cells.Count != next.Count || !_cells.SequenceEqual(next) || next.Any(cell => !track.Children.Contains(cell));
        if (changed)
        {
            foreach (var cell in previousCells)
            {
                track.Children.Remove(cell); if (!Current()) return;
                if (!next.Contains(cell)) cell.Step = null; if (!Current()) return;
            }
            _cells.Clear(); _cells.AddRange(next);
            foreach (var cell in next) { track.Children.Add(cell); if (!Current()) return; }
        }
        bool vertical = orientation == Orientation.Vertical;
        // These are the control-owned layout definitions; unrelated consumer decorations remain in the track.
        if (_layoutCount != next.Count || _layoutOrientation != orientation)
        {
            track.RowDefinitions.Clear(); if (!Current()) return;
            track.ColumnDefinitions.Clear(); if (!Current()) return;
            if (vertical) track.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
            else track.RowDefinitions.Add(new() { Height = GridLength.Auto });
            if (!Current()) return;
            for (int i = 0; i < next.Count; i++)
            {
                if (vertical) track.RowDefinitions.Add(new() { Height = GridLength.Auto }); else track.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
                if (!Current()) return;
            }
            _layoutCount = next.Count; _layoutOrientation = orientation;
        }
        double width = double.IsFinite(StepWidth) && StepWidth is >= 160 and <= 4096 ? StepWidth : 220;
        for (int i = 0; i < next.Count; i++)
        {
            if (!Current()) return;
            var cell = next[i]; cell.Step = steps[i]; if (!Current()) return;
            cell.Position = i + 1; if (!Current()) return;
            cell.StepCount = steps.Length; if (!Current()) return;
            cell.Orientation = orientation; if (!Current()) return;
            cell.Width = vertical ? double.NaN : width; if (!Current()) return;
            Grid.SetRow(cell, vertical ? i : 0); if (!Current()) return;
            Grid.SetColumn(cell, vertical ? 0 : i); if (!Current()) return;
        }
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new IndicatorPeer(this);
    private sealed class IndicatorPeer(IndustrialStepIndicator owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(IndustrialStepIndicator);
        protected override string GetHelpTextCore() => owner.State == IndustrialViewState.Content ? owner.SummaryText : owner.StateDescription;
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? ControlsText.Get("StepIndicatorName") : base.GetNameCore();
    }
}
