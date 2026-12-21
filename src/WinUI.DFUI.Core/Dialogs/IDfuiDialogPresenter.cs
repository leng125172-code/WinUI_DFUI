// ============================================================================
// 文件名称 / File Name   : IDfuiDialogPresenter.cs
// 项目/模块 / Module      : WinUI.DFUI.Dialogs
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiDialogService.cs 拆分 / Extracted from IDfuiDialogService.cs
// 功能说明 / Description : 为 IDfuiDialogService 提供 ShowAsync 操作，调用范围由 IDfuiDialogPresenter 限定。
//                          Provides ShowAsync operations for IDfuiDialogService through IDfuiDialogPresenter.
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
/// 在 DialogService 中隔离 IDfuiDialogPresenter 的窗口对话框队列。
/// <para>Invoked on the owning dispatcher. Cancellation must close the native dialog; the task must complete only after the dialog has actually closed.</para>
/// </summary>
public interface IDfuiDialogPresenter
{
    /// <summary>
    /// 在 IDfuiDialogPresenter 中调度 Show，调用方需要观察异步结果及异常。
    /// <para>Coordinates show in IDfuiDialogPresenter. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 ShowAsync 的处理结果。 / Await for the result of show.</returns>
    Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken cancellationToken);
}
