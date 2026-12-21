// ============================================================================
// 文件名称 / File Name   : IDfuiTaskService.cs
// 项目/模块 / Module      : WinUI.DFUI.Tasks
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 TaskService 中的后台任务与进度。
//                          Handles background tasks and progress in TaskService.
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
/// 处理 TaskService 中的后台任务与进度。
/// <para>Handles background tasks and progress in TaskService.</para>
/// </summary>
public interface IDfuiTaskService
{
    /// <summary>
    /// 在 IDfuiTaskService 中调度 Enqueue，调用方需要观察异步结果及异常。
    /// <para>Coordinates enqueue in IDfuiTaskService. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="definitionId">传给 Enqueue 的 string 输入。 / string input to Enqueue.</param>
    /// <returns>异步完成后提供 Enqueue 的处理结果。 / Await for the result of enqueue.</returns>
    DfuiTaskHandle Enqueue(string definitionId);
    /// <summary>
    /// 在 IDfuiTaskService 中调度 Retry，调用方需要观察异步结果及异常。
    /// <para>Coordinates retry in IDfuiTaskService. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="executionId">传给 Retry 的 Guid 输入。 / Guid input to Retry.</param>
    /// <returns>异步完成后提供 Retry 的处理结果。 / Await for the result of retry.</returns>
    DfuiTaskHandle Retry(Guid executionId);
    /// <summary>
    /// 为 IDfuiTaskService 约定 Cancel 的调用边界，依据后台任务与进度的当前状态处理。
    /// <para>Defines the cancel operation for background tasks and progress within IDfuiTaskService.</para>
    /// </summary>
    /// <param name="executionId">传给 Cancel 的 Guid 输入。 / Guid input to Cancel.</param>
    /// <returns>满足 Cancel 判定条件时为真。 / True when the cancel condition holds.</returns>
    bool Cancel(Guid executionId);
    /// <summary>
    /// 在调用时取得状态视图，后续状态变化需重新读取。
    /// <para>Captures the state visible at the call. Read again to observe later transitions.</para>
    /// </summary>
    /// <param name="executionId">传给 GetSnapshot 的 Guid 输入。 / Guid input to GetSnapshot.</param>
    /// <returns>异步完成后提供 GetSnapshot 的处理结果。 / Await for the result of get snapshot.</returns>
    DfuiTaskSnapshot? GetSnapshot(Guid executionId);
    /// <summary>
    /// 在 IDfuiTaskService 中调度 Get Snapshots，调用方需要观察异步结果及异常。
    /// <para>Coordinates get snapshots in IDfuiTaskService. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <returns>异步完成后提供 GetSnapshots 的处理结果。 / Await for the result of get snapshots.</returns>
    IReadOnlyList<DfuiTaskSnapshot> GetSnapshots();
    /// <summary>
    /// 供 IDfuiTaskService 处理后台任务与进度时使用的 DroppedEvents，按 long 契约传递。
    /// <para>Carries dropped events as long for background tasks and progress in IDfuiTaskService.</para>
    /// </summary>
    long DroppedEvents { get; }
    /// <summary>
    /// 供 IDfuiTaskService 处理后台任务与进度时使用的 FailedEvents，按 long 契约传递。
    /// <para>Carries failed events as long for background tasks and progress in IDfuiTaskService.</para>
    /// </summary>
    long FailedEvents { get; }
}
