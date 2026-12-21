// ============================================================================
// 文件名称 / File Name   : DfuiTrendDefinition.cs
// 项目/模块 / Module      : WinUI.DFUI.Trends
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiTrendStore.cs 拆分 / Extracted from DfuiTrendStore.cs
// 功能说明 / Description : 为 DfuiTrendStore 提供 Validate 操作，调用范围由 DfuiTrendDefinition 限定。
//                          Provides Validate operations for DfuiTrendStore through DfuiTrendDefinition.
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
/// 在 TrendStore 中隔离 DfuiTrendDefinition 的时间序列与趋势曲线。
/// <para>Isolates time series and trend plots for DfuiTrendDefinition within TrendStore.</para>
/// </summary>
[Bindable]
public sealed class DfuiTrendDefinition
{
    /// <summary>
    /// 为 DfuiTrendDefinition 绑定本次使用的依赖与初始条件（key, title, unit）。
    /// <para>Initializes DfuiTrendDefinition with the supplied key, title, unit context.</para>
    /// </summary>
    /// <param name="key">用于初始化 Key 的 string 值。 / string value used to initialize Key.</param>
    /// <param name="title">用于初始化 Title 的 string 值。 / string value used to initialize Title.</param>
    /// <param name="unit">用于初始化 Unit 的 string 值。不可为空。 / string value used to initialize Unit. Required.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>unit.Length&gt;32</c>。 / Rejected when a guard holds, including <c>unit.Length&gt;32</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiTrendDefinition(string key, string title, string unit)
    { Validate(key,128,nameof(key)); Validate(title,256,nameof(title)); ArgumentNullException.ThrowIfNull(unit); if(unit.Length>32)throw new ArgumentOutOfRangeException(nameof(unit)); Key=key;Title=title;Unit=unit; }
    private static void Validate(string value,int limit,string name){ArgumentException.ThrowIfNullOrWhiteSpace(value,name);if(value.Length>limit)throw new ArgumentOutOfRangeException(name);}
    /// <summary>
    /// 用于在 DfuiTrendDefinition 范围内关联 Key 对应的记录，不能以显示文本替代。
    /// <para>Correlates key records within DfuiTrendDefinition independently of display text.</para>
    /// </summary>
    public string Key { get; }
    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get; }
    /// <summary>
    /// 与显示数值对应的计量单位，换算时应同步更新。
    /// <para>Measurement unit associated with the displayed value.</para>
    /// </summary>
    public string Unit { get; }
}
