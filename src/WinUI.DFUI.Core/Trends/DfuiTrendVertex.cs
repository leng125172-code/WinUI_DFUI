// ============================================================================
// 文件名称 / File Name   : DfuiTrendVertex.cs
// 项目/模块 / Module      : WinUI.DFUI.Trends
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiTrendPlot.cs 拆分 / Extracted from DfuiTrendPlot.cs
// 功能说明 / Description : 为 DfuiTrendPlot 单独定义 DfuiTrendVertex，调用方沿用现有类型标识。
//                          Defines DfuiTrendVertex independently for DfuiTrendPlot while preserving its type identity.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Trends 内协调调用方和 TrendPlot 的数据边界。
//                          Coordinates data exchanged with TrendPlot in Trends.
// 关键约束 / Constraints : 区分缺失样本和零值，保留采样顺序。
//                          Preserve sample order and distinguish missing readings from zero.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Trends;

/// <summary>
/// 在 TrendPlot 中隔离 DfuiTrendVertex 的时间序列与趋势曲线。
/// <para>Isolates time series and trend plots for DfuiTrendVertex within TrendPlot.</para>
/// </summary>
public sealed class DfuiTrendVertex
{
    internal DfuiTrendVertex(DfuiTrendPoint point,double x,double y,bool breakBefore){Point=point;X=x;Y=y;BreakBefore=breakBefore;}
    /// <summary>
    /// 供 DfuiTrendVertex 处理时间序列与趋势曲线时使用的 Point，按 DfuiTrendPoint 契约传递。
    /// <para>Carries point as DfuiTrendPoint for time series and trend plots in DfuiTrendVertex.</para>
    /// </summary>
    public DfuiTrendPoint Point {get;}
    /// <summary>
    /// 供 DfuiTrendVertex 处理时间序列与趋势曲线时使用的 X，按 double 契约传递。
    /// <para>Carries x as double for time series and trend plots in DfuiTrendVertex.</para>
    /// </summary>
    public double X {get;}
    /// <summary>
    /// 供 DfuiTrendVertex 处理时间序列与趋势曲线时使用的 Y，按 double 契约传递。
    /// <para>Carries y as double for time series and trend plots in DfuiTrendVertex.</para>
    /// </summary>
    public double Y {get;}
    /// <summary>
    /// 供 DfuiTrendVertex 在处理 Break Before 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for break before in DfuiTrendVertex. Re-evaluate after a state change.</para>
    /// </summary>
    public bool BreakBefore {get;}
}
