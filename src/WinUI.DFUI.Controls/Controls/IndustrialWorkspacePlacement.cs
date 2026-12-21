// ============================================================================
// 文件名称 / File Name   : IndustrialWorkspacePlacement.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialWorkspaceModel.cs 拆分 / Extracted from IndustrialWorkspaceModel.cs
// 功能说明 / Description : 将 Id, Pane, IsPinned 等关联数据传给 IndustrialWorkspaceModel，保持同一份上下文。
//                          Groups Id, Pane, IsPinned in a single IndustrialWorkspacePlacement context for IndustrialWorkspaceModel.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 WorkspaceModel。
//                          Map view data and interaction results to WorkspaceModel.
// 关键约束 / Constraints : 用稳定标识恢复布局，不能按本地化标题匹配。
//                          Restore layout using stable identifiers rather than translated titles.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 WorkspaceModel 中隔离 IndustrialWorkspacePlacement 的工作区与选项卡布局。
/// <para>Isolates workspace and tab layout for IndustrialWorkspacePlacement within WorkspaceModel.</para>
/// </summary>
public sealed class IndustrialWorkspacePlacement
{
    /// <summary>
    /// 在所属集合内关联记录的标识，避免用界面文本匹配。
    /// <para>Identity for correlating records within the owning collection.</para>
    /// </summary>
    public string Id { get; init; } = "";
    /// <summary>
    /// 供 IndustrialWorkspacePlacement 处理工作区与选项卡布局时使用的 Pane，按 IndustrialWorkspacePane 契约传递。
    /// <para>Carries pane as IndustrialWorkspacePane for workspace and tab layout in IndustrialWorkspacePlacement.</para>
    /// </summary>
    public IndustrialWorkspacePane Pane { get; init; }
    /// <summary>
    /// 供 IndustrialWorkspacePlacement 在处理 Is Pinned 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is pinned in IndustrialWorkspacePlacement. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsPinned { get; init; }
}
