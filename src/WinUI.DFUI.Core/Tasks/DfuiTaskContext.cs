// ============================================================================
// 文件名称 / File Name   : DfuiTaskContext.cs
// 项目/模块 / Module      : WinUI.DFUI.Tasks
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiTaskService.cs 拆分 / Extracted from IDfuiTaskService.cs
// 功能说明 / Description : 为 IDfuiTaskService 提供 ReportProgress 操作，调用范围由 DfuiTaskContext 限定。
//                          Provides ReportProgress operations for IDfuiTaskService through DfuiTaskContext.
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
/// 在 TaskService 中隔离 DfuiTaskContext 的后台任务与进度。
/// <para>Isolates background tasks and progress for DfuiTaskContext within TaskService.</para>
/// </summary>
public sealed class DfuiTaskContext
{
    private readonly Func<double, string?, bool> _report;
    internal DfuiTaskContext(Guid executionId, string definitionId, CancellationToken cancellationToken,
        Func<double, string?, bool> report)
    { ExecutionId = executionId; DefinitionId = definitionId; CancellationToken = cancellationToken; _report = report; }
    /// <summary>
    /// 用于在 DfuiTaskContext 范围内关联 Execution Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates execution id records within DfuiTaskContext independently of display text.</para>
    /// </summary>
    public Guid ExecutionId { get; }
    /// <summary>
    /// 用于在 DfuiTaskContext 范围内关联 Definition Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates definition id records within DfuiTaskContext independently of display text.</para>
    /// </summary>
    public string DefinitionId { get; }
    /// <summary>
    /// 向本次操作传播取消请求，不能替代资源释放确认。
    /// <para>Propagates cancellation for the operation without certifying resource release.</para>
    /// </summary>
    public CancellationToken CancellationToken { get; }
    /// <summary>
    /// DfuiTaskContext 处理 Report Progress 时使用 _report，结果受本次调用上下文约束。
    /// <para>Uses _report in the DfuiTaskContext path for report progress.</para>
    /// </summary>
    /// <param name="progress">传给 ReportProgress 的 double 输入。 / double input to ReportProgress.</param>
    /// <param name="message">本次投递或记录的消息。省略时为 <c>null</c>。 / Message to deliver or record. Defaults to <c>null</c>.</param>
    /// <returns>满足 ReportProgress 判定条件时为真。 / True when the report progress condition holds.</returns>
    public bool ReportProgress(double progress, string? message = null) => _report(progress, message);
}
