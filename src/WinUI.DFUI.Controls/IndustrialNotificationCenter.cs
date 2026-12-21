// ============================================================================
// 文件名称 / File Name   : IndustrialNotificationCenter.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 NotificationCenter 的通知分发与显示。
//                          Coordinates notification delivery and display for NotificationCenter in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 NotificationCenter。
//                          Map view data and interaction results to NotificationCenter.
// 关键约束 / Constraints : 区分入队、显示与用户处理三个阶段。
//                          Distinguish admission, display and operator action.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Localization;
using Windows.Foundation;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 NotificationCenter 的通知分发与显示。
/// <para>Coordinates notification delivery and display for NotificationCenter in Controls.</para>
/// </summary>
public class IndustrialNotificationCenter : Control
{
    /// <summary>
    /// WindowContext 的元数据默认值为 <c>null</c>，有效值变化时调用 OnContextChanged。
    /// <para>WindowContext defaults to <c>null</c> in metadata. Effective changes invoke OnContextChanged.</para>
    /// </summary>
    public static readonly DependencyProperty WindowContextProperty = DependencyProperty.Register(nameof(WindowContext),
        typeof(object), typeof(IndustrialNotificationCenter), new PropertyMetadata(null, OnContextChanged));
    /// <summary>
    /// IncludeHistory 的元数据默认值为 <c>true</c>，有效值变化时调用 OnContextChanged。
    /// <para>IncludeHistory defaults to <c>true</c> in metadata. Effective changes invoke OnContextChanged.</para>
    /// </summary>
    public static readonly DependencyProperty IncludeHistoryProperty = DependencyProperty.Register(nameof(IncludeHistory),
        typeof(bool), typeof(IndustrialNotificationCenter), new PropertyMetadata(true, OnContextChanged));
    /// <summary>
    /// ItemsSource 的元数据默认值为 <c>null</c>，有效值变化时调用 OnContextChanged。
    /// <para>ItemsSource defaults to <c>null</c> in metadata. Effective changes invoke OnContextChanged.</para>
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource),
        typeof(object), typeof(IndustrialNotificationCenter), new PropertyMetadata(null, OnContextChanged));
    /// <summary>
    /// PresentedItems 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>PresentedItems uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty PresentedItemsProperty = DependencyProperty.Register(nameof(PresentedItems),
        typeof(object), typeof(IndustrialNotificationCenter), new PropertyMetadata(null));
    /// <summary>
    /// ItemTemplate 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>ItemTemplate uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(nameof(ItemTemplate),
        typeof(DataTemplate), typeof(IndustrialNotificationCenter), new PropertyMetadata(null));
    private readonly ObservableCollection<DfuiNotificationSnapshot> _items = [];
    private IDfuiNotificationWindow? _scope;
    private ListView? _list;
    private readonly LocalizedControlDefault _listName = new(AutomationProperties.NameProperty);
    internal IDfuiNotificationWindow? ActiveContext => _scope ?? WindowContext ?? DfuiNotifications.FindWindowContext(this);

    /// <summary>
    /// 建立 IndustrialNotificationCenter 的初始状态，供通知分发与显示使用。
    /// <para>Prepares the initial IndustrialNotificationCenter state for notification delivery and display.</para>
    /// </summary>
    public IndustrialNotificationCenter()
    {
        DefaultStyleKey = typeof(IndustrialNotificationCenter);
        SetValue(PresentedItemsProperty, _items);
        Loaded += (_, _) => Attach();
        Unloaded += (_, _) => Detach();
    }
    /// <summary>
    /// 由 IndustrialNotificationCenter 的绑定或样式提供 WindowContext，本地赋值时注意依赖属性优先级。
    /// <para>Controls window context on IndustrialNotificationCenter. Local values take precedence over styles.</para>
    /// </summary>
    public IDfuiNotificationWindow? WindowContext { get => (IDfuiNotificationWindow?)GetValue(WindowContextProperty); set => SetValue(WindowContextProperty, value); }
    /// <summary>
    /// 控制 Include History 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the include history behavior using the effective template value.</para>
    /// </summary>
    public bool IncludeHistory { get => (bool)GetValue(IncludeHistoryProperty); set => SetValue(IncludeHistoryProperty, value); }
    /// <summary>
    /// 允许页面通过 ItemsSource 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom items source content for the control template.</para>
    /// </summary>
    public object? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    /// <summary>
    /// 允许页面通过 PresentedItems 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom presented items content for the control template.</para>
    /// </summary>
    public object? PresentedItems => GetValue(PresentedItemsProperty);
    /// <summary>
    /// 决定集合中每一项的视觉结构，模板的数据上下文为当前项。
    /// <para>Defines each item's visual structure using that item as the data context.</para>
    /// </summary>
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _list = GetTemplateChild("PART_List") as ListView;
        UpdateListName();
    }
    private void UpdateListName()
    {
        if (_list is not null) _listName.Apply(_list, string.IsNullOrEmpty(AutomationProperties.GetName(this))
            ? ControlsText.Get("NotificationCenterName") : AutomationProperties.GetName(this));
    }
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new NotificationCenterPeer(this);
    private sealed class NotificationCenterPeer(IndustrialNotificationCenter center) : FrameworkElementAutomationPeer(center)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialNotificationCenter);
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
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(center)) ? ControlsText.Get("NotificationCenterName") : base.GetNameCore();
    }
    private static void OnContextChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var center = (IndustrialNotificationCenter)sender;
        if (center.IsLoaded) center.Attach();
        else center.SetValue(PresentedItemsProperty, center.ItemsSource ?? center._items);
    }
    private void Attach()
    {
        Detach();
        UpdateListName();
        if (ItemsSource is not null) return;
        _scope = WindowContext ?? DfuiNotifications.FindWindowContext(this);
        if (_scope is null) return;
        _scope.Changed += OnChanged;
        Refresh();
    }
    private void Detach()
    {
        if (_scope is not null) _scope.Changed -= OnChanged;
        _scope = null;
        _items.Clear();
        SetValue(PresentedItemsProperty, ItemsSource ?? _items);
    }
    private void OnChanged(object? sender, EventArgs args) => Refresh();
    private void Refresh()
    {
        UpdateListName();
        if (_scope is null) return;
        var snapshots = _scope.GetSnapshots().Where(item => IncludeHistory || item.IsOpen).ToArray();
        var ids = snapshots.Select(item => item.Id).ToHashSet();
        for (int index = _items.Count - 1; index >= 0; index--)
            if (!ids.Contains(_items[index].Id)) _items.RemoveAt(index);
        foreach (var snapshot in snapshots)
        {
            int index = -1;
            for (int i = 0; i < _items.Count; i++) if (_items[i].Id == snapshot.Id) { index = i; break; }
            if (index < 0) _items.Insert(0, snapshot);
            else if (_items[index].Revision != snapshot.Revision) _items[index] = snapshot;
        }
    }
}
