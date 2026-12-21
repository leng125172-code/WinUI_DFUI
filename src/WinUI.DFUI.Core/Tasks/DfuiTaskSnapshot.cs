// ============================================================================
// 文件名称 / File Name   : DfuiTaskSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Tasks
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiTaskService.cs 拆分 / Extracted from IDfuiTaskService.cs
// 功能说明 / Description : 为 IDfuiTaskService 提供 ToString 操作，调用范围由 DfuiTaskSnapshot 限定。
//                          Provides ToString operations for IDfuiTaskService through DfuiTaskSnapshot.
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
/// 在 TaskService 中隔离 DfuiTaskSnapshot 的后台任务与进度。
/// <para>An immutable execution state. Revision increases for every accepted change.</para>
/// </summary>
public sealed class DfuiTaskSnapshot
{
    internal DfuiTaskSnapshot(Guid executionId, string definitionId, Guid? retryOfExecutionId,
        DfuiTaskState state, long revision, double progress, string? message, bool cancellationRequested,
        string? error, DateTimeOffset queuedAt, DateTimeOffset? startedAt, DateTimeOffset? finishedAt)
    {
        ExecutionId = executionId; DefinitionId = definitionId; RetryOfExecutionId = retryOfExecutionId;
        State = state; Revision = revision; Progress = progress; Message = message;
        CancellationRequested = cancellationRequested; Error = error;
        QueuedAt = queuedAt; StartedAt = startedAt; FinishedAt = finishedAt;
    }
    /// <summary>
    /// 用于在 DfuiTaskSnapshot 范围内关联 Execution Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates execution id records within DfuiTaskSnapshot independently of display text.</para>
    /// </summary>
    public Guid ExecutionId { get; }
    /// <summary>
    /// 用于在 DfuiTaskSnapshot 范围内关联 Definition Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates definition id records within DfuiTaskSnapshot independently of display text.</para>
    /// </summary>
    public string DefinitionId { get; }
    /// <summary>
    /// 用于在 DfuiTaskSnapshot 范围内关联 Retry Of Execution Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates retry of execution id records within DfuiTaskSnapshot independently of display text.</para>
    /// </summary>
    public Guid? RetryOfExecutionId { get; }
    /// <summary>
    /// 当前生命周期或显示阶段，使用前核对是否发生转换。
    /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
    /// </summary>
    public DfuiTaskState State { get; }
    /// <summary>
    /// 供提交方检测并发修改，使用前应与当前版本核对。
    /// <para>Lets a submitter detect concurrent changes by comparing revisions.</para>
    /// </summary>
    public long Revision { get; }
    /// <summary>
    /// 当前执行进度，完成状态以最终结果为准。
    /// <para>Execution progress independent of the final outcome.</para>
    /// </summary>
    public double Progress { get; }
    /// <summary>
    /// 供 DfuiTaskSnapshot 呈现 Message，不作为持久化标识。
    /// <para>Presentation text for DfuiTaskSnapshot message. Do not use it as a persisted key.</para>
    /// </summary>
    public string? Message { get; }
    /// <summary>
    /// 供 DfuiTaskSnapshot 在处理 Cancellation Requested 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for cancellation requested in DfuiTaskSnapshot. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CancellationRequested { get; }
    /// <summary>
    /// 供 DfuiTaskSnapshot 处理后台任务与进度时使用的 Error，按 string? 契约传递。
    /// <para>Carries error as string? for background tasks and progress in DfuiTaskSnapshot.</para>
    /// </summary>
    public string? Error { get; }
    /// <summary>
    /// 任务进入等待队列的时刻，用于计算排队时长。
    /// <para>Enqueue time used to measure queue delay.</para>
    /// </summary>
    public DateTimeOffset QueuedAt { get; }
    /// <summary>
    /// 实际开始处理的时刻，计算耗时时应与排队时间分开。
    /// <para>Execution start time, separate from time spent waiting in a queue.</para>
    /// </summary>
    public DateTimeOffset? StartedAt { get; }
    /// <summary>
    /// 任务结束时间，成功与否需结合最终状态判断。
    /// <para>End time. Consult the final state to determine success.</para>
    /// </summary>
    public DateTimeOffset? FinishedAt { get; }
    /// <inheritdoc />
    /// <remarks>
    /// 生成 DfuiTaskSnapshot 的文本表示，不用作稳定的序列化协议。
    /// <para>Formats DfuiTaskSnapshot for display without defining a persistence format.</para>
    /// </remarks>
    public override string ToString() => DefinitionId;
}
