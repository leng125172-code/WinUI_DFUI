// ============================================================================
// 文件名称 / File Name   : DfuiTrendOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Trends
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiTrendStore.cs 拆分 / Extracted from DfuiTrendStore.cs
// 功能说明 / Description : 将 CapacityPerSeries, Retention, Definitions 等关联数据传给 DfuiTrendStore，保持同一份上下文。
//                          Groups CapacityPerSeries, Retention, Definitions in a single DfuiTrendOptions context for DfuiTrendStore.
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
/// 在 TrendStore 中隔离 DfuiTrendOptions 的时间序列与趋势曲线。
/// <para>Isolates time series and trend plots for DfuiTrendOptions within TrendStore.</para>
/// </summary>
public sealed class DfuiTrendOptions
{
    /// <summary>
    /// 用于 DfuiTrendOptions 的 Capacity Per Series 边界判断，应在分配或执行前核对。
    /// <para>Bounds capacity per series in DfuiTrendOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int CapacityPerSeries { get; set; }=10000;
    /// <summary>
    /// 用于 DfuiTrendOptions 的 Retention 时间计算，调用方应保持计时基准一致。
    /// <para>Time interval for DfuiTrendOptions retention. Use a consistent time base.</para>
    /// </summary>
    public TimeSpan Retention { get; set; }=TimeSpan.FromHours(1);
    /// <summary>
    /// 供 DfuiTrendOptions 处理时间序列与趋势曲线时使用的 Definitions，按 IList&lt;DfuiTrendDefinition&gt; 契约传递。
    /// <para>Carries definitions as IList&lt;DfuiTrendDefinition&gt; for time series and trend plots in DfuiTrendOptions.</para>
    /// </summary>
    public IList<DfuiTrendDefinition> Definitions { get; }=new List<DfuiTrendDefinition>();
}
