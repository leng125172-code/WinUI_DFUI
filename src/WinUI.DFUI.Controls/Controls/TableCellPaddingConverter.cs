// ============================================================================
// 文件名称 / File Name   : TableCellPaddingConverter.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 TableCellPaddingConverter 的表格列与行数据。
//                          Coordinates table columns and rows for TableCellPaddingConverter in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 TableCellPaddingConverter。
//                          Map view data and interaction results to TableCellPaddingConverter.
// 关键约束 / Constraints : 显示顺序可能变化，定位数据时使用行或列标识。
//                          Use stable row or column identities across presentation order changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace WinUI.DFUI.Controls;

// Keep content space available at the column model's supported 24-DIP minimum.
internal sealed class TableCellPaddingConverter : IValueConverter
{
    internal static readonly TableCellPaddingConverter Instance = new();
    /// <summary>
    /// TableCellPaddingConverter 处理 Convert 时使用 Thickness，结果受本次调用上下文约束。
    /// <para>Uses Thickness in the TableCellPaddingConverter path for convert.</para>
    /// </summary>
    /// <param name="value">传给 Convert 的 object 输入。 / object input to Convert.</param>
    /// <param name="targetType">传给 Convert 的 Type 输入。 / Type input to Convert.</param>
    /// <param name="parameter">传给 Convert 的 object 输入。 / object input to Convert.</param>
    /// <param name="language">传给 Convert 的 string 输入。 / string input to Convert.</param>
    /// <returns>供调用方继续处理的 object 结果。 / object result for the caller of convert.</returns>
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        double inset = value is double width && width < 48 ? 4 : 12;
        return new Thickness(inset, 8, inset, 8);
    }
    /// <summary>
    /// 为 TableCellPaddingConverter 约定 Convert Back 的调用边界，依据表格列与行数据的当前状态处理。
    /// <para>Defines the convert back operation for table columns and rows within TableCellPaddingConverter.</para>
    /// </summary>
    /// <param name="value">传给 ConvertBack 的 object 输入。 / object input to ConvertBack.</param>
    /// <param name="targetType">传给 ConvertBack 的 Type 输入。 / Type input to ConvertBack.</param>
    /// <param name="parameter">传给 ConvertBack 的 object 输入。 / object input to ConvertBack.</param>
    /// <param name="language">传给 ConvertBack 的 string 输入。 / string input to ConvertBack.</param>
    /// <returns>供调用方继续处理的 object 结果。 / object result for the caller of convert back.</returns>
    /// <exception cref="NotSupportedException">当前状态无法完成 ConvertBack 所要求的操作。 / The current state prevents completion of convert back.</exception>
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}
