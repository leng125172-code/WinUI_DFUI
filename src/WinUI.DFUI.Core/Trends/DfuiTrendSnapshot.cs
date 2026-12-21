// ============================================================================
// 文件名称 / File Name   : DfuiTrendSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Trends
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiTrendStore.cs 拆分 / Extracted from DfuiTrendStore.cs
// 功能说明 / Description : 将 Definition, Revision, EvictedCount, RetainedCount 等关联数据传给 DfuiTrendStore，保持同一份上下文。
//                          Groups Definition, Revision, EvictedCount, RetainedCount in a single DfuiTrendSnapshot context for DfuiTrendStore.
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
/// 在 TrendStore 中隔离 DfuiTrendSnapshot 的时间序列与趋势曲线。
/// <para>Isolates time series and trend plots for DfuiTrendSnapshot within TrendStore.</para>
/// </summary>
[Bindable]
public sealed class DfuiTrendSnapshot
{
    internal DfuiTrendSnapshot(DfuiTrendDefinition definition,long revision,long evicted,int retained,DateTimeOffset from,DateTimeOffset to,IReadOnlyList<DfuiTrendPoint> points)
    {Definition=definition;Revision=revision;EvictedCount=evicted;RetainedCount=retained;From=from;To=to;Points=points;}
    /// <summary>
    /// 供 DfuiTrendSnapshot 处理时间序列与趋势曲线时使用的 Definition，按 DfuiTrendDefinition 契约传递。
    /// <para>Carries definition as DfuiTrendDefinition for time series and trend plots in DfuiTrendSnapshot.</para>
    /// </summary>
    public DfuiTrendDefinition Definition { get; }
    /// <summary>
    /// 供提交方检测并发修改，使用前应与当前版本核对。
    /// <para>Lets a submitter detect concurrent changes by comparing revisions.</para>
    /// </summary>
    public long Revision { get; }
    /// <summary>
    /// 供 DfuiTrendSnapshot 核对 Evicted Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed evicted count in DfuiTrendSnapshot. Read again after concurrent updates.</para>
    /// </summary>
    public long EvictedCount { get; }
    /// <summary>
    /// 供 DfuiTrendSnapshot 核对 Retained Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed retained count in DfuiTrendSnapshot. Read again after concurrent updates.</para>
    /// </summary>
    public int RetainedCount { get; }
    /// <summary>
    /// 供 DfuiTrendSnapshot 处理时间序列与趋势曲线时使用的 From，按 DateTimeOffset 契约传递。
    /// <para>Carries from as DateTimeOffset for time series and trend plots in DfuiTrendSnapshot.</para>
    /// </summary>
    public DateTimeOffset From { get; }
    /// <summary>
    /// 供 DfuiTrendSnapshot 处理时间序列与趋势曲线时使用的 To，按 DateTimeOffset 契约传递。
    /// <para>Carries to as DateTimeOffset for time series and trend plots in DfuiTrendSnapshot.</para>
    /// </summary>
    public DateTimeOffset To { get; }
    /// <summary>
    /// 按点位标识匹配读写请求的配置集合。
    /// <para>Configured points used to match read and write requests.</para>
    /// </summary>
    public IReadOnlyList<DfuiTrendPoint> Points { get; }
}
