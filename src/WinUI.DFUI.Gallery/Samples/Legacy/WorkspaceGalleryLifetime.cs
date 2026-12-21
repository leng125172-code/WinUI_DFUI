// ============================================================================
// 文件名称 / File Name   : WorkspaceGalleryLifetime.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 WorkspaceGalleryPersistence.cs 拆分 / Extracted from WorkspaceGalleryPersistence.cs
// 功能说明 / Description : 为 WorkspaceGalleryPersistence 提供 StartAsync, StopAsync 操作，调用范围由 WorkspaceGalleryLifetime 限定。
//                          Provides StartAsync, StopAsync operations for WorkspaceGalleryPersistence through WorkspaceGalleryLifetime.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 WorkspaceGalleryPersistence。
//                          Map view data and interaction results to WorkspaceGalleryPersistence.
// 关键约束 / Constraints : 用稳定标识恢复布局，不能按本地化标题匹配。
//                          Restore layout using stable identifiers rather than translated titles.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Hosting;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Gallery.Samples.Legacy;

internal sealed class WorkspaceGalleryLifetime(WorkspaceGalleryPersistence persistence) : IHostedService
{
    /// <inheritdoc />
    /// <remarks>
    /// 进入宿主启动流程，调用方应等待初始化结果后再使用服务。
    /// <para>Starts the hosted operation. Await initialization before consuming the service.</para>
    /// </remarks>
    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    /// <inheritdoc />
    /// <remarks>
    /// 发起有序停机，取消等待不表示后台工作已经结束。
    /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
    /// </remarks>
    public Task StopAsync(CancellationToken cancellationToken) => persistence.StopAsync(cancellationToken);
}
