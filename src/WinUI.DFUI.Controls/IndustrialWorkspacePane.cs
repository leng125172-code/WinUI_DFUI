// ============================================================================
// 文件名称 / File Name   : IndustrialWorkspacePane.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialWorkspaceModel.cs 拆分 / Extracted from IndustrialWorkspaceModel.cs
// 功能说明 / Description : 区分 IndustrialWorkspaceModel 中的 Primary, Secondary 等取值，供调用方选择处理分支。
//                          Distinguishes Primary, Secondary in IndustrialWorkspaceModel for callers handling each case.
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
/// 在 Controls 中组织 WorkspaceModel 的工作区与选项卡布局。
/// <para>Coordinates workspace and tab layout for WorkspaceModel in Controls.</para>
/// </summary>
public enum IndustrialWorkspacePane {
    /// <summary>工作区的主窗格。 / Primary workspace pane.</summary>
    Primary,
    /// <summary>与主视图并排的辅助窗格。 / Secondary pane alongside the primary view.</summary>
    Secondary }
