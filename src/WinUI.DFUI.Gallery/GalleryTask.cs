// ============================================================================
// 文件名称 / File Name   : GalleryTask.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Gallery 中组织 GalleryTask 的后台任务与进度。
//                          Coordinates background tasks and progress for GalleryTask in Gallery.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryTask。
//                          Map view data and interaction results to GalleryTask.
// 关键约束 / Constraints : 取消请求与执行结束分别记录，释放资源前等待在途工作。
//                          Distinguish cancellation requests from completion and drain work before release.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Tasks;
namespace WinUI.DFUI.Gallery;
/// <summary>
/// 在 Gallery 中组织 GalleryTask 的后台任务与进度。
/// <para>Coordinates background tasks and progress for GalleryTask in Gallery.</para>
/// </summary>
/// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
public sealed class GalleryTask(GallerySession session) : IDfuiTask
{
    /// <inheritdoc />
    /// <remarks>
    /// 在 GalleryTask 中执行 Execute，等待 Delay 返回后再继续后续处理。
    /// <para>Coordinates execute in GalleryTask, awaiting Delay before continuing.</para>
    /// </remarks>
    public async Task ExecuteAsync(DfuiTaskContext context)
    {
        for (int step = 0; step <= 10; step++)
        {
            context.ReportProgress(step / 10d, session.Get("Sample_tasks"));
            await Task.Delay(Models.GalleryActivityCode.TaskStepMilliseconds, context.CancellationToken).ConfigureAwait(false);
        }
    }
}
