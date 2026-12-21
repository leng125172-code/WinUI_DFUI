// ============================================================================
// 文件名称 / File Name   : DfuiDialogResult.cs
// 项目/模块 / Module      : WinUI.DFUI.Dialogs
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiDialogService.cs 拆分 / Extracted from IDfuiDialogService.cs
// 功能说明 / Description : 将 Status, Text, Number 等关联数据传给 IDfuiDialogService，保持同一份上下文。
//                          Groups Status, Text, Number in a single DfuiDialogResult context for IDfuiDialogService.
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
/// 在 DialogService 中隔离 DfuiDialogResult 的窗口对话框队列。
/// <para>Isolates window dialog queues for DfuiDialogResult within DialogService.</para>
/// </summary>
public sealed class DfuiDialogResult
{
    /// <summary>
    /// 为 DfuiDialogResult 绑定本次使用的依赖与初始条件（status, text, number）。
    /// <para>Initializes DfuiDialogResult with the supplied status, text, number context.</para>
    /// </summary>
    /// <param name="status">用于初始化 Status 的 DfuiDialogStatus 值。 / DfuiDialogStatus value used to initialize Status.</param>
    /// <param name="text">用于初始化 Text 的 string? 值。省略时为 <c>null</c>。 / string? value used to initialize Text. Defaults to <c>null</c>.</param>
    /// <param name="number">用于初始化 Number 的 double? 值。省略时为 <c>null</c>。 / double? value used to initialize Number. Defaults to <c>null</c>.</param>
    public DfuiDialogResult(DfuiDialogStatus status, string? text = null, double? number = null)
    { Status = status; Text = text; Number = number; }
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public DfuiDialogStatus Status { get; }
    /// <summary>
    /// 供 DfuiDialogResult 呈现 Text，不作为持久化标识。
    /// <para>Presentation text for DfuiDialogResult text. Do not use it as a persisted key.</para>
    /// </summary>
    public string? Text { get; }
    /// <summary>
    /// 供 DfuiDialogResult 处理窗口对话框队列时使用的 Number，按 double? 契约传递。
    /// <para>Carries number as double? for window dialog queues in DfuiDialogResult.</para>
    /// </summary>
    public double? Number { get; }
}
