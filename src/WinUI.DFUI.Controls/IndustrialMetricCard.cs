// ============================================================================
// 文件名称 / File Name   : IndustrialMetricCard.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 MetricCard 的生产指标与单位。
//                          Coordinates metric values and units for MetricCard in Controls.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 MetricCard。
//                          Map view data and interaction results to MetricCard.
// 关键约束 / Constraints : 数值和单位应同步显示，缺失读数不得显示成零。
//                          Present units with values and avoid treating missing readings as zero.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 MetricCard 的生产指标与单位。
/// <para>Sharp industrial KPI/telemetry metric card with optional technical index code, unit label, and semantic accent bar.</para>
/// </summary>
public class IndustrialMetricCard : Control
{
    /// <summary>
    /// 供 IndustrialMetricCard 的绑定和样式定位 Title 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialMetricCard.Title. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(IndustrialMetricCard), new PropertyMetadata(""));

    /// <summary>
    /// 供 IndustrialMetricCard 的绑定和样式定位 IndexTag 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialMetricCard.IndexTag. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty IndexTagProperty = DependencyProperty.Register(
        nameof(IndexTag), typeof(string), typeof(IndustrialMetricCard), new PropertyMetadata(""));

    /// <summary>
    /// 供 IndustrialMetricCard 的绑定和样式定位 Value 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialMetricCard.Value. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(string), typeof(IndustrialMetricCard), new PropertyMetadata("—"));

    /// <summary>
    /// 供 IndustrialMetricCard 的绑定和样式定位 Unit 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialMetricCard.Unit. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty UnitProperty = DependencyProperty.Register(
        nameof(Unit), typeof(string), typeof(IndustrialMetricCard), new PropertyMetadata(""));

    /// <summary>
    /// 供 IndustrialMetricCard 的绑定和样式定位 Subtitle 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialMetricCard.Subtitle. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(
        nameof(Subtitle), typeof(string), typeof(IndustrialMetricCard), new PropertyMetadata(""));

    /// <summary>
    /// 供 IndustrialMetricCard 的绑定和样式定位 ValueAutomationId 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialMetricCard.ValueAutomationId. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty ValueAutomationIdProperty = DependencyProperty.Register(
        nameof(ValueAutomationId), typeof(string), typeof(IndustrialMetricCard), new PropertyMetadata(""));

    /// <summary>
    /// ShowAccent 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>ShowAccent uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ShowAccentProperty = DependencyProperty.Register(
        nameof(ShowAccent), typeof(bool), typeof(IndustrialMetricCard), new PropertyMetadata(false));

    /// <summary>
    /// Status 的元数据默认值为 <c>IndustrialStatus.Neutral</c>，有效值变化时调用 OnStatusChanged。
    /// <para>Status defaults to <c>IndustrialStatus.Neutral</c> in metadata. Effective changes invoke OnStatusChanged.</para>
    /// </summary>
    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
        nameof(Status), typeof(IndustrialStatus), typeof(IndustrialMetricCard), new PropertyMetadata(IndustrialStatus.Neutral, OnStatusChanged));

    /// <summary>
    /// 建立 IndustrialMetricCard 的初始状态，供生产指标与单位使用。
    /// <para>Prepares the initial IndustrialMetricCard state for metric values and units.</para>
    /// </summary>
    public IndustrialMetricCard() => DefaultStyleKey = typeof(IndustrialMetricCard);

    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>
    /// 由 IndustrialMetricCard 的绑定或样式提供 IndexTag，本地赋值时注意依赖属性优先级。
    /// <para>Controls index tag on IndustrialMetricCard. Local values take precedence over styles.</para>
    /// </summary>
    public string IndexTag { get => (string)GetValue(IndexTagProperty); set => SetValue(IndexTagProperty, value); }
    /// <summary>
    /// 由 IndustrialMetricCard 的绑定或样式提供 Value，本地赋值时注意依赖属性优先级。
    /// <para>Controls value on IndustrialMetricCard. Local values take precedence over styles.</para>
    /// </summary>
    public string Value { get => (string)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    /// <summary>
    /// 与显示数值对应的计量单位，换算时应同步更新。
    /// <para>Measurement unit associated with the displayed value.</para>
    /// </summary>
    public string Unit { get => (string)GetValue(UnitProperty); set => SetValue(UnitProperty, value); }
    /// <summary>
    /// 由 IndustrialMetricCard 的绑定或样式提供 Subtitle，本地赋值时注意依赖属性优先级。
    /// <para>Controls subtitle on IndustrialMetricCard. Local values take precedence over styles.</para>
    /// </summary>
    public string Subtitle { get => (string)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    /// <summary>
    /// 由 IndustrialMetricCard 的绑定或样式提供 ValueAutomationId，本地赋值时注意依赖属性优先级。
    /// <para>Controls value automation id on IndustrialMetricCard. Local values take precedence over styles.</para>
    /// </summary>
    public string ValueAutomationId { get => (string)GetValue(ValueAutomationIdProperty); set => SetValue(ValueAutomationIdProperty, value); }
    /// <summary>
    /// 控制 Show Accent 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the show accent behavior using the effective template value.</para>
    /// </summary>
    public bool ShowAccent { get => (bool)GetValue(ShowAccentProperty); set => SetValue(ShowAccentProperty, value); }
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public IndustrialStatus Status { get => (IndustrialStatus)GetValue(StatusProperty); set => SetValue(StatusProperty, value); }

    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateStatusState();
    }

    private static void OnStatusChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((IndustrialMetricCard)sender).UpdateStatusState();

    private void UpdateStatusState()
    {
        string state = Status switch
        {
            IndustrialStatus.Ready => "StatusReady",
            IndustrialStatus.Attention => "StatusAttention",
            IndustrialStatus.Fault => "StatusFault",
            _ => "StatusNeutral"
        };
        VisualStateManager.GoToState(this, state, useTransitions: false);
    }
}
