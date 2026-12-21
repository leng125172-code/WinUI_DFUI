// ============================================================================
// 文件名称 / File Name   : DfuiTaskEvent.cs
// 项目/模块 / Module      : WinUI.DFUI.Tasks
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiTaskService.cs 拆分 / Extracted from IDfuiTaskService.cs
// 功能说明 / Description : 将 Kind, Snapshot 等关联数据传给 IDfuiTaskService，保持同一份上下文。
//                          Groups Kind, Snapshot in a single DfuiTaskEvent context for IDfuiTaskService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 在 Tasks 内协调调用方和 TaskService 的数据边界。
//                          Coordinates data exchanged with TaskService in Tasks.
// 关键约束 / Constraints : 取消请求与执行结束分别记录，释放资源前等待在途工作。
//                          Distinguish cancellation requests from completion and drain work before release.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Threading.Channels;
using WinUI.DFUI.Messaging;

namespace WinUI.DFUI.Tasks;

/// <summary>
/// 在 TaskService 中隔离 DfuiTaskEvent 的后台任务与进度。
/// <para>Best-effort host-local notification. Query snapshots to recover from event overflow.</para>
/// </summary>
public sealed class DfuiTaskEvent
{
    internal DfuiTaskEvent(DfuiTaskEventKind kind, DfuiTaskSnapshot snapshot) { Kind = kind; Snapshot = snapshot; }
    /// <summary>
    /// 供 DfuiTaskEvent 处理后台任务与进度时使用的 Kind，按 DfuiTaskEventKind 契约传递。
    /// <para>Carries kind as DfuiTaskEventKind for background tasks and progress in DfuiTaskEvent.</para>
    /// </summary>
    public DfuiTaskEventKind Kind { get; }
    /// <summary>
    /// 供使用方核对当前观测结果，不能用于推断后续变化。
    /// <para>Exposes the observed state without predicting later transitions.</para>
    /// </summary>
    public DfuiTaskSnapshot Snapshot { get; }
}
