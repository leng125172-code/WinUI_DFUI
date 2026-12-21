// ============================================================================
// 文件名称 / File Name   : DfuiDialogRequest.cs
// 项目/模块 / Module      : WinUI.DFUI.Dialogs
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiDialogService.cs 拆分 / Extracted from IDfuiDialogService.cs
// 功能说明 / Description : 将 Kind, Title, Message, IsDangerous 等关联数据传给 IDfuiDialogService，保持同一份上下文。
//                          Groups Kind, Title, Message, IsDangerous in a single DfuiDialogRequest context for IDfuiDialogService.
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
/// 在 DialogService 中隔离 DfuiDialogRequest 的窗口对话框队列。
/// <para>Immutable input captured at enqueue time. Captions are supplied by the caller.</para>
/// </summary>
public sealed class DfuiDialogRequest
{
    /// <summary>
    /// 供 DfuiDialogRequest 处理窗口对话框队列时使用的 Kind，按 DfuiDialogKind 契约传递。
    /// <para>Carries kind as DfuiDialogKind for window dialog queues in DfuiDialogRequest.</para>
    /// </summary>
    public DfuiDialogKind Kind { get; init; }
    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get; init; } = "";
    /// <summary>
    /// 供 DfuiDialogRequest 呈现 Message，不作为持久化标识。
    /// <para>Presentation text for DfuiDialogRequest message. Do not use it as a persisted key.</para>
    /// </summary>
    public string Message { get; init; } = "";
    /// <summary>
    /// 供 DfuiDialogRequest 在处理 Is Dangerous 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is dangerous in DfuiDialogRequest. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsDangerous { get; init; }
    /// <summary>
    /// 供 DfuiDialogRequest 呈现 Initial Text，不作为持久化标识。
    /// <para>Presentation text for DfuiDialogRequest initial text. Do not use it as a persisted key.</para>
    /// </summary>
    public string InitialText { get; init; } = "";
    /// <summary>
    /// 供 DfuiDialogRequest 处理窗口对话框队列时使用的 MaxLength，按 int 契约传递。
    /// <para>Carries max length as int for window dialog queues in DfuiDialogRequest.</para>
    /// </summary>
    public int MaxLength { get; init; } = 4096;
    /// <summary>
    /// 供 DfuiDialogRequest 处理窗口对话框队列时使用的 InitialNumber，按 double 契约传递。
    /// <para>Carries initial number as double for window dialog queues in DfuiDialogRequest.</para>
    /// </summary>
    public double InitialNumber { get; init; }
    /// <summary>
    /// 允许区间的下界，需与上界一起核对。
    /// <para>Lower limit to evaluate alongside the maximum.</para>
    /// </summary>
    public double Minimum { get; init; } = double.MinValue;
    /// <summary>
    /// 允许区间的上界，需与下界一起核对。
    /// <para>Upper limit to evaluate alongside the minimum.</para>
    /// </summary>
    public double Maximum { get; init; } = double.MaxValue;
}
