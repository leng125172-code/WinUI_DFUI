// ============================================================================
// 文件名称 / File Name   : IDfuiInteractionPresenter.cs
// 项目/模块 / Module      : WinUI.DFUI.Dialogs
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiWindowInteractions.cs 拆分 / Extracted from DfuiWindowInteractions.cs
//                          2026-12-21 Codex 说明窗口关闭与回调约束 / Clarified dismissal and callback contracts
// 功能说明 / Description : 约定文件选择器和忙碌提示在窗口中的显示及关闭时机。
//                          Defines when a window shows and dismisses file pickers and busy dialogs.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 选择器返回用户选中的路径，忙碌提示等待异步任务结束。
//                          Return selected paths from the picker and keep the busy dialog open until work ends.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;

namespace WinUI.DFUI.Dialogs;

/// <summary>
/// 文件选择器和忙碌提示在所属窗口的调度线程上显示，原生界面关闭后才能完成调用。
/// <para>Optional presenter capability for pickers and busy dialogs. All methods run on the owning dispatcher and must wait for native dismissal before completing.</para>
/// </summary>
public interface IDfuiInteractionPresenter : IDfuiDialogPresenter
{
    /// <summary>
    /// 在所属窗口打开文件或目录选择器，等待用户确认或关闭。
    /// <para>Open a file or folder picker owned by the window and wait for confirmation or dismissal.</para>
    /// </summary>
    /// <param name="request">选择模式、文件类型筛选条件及是否允许多选。 / Picker mode, file filters and multiple selection policy.</param>
    /// <param name="cancellationToken">调用方请求取消本次交互的信号。 / Caller cancellation for this interaction.</param>
    /// <returns>确认后返回所选路径，未选择时返回关闭状态。 / Selected paths on confirmation, or dismissal for an empty selection.</returns>
    Task<DfuiFilePickerResult> PickAsync(DfuiFilePickerRequest request, CancellationToken cancellationToken);
    /// <summary>
    /// 忙碌提示打开后再启动操作，等待操作结束后关闭提示。
    /// <para>Start work once the busy dialog opens and wait for completion before dismissing it.</para>
    /// </summary>
    /// <param name="request">提示内容及是否允许用户取消。 / Dialog content and user cancellation policy.</param>
    /// <param name="operation">由调用方安排到界面线程之外的工作，接收关联的取消令牌。 / Work scheduled off the UI thread by the caller, receiving the linked cancellation token.</param>
    /// <param name="cancellationToken">调用方请求取消本次交互的信号。 / Caller cancellation for this interaction.</param>
    /// <returns>操作正常结束时返回确认状态，用户取消或提示未能保持打开时返回关闭状态。 / Acceptance on completion, or dismissal on user cancellation or early closure.</returns>
    Task<DfuiDialogStatus> RunBusyAsync(DfuiBusyRequest request, Func<CancellationToken, Task> operation, CancellationToken cancellationToken);
}
