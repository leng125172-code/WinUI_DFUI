// ============================================================================
// 文件名称 / File Name   : IndustrialWorkspaceTab.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialWorkspaceModel.cs 拆分 / Extracted from IndustrialWorkspaceModel.cs
// 功能说明 / Description : 将 Document, Pane, IsPinned, CanClose 等关联数据传给 IndustrialWorkspaceModel，保持同一份上下文。
//                          Groups Document, Pane, IsPinned, CanClose in a single IndustrialWorkspaceTab context for IndustrialWorkspaceModel.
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
/// 在 WorkspaceModel 中隔离 IndustrialWorkspaceTab 的工作区与选项卡布局。
/// <para>An immutable view of an open document's placement.</para>
/// </summary>
[Microsoft.UI.Xaml.Data.Bindable]
public sealed class IndustrialWorkspaceTab
{
    internal IndustrialWorkspaceTab(IndustrialWorkspaceDocument document, IndustrialWorkspacePane pane, bool pinned)
    { Document = document; Pane = pane; IsPinned = pinned; }
    /// <summary>
    /// 供 IndustrialWorkspaceTab 处理工作区与选项卡布局时使用的 Document，按 IndustrialWorkspaceDocument 契约传递。
    /// <para>Carries document as IndustrialWorkspaceDocument for workspace and tab layout in IndustrialWorkspaceTab.</para>
    /// </summary>
    public IndustrialWorkspaceDocument Document { get; }
    /// <summary>
    /// 供 IndustrialWorkspaceTab 处理工作区与选项卡布局时使用的 Pane，按 IndustrialWorkspacePane 契约传递。
    /// <para>Carries pane as IndustrialWorkspacePane for workspace and tab layout in IndustrialWorkspaceTab.</para>
    /// </summary>
    public IndustrialWorkspacePane Pane { get; }
    /// <summary>
    /// 供 IndustrialWorkspaceTab 在处理 Is Pinned 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is pinned in IndustrialWorkspaceTab. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsPinned { get; }
    /// <summary>
    /// 供 IndustrialWorkspaceTab 在处理 Can Close 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can close in IndustrialWorkspaceTab. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CanClose => Document.CanClose && !IsPinned;
}
