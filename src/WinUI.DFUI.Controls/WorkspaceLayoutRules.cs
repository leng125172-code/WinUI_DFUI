// ============================================================================
// 文件名称 / File Name   : WorkspaceLayoutRules.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialWorkspaceModel.cs 拆分 / Extracted from IndustrialWorkspaceModel.cs
// 功能说明 / Description : 为 IndustrialWorkspaceModel 提供 ValidateId, ValidatePane, IsValid 操作，调用范围由 WorkspaceLayoutRules 限定。
//                          Provides ValidateId, ValidatePane, IsValid operations for IndustrialWorkspaceModel through WorkspaceLayoutRules.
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

internal static class WorkspaceLayoutRules
{
    internal static void ValidateId(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (id.Length > 128 || id != id.Trim() || id.Any(char.IsControl)) throw new ArgumentException("Use a stable ID of at most 128 characters without surrounding whitespace or control characters.", nameof(id));
    }
    internal static void ValidatePane(IndustrialWorkspacePane pane)
    { if (pane is not (IndustrialWorkspacePane.Primary or IndustrialWorkspacePane.Secondary)) throw new ArgumentOutOfRangeException(nameof(pane)); }
    internal static bool IsValid(IndustrialWorkspaceLayout layout)
    {
        if (layout.Version != 1 || layout.Documents is null || layout.Documents.Count > IndustrialWorkspaceModel.MaximumDocumentCount || layout.Documents.Count < 0) return false;
        try
        {
            ValidatePane(layout.ActivePane); if (layout.PrimarySelectedId is not null) ValidateId(layout.PrimarySelectedId); if (layout.SecondarySelectedId is not null) ValidateId(layout.SecondarySelectedId);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in layout.Documents) { if (entry is null) return false; ValidateId(entry.Id); ValidatePane(entry.Pane); if (!ids.Add(entry.Id)) return false; }
            return true;
        }
        catch (ArgumentException) { return false; }
    }
}
