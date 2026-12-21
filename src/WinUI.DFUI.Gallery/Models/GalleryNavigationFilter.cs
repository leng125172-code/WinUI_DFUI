// ============================================================================
// 文件名称 / File Name   : GalleryNavigationFilter.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Models 中组织 GalleryNavigationFilter 的页面导航与选中状态。
//                          Coordinates page navigation and selection for GalleryNavigationFilter in Models.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryNavigationFilter。
//                          Map view data and interaction results to GalleryNavigationFilter.
// 关键约束 / Constraints : 导航标识独立于显示名称，页面退出后停止响应旧事件。
//                          Keep navigation keys independent of labels and detach handlers on exit.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Gallery.Models;

internal static class GalleryNavigationFilter
{
    // The sidebar shows every match; only the suggestion popup has a 12-item limit.
    internal static IReadOnlyList<GalleryNavigationSection> Create(string? query, Func<string, string> searchText)
    {
        var matches = GalleryCatalog.Search(query, null, searchText);
        return Array.AsReadOnly(GalleryCatalog.Categories.Select(category =>
            new GalleryNavigationSection(category, Array.AsReadOnly(matches.Where(e => e.Category == category).ToArray())))
            .Where(section => section.Entries.Count > 0).ToArray());
    }
}
