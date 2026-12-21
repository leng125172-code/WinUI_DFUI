// ============================================================================
// 文件名称 / File Name   : GalleryServiceActions.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Models 中组织 GalleryServiceActions 的界面状态和数据绑定。
//                          Coordinates view state and data binding for GalleryServiceActions in Models.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryServiceActions。
//                          Map view data and interaction results to GalleryServiceActions.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Gallery.Models;

internal static class GalleryServiceActions
{
    private static readonly IReadOnlyList<string> Empty = Array.Empty<string>();
    internal static IReadOnlyList<string> For(string entry) => entry switch
    {
        "dialogs" => Array.AsReadOnly<string>(["Confirm", "Text", "Number", "Open", "SavePath", "Folder", "Busy"]),
        "configuration" => Array.AsReadOnly<string>(["ReadConfig", "ReadOptions", "WriteOptions"]),
        "sqlite" => Array.AsReadOnly<string>(["SqliteCache", "SqliteStats", "SqliteAudit", "SqliteBenchmark"]),
        _ => Empty
    };
}
