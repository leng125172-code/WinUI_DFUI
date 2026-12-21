// ============================================================================
// 文件名称 / File Name   : GalleryTableItem.Bindable.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 GalleryTablePreview.cs 拆分 / Extracted from GalleryTablePreview.cs
// 功能说明 / Description : 将演示数据及交互结果映射到 GalleryTablePreview。
//                          Map view data and interaction results to GalleryTablePreview.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryTablePreview。
//                          Map view data and interaction results to GalleryTablePreview.
// 关键约束 / Constraints : 显示顺序可能变化，定位数据时使用行或列标识。
//                          Use stable row or column identities across presentation order changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;

namespace WinUI.DFUI.Gallery.Models;

/// <summary>
/// 在 Models 中组织 GalleryTablePreview 的表格列与行数据。
/// <para>Coordinates table columns and rows for GalleryTablePreview in Models.</para>
/// </summary>
[Microsoft.UI.Xaml.Data.Bindable]
public sealed partial class GalleryTableItem { }
