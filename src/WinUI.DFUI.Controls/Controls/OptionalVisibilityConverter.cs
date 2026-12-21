// ============================================================================
// 文件名称 / File Name   : OptionalVisibilityConverter.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 OptionalVisibilityConverter 的界面状态和数据绑定。
//                          Coordinates view state and data binding for OptionalVisibilityConverter in Controls.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 OptionalVisibilityConverter。
//                          Map view data and interaction results to OptionalVisibilityConverter.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace WinUI.DFUI.Controls;

internal sealed class OptionalVisibilityConverter : IValueConverter
{
    /// <summary>
    /// OptionalVisibilityConverter 处理 Convert 时使用 IsNullOrWhiteSpace，结果受本次调用上下文约束。
    /// <para>Uses IsNullOrWhiteSpace in the OptionalVisibilityConverter path for convert.</para>
    /// </summary>
    /// <param name="value">传给 Convert 的 object 输入。 / object input to Convert.</param>
    /// <param name="targetType">传给 Convert 的 Type 输入。 / Type input to Convert.</param>
    /// <param name="parameter">传给 Convert 的 object 输入。 / object input to Convert.</param>
    /// <param name="language">传给 Convert 的 string 输入。 / string input to Convert.</param>
    /// <returns>供调用方继续处理的 object 结果。 / object result for the caller of convert.</returns>
    public object Convert(object value, Type targetType, object parameter, string language) =>
        (value is true || (value is string text && !string.IsNullOrWhiteSpace(text)))
            ? Visibility.Visible
            : Visibility.Collapsed;

    /// <summary>
    /// 为 OptionalVisibilityConverter 约定 Convert Back 的调用边界，依据组件调用与数据传递的当前状态处理。
    /// <para>Defines the convert back operation for component calls and data flow within OptionalVisibilityConverter.</para>
    /// </summary>
    /// <param name="value">传给 ConvertBack 的 object 输入。 / object input to ConvertBack.</param>
    /// <param name="targetType">传给 ConvertBack 的 Type 输入。 / Type input to ConvertBack.</param>
    /// <param name="parameter">传给 ConvertBack 的 object 输入。 / object input to ConvertBack.</param>
    /// <param name="language">传给 ConvertBack 的 string 输入。 / string input to ConvertBack.</param>
    /// <returns>供调用方继续处理的 object 结果。 / object result for the caller of convert back.</returns>
    /// <exception cref="NotSupportedException">当前状态无法完成 ConvertBack 所要求的操作。 / The current state prevents completion of convert back.</exception>
    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException("Optional control visibility is a one-way binding.");
}
