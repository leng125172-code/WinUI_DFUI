// ============================================================================
// 文件名称 / File Name   : IndustrialStepIndicator.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 StepIndicator 的工序步骤与进度。
//                          Coordinates process steps for StepIndicator in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 StepIndicator。
//                          Map view data and interaction results to StepIndicator.
// 关键约束 / Constraints : 区分当前步骤和已完成步骤。
//                          Distinguish the current step from completed ones.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Specialized;
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 StepIndicator 的工序步骤与进度。
/// <para>A read-only finite process sequence. Publish indexed collection updates on the view's UI dispatcher.</para>
/// </summary>
public class IndustrialStepIndicator : Control
{
    /// <summary>
    /// 用于 IndustrialStepIndicator 的 Maximum Step Count 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum step count in IndustrialStepIndicator. Check it before allocating or starting work.</para>
    /// </summary>
    public const int MaximumStepCount = StepSequence.MaximumCount;
    /// <summary>
    /// ItemsSource 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>ItemsSource uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(IndustrialStepIndicator), new PropertyMetadata(null, SourceChanged));
    /// <summary>
    /// Orientation 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>Orientation.Horizontal</c>。
    /// <para>Orientation uses the metadata default <c>Orientation.Horizontal</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(IndustrialStepIndicator), new PropertyMetadata(Orientation.Horizontal, Changed));
    /// <summary>
    /// CompactBreakpoint 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>640d</c>。
    /// <para>CompactBreakpoint uses the metadata default <c>640d</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty CompactBreakpointProperty = DependencyProperty.Register(nameof(CompactBreakpoint), typeof(double), typeof(IndustrialStepIndicator), new PropertyMetadata(640d, Changed));
    /// <summary>
    /// StepWidth 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>220d</c>。
    /// <para>StepWidth uses the metadata default <c>220d</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty StepWidthProperty = DependencyProperty.Register(nameof(StepWidth), typeof(double), typeof(IndustrialStepIndicator), new PropertyMetadata(220d, Changed));
    /// <summary>
    /// EffectiveOrientation 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>Orientation.Horizontal</c>。
    /// <para>EffectiveOrientation uses the metadata default <c>Orientation.Horizontal</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty EffectiveOrientationProperty = DependencyProperty.Register(nameof(EffectiveOrientation), typeof(Orientation), typeof(IndustrialStepIndicator), new PropertyMetadata(Orientation.Horizontal));
    /// <summary>
    /// StepCount 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>0</c>。
    /// <para>StepCount uses the metadata default <c>0</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty StepCountProperty = DependencyProperty.Register(nameof(StepCount), typeof(int), typeof(IndustrialStepIndicator), new PropertyMetadata(0));
    /// <summary>
    /// 供 IndustrialStepIndicator 的绑定和样式定位 SummaryText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStepIndicator.SummaryText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty SummaryTextProperty = DependencyProperty.Register(nameof(SummaryText), typeof(string), typeof(IndustrialStepIndicator), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialStepIndicator 的绑定和样式定位 StateDescription 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStepIndicator.StateDescription. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty StateDescriptionProperty = DependencyProperty.Register(nameof(StateDescription), typeof(string), typeof(IndustrialStepIndicator), new PropertyMetadata(""));
    /// <summary>
    /// State 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>IndustrialViewState.Empty</c>。
    /// <para>State uses the metadata default <c>IndustrialViewState.Empty</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(nameof(State), typeof(IndustrialViewState), typeof(IndustrialStepIndicator), new PropertyMetadata(IndustrialViewState.Empty));
    /// <summary>
    /// IsSourceValid 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>true</c>。
    /// <para>IsSourceValid uses the metadata default <c>true</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty IsSourceValidProperty = DependencyProperty.Register(nameof(IsSourceValid), typeof(bool), typeof(IndustrialStepIndicator), new PropertyMetadata(true));
    private Grid? _track; private ScrollViewer? _scroll;
    private readonly List<IndustrialStepItem> _cells = [];
    private Dictionary<string, IndustrialStepItem> _byId = new(StringComparer.Ordinal);
    private INotifyCollectionChanged? _observed;
    private bool _attached, _refreshing, _again; private int _generation, _queued, _templateEpoch, _layoutCount = -1; private Orientation _layoutOrientation;
    /// <summary>
    /// 建立 IndustrialStepIndicator 的初始状态，供工序步骤与进度使用。
    /// <para>Prepares the initial IndustrialStepIndicator state for process steps.</para>
    /// </summary>
    public IndustrialStepIndicator()
    {
        DefaultStyleKey = typeof(IndustrialStepIndicator);
        Loaded += (_, _) => { _attached = true; Observe(); Refresh(); };
        Unloaded += (_, _) => { _attached = false; _generation++; _queued = 0; Observe(); ClearOwned(_track); };
        SizeChanged += (_, _) => Refresh(); Refresh();
    }
    /// <summary>
    /// 允许页面通过 ItemsSource 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom items source content for the control template.</para>
    /// </summary>
    public object? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    /// <summary>
    /// 由 IndustrialStepIndicator 的绑定或样式提供 Orientation，本地赋值时注意依赖属性优先级。
    /// <para>Controls orientation on IndustrialStepIndicator. Local values take precedence over styles.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>value is not (Orientation.Horizontal or Orientation.Vertical)</c>。 / Rejected when a guard holds, including <c>value is not (Orientation.Horizontal or Orientation.Vertical)</c>.</exception>
    public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty); set { if (value is not (Orientation.Horizontal or Orientation.Vertical)) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(OrientationProperty, value); } }
    /// <summary>
    /// 决定紧凑布局的切换边界，按控件可用宽度判断。
    /// <para>Defines the compact layout threshold using available control width.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!double.IsFinite(value) || value &lt; 0</c>。 / Rejected when a guard holds, including <c>!double.IsFinite(value) || value &lt; 0</c>.</exception>
    public double CompactBreakpoint { get => (double)GetValue(CompactBreakpointProperty); set { if (!double.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(CompactBreakpointProperty, value); } }
    /// <summary>
    /// 由 IndustrialStepIndicator 的绑定或样式提供 StepWidth，本地赋值时注意依赖属性优先级。
    /// <para>Controls step width on IndustrialStepIndicator. Local values take precedence over styles.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!double.IsFinite(value) || value &lt; 160 || value &gt; 4096</c>。 / Rejected when a guard holds, including <c>!double.IsFinite(value) || value &lt; 160 || value &gt; 4096</c>.</exception>
    public double StepWidth { get => (double)GetValue(StepWidthProperty); set { if (!double.IsFinite(value) || value < 160 || value > 4096) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(StepWidthProperty, value); } }
    /// <summary>
    /// 由 IndustrialStepIndicator 的绑定或样式提供 EffectiveOrientation，本地赋值时注意依赖属性优先级。
    /// <para>Controls effective orientation on IndustrialStepIndicator. Local values take precedence over styles.</para>
    /// </summary>
    public Orientation EffectiveOrientation => (Orientation)GetValue(EffectiveOrientationProperty);
    /// <summary>
    /// 由 IndustrialStepIndicator 的绑定或样式提供 StepCount，本地赋值时注意依赖属性优先级。
    /// <para>Controls step count on IndustrialStepIndicator. Local values take precedence over styles.</para>
    /// </summary>
    public int StepCount => (int)GetValue(StepCountProperty);
    /// <summary>
    /// 呈现 IndustrialStepIndicator 的 Summary Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialStepIndicator summary text.</para>
    /// </summary>
    public string SummaryText => (string)GetValue(SummaryTextProperty);
    /// <summary>
    /// 呈现 IndustrialStepIndicator 的 State Description，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialStepIndicator state description.</para>
    /// </summary>
    public string StateDescription => (string)GetValue(StateDescriptionProperty);
    /// <summary>
    /// 当前生命周期或显示阶段，使用前核对是否发生转换。
    /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
    /// </summary>
    public IndustrialViewState State => (IndustrialViewState)GetValue(StateProperty);
    /// <summary>
    /// 控制 Is Source Valid 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is source valid behavior using the effective template value.</para>
    /// </summary>
    public bool IsSourceValid => (bool)GetValue(IsSourceValidProperty);
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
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
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new IndicatorPeer(this);
    private sealed class IndicatorPeer(IndustrialStepIndicator owner) : FrameworkElementAutomationPeer(owner)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialStepIndicator);
        /// <inheritdoc />
        /// <remarks>
        /// 为辅助技术补充名称以外的操作提示。
        /// <para>Provides assistive instructions beyond the control name.</para>
        /// </remarks>
        protected override string GetHelpTextCore() => owner.State == IndustrialViewState.Content ? owner.SummaryText : owner.StateDescription;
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
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? ControlsText.Get("StepIndicatorName") : base.GetNameCore();
    }
}
