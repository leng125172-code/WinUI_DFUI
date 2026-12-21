// ============================================================================
// 文件名称 / File Name   : ExportTask.cs
// 项目/模块 / Module      : WinUI.DFUI.RuntimeTaskSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 Program.cs 拆分 / Extracted from Program.cs
// 功能说明 / Description : 首次执行报告进度后失败，供测试核对重试标识和资源释放。
//                          Fails the first attempt after reporting progress to test retry identity and disposal.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 通过独立用例核对后台任务与进度。
//                          Checks background tasks and progress using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Tasks;

internal sealed class ExportTask(Probe probe, Lease lease) : IDfuiTask
{
    /// <inheritdoc />
    /// <remarks>
    /// 在 ExportTask 中执行 Execute，等待 Delay 返回后再继续后续处理。
    /// <para>Coordinates execute in ExportTask, awaiting Delay before continuing.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>Interlocked.Increment(ref probe.Attempts) == 1</c>。 / Rejected when a guard holds, including <c>Interlocked.Increment(ref probe.Attempts) == 1</c>.</exception>
    public async Task ExecuteAsync(DfuiTaskContext context)
    {
        GC.KeepAlive(lease);
        context.ReportProgress(0.25, "reading");
        await Task.Delay(10, context.CancellationToken);
        if (Interlocked.Increment(ref probe.Attempts) == 1) throw new InvalidOperationException("package retry fixture");
        context.ReportProgress(0.75, "writing");
    }
}
