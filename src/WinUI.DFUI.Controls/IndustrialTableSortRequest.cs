// ============================================================================
// 文件名称 / File Name   : IndustrialTableSortRequest.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialTableColumn.cs 拆分 / Extracted from IndustrialTableColumn.cs
// 功能说明 / Description : 将 Key, Descending 等关联数据传给 IndustrialTableColumn，保持同一份上下文。
//                          Groups Key, Descending in a single IndustrialTableSortRequest context for IndustrialTableColumn.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 TableColumn。
//                          Map view data and interaction results to TableColumn.
// 关键约束 / Constraints : 显示顺序可能变化，定位数据时使用行或列标识。
//                          Use stable row or column identities across presentation order changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 TableColumn 中隔离 IndustrialTableSortRequest 的表格列与行数据。
/// <para>Isolates table columns and rows for IndustrialTableSortRequest within TableColumn.</para>
/// </summary>
/// <param name="key">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
/// <param name="descending">控制结果集排序方向，分页前应采用同一顺序。 / Direction applied consistently before splitting the result set into pages.</param>
public sealed class IndustrialTableSortRequest(string key, bool descending) : EventArgs
{
    /// <summary>
    /// 用于在 IndustrialTableSortRequest 范围内关联 Key 对应的记录，不能以显示文本替代。
    /// <para>Correlates key records within IndustrialTableSortRequest independently of display text.</para>
    /// </summary>
    public string Key { get; } = key;
    /// <summary>
    /// 供 IndustrialTableSortRequest 在处理 Descending 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for descending in IndustrialTableSortRequest. Re-evaluate after a state change.</para>
    /// </summary>
    public bool Descending { get; } = descending;
}
