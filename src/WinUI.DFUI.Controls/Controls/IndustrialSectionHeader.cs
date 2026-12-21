// ============================================================================
// 文件名称 / File Name   : IndustrialSectionHeader.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 SectionHeader 的界面状态和数据绑定。
//                          Coordinates view state and data binding for SectionHeader in Controls.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 SectionHeader。
//                          Map view data and interaction results to SectionHeader.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 SectionHeader 的界面状态和数据绑定。
/// <para>Endfield-inspired industrial section header with diagonal arrow tag, uppercase code, CMY calibration strip, micro-dot matrix, bold display heading, and optional trailing actions.</para>
/// </summary>
[ContentProperty(Name = nameof(Actions))]
public class IndustrialSectionHeader : Control
{
    /// <summary>
    /// 供 IndustrialSectionHeader 的绑定和样式定位 Eyebrow 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialSectionHeader.Eyebrow. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty EyebrowProperty = DependencyProperty.Register(
        nameof(Eyebrow), typeof(string), typeof(IndustrialSectionHeader), new PropertyMetadata(""));

    /// <summary>
    /// 供 IndustrialSectionHeader 的绑定和样式定位 Code 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialSectionHeader.Code. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty CodeProperty = DependencyProperty.Register(
        nameof(Code), typeof(string), typeof(IndustrialSectionHeader), new PropertyMetadata("SECTION"));

    /// <summary>
    /// 供 IndustrialSectionHeader 的绑定和样式定位 Title 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialSectionHeader.Title. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(IndustrialSectionHeader), new PropertyMetadata(""));

    /// <summary>
    /// 供 IndustrialSectionHeader 的绑定和样式定位 Subtitle 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialSectionHeader.Subtitle. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(
        nameof(Subtitle), typeof(string), typeof(IndustrialSectionHeader), new PropertyMetadata(""));

    /// <summary>
    /// 供 IndustrialSectionHeader 的绑定和样式定位 TitleAutomationId 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialSectionHeader.TitleAutomationId. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty TitleAutomationIdProperty = DependencyProperty.Register(
        nameof(TitleAutomationId), typeof(string), typeof(IndustrialSectionHeader), new PropertyMetadata(""));

    /// <summary>
    /// ShowCalibrationMarks 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>true</c>。
    /// <para>ShowCalibrationMarks uses the metadata default <c>true</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ShowCalibrationMarksProperty = DependencyProperty.Register(
        nameof(ShowCalibrationMarks), typeof(bool), typeof(IndustrialSectionHeader), new PropertyMetadata(true));

    /// <summary>
    /// Actions 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Actions uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ActionsProperty = DependencyProperty.Register(
        nameof(Actions), typeof(object), typeof(IndustrialSectionHeader), new PropertyMetadata(null));

    /// <summary>
    /// 建立 IndustrialSectionHeader 的初始状态，供组件调用与数据传递使用。
    /// <para>Prepares the initial IndustrialSectionHeader state for component calls and data flow.</para>
    /// </summary>
    public IndustrialSectionHeader() => DefaultStyleKey = typeof(IndustrialSectionHeader);

    /// <summary>
    /// 由 IndustrialSectionHeader 的绑定或样式提供 Eyebrow，本地赋值时注意依赖属性优先级。
    /// <para>Controls eyebrow on IndustrialSectionHeader. Local values take precedence over styles.</para>
    /// </summary>
    public string Eyebrow { get => (string)GetValue(EyebrowProperty); set => SetValue(EyebrowProperty, value); }
    /// <summary>
    /// 由 IndustrialSectionHeader 的绑定或样式提供 Code，本地赋值时注意依赖属性优先级。
    /// <para>Controls code on IndustrialSectionHeader. Local values take precedence over styles.</para>
    /// </summary>
    public string Code { get => (string)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>
    /// 由 IndustrialSectionHeader 的绑定或样式提供 Subtitle，本地赋值时注意依赖属性优先级。
    /// <para>Controls subtitle on IndustrialSectionHeader. Local values take precedence over styles.</para>
    /// </summary>
    public string Subtitle { get => (string)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    /// <summary>
    /// 由 IndustrialSectionHeader 的绑定或样式提供 TitleAutomationId，本地赋值时注意依赖属性优先级。
    /// <para>Controls title automation id on IndustrialSectionHeader. Local values take precedence over styles.</para>
    /// </summary>
    public string TitleAutomationId { get => (string)GetValue(TitleAutomationIdProperty); set => SetValue(TitleAutomationIdProperty, value); }
    /// <summary>
    /// 控制 Show Calibration Marks 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the show calibration marks behavior using the effective template value.</para>
    /// </summary>
    public bool ShowCalibrationMarks { get => (bool)GetValue(ShowCalibrationMarksProperty); set => SetValue(ShowCalibrationMarksProperty, value); }
    /// <summary>
    /// 允许页面通过 Actions 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom actions content for the control template.</para>
    /// </summary>
    public object? Actions { get => GetValue(ActionsProperty); set => SetValue(ActionsProperty, value); }
}
