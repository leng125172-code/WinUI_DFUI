// ============================================================================
// 文件名称 / File Name   : DfuiTaskOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Tasks
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiTaskService.cs 拆分 / Extracted from IDfuiTaskService.cs
// 功能说明 / Description : 将 QueueCapacity, MaxConcurrency, HistoryCapacity, EventCapacity 等关联数据传给 IDfuiTaskService，保持同一份上下文。
//                          Groups QueueCapacity, MaxConcurrency, HistoryCapacity, EventCapacity in a single DfuiTaskOptions context for IDfuiTaskService.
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
/// 在 TaskService 中隔离 DfuiTaskOptions 的后台任务与进度。
/// <para>Isolates background tasks and progress for DfuiTaskOptions within TaskService.</para>
/// </summary>
public sealed class DfuiTaskOptions
{
    /// <summary>
    /// 用于 DfuiTaskOptions 的 Queue Capacity 边界判断，应在分配或执行前核对。
    /// <para>Bounds queue capacity in DfuiTaskOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int QueueCapacity { get; set; } = 64;
    /// <summary>
    /// 同时执行的任务上限，排队任务不占用运行名额。
    /// <para>Maximum simultaneous executions, excluding queued work.</para>
    /// </summary>
    public int MaxConcurrency { get; set; } = 2;
    /// <summary>
    /// 用于 DfuiTaskOptions 的 History Capacity 边界判断，应在分配或执行前核对。
    /// <para>Bounds history capacity in DfuiTaskOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int HistoryCapacity { get; set; } = 100;
    /// <summary>
    /// 用于 DfuiTaskOptions 的 Event Capacity 边界判断，应在分配或执行前核对。
    /// <para>Bounds event capacity in DfuiTaskOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int EventCapacity { get; set; } = 256;
}
