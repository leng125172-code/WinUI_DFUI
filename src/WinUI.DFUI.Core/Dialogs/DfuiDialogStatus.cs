// ============================================================================
// 文件名称 / File Name   : DfuiDialogStatus.cs
// 项目/模块 / Module      : WinUI.DFUI.Dialogs
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiDialogService.cs 拆分 / Extracted from IDfuiDialogService.cs
// 功能说明 / Description : 区分 IDfuiDialogService 中的 Accepted, Dismissed, QueueFull, WindowClosed 等取值，供调用方选择处理分支。
//                          Distinguishes Accepted, Dismissed, QueueFull, WindowClosed in IDfuiDialogService for callers handling each case.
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
/// 限定 DialogService 可识别的 DfuiDialogStatus 分支，调用方须处理不支持的取值。
/// <para>Defines the Dfui Dialog Status cases recognized by DialogService. Callers must handle unsupported values.</para>
/// </summary>
public enum DfuiDialogStatus {
    /// <summary>已满足当前准入条件，后续结果另行确认。 / Admission granted, subsequent outcome tracked separately.</summary>
    Accepted,
    /// <summary>交互已关闭，不视作显式确认。 / Dismissed without treating closure as confirmation.</summary>
    Dismissed,
    /// <summary>当前容量不足，拒绝本次准入。 / No capacity remains for this admission.</summary>
    QueueFull,
    /// <summary>目标窗口已关闭，不再向其派发操作。 / Do not dispatch to the closed window.</summary>
    WindowClosed }
