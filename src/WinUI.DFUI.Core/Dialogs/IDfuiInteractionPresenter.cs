// ============================================================================
// 文件名称 / File Name   : IDfuiInteractionPresenter.cs
// 项目/模块 / Module      : WinUI.DFUI.Dialogs
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiWindowInteractions.cs 拆分 / Extracted from DfuiWindowInteractions.cs
// 功能说明 / Description : 处理 WindowInteractions 中的窗口作用域与生命周期。
//                          Optional presenter capability for pickers and busy dialogs. All methods run on the owning dispatcher and must wait for native dismissal before completing.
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
/// 处理 WindowInteractions 中的窗口作用域与生命周期。
/// <para>Optional presenter capability for pickers and busy dialogs. All methods run on the owning dispatcher and must wait for native dismissal before completing.</para>
/// </summary>
public interface IDfuiInteractionPresenter : IDfuiDialogPresenter
{
    /// <summary>
    /// 在 IDfuiInteractionPresenter 中调度 Pick，调用方需要观察异步结果及异常。
    /// <para>Coordinates pick in IDfuiInteractionPresenter. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 PickAsync 的处理结果。 / Await for the result of pick.</returns>
    Task<DfuiFilePickerResult> PickAsync(DfuiFilePickerRequest request, CancellationToken cancellationToken);
    /// <summary>
    /// 在 IDfuiInteractionPresenter 中调度 Run Busy，调用方需要观察异步结果及异常。
    /// <para>Invoke operation after the modal surface is open, then await it before dismissal. The supplied delegate already schedules user work off the UI thread.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="operation">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 RunBusyAsync 的处理结果。 / Await for the result of run busy.</returns>
    Task<DfuiDialogStatus> RunBusyAsync(DfuiBusyRequest request, Func<CancellationToken, Task> operation, CancellationToken cancellationToken);
}
