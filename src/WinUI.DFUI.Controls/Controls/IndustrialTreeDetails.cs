// ============================================================================
// 文件名称 / File Name   : IndustrialTreeDetails.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 TreeDetails 的层级数据与节点选择。
//                          Coordinates hierarchies and node selection for TreeDetails in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 TreeDetails。
//                          Map view data and interaction results to TreeDetails.
// 关键约束 / Constraints : 展开状态与选中状态分别维护。
//                          Track expansion separately from selection.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 TreeDetails 的层级数据与节点选择。
/// <para>Native single-selection tree and application-owned detail content with responsive layout.</para>
/// </summary>
public class IndustrialTreeDetails : Control
{
    /// <summary>
    /// ItemsSource 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>ItemsSource uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(IndustrialTreeDetails), new PropertyMetadata(null));
    /// <summary>
    /// ItemTemplate 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>ItemTemplate uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(IndustrialTreeDetails), new PropertyMetadata(null));
    /// <summary>
    /// SelectedItem 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>SelectedItem uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(nameof(SelectedItem), typeof(object), typeof(IndustrialTreeDetails), new PropertyMetadata(null));
    /// <summary>
    /// Detail 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Detail uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty DetailProperty = DependencyProperty.Register(nameof(Detail), typeof(object), typeof(IndustrialTreeDetails), new PropertyMetadata(null));
    /// <summary>
    /// DetailTemplate 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>DetailTemplate uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty DetailTemplateProperty = DependencyProperty.Register(nameof(DetailTemplate), typeof(DataTemplate), typeof(IndustrialTreeDetails), new PropertyMetadata(null));
    /// <summary>
    /// Header 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Header uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(object), typeof(IndustrialTreeDetails), new PropertyMetadata(null));
    /// <summary>
    /// State 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>IndustrialViewState.Content</c>。
    /// <para>State uses the metadata default <c>IndustrialViewState.Content</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(nameof(State), typeof(IndustrialViewState), typeof(IndustrialTreeDetails), new PropertyMetadata(IndustrialViewState.Content));
    /// <summary>
    /// 供 IndustrialTreeDetails 的绑定和样式定位 Description 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialTreeDetails.Description. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(nameof(Description), typeof(string), typeof(IndustrialTreeDetails), new PropertyMetadata(""));
    /// <summary>
    /// RetryCommand 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>RetryCommand uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty RetryCommandProperty = DependencyProperty.Register(nameof(RetryCommand), typeof(object), typeof(IndustrialTreeDetails), new PropertyMetadata(null));
    /// <summary>
    /// IsCompact 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>IsCompact uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty IsCompactProperty = DependencyProperty.Register(nameof(IsCompact), typeof(bool), typeof(IndustrialTreeDetails), new PropertyMetadata(false));
    private TreeView? _tree;
    private IndustrialStateView? _state;
    private bool _attached;
    /// <summary>
    /// 建立 IndustrialTreeDetails 的初始状态，供层级数据与节点选择使用。
    /// <para>Prepares the initial IndustrialTreeDetails state for hierarchies and node selection.</para>
    /// </summary>
    public IndustrialTreeDetails()
    {
        DefaultStyleKey = typeof(IndustrialTreeDetails);
        Loaded += (_, _) => { _attached = true; Attach(); UpdateLayoutState(); };
        Unloaded += (_, _) => { _attached = false; Detach(_tree); };
        SizeChanged += (_, _) => UpdateLayoutState();
    }
    /// <summary>
    /// 允许页面通过 ItemsSource 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom items source content for the control template.</para>
    /// </summary>
    public object? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    /// <summary>
    /// 决定集合中每一项的视觉结构，模板的数据上下文为当前项。
    /// <para>Defines each item's visual structure using that item as the data context.</para>
    /// </summary>
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    /// <summary>
    /// 允许页面通过 SelectedItem 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom selected item content for the control template.</para>
    /// </summary>
    public object? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    /// <summary>
    /// 允许页面通过 Detail 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom detail content for the control template.</para>
    /// </summary>
    public object? Detail { get => GetValue(DetailProperty); set => SetValue(DetailProperty, value); }
    /// <summary>
    /// 由 IndustrialTreeDetails 的绑定或样式提供 DetailTemplate，本地赋值时注意依赖属性优先级。
    /// <para>Controls detail template on IndustrialTreeDetails. Local values take precedence over styles.</para>
    /// </summary>
    public DataTemplate? DetailTemplate { get => (DataTemplate?)GetValue(DetailTemplateProperty); set => SetValue(DetailTemplateProperty, value); }
    /// <summary>
    /// 允许页面通过 Header 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom header content for the control template.</para>
    /// </summary>
    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    /// <summary>
    /// 当前生命周期或显示阶段，使用前核对是否发生转换。
    /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
    /// </summary>
    public IndustrialViewState State { get => (IndustrialViewState)GetValue(StateProperty); set => SetValue(StateProperty, value); }
    /// <summary>
    /// 补充当前项目的上下文，供界面展示。
    /// <para>Additional context for the displayed item.</para>
    /// </summary>
    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    /// <summary>
    /// 将 Retry 交给绑定命令，触发前应检查能否执行。
    /// <para>Delegates retry to a bound command subject to execution availability.</para>
    /// </summary>
    public ICommand? RetryCommand { get => (ICommand?)GetValue(RetryCommandProperty); set => SetValue(RetryCommandProperty, value); }
    /// <summary>
    /// 控制 Is Compact 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is compact behavior using the effective template value.</para>
    /// </summary>
    public bool IsCompact => (bool)GetValue(IsCompactProperty);
    /// <summary>
    /// 在 IndustrialTreeDetails 的 Node Expanding 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Forwards the native expansion request on the UI thread; the consumer owns loading.</para>
    /// </summary>
    public event EventHandler<TreeViewExpandingEventArgs>? NodeExpanding;
    /// <summary>
    /// 在 IndustrialTreeDetails 的 Node Collapsed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Forwards native collapse on the UI thread; the consumer chooses cancellation policy.</para>
    /// </summary>
    public event EventHandler<TreeViewCollapsedEventArgs>? NodeCollapsed;
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        var previous = _tree; var state = _state; Detach(previous);
        base.OnApplyTemplate();
        _tree = GetTemplateChild("PART_Tree") as TreeView;
        _state = GetTemplateChild("PART_State") as IndustrialStateView;
        if (previous is not null && !ReferenceEquals(previous, _tree))
        {
            previous.ClearValue(TreeView.SelectedItemProperty);
            previous.ClearValue(TreeView.ItemsSourceProperty);
            previous.ClearValue(TreeView.ItemTemplateProperty);
            previous.IsEnabled = false;
        }
        if (state is not null && !ReferenceEquals(state, _state)) state.ClearValue(IndustrialStateView.RetryCommandProperty);
        Attach(); UpdateLayoutState();
    }
    private void Attach()
    {
        Detach(_tree);
        if (_tree is null || !_attached) return;
        _tree.Expanding += OnExpanding; _tree.Collapsed += OnCollapsed;
    }
    private void Detach(TreeView? tree)
    { if (tree is not null) { tree.Expanding -= OnExpanding; tree.Collapsed -= OnCollapsed; } }
    private void OnExpanding(TreeView sender, TreeViewExpandingEventArgs args)
    { if (_attached && IsLoaded && IsEnabled && State == IndustrialViewState.Content) NodeExpanding?.Invoke(this, args); }
    private void OnCollapsed(TreeView sender, TreeViewCollapsedEventArgs args)
    { if (_attached && IsLoaded && IsEnabled && State == IndustrialViewState.Content) NodeCollapsed?.Invoke(this, args); }
    private void UpdateLayoutState()
    {
        bool compact = ActualWidth > 0 && ActualWidth < 640;
        SetValue(IsCompactProperty, compact);
        VisualStateManager.GoToState(this, compact ? "LayoutCompact" : "LayoutWide", false);
    }
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new TreeDetailsPeer(this);
    private sealed class TreeDetailsPeer(IndustrialTreeDetails owner) : FrameworkElementAutomationPeer(owner)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialTreeDetails);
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
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? ControlsText.Get("TreeDetailsName") : base.GetNameCore();
    }
}
