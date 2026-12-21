// ============================================================================
// 文件名称 / File Name   : DfuiTrendWriteStatus.cs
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
public enum DfuiTrendWriteStatus {
    /// <summary>已满足当前准入条件，后续结果另行确认。 / Admission granted, subsequent outcome tracked separately.</summary>
    Accepted,
    /// <summary>读数已过有效期。 / Reading beyond the freshness window.</summary>
    Stale,
    /// <summary>当前配置中没有与输入对应的项。 / No entry matches the supplied key.</summary>
    UnknownSeries }
