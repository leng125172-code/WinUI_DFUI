// ============================================================================
// 文件名称 / File Name   : GalleryTableData.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Models 中组织 GalleryTableData 的指示灯与点阵。
//                          Coordinates indicator cells for GalleryTableData in Models.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryTableData。
//                          Map view data and interaction results to GalleryTableData.
// 关键约束 / Constraints : 更新显示时保留行列位置和对应状态。
//                          Preserve cell positions and states across updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Gallery.Models;

internal static class GalleryTableData
{
    internal static IReadOnlyList<GalleryTableItem> Rows { get; } = Array.AsReadOnly<GalleryTableItem>(
    [
        new("LINE-A", "ASSEMBLY", 35, "READY"), new("LINE-B", "PACKAGING", 9, "WARNING"),
        new("LINE-C", "ASSEMBLY", 42, "READY"), new("LINE-D", "TEST", 12, "OFFLINE"),
        new("LINE-E", "PACKAGING", 75, "WARNING"), new("LINE-F", "TEST", 28, "READY"),
        new("LINE-G", "ASSEMBLY", 100, "READY"), new("LINE-H", "PACKAGING", 5, "OFFLINE")
    ]);
    internal static IReadOnlyList<GalleryTableItem> Query(string filter, string sortKey, bool descending, IEnumerable<GalleryTableItem>? source = null)
    {
        string text = filter.Trim();
        var matches = (source ?? Rows).Where(row => text.Length == 0 || string.Join(" ", row.Id, row.Area, row.Status)
            .Contains(text, StringComparison.OrdinalIgnoreCase));
        IOrderedEnumerable<GalleryTableItem> sorted = sortKey switch
        {
            "Pressure" => descending ? matches.OrderByDescending(row => row.Pressure) : matches.OrderBy(row => row.Pressure),
            "Area" => descending ? matches.OrderByDescending(row => row.Area, StringComparer.Ordinal) : matches.OrderBy(row => row.Area, StringComparer.Ordinal),
            "Status" => descending ? matches.OrderByDescending(row => row.Status, StringComparer.Ordinal) : matches.OrderBy(row => row.Status, StringComparer.Ordinal),
            _ => descending ? matches.OrderByDescending(row => row.Id, StringComparer.Ordinal) : matches.OrderBy(row => row.Id, StringComparer.Ordinal)
        };
        return Array.AsReadOnly(sorted.ThenBy(row => row.Id, StringComparer.Ordinal).ToArray());
    }
}
