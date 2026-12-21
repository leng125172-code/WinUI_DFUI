// ============================================================================
// 文件名称 / File Name   : SampleTask.cs
// 项目/模块 / Module      : DFUI_APP_NAMESPACE
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 DFUI_APP_NAMESPACE 中组织 SampleTask 的后台任务与进度。
//                          Coordinates background tasks and progress for SampleTask in DFUI_APP_NAMESPACE.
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
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Tasks;

namespace DFUI_APP_NAMESPACE;

/// <summary>
/// 在 DFUI_APP_NAMESPACE 中组织 SampleTask 的后台任务与进度。
/// <para>Coordinates background tasks and progress for SampleTask in DFUI_APP_NAMESPACE.</para>
/// </summary>
/// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
public sealed class SampleTask(ILogger<SampleTask> logger) : IDfuiTask
{
    /// <inheritdoc />
    /// <remarks>
    /// 在 SampleTask 中执行 Execute，等待 Delay 返回后再继续后续处理。
    /// <para>Coordinates execute in SampleTask, awaiting Delay before continuing.</para>
    /// </remarks>
    public async Task ExecuteAsync(DfuiTaskContext context)
    {
        for (int step = 0; step <= 10; step++)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            context.ReportProgress(step / 10d, WorkbenchText.Get("TaskProgress"));
            await Task.Delay(200, context.CancellationToken).ConfigureAwait(false);
        }
        logger.LogInformation("Sample task completed: {ExecutionId}", context.ExecutionId);
    }
}
