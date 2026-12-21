// ============================================================================
// 文件名称 / File Name   : GalleryTemplate.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 GalleryTemplateCommand.cs 拆分 / Extracted from GalleryTemplateCommand.cs
// 功能说明 / Description : 区分 GalleryTemplateCommand 中的 App, Workbench 等取值，供调用方选择处理分支。
//                          Distinguishes App, Workbench in GalleryTemplateCommand for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryTemplateCommand。
//                          Map view data and interaction results to GalleryTemplateCommand.
// 关键约束 / Constraints : 提交成功不代表设备已执行，发送后须保留结果证据。
//                          Submission does not establish device execution. Preserve the observed outcome.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.RegularExpressions;

namespace WinUI.DFUI.Gallery.Models;

internal enum GalleryTemplate {
    /// <summary>生成基础应用项目。 / Generate the starter application.</summary>
    App,
    /// <summary>生成包含工序台布局的应用项目。 / Generate the workstation application.</summary>
    Workbench }
