// ============================================================================
// 文件名称 / File Name   : IDfuiDialogService.cs
// 项目/模块 / Module      : WinUI.DFUI.Dialogs
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 DialogService 中的窗口对话框队列。
//                          Handles window dialog queues in DialogService.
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
/// 处理 DialogService 中的窗口对话框队列。
/// <para>Handles window dialog queues in DialogService.</para>
/// </summary>
public interface IDfuiDialogService
{
    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="windowId">限定操作范围的窗口标识。 / Window identity delimiting the operation.</param>
    /// <param name="dispatcher">传给 AttachWindow 的 IDfuiDispatcher 输入。 / IDfuiDispatcher input to AttachWindow.</param>
    /// <param name="presenter">传给 AttachWindow 的 IDfuiDialogPresenter 输入。 / IDfuiDialogPresenter input to AttachWindow.</param>
    /// <returns>供调用方继续处理的 IDfuiDialogWindow 结果。 / IDfuiDialogWindow result for the caller of attach window.</returns>
    IDfuiDialogWindow AttachWindow(string windowId, IDfuiDispatcher dispatcher, IDfuiDialogPresenter presenter);
    /// <summary>
    /// 为 IDfuiDialogService 约定 Find Window 的调用边界，依据窗口对话框队列的当前状态处理。
    /// <para>Defines the find window operation for window dialog queues within IDfuiDialogService.</para>
    /// </summary>
    /// <param name="windowId">限定操作范围的窗口标识。 / Window identity delimiting the operation.</param>
    /// <returns>可用时返回 IDfuiDialogWindow，否则为空。 / A IDfuiDialogWindow when available, otherwise null.</returns>
    IDfuiDialogWindow? FindWindow(string windowId);
}
