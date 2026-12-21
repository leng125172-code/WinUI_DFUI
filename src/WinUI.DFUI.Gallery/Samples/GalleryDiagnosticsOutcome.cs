// ============================================================================
// 文件名称 / File Name   : GalleryDiagnosticsOutcome.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 GalleryDiagnosticsSample.cs 拆分 / Extracted from GalleryDiagnosticsSample.cs
// 功能说明 / Description : 将 Status, Bundle 等关联数据传给 GalleryDiagnosticsSample，保持同一份上下文。
//                          Groups Status, Bundle in a single GalleryDiagnosticsOutcome context for GalleryDiagnosticsSample.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryDiagnosticsSample。
//                          Map view data and interaction results to GalleryDiagnosticsSample.
// 关键约束 / Constraints : 诊断输出仅保留排查所需信息，避免记录凭据。
//                          Limit output to useful diagnostics and exclude credentials.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Dialogs;

namespace WinUI.DFUI.Gallery.Samples;

internal sealed record GalleryDiagnosticsOutcome(DfuiDialogStatus Status, DfuiDiagnosticsBundleResult? Bundle);
