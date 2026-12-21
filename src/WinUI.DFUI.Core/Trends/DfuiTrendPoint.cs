// ============================================================================
// 文件名称 / File Name   : DfuiTrendPoint.cs
// 项目/模块 / Module      : WinUI.DFUI.Trends
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiTrendStore.cs 拆分 / Extracted from DfuiTrendStore.cs
// 功能说明 / Description : 为 DfuiTrendStore 提供 ToString 操作，调用范围由 DfuiTrendPoint 限定。
//                          Provides ToString operations for DfuiTrendStore through DfuiTrendPoint.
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
/// 在 TrendStore 中隔离 DfuiTrendPoint 的时间序列与趋势曲线。
/// <para>Isolates time series and trend plots for DfuiTrendPoint within TrendStore.</para>
/// </summary>
[Bindable]
public sealed class DfuiTrendPoint
{
    internal DfuiTrendPoint(long sequence,DateTimeOffset timestamp,double? value){Sequence=sequence;Timestamp=timestamp;Value=value;}
    /// <summary>
    /// 供同一来源的记录排序使用，不能跨独立会话推定先后关系。
    /// <para>Orders records within one source without imposing order across unrelated sessions.</para>
    /// </summary>
    public long Sequence { get; }
    /// <summary>
    /// 供 DfuiTrendPoint 处理时间序列与趋势曲线时使用的 Timestamp，按 DateTimeOffset 契约传递。
    /// <para>Carries timestamp as DateTimeOffset for time series and trend plots in DfuiTrendPoint.</para>
    /// </summary>
    public DateTimeOffset Timestamp { get; }
    /// <summary>
    /// 供 DfuiTrendPoint 处理时间序列与趋势曲线时使用的 Value，按 double? 契约传递。
    /// <para>Carries value as double? for time series and trend plots in DfuiTrendPoint.</para>
    /// </summary>
    public double? Value { get; }
    /// <inheritdoc />
    /// <remarks>
    /// 生成 DfuiTrendPoint 的文本表示，不用作稳定的序列化协议。
    /// <para>Formats DfuiTrendPoint for display without defining a persistence format.</para>
    /// </remarks>
    public override string ToString()=>$"#{Sequence} {Timestamp:O} · {(Value is { } value ? value.ToString("G",CultureInfo.InvariantCulture) : "Gap")}";
}
