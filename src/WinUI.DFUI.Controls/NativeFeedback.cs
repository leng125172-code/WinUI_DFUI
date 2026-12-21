// ============================================================================
// 文件名称 / File Name   : NativeFeedback.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 NativeFeedback 的界面状态和数据绑定。
//                          Coordinates view state and data binding for NativeFeedback in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 NativeFeedback。
//                          Map view data and interaction results to NativeFeedback.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 NativeFeedback 的界面状态和数据绑定。
/// <para>Opt-in native feedback behavior used by the industrial presets.</para>
/// </summary>
public static class NativeFeedback
{
    /// <summary>
    /// RefreshInfoBarTheme 的元数据默认值为 <c>false</c>，有效值变化时调用 OnRefreshChanged。
    /// <para>RefreshInfoBarTheme defaults to <c>false</c> in metadata. Effective changes invoke OnRefreshChanged.</para>
    /// </summary>
    public static readonly DependencyProperty RefreshInfoBarThemeProperty = DependencyProperty.RegisterAttached(
        "RefreshInfoBarTheme", typeof(bool), typeof(NativeFeedback), new PropertyMetadata(false, OnRefreshChanged));

    /// <summary>
    /// NativeFeedback 处理 Get Refresh Info Bar Theme 时使用 GetValue，结果受本次调用上下文约束。
    /// <para>Uses GetValue in the NativeFeedback path for get refresh info bar theme.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。不可为空。 / Target element that owns the attached value or behavior. Required.</param>
    /// <returns>满足 GetRefreshInfoBarTheme 判定条件时为真。 / True when the get refresh info bar theme condition holds.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static bool GetRefreshInfoBarTheme(InfoBar element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(RefreshInfoBarThemeProperty);
    }
    /// <summary>
    /// NativeFeedback 处理 Set Refresh Info Bar Theme 时使用 SetValue，结果受本次调用上下文约束。
    /// <para>Uses SetValue in the NativeFeedback path for set refresh info bar theme.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。不可为空。 / Target element that owns the attached value or behavior. Required.</param>
    /// <param name="value">传给 SetValue 的 bool 输入。 / bool input to SetValue.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static void SetRefreshInfoBarTheme(InfoBar element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(RefreshInfoBarThemeProperty, value);
    }
    private static void OnRefreshChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not InfoBar bar)
            throw new ArgumentException("RefreshInfoBarTheme applies to native InfoBar controls.");
        if ((bool)args.OldValue)
        {
            bar.Loaded -= OnLoaded;
            bar.ActualThemeChanged -= OnThemeChanged;
        }
        if ((bool)args.NewValue)
        {
            bar.Loaded += OnLoaded;
            bar.ActualThemeChanged += OnThemeChanged;
            Refresh(bar);
        }
    }
    private static void OnLoaded(object sender, RoutedEventArgs args) => Refresh((InfoBar)sender);
    private static void OnThemeChanged(FrameworkElement sender, object args) => Refresh((InfoBar)sender);
    private static void Refresh(InfoBar bar)
    {
        if (!bar.IsLoaded) return;
        bar.ApplyTemplate();
        string state = bar.Severity switch
        {
            InfoBarSeverity.Error => "Error",
            InfoBarSeverity.Warning => "Warning",
            InfoBarSeverity.Success => "Success",
            _ => "Informational"
        };
        // An off-tree theme change can leave the existing native severity setter's brush
        // in the old theme. Re-enter that group after attachment. No bound property,
        // resource brush, close/foreground state or application command is changed.
        VisualStateManager.GoToState(bar, state == "Informational" ? "Error" : "Informational", false);
        VisualStateManager.GoToState(bar, state, false);
    }
}
