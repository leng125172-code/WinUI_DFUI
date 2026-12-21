// ============================================================================
// 文件名称 / File Name   : IndustrialNavigationRailItem.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 NavigationRailItem 的页面导航与选中状态。
//                          Coordinates page navigation and selection for NavigationRailItem in Controls.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 NavigationRailItem。
//                          Map view data and interaction results to NavigationRailItem.
// 关键约束 / Constraints : 导航标识独立于显示名称，页面退出后停止响应旧事件。
//                          Keep navigation keys independent of labels and detach handlers on exit.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 NavigationRailItem 的页面导航与选中状态。
/// <para>Coordinates page navigation and selection for NavigationRailItem in Controls.</para>
/// </summary>
public class IndustrialNavigationRailItem : Button
{
    /// <summary>
    /// RouteKey 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>RouteKey uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty RouteKeyProperty = DependencyProperty.Register(
        nameof(RouteKey), typeof(string), typeof(IndustrialNavigationRailItem), new PropertyMetadata(null));

    /// <summary>
    /// 供 IndustrialNavigationRailItem 的绑定和样式定位 Glyph 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialNavigationRailItem.Glyph. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(
        nameof(Glyph), typeof(string), typeof(IndustrialNavigationRailItem), new PropertyMetadata(""));

    /// <summary>
    /// IconData 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>IconData uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty IconDataProperty = DependencyProperty.Register(
        nameof(IconData), typeof(Geometry), typeof(IndustrialNavigationRailItem),
        new PropertyMetadata(null, (sender, _) => ((IndustrialNavigationRailItem)sender).UpdateIconState()));

    /// <summary>
    /// 供 IndustrialNavigationRailItem 的绑定和样式定位 LabelAutomationId 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialNavigationRailItem.LabelAutomationId. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty LabelAutomationIdProperty = DependencyProperty.Register(
        nameof(LabelAutomationId), typeof(string), typeof(IndustrialNavigationRailItem), new PropertyMetadata(""));

    private bool _selected;
    private bool _expanded;

    /// <summary>
    /// 建立 IndustrialNavigationRailItem 的初始状态，供页面导航与选中状态使用。
    /// <para>Prepares the initial IndustrialNavigationRailItem state for page navigation and selection.</para>
    /// </summary>
    public IndustrialNavigationRailItem() => DefaultStyleKey = typeof(IndustrialNavigationRailItem);

    /// <summary>
    /// 由 IndustrialNavigationRailItem 的绑定或样式提供 RouteKey，本地赋值时注意依赖属性优先级。
    /// <para>Controls route key on IndustrialNavigationRailItem. Local values take precedence over styles.</para>
    /// </summary>
    public string? RouteKey { get => (string?)GetValue(RouteKeyProperty); set => SetValue(RouteKeyProperty, value); }
    /// <summary>
    /// 由 IndustrialNavigationRailItem 的绑定或样式提供 Glyph，本地赋值时注意依赖属性优先级。
    /// <para>Controls glyph on IndustrialNavigationRailItem. Local values take precedence over styles.</para>
    /// </summary>
    public string Glyph { get => (string)GetValue(GlyphProperty); set => SetValue(GlyphProperty, value); }
    /// <summary>
    /// 由 IndustrialNavigationRailItem 的绑定或样式提供 IconData，本地赋值时注意依赖属性优先级。
    /// <para>Controls icon data on IndustrialNavigationRailItem. Local values take precedence over styles.</para>
    /// </summary>
    public Geometry? IconData { get => (Geometry?)GetValue(IconDataProperty); set => SetValue(IconDataProperty, value); }
    /// <summary>
    /// 由 IndustrialNavigationRailItem 的绑定或样式提供 LabelAutomationId，本地赋值时注意依赖属性优先级。
    /// <para>Controls label automation id on IndustrialNavigationRailItem. Local values take precedence over styles.</para>
    /// </summary>
    public string LabelAutomationId { get => (string)GetValue(LabelAutomationIdProperty); set => SetValue(LabelAutomationIdProperty, value); }

    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateIconState();
        UpdateStates();
    }

    internal void Update(bool selected, bool expanded)
    {
        _selected = selected;
        _expanded = expanded;
        UpdateStates();
    }

    private void UpdateIconState() =>
        VisualStateManager.GoToState(this, IconData is null ? "GlyphIcon" : "GeometryIcon", false);

    private void UpdateStates()
    {
        VisualStateManager.GoToState(this, _selected ? "Selected" : "Unselected", false);
        VisualStateManager.GoToState(this, _expanded ? "Expanded" : "Compact", false);
    }
}
