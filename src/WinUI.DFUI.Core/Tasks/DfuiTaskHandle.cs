// ============================================================================
// 文件名称 / File Name   : DfuiTaskHandle.cs
// 项目/模块 / Module      : WinUI.DFUI.Tasks
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiTaskService.cs 拆分 / Extracted from IDfuiTaskService.cs
// 功能说明 / Description : 将 ExecutionId, Completion, Snapshot 等关联数据传给 IDfuiTaskService，保持同一份上下文。
//                          Groups ExecutionId, Completion, Snapshot in a single DfuiTaskHandle context for IDfuiTaskService.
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
/// 在 TaskService 中隔离 DfuiTaskHandle 的后台任务与进度。
/// <para>Isolates background tasks and progress for DfuiTaskHandle within TaskService.</para>
/// </summary>
public sealed class DfuiTaskHandle
{
    private readonly Func<DfuiTaskSnapshot> _snapshot;
    internal DfuiTaskHandle(Guid executionId, Task<DfuiTaskSnapshot> completion, Func<DfuiTaskSnapshot> snapshot)
    { ExecutionId = executionId; Completion = completion; _snapshot = snapshot; }
    /// <summary>
    /// 用于在 DfuiTaskHandle 范围内关联 Execution Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates execution id records within DfuiTaskHandle independently of display text.</para>
    /// </summary>
    public Guid ExecutionId { get; }
    /// <summary>
    /// 供所有者观察最终结果，不能用任务已创建来推断成功。
    /// <para>Lets the owner observe the final outcome independently of task creation.</para>
    /// </summary>
    public Task<DfuiTaskSnapshot> Completion { get; }
    /// <summary>
    /// 供使用方核对当前观测结果，不能用于推断后续变化。
    /// <para>Exposes the observed state without predicting later transitions.</para>
    /// </summary>
    public DfuiTaskSnapshot Snapshot => _snapshot();
}
