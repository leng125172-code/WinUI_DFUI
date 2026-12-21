// ============================================================================
// 文件名称 / File Name   : DfuiBusyRequest.cs
// 项目/模块 / Module      : WinUI.DFUI.Dialogs
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiWindowInteractions.cs 拆分 / Extracted from DfuiWindowInteractions.cs
// 功能说明 / Description : 将 Title, Message, AllowCancellation 等关联数据传给 DfuiWindowInteractions，保持同一份上下文。
//                          Groups Title, Message, AllowCancellation in a single DfuiBusyRequest context for DfuiWindowInteractions.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Dialogs 内协调调用方和 WindowInteractions 的数据边界。
//                          Coordinates data exchanged with WindowInteractions in Dialogs.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;

namespace WinUI.DFUI.Dialogs;

/// <summary>
/// 在 WindowInteractions 中隔离 DfuiBusyRequest 的窗口作用域与生命周期。
/// <para>Isolates window scope and lifetime for DfuiBusyRequest within WindowInteractions.</para>
/// </summary>
public sealed class DfuiBusyRequest
{
    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get; init; } = "";
    /// <summary>
    /// 供 DfuiBusyRequest 呈现 Message，不作为持久化标识。
    /// <para>Presentation text for DfuiBusyRequest message. Do not use it as a persisted key.</para>
    /// </summary>
    public string Message { get; init; } = "";
    /// <summary>
    /// 供 DfuiBusyRequest 在处理 Allow Cancellation 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for allow cancellation in DfuiBusyRequest. Re-evaluate after a state change.</para>
    /// </summary>
    public bool AllowCancellation { get; init; } = true;
}
