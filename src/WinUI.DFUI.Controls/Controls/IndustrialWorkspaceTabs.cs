using System.Globalization;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>A finite document workspace using two native TabViews. The application owns document contents and persistence.</summary>
public class IndustrialWorkspaceTabs : Control
{
    public static readonly DependencyProperty ModelProperty = DependencyProperty.Register(nameof(Model), typeof(IndustrialWorkspaceModel), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(null, ModelChanged));
    public static readonly DependencyProperty DocumentTemplateProperty = DependencyProperty.Register(nameof(DocumentTemplate), typeof(DataTemplate), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(null, Changed));
    public static readonly DependencyProperty CompactBreakpointProperty = DependencyProperty.Register(nameof(CompactBreakpoint), typeof(double), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(760d, Changed));
    public static readonly DependencyProperty MinimumPaneHeightProperty = DependencyProperty.Register(nameof(MinimumPaneHeight), typeof(double), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(240d, Changed));
    public static readonly DependencyProperty DocumentCountProperty = DependencyProperty.Register(nameof(DocumentCount), typeof(int), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(0));
    public static readonly DependencyProperty IsSplitProperty = DependencyProperty.Register(nameof(IsSplit), typeof(bool), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(false));
    public static readonly DependencyProperty IsStackedProperty = DependencyProperty.Register(nameof(IsStacked), typeof(bool), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(false));
    public static readonly DependencyProperty SummaryTextProperty = DependencyProperty.Register(nameof(SummaryText), typeof(string), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(""));
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(nameof(State), typeof(IndustrialViewState), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(IndustrialViewState.Empty));
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(nameof(Description), typeof(string), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(""));
    private IndustrialWorkspaceModel? _observed;
    private PaneView? _primary, _secondary;
    private ScrollViewer? _viewport;
    private Grid? _panes;
    private readonly Dictionary<string, Cell> _cells = new(StringComparer.Ordinal);
    private readonly CloseDocumentCommand _close;
    private bool _attached, _rendering, _again;
    private int _generation, _templateEpoch, _queued, _teardown;
    public IndustrialWorkspaceTabs()
    {
        DefaultStyleKey = typeof(IndustrialWorkspaceTabs); _close = new(this);
        Loaded += (_, _) => { _attached = true; _generation++; Observe(); Attach(_primary); Attach(_secondary); ObserveViewport(true); Refresh(); };
        Unloaded += (_, _) => { _attached = false; _generation++; _queued = 0; Observe(); Detach(_primary); Detach(_secondary); ObserveViewport(false); ClearOwned(); };
        SizeChanged += (_, _) => Refresh();
        RegisterPropertyChangedCallback(IsEnabledProperty, (_, _) => Refresh());
    }
    public IndustrialWorkspaceModel? Model { get => (IndustrialWorkspaceModel?)GetValue(ModelProperty); set => SetValue(ModelProperty, value); }
    public DataTemplate? DocumentTemplate { get => (DataTemplate?)GetValue(DocumentTemplateProperty); set => SetValue(DocumentTemplateProperty, value); }
    public double CompactBreakpoint { get => (double)GetValue(CompactBreakpointProperty); set { if (!double.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(CompactBreakpointProperty, value); } }
    public double MinimumPaneHeight { get => (double)GetValue(MinimumPaneHeightProperty); set { if (!double.IsFinite(value) || value < 160 || value > 4096) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(MinimumPaneHeightProperty, value); } }
    public int DocumentCount => (int)GetValue(DocumentCountProperty);
    public bool IsSplit => (bool)GetValue(IsSplitProperty);
    public bool IsStacked => (bool)GetValue(IsStackedProperty);
    public string SummaryText => (string)GetValue(SummaryTextProperty);
    public IndustrialViewState State => (IndustrialViewState)GetValue(StateProperty);
    public string Description => (string)GetValue(DescriptionProperty);
    protected override void OnApplyTemplate()
    {
        _teardown++;
        try
        {
        int epoch = ++_templateEpoch; _generation++; _queued = 0;
        ObserveViewport(false); _viewport = null; _panes = null;
        var primary = _primary; var secondary = _secondary; _primary = _secondary = null;
        Detach(primary); Detach(secondary); ClearOwned(primary, secondary);
        if (epoch != _templateEpoch) return;
        base.OnApplyTemplate(); if (epoch != _templateEpoch) return;
        _primary = ReadPane(IndustrialWorkspacePane.Primary, "Primary");
        _secondary = ReadPane(IndustrialWorkspacePane.Secondary, "Secondary");
        _viewport = GetTemplateChild("PART_Viewport") as ScrollViewer; _panes = GetTemplateChild("PART_Panes") as Grid;
        ObserveViewport(_attached);
        if (_attached) { Attach(_primary); Attach(_secondary); }
        }
        finally { if (--_teardown == 0) Refresh(); }
    }
    private PaneView? ReadPane(IndustrialWorkspacePane pane, string prefix) => GetTemplateChild("PART_" + prefix + "Tabs") is TabView tabs
        ? new(pane, tabs, GetTemplateChild("PART_" + prefix + "Pane") as FrameworkElement,
            GetTemplateChild("PART_" + prefix + "Pin") as Button, GetTemplateChild("PART_" + prefix + "Move") as Button,
            GetTemplateChild("PART_" + prefix + "Close") as Button, GetTemplateChild("PART_" + prefix + "Split") as Button) : null;
    private static void ModelChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    { var control = (IndustrialWorkspaceTabs)sender; control._generation++; control._queued = 0; control.Observe(); control.Refresh(); }
    private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((IndustrialWorkspaceTabs)sender).Refresh();
    private void ObserveViewport(bool attached)
    { if (_viewport is null) return; _viewport.SizeChanged -= OnViewportSize; if (attached) _viewport.SizeChanged += OnViewportSize; }
    private void OnViewportSize(object sender, SizeChangedEventArgs args) => Refresh();
    private void Observe()
    {
        var next = _attached ? Model : null;
        if (ReferenceEquals(next, _observed)) return;
        if (_observed is not null) _observed.Changed -= OnModelChanged;
        _observed = next; if (next is not null) next.Changed += OnModelChanged;
    }
    private void OnModelChanged(object? sender, EventArgs args)
    { if (!ReferenceEquals(sender, _observed)) return; if (DispatcherQueue.HasThreadAccess) Refresh(); else QueueRefresh(); }
    private void QueueRefresh()
    {
        if (Interlocked.Exchange(ref _queued, 1) != 0) return; int generation = _generation;
        if (!DispatcherQueue.TryEnqueue(() => { if (generation != _generation) return; _queued = 0; Refresh(); })) _queued = 0;
    }
    private void Attach(PaneView? pane)
    {
        if (pane is null || pane.Attached) return; pane.Attached = true;
        pane.Tabs.SelectionChanged += OnSelectionChanged; pane.Tabs.TabCloseRequested += OnCloseRequested; pane.Tabs.GotFocus += OnPaneFocus;
        NativeTabNavigation.SetCloseCommand(pane.Tabs, _close); NativeTabNavigation.SetIsEnabled(pane.Tabs, true);
        foreach (var button in pane.Buttons) button.Click += OnAction;
    }
    private void Detach(PaneView? pane)
    {
        if (pane is null) return; pane.Attached = false;
        pane.Tabs.SelectionChanged -= OnSelectionChanged; pane.Tabs.TabCloseRequested -= OnCloseRequested; pane.Tabs.GotFocus -= OnPaneFocus;
        NativeTabNavigation.SetIsEnabled(pane.Tabs, false); NativeTabNavigation.SetCloseCommand(pane.Tabs, null);
        foreach (var button in pane.Buttons) button.Click -= OnAction;
    }
    private void ClearOwned(PaneView? primary = null, PaneView? secondary = null)
    {
        _teardown++;
        try
        {
        primary ??= _primary; secondary ??= _secondary;
        var cells = _cells.Values.ToArray(); _cells.Clear();
        foreach (var cell in cells)
        {
            cell.Item.Content = null; cell.Item.ContentTemplate = null; cell.Item.DataContext = null;
            primary?.Tabs.TabItems.Remove(cell.Item); secondary?.Tabs.TabItems.Remove(cell.Item);
        }
        }
        finally { if (--_teardown == 0 && _attached && !_rendering) Refresh(); }
    }
    private bool CanInteract => _attached && !_rendering && _teardown == 0 && IsEnabled && Model is not null;
    private string? IdOf(object? item) => item is TabViewItem tab ? _cells.Values.FirstOrDefault(c => ReferenceEquals(c.Item, tab))?.Id : null;
    private PaneView? PaneOf(object? sender) => ReferenceEquals(sender, _primary?.Tabs) ? _primary : ReferenceEquals(sender, _secondary?.Tabs) ? _secondary : null;
    private void OnSelectionChanged(object sender, SelectionChangedEventArgs args)
    {
        if (!CanInteract || PaneOf(sender) is not { } pane || IdOf(pane.Tabs.SelectedItem) is not { } id) return;
        var model = Model!;
        string? selected = pane.Pane == IndustrialWorkspacePane.Primary ? model.PrimarySelectedId : model.SecondarySelectedId;
        // The SDK can deliver selection notifications after our render transaction.
        // A matching selection is a projection echo, not a request to activate that pane.
        // Actual focus changes still activate their pane through OnPaneFocus.
        if (!string.Equals(selected, id, StringComparison.Ordinal)) model.Select(id);
    }
    private void OnPaneFocus(object sender, RoutedEventArgs args)
    { if (CanInteract && PaneOf(sender) is { } pane && IdOf(pane.Tabs.SelectedItem) is { } id) Model!.Select(id); }
    private void OnCloseRequested(TabView sender, TabViewTabCloseRequestedEventArgs args)
    { if (CanInteract && IdOf(args.Tab) is { } id) Model!.Close(id); }
    private void OnAction(object sender, RoutedEventArgs args)
    {
        if (!CanInteract) return;
        var pane = new[] { _primary, _secondary }.FirstOrDefault(p => p is not null && p.Buttons.Contains(sender));
        if (pane is null) return;
        if (ReferenceEquals(sender, pane.Split))
        {
            var model = Model!; bool split = !model.IsSplit;
            string? selected = pane.Pane == IndustrialWorkspacePane.Primary ? model.PrimarySelectedId : model.SecondarySelectedId;
            // A toolbar invocation need not focus its TabView first. Merge from this pane's
            // document even if native focus recovery previously activated the other pane.
            if (selected is not null) model.Select(selected);
            if (CanInteract && ReferenceEquals(Model, model)) model.SetSplit(split);
            return;
        }
        string? id = pane.Pane == IndustrialWorkspacePane.Primary ? Model!.PrimarySelectedId : Model!.SecondarySelectedId;
        var tab = Model.Documents.FirstOrDefault(t => t.Document.Id == id); if (tab is null) return;
        if (ReferenceEquals(sender, pane.Pin)) Model.SetPinned(tab.Document.Id, !tab.IsPinned);
        else if (ReferenceEquals(sender, pane.Move)) Model.Move(tab.Document.Id, pane.Pane == IndustrialWorkspacePane.Primary ? IndustrialWorkspacePane.Secondary : IndustrialWorkspacePane.Primary);
        else if (ReferenceEquals(sender, pane.Close)) Model.Close(tab.Document.Id);
    }
    private void Refresh()
    {
        if (_rendering || _teardown > 0) { _again = true; return; } _rendering = true;
        try { for (int pass = 0; pass < 2; pass++) { _again = false; Render(); if (!_again) break; } }
        finally { _rendering = false; }
        if (_again) QueueRefresh();
    }
    private void Render()
    {
        var model = Model; var primary = _primary; var secondary = _secondary;
        int generation = _generation, epoch = _templateEpoch; long revision = model?.Revision ?? 0;
        bool Current() => _attached && generation == _generation && epoch == _templateEpoch && ReferenceEquals(model, Model) && (model?.Revision ?? 0) == revision && ReferenceEquals(primary, _primary) && ReferenceEquals(secondary, _secondary);
        var docs = model?.Documents.ToArray() ?? [];
        bool split = model?.IsSplit == true;
        bool stacked = split && StepSequence.UseVertical(false, ActualWidth, CompactBreakpoint);
        bool valid = docs.Select(t => t.Document.Content).OfType<UIElement>().Distinct(ReferenceEqualityComparer.Instance).Count() == docs.Count(t => t.Document.Content is UIElement);
        SetValue(DocumentCountProperty, docs.Length); if (generation != _generation) return;
        SetValue(IsSplitProperty, split); if (generation != _generation) return;
        SetValue(IsStackedProperty, stacked); if (generation != _generation) return;
        SetValue(SummaryTextProperty, string.Format(CultureInfo.CurrentCulture, ControlsText.Get(split ? "WorkspaceSplitSummary" : "WorkspaceSingleSummary"), docs.Length)); if (generation != _generation) return;
        SetValue(DescriptionProperty, ControlsText.Get(valid ? "WorkspaceEmptyDescription" : "WorkspaceInvalidDescription")); if (generation != _generation) return;
        SetValue(StateProperty, !valid ? IndustrialViewState.Error : docs.Length == 0 ? IndustrialViewState.Empty : IndustrialViewState.Content);
        if (!Current()) return;
        VisualStateManager.GoToState(this, split ? "Split" : "Single", false); if (!Current()) return;
        VisualStateManager.GoToState(this, stacked ? "Compact" : "Wide", false); if (!Current()) return;
        VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", false); if (!Current()) return;
        if (_panes is not null && _viewport is not null)
        {
            double minimum = double.IsFinite(MinimumPaneHeight) && MinimumPaneHeight is >= 160 and <= 4096 ? MinimumPaneHeight : 240;
            double available = _viewport.ActualHeight > 0 ? _viewport.ActualHeight : Math.Max(0, ActualHeight - 32);
            _panes.Height = Math.Max(available, stacked ? minimum * 2 + 12 : minimum); if (!Current()) return;
        }
        if (!valid || model is null) { ClearOwned(); return; }
        if (primary is null || secondary is null) return;
        var desired = docs.ToDictionary(t => t.Document.Id, StringComparer.Ordinal);
        foreach (var cell in _cells.Values.ToArray())
        {
            bool keep = desired.TryGetValue(cell.Id, out var tab);
            var destination = tab?.Pane == IndustrialWorkspacePane.Secondary ? secondary : primary;
            bool moving = keep && !destination.Tabs.TabItems.Contains(cell.Item);
            if (!keep || moving || !ReferenceEquals(cell.Item.Content, tab!.Document.Content) || !ReferenceEquals(cell.Item.ContentTemplate, DocumentTemplate))
            { cell.Item.Content = null; if (!Current()) return; }
            if (!keep || moving)
            {
                primary.Tabs.TabItems.Remove(cell.Item); if (!Current()) return;
                secondary.Tabs.TabItems.Remove(cell.Item); if (!Current()) return;
            }
            // A native TabViewItem keeps SDK owner bookkeeping. Crossing panes gets a fresh
            // native container, while the application's content instance is retained.
            if (!keep || moving) { _cells.Remove(cell.Id); cell.Item.DataContext = null; cell.Item.ContentTemplate = null; if (!Current()) return; }
        }
        foreach (var pane in new[] { primary, secondary })
        {
            var ordered = docs.Where(t => t.Pane == pane.Pane).ToArray();
            for (int index = 0; index < ordered.Length; index++)
            {
                var tab = ordered[index]; string id = tab.Document.Id;
                if (!_cells.TryGetValue(id, out var cell)) { cell = new(id, new TabViewItem()); _cells.Add(id, cell); }
                var item = cell.Item; int previous = pane.Tabs.TabItems.IndexOf(item);
                if (previous != index)
                {
                    if (previous >= 0) { pane.Tabs.TabItems.RemoveAt(previous); if (!Current()) return; }
                    pane.Tabs.TabItems.Insert(index, item); if (!Current()) return;
                }
                item.Header = tab.Document.Title; if (!Current()) return;
                if (tab.IsPinned && item.IconSource is not SymbolIconSource { Symbol: Symbol.Pin }) item.IconSource = new SymbolIconSource { Symbol = Symbol.Pin };
                else if (!tab.IsPinned && item.IconSource is not null) item.IconSource = null;
                if (!Current()) return;
                item.IsClosable = tab.CanClose; if (!Current()) return;
                item.DataContext = tab.Document; if (!Current()) return;
                item.ContentTemplate = DocumentTemplate; if (!Current()) return;
                item.Content = tab.Document.Content; if (!Current()) return;
                AutomationProperties.SetAutomationId(item, "WorkspaceTab_" + id); if (!Current()) return;
                AutomationProperties.SetName(item, tab.IsPinned ? string.Format(CultureInfo.CurrentCulture, ControlsText.Get("WorkspacePinnedName"), tab.Document.Title) : tab.Document.Title); if (!Current()) return;
                ToolTipService.SetToolTip(item, tab.Document.Title); if (!Current()) return;
            }
            string? selectedId = pane.Pane == IndustrialWorkspacePane.Primary ? model.PrimarySelectedId : model.SecondarySelectedId;
            var selected = selectedId is not null && _cells.TryGetValue(selectedId, out var current) ? current.Item : null;
            if (!ReferenceEquals(pane.Tabs.SelectedItem, selected)) pane.Tabs.SelectedItem = selected;
            if (!Current()) return;
            var selection = docs.FirstOrDefault(t => t.Document.Id == selectedId);
            if (pane.Pin is { } pin) { pin.Content = ControlsText.Get(selection?.IsPinned == true ? "WorkspaceUnpin" : "WorkspacePin"); if (!Current()) return; pin.IsEnabled = selection is not null; if (!Current()) return; }
            if (pane.Move is { } move) { move.IsEnabled = selection is not null; if (!Current()) return; }
            if (pane.Close is { } close) { close.IsEnabled = selection?.CanClose == true; if (!Current()) return; }
            if (pane.Split is { } splitButton) { splitButton.Content = ControlsText.Get(split ? "WorkspaceMerge" : "WorkspaceSplit"); if (!Current()) return; }
            if (pane.Host is { } host)
            {
                Grid.SetRow(host, stacked && pane.Pane == IndustrialWorkspacePane.Secondary ? 1 : 0); if (!Current()) return;
                Grid.SetColumn(host, split && !stacked && pane.Pane == IndustrialWorkspacePane.Secondary ? 1 : 0); if (!Current()) return;
                Grid.SetRowSpan(host, stacked ? 1 : 2); if (!Current()) return;
                Grid.SetColumnSpan(host, !split || stacked ? 2 : 1); if (!Current()) return;
            }
        }
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new WorkspacePeer(this);
    private sealed class WorkspacePeer(IndustrialWorkspaceTabs owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(IndustrialWorkspaceTabs);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? ControlsText.Get("WorkspaceName") : base.GetNameCore();
        protected override string GetHelpTextCore() => owner.State == IndustrialViewState.Content ? owner.SummaryText : owner.Description;
    }
    private sealed record Cell(string Id, TabViewItem Item);
    private sealed class PaneView(IndustrialWorkspacePane pane, TabView tabs, FrameworkElement? host, Button? pin, Button? move, Button? close, Button? split)
    {
        internal IndustrialWorkspacePane Pane { get; } = pane;
        internal TabView Tabs { get; } = tabs;
        internal FrameworkElement? Host { get; } = host;
        internal Button? Pin { get; } = pin;
        internal Button? Move { get; } = move;
        internal Button? Close { get; } = close;
        internal Button? Split { get; } = split;
        internal Button[] Buttons { get; } = new[] { pin, move, close, split }.OfType<Button>().ToArray();
        internal bool Attached { get; set; }
    }
    private sealed class CloseDocumentCommand(IndustrialWorkspaceTabs owner) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => owner.CanInteract && owner.IdOf(parameter) is { } id && owner.Model!.Documents.Any(t => t.Document.Id == id && t.CanClose);
        public void Execute(object? parameter) { if (CanExecute(parameter) && owner.IdOf(parameter) is { } id) owner.Model!.Close(id); }
    }
}
