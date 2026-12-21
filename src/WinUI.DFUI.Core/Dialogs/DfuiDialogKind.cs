// ============================================================================
// 文件名称 / File Name   : DfuiDialogKind.cs
// 项目/模块 / Module      : WinUI.DFUI.Dialogs
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiDialogService.cs 拆分 / Extracted from IDfuiDialogService.cs
// 功能说明 / Description : 区分 IDfuiDialogService 中的 Confirmation, TextInput, NumberInput 等取值，供调用方选择处理分支。
//                          Distinguishes Confirmation, TextInput, NumberInput in IDfuiDialogService for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Dialogs 内协调调用方和 DialogService 的数据边界。
//                          Coordinates data exchanged with DialogService in Dialogs.
// 关键约束 / Constraints : 同一窗口按顺序显示对话框，关闭后不再接受请求。
//                          Serialize dialogs per window and stop admitting requests after close.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Shortcuts;

namespace WinUI.DFUI.Dialogs;

/// <summary>
/// 限定 DialogService 可识别的 DfuiDialogKind 分支，调用方须处理不支持的取值。
/// <para>Defines the Dfui Dialog Kind cases recognized by DialogService. Callers must handle unsupported values.</para>
/// </summary>
public enum DfuiDialogKind {
    /// <summary>等待用户明确确认或取消。 / Wait for explicit confirmation or cancellation.</summary>
    Confirmation,
    /// <summary>收集文本，保留用户取消的区别。 / Collect text separately from cancellation.</summary>
    TextInput,
    /// <summary>接收需要数值校验的输入。 / Accept input subject to numeric validation.</summary>
    NumberInput }
