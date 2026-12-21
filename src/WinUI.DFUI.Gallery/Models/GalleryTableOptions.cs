// ============================================================================
// 文件名称 / File Name   : GalleryTableOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 GalleryTableCode.cs 拆分 / Extracted from GalleryTableCode.cs
// 功能说明 / Description : 将 Filter, SortKey, Descending, CanSort 等关联数据传给 GalleryTableCode，保持同一份上下文。
//                          Groups Filter, SortKey, Descending, CanSort in a single GalleryTableOptions context for GalleryTableCode.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryTableCode。
//                          Map view data and interaction results to GalleryTableCode.
// 关键约束 / Constraints : 格式调整不能改动示例代码的实际含义。
//                          Preserve the semantics of displayed code during formatting.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Security;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace WinUI.DFUI.Gallery.Models;

internal sealed record GalleryTableOptions(string Filter = "", string SortKey = "Id", bool Descending = false,
    bool CanSort = true, bool CanResize = true, double IdWidth = 128, double AreaWidth = 144, double PressureWidth = 120, double StatusWidth = 128);
