// ============================================================================
// 文件名称 / File Name   : IndustrialWorkspaceTabs.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 WorkspaceTabs 的工作区与选项卡布局。
//                          Coordinates workspace and tab layout for WorkspaceTabs in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 WorkspaceTabs。
//                          Map view data and interaction results to WorkspaceTabs.
// 关键约束 / Constraints : 用稳定标识恢复布局，不能按本地化标题匹配。
//                          Restore layout using stable identifiers rather than translated titles.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 WorkspaceTabs 的工作区与选项卡布局。
/// <para>A finite document workspace using two native TabViews. The application owns document contents and persistence.</para>
/// </summary>
public class IndustrialWorkspaceTabs : Control
{
    /// <summary>
    /// Model 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Model uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ModelProperty = DependencyProperty.Register(nameof(Model), typeof(IndustrialWorkspaceModel), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(null, ModelChanged));
    /// <summary>
    /// DocumentTemplate 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>DocumentTemplate uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty DocumentTemplateProperty = DependencyProperty.Register(nameof(DocumentTemplate), typeof(DataTemplate), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(null, Changed));
    /// <summary>
    /// CompactBreakpoint 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>760d</c>。
    /// <para>CompactBreakpoint uses the metadata default <c>760d</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty CompactBreakpointProperty = DependencyProperty.Register(nameof(CompactBreakpoint), typeof(double), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(760d, Changed));
    /// <summary>
    /// MinimumPaneHeight 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>240d</c>。
    /// <para>MinimumPaneHeight uses the metadata default <c>240d</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty MinimumPaneHeightProperty = DependencyProperty.Register(nameof(MinimumPaneHeight), typeof(double), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(240d, Changed));
    /// <summary>
    /// DocumentCount 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>0</c>。
    /// <para>DocumentCount uses the metadata default <c>0</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty DocumentCountProperty = DependencyProperty.Register(nameof(DocumentCount), typeof(int), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(0));
    /// <summary>
    /// IsSplit 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>IsSplit uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty IsSplitProperty = DependencyProperty.Register(nameof(IsSplit), typeof(bool), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(false));
    /// <summary>
    /// IsStacked 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>IsStacked uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty IsStackedProperty = DependencyProperty.Register(nameof(IsStacked), typeof(bool), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(false));
    /// <summary>
    /// 供 IndustrialWorkspaceTabs 的绑定和样式定位 SummaryText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialWorkspaceTabs.SummaryText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty SummaryTextProperty = DependencyProperty.Register(nameof(SummaryText), typeof(string), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(""));
    /// <summary>
    /// State 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>IndustrialViewState.Empty</c>。
    /// <para>State uses the metadata default <c>IndustrialViewState.Empty</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(nameof(State), typeof(IndustrialViewState), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(IndustrialViewState.Empty));
    /// <summary>
    /// 供 IndustrialWorkspaceTabs 的绑定和样式定位 Description 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialWorkspaceTabs.Description. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(nameof(Description), typeof(string), typeof(IndustrialWorkspaceTabs), new PropertyMetadata(""));
    private IndustrialWorkspaceModel? _observed;
    private PaneView? _primary, _secondary;
    private ScrollViewer? _viewport;
    private Grid? _panes;
    private readonly Dictionary<string, Cell> _cells = new(StringComparer.Ordinal);
    private readonly CloseDocumentCommand _close;
    private bool _attached, _rendering, _again;
    private int _generation, _templateEpoch, _queued, _teardown;
    /// <summary>
    /// 建立 IndustrialWorkspaceTabs 的初始状态，供工作区与选项卡布局使用。
    /// <para>Prepares the initial IndustrialWorkspaceTabs state for workspace and tab layout.</para>
    /// </summary>
    public IndustrialWorkspaceTabs()
    {
        DefaultStyleKey = typeof(IndustrialWorkspaceTabs); _close = new(this);
        Loaded += (_, _) => { _attached = true; _generation++; Observe(); Attach(_primary); Attach(_secondary); ObserveViewport(true); Refresh(); };
        Unloaded += (_, _) => { _attached = false; _generation++; _queued = 0; Observe(); Detach(_primary); Detach(_secondary); ObserveViewport(false); ClearOwned(); };
        SizeChanged += (_, _) => Refresh();
        RegisterPropertyChangedCallback(IsEnabledProperty, (_, _) => Refresh());
    }
    /// <summary>
    /// 由 IndustrialWorkspaceTabs 的绑定或样式提供 Model，本地赋值时注意依赖属性优先级。
    /// <para>Controls model on IndustrialWorkspaceTabs. Local values take precedence over styles.</para>
    /// </summary>
    public IndustrialWorkspaceModel? Model { get => (IndustrialWorkspaceModel?)GetValue(ModelProperty); set => SetValue(ModelProperty, value); }
    /// <summary>
    /// 由 IndustrialWorkspaceTabs 的绑定或样式提供 DocumentTemplate，本地赋值时注意依赖属性优先级。
    /// <para>Controls document template on IndustrialWorkspaceTabs. Local values take precedence over styles.</para>
    /// </summary>
    public DataTemplate? DocumentTemplate { get => (DataTemplate?)GetValue(DocumentTemplateProperty); set => SetValue(DocumentTemplateProperty, value); }
    /// <summary>
    /// 决定紧凑布局的切换边界，按控件可用宽度判断。
    /// <para>Defines the compact layout threshold using available control width.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!double.IsFinite(value) || value &lt; 0</c>。 / Rejected when a guard holds, including <c>!double.IsFinite(value) || value &lt; 0</c>.</exception>
    public double CompactBreakpoint { get => (double)GetValue(CompactBreakpointProperty); set { if (!double.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(CompactBreakpointProperty, value); } }
    /// <summary>
    /// 由 IndustrialWorkspaceTabs 的绑定或样式提供 MinimumPaneHeight，本地赋值时注意依赖属性优先级。
    /// <para>Controls minimum pane height on IndustrialWorkspaceTabs. Local values take precedence over styles.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!double.IsFinite(value) || value &lt; 160 || value &gt; 4096</c>。 / Rejected when a guard holds, including <c>!double.IsFinite(value) || value &lt; 160 || value &gt; 4096</c>.</exception>
    public double MinimumPaneHeight { get => (double)GetValue(MinimumPaneHeightProperty); set { if (!double.IsFinite(value) || value < 160 || value > 4096) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(MinimumPaneHeightProperty, value); } }
    /// <summary>
    /// 由 IndustrialWorkspaceTabs 的绑定或样式提供 DocumentCount，本地赋值时注意依赖属性优先级。
    /// <para>Controls document count on IndustrialWorkspaceTabs. Local values take precedence over styles.</para>
    /// </summary>
    public int DocumentCount => (int)GetValue(DocumentCountProperty);
    /// <summary>
    /// 控制 Is Split 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is split behavior using the effective template value.</para>
    /// </summary>
    public bool IsSplit => (bool)GetValue(IsSplitProperty);
    /// <summary>
    /// 控制 Is Stacked 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is stacked behavior using the effective template value.</para>
    /// </summary>
    public bool IsStacked => (bool)GetValue(IsStackedProperty);
    /// <summary>
    /// 呈现 IndustrialWorkspaceTabs 的 Summary Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialWorkspaceTabs summary text.</para>
    /// </summary>
    public string SummaryText => (string)GetValue(SummaryTextProperty);
    /// <summary>
    /// 当前生命周期或显示阶段，使用前核对是否发生转换。
    /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
    /// </summary>
    public IndustrialViewState State => (IndustrialViewState)GetValue(StateProperty);
    /// <summary>
    /// 补充当前项目的上下文，供界面展示。
    /// <para>Additional context for the displayed item.</para>
    /// </summary>
    public string Description => (string)GetValue(DescriptionProperty);
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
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
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new WorkspacePeer(this);
    private sealed class WorkspacePeer(IndustrialWorkspaceTabs owner) : FrameworkElementAutomationPeer(owner)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialWorkspaceTabs);
        /// <inheritdoc />
        /// <remarks>
        /// 向自动化客户端声明交互角色，影响屏幕阅读器的操作提示。
        /// <para>Identifies the interaction role used by screen readers and automation clients.</para>
        /// </remarks>
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        /// <inheritdoc />
        /// <remarks>
        /// 提供屏幕阅读器用于区分当前控件的名称。
        /// <para>Supplies the name used by screen readers to distinguish this control.</para>
        /// </remarks>
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? ControlsText.Get("WorkspaceName") : base.GetNameCore();
        /// <inheritdoc />
        /// <remarks>
        /// 为辅助技术补充名称以外的操作提示。
        /// <para>Provides assistive instructions beyond the control name.</para>
        /// </remarks>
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
        /// <summary>
        /// 在 CloseDocumentCommand 的 Can Execute Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies CloseDocumentCommand subscribers of Can Execute Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        /// <inheritdoc />
        /// <remarks>
        /// 判断当前上下文能否触发命令，结果仅对检查时刻有效。
        /// <para>Checks command availability for the current context at the time of the call.</para>
        /// </remarks>
        public bool CanExecute(object? parameter) => owner.CanInteract && owner.IdOf(parameter) is { } id && owner.Model!.Documents.Any(t => t.Document.Id == id && t.CanClose);
        /// <inheritdoc />
        /// <remarks>
        /// 执行当前命令，调用前应核对参数和可执行状态。
        /// <para>Invokes the command with its current context after checking availability and input.</para>
        /// </remarks>
        public void Execute(object? parameter) { if (CanExecute(parameter) && owner.IdOf(parameter) is { } id) owner.Model!.Close(id); }
    }
}
