// ============================================================================
// 文件名称 / File Name   : IDfuiTrendStore.cs
// 项目/模块 / Module      : WinUI.DFUI.Trends
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiTrendStore.cs 拆分 / Extracted from DfuiTrendStore.cs
// 功能说明 / Description : 处理 TrendStore 中的时间序列与趋势曲线。
//                          Handles time series and trend plots in TrendStore.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Trends 内协调调用方和 TrendStore 的数据边界。
//                          Coordinates data exchanged with TrendStore in Trends.
// 关键约束 / Constraints : 区分缺失样本和零值，保留采样顺序。
//                          Preserve sample order and distinguish missing readings from zero.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml.Data;
namespace WinUI.DFUI.Trends;

/// <summary>
/// 处理 TrendStore 中的时间序列与趋势曲线。
/// <para>Handles time series and trend plots in TrendStore.</para>
/// </summary>
public interface IDfuiTrendStore
{
    /// <summary>
    /// 为 IDfuiTrendStore 约定 Write 的调用边界，依据时间序列与趋势曲线的当前状态处理。
    /// <para>Defines the write operation for time series and trend plots within IDfuiTrendStore.</para>
    /// </summary>
    /// <param name="key">传给 Write 的 string 输入。 / string input to Write.</param>
    /// <param name="timestamp">传给 Write 的 DateTimeOffset 输入。 / DateTimeOffset input to Write.</param>
    /// <param name="value">传给 Write 的 double? 输入。 / double? input to Write.</param>
    /// <returns>供调用方继续处理的 DfuiTrendWriteStatus 结果。 / DfuiTrendWriteStatus result for the caller of write.</returns>
    DfuiTrendWriteStatus Write(string key,DateTimeOffset timestamp,double? value);
    /// <summary>
    /// 为 IDfuiTrendStore 约定 Read 的调用边界，依据时间序列与趋势曲线的当前状态处理。
    /// <para>Defines the read operation for time series and trend plots within IDfuiTrendStore.</para>
    /// </summary>
    /// <param name="key">传给 Read 的 string 输入。 / string input to Read.</param>
    /// <param name="from">传给 Read 的 DateTimeOffset 输入。 / DateTimeOffset input to Read.</param>
    /// <param name="to">传给 Read 的 DateTimeOffset 输入。 / DateTimeOffset input to Read.</param>
    /// <returns>供调用方继续处理的 DfuiTrendSnapshot 结果。 / DfuiTrendSnapshot result for the caller of read.</returns>
    DfuiTrendSnapshot Read(string key,DateTimeOffset from,DateTimeOffset to);
    /// <summary>
    /// 为 IDfuiTrendStore 约定 Read Recent 的调用边界，依据时间序列与趋势曲线的当前状态处理。
    /// <para>Defines the read recent operation for time series and trend plots within IDfuiTrendStore.</para>
    /// </summary>
    /// <param name="key">传给 ReadRecent 的 string 输入。 / string input to ReadRecent.</param>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <returns>供调用方继续处理的 DfuiTrendSnapshot 结果。 / DfuiTrendSnapshot result for the caller of read recent.</returns>
    DfuiTrendSnapshot ReadRecent(string key,TimeSpan window);
}
