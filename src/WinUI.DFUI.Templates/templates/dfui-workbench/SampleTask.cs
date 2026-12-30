// ============================================================================
// 文件名称 / File Name   : SampleTask.cs
// 项目/模块 / Module      : DFUI_APP_NAMESPACE
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-30 Codex 记录实际完成的步骤 / Report completed steps
// 功能说明 / Description : 演示后台任务的进度上报、取消和完成日志。
//                          Demonstrate task progress, cancellation and completion logging.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 SampleTask。
//                          Map view data and interaction results to SampleTask.
// 关键约束 / Constraints : 取消请求与执行结束分别记录，释放资源前等待在途工作。
//                          Distinguish cancellation requests from completion and drain work before release.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Tasks;

namespace DFUI_APP_NAMESPACE;

/// <summary>
/// 分十步执行本地示例。任务列表保留最后一次进度，最终状态由任务服务设置。
/// <para>Run ten local steps. The task list retains the last progress message and the service sets the final state.</para>
/// </summary>
/// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
public sealed class SampleTask(ILogger<SampleTask> logger) : IDfuiTask
{
    /// <summary>
    /// 每完成一步再报告进度，取消时保留已完成的步数。
    /// <para>Report a step only after it finishes so a cancellation preserves the last completed count.</para>
    /// </summary>
    /// <param name="context">当前任务的进度、编号和取消信号。 / Progress, identity and cancellation for this execution.</param>
    /// <returns>全部步骤结束并记录完成日志后返回。 / Completes after all steps and the completion log.</returns>
    /// <exception cref="OperationCanceledException">任务收到取消请求。 / The execution was canceled.</exception>
    public async Task ExecuteAsync(DfuiTaskContext context)
    {
        const int steps = 10;
        for (int completed = 0; completed <= steps; completed++)
        {
            if (completed > 0)
                await Task.Delay(200, context.CancellationToken).ConfigureAwait(false);
            context.CancellationToken.ThrowIfCancellationRequested();
            string message = string.Format(CultureInfo.CurrentCulture, WorkbenchText.Get("TaskProgress"), completed, steps);
            context.ReportProgress((double)completed / steps, message);
        }
        logger.LogInformation("Sample task {ExecutionId} completed.", context.ExecutionId);
    }
}
