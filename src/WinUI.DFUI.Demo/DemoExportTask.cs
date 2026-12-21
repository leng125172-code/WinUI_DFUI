// ============================================================================
// 文件名称 / File Name   : DemoExportTask.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Demo 中组织 DemoExportTask 的后台任务与进度。
//                          Coordinates background tasks and progress for DemoExportTask in Demo.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DemoExportTask。
//                          Map view data and interaction results to DemoExportTask.
// 关键约束 / Constraints : 取消请求与执行结束分别记录，释放资源前等待在途工作。
//                          Distinguish cancellation requests from completion and drain work before release.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Tasks;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 在 Demo 中组织 DemoExportTask 的后台任务与进度。
/// <para>A cancelable demonstration workload. It does not write or export production data.</para>
/// </summary>
public sealed class DemoExportTask : IDfuiTask
{
    /// <inheritdoc />
    /// <remarks>
    /// 在 DemoExportTask 中执行 Execute，等待 Delay 返回后再继续后续处理。
    /// <para>Coordinates execute in DemoExportTask, awaiting Delay before continuing.</para>
    /// </remarks>
    public async Task ExecuteAsync(DfuiTaskContext context)
    {
        for (int step = 0; step <= 20; step++)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            context.ReportProgress(step / 20d, string.Format(System.Globalization.CultureInfo.CurrentCulture,
                Localization.DemoText.Get("ExportProgress"), step * 5));
            await Task.Delay(750, context.CancellationToken).ConfigureAwait(false);
        }
    }
}
