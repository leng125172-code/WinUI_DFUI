// ============================================================================
// 文件名称 / File Name   : DfuiDialogOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Dialogs
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiDialogService.cs 拆分 / Extracted from IDfuiDialogService.cs
// 功能说明 / Description : 将 QueueCapacity 等关联数据传给 IDfuiDialogService，保持同一份上下文。
//                          Groups QueueCapacity in a single DfuiDialogOptions context for IDfuiDialogService.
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
/// 在 DialogService 中隔离 DfuiDialogOptions 的窗口对话框队列。
/// <para>Isolates window dialog queues for DfuiDialogOptions within DialogService.</para>
/// </summary>
public sealed class DfuiDialogOptions
{
    /// <summary>
    /// 用于 DfuiDialogOptions 的 Queue Capacity 边界判断，应在分配或执行前核对。
    /// <para>Waiting requests per window, excluding its currently displayed dialog.</para>
    /// </summary>
    public int QueueCapacity { get; set; } = 32;
}
