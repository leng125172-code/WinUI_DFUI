// ============================================================================
// 文件名称 / File Name   : IndustrialWorkspaceLayout.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialWorkspaceModel.cs 拆分 / Extracted from IndustrialWorkspaceModel.cs
// 功能说明 / Description : 将 Version, IsSplit, ActivePane, PrimarySelectedId 等关联数据传给 IndustrialWorkspaceModel，保持同一份上下文。
//                          Groups Version, IsSplit, ActivePane, PrimarySelectedId in a single IndustrialWorkspaceLayout context for IndustrialWorkspaceModel.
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
/// 在 WorkspaceModel 中隔离 IndustrialWorkspaceLayout 的工作区与选项卡布局。
/// <para>Versioned, presentation-only layout. Documents are ordered within each pane by their list order.</para>
/// </summary>
public sealed class IndustrialWorkspaceLayout
{
    /// <summary>
    /// 供 IndustrialWorkspaceLayout 处理工作区与选项卡布局时使用的 Version，按 int 契约传递。
    /// <para>Carries version as int for workspace and tab layout in IndustrialWorkspaceLayout.</para>
    /// </summary>
    public int Version { get; init; } = 1;
    /// <summary>
    /// 供 IndustrialWorkspaceLayout 在处理 Is Split 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is split in IndustrialWorkspaceLayout. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsSplit { get; init; }
    /// <summary>
    /// 供 IndustrialWorkspaceLayout 处理工作区与选项卡布局时使用的 ActivePane，按 IndustrialWorkspacePane 契约传递。
    /// <para>Carries active pane as IndustrialWorkspacePane for workspace and tab layout in IndustrialWorkspaceLayout.</para>
    /// </summary>
    public IndustrialWorkspacePane ActivePane { get; init; }
    /// <summary>
    /// 用于在 IndustrialWorkspaceLayout 范围内关联 Primary Selected Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates primary selected id records within IndustrialWorkspaceLayout independently of display text.</para>
    /// </summary>
    public string? PrimarySelectedId { get; init; }
    /// <summary>
    /// 用于在 IndustrialWorkspaceLayout 范围内关联 Secondary Selected Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates secondary selected id records within IndustrialWorkspaceLayout independently of display text.</para>
    /// </summary>
    public string? SecondarySelectedId { get; init; }
    /// <summary>
    /// 供 IndustrialWorkspaceLayout 处理工作区与选项卡布局时使用的 Documents，按 IReadOnlyList&lt;IndustrialWorkspacePlacement&gt; 契约传递。
    /// <para>Carries documents as IReadOnlyList&lt;IndustrialWorkspacePlacement&gt; for workspace and tab layout in IndustrialWorkspaceLayout.</para>
    /// </summary>
    public IReadOnlyList<IndustrialWorkspacePlacement> Documents { get; init; } = [];
}
