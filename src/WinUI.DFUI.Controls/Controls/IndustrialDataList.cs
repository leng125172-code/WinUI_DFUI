// ============================================================================
// 文件名称 / File Name   : IndustrialDataList.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 DataList 的列表数据与选择。
//                          Coordinates list data and selection for DataList in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 DataList。
//                          Map view data and interaction results to DataList.
// 关键约束 / Constraints : 刷新集合后重新核对选中项，避免沿用失效下标。
//                          Recheck selection after collection changes instead of reusing stale indices.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 DataList 的列表数据与选择。
/// <para>A templated, single-selection native list with consumer-owned data and loading state. Give it a finite viewport.</para>
/// </summary>
public class IndustrialDataList : Control
{
    /// <summary>
    /// ItemsSource 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>ItemsSource uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(IndustrialDataList), new PropertyMetadata(null));
    /// <summary>
    /// ItemTemplate 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>ItemTemplate uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(IndustrialDataList), new PropertyMetadata(null));
    /// <summary>
    /// SelectedItem 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>SelectedItem uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(nameof(SelectedItem), typeof(object), typeof(IndustrialDataList), new PropertyMetadata(null));
    /// <summary>
    /// State 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>IndustrialViewState.Empty</c>。
    /// <para>State uses the metadata default <c>IndustrialViewState.Empty</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(nameof(State), typeof(IndustrialViewState), typeof(IndustrialDataList), new PropertyMetadata(IndustrialViewState.Empty));
    /// <summary>
    /// 供 IndustrialDataList 的绑定和样式定位 Description 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialDataList.Description. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(nameof(Description), typeof(string), typeof(IndustrialDataList), new PropertyMetadata(""));
    /// <summary>
    /// RetryCommand 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>RetryCommand uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty RetryCommandProperty = DependencyProperty.Register(nameof(RetryCommand), typeof(object), typeof(IndustrialDataList), new PropertyMetadata(null));
    /// <summary>
    /// Header 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Header uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(object), typeof(IndustrialDataList), new PropertyMetadata(null));
    /// <summary>
    /// Footer 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Footer uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(nameof(Footer), typeof(object), typeof(IndustrialDataList), new PropertyMetadata(null));
    private ListViewBase? _list;
    private IndustrialStateView? _stateView;
    private bool _attached;
    /// <summary>
    /// 建立 IndustrialDataList 的初始状态，供列表数据与选择使用。
    /// <para>Prepares the initial IndustrialDataList state for list data and selection.</para>
    /// </summary>
    public IndustrialDataList()
    {
        DefaultStyleKey = typeof(IndustrialDataList);
        Loaded += (_, _) => { _attached = true; Attach(); };
        Unloaded += (_, _) => { _attached = false; if (_list is not null) _list.ItemClick -= OnItemClick; };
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
    /// 允许页面通过 Header 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom header content for the control template.</para>
    /// </summary>
    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    /// <summary>
    /// 允许页面通过 Footer 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom footer content for the control template.</para>
    /// </summary>
    public object? Footer { get => GetValue(FooterProperty); set => SetValue(FooterProperty, value); }
    /// <summary>
    /// 在 IndustrialDataList 的 Item Invoked 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Raised on the owning UI thread when a native row is activated in content state.</para>
    /// </summary>
    public event EventHandler<object>? ItemInvoked;
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        var previous = _list; var state = _stateView;
        if (previous is not null) previous.ItemClick -= OnItemClick;
        base.OnApplyTemplate();
        _list = GetTemplateChild("PART_List") as ListViewBase;
        _stateView = GetTemplateChild("PART_State") as IndustrialStateView;
        if (previous is not null && !ReferenceEquals(previous, _list))
        {
            // Remove the two-way selection link before clearing the source.
            previous.ClearValue(ListView.SelectedItemProperty);
            previous.ClearValue(ListView.ItemsSourceProperty);
            previous.ClearValue(ListView.ItemTemplateProperty);
            previous.IsEnabled = false;
        }
        if (state is not null && !ReferenceEquals(state, _stateView)) state.ClearValue(IndustrialStateView.RetryCommandProperty);
        Attach();
    }
    private void Attach()
    {
        if (_list is null) return;
        _list.ItemClick -= OnItemClick;
        if (_attached) _list.ItemClick += OnItemClick;
    }
    private void OnItemClick(object sender, ItemClickEventArgs args)
    {
        if (_attached && IsLoaded && IsEnabled && State == IndustrialViewState.Content) ItemInvoked?.Invoke(this, args.ClickedItem);
    }
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new DataListPeer(this);
    private sealed class DataListPeer(IndustrialDataList owner) : FrameworkElementAutomationPeer(owner)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialDataList);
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
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? ControlsText.Get("DataListName") : base.GetNameCore();
    }
}
