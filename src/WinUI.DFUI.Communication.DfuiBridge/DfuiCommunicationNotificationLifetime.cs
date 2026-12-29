// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationNotificationLifetime.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 将通知派发任务纳入宿主停机流程。
//                          Join notification dispatch during host shutdown.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 将通知派发任务纳入宿主停机流程。
//                          Join notification dispatch during host shutdown.
// 关键约束 / Constraints : 只管理内置桥接，保留外部实现的生命周期。
//                          Only manage the built-in bridge and leave custom implementations to their owners.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using Microsoft.Extensions.Hosting;

namespace WinUI.DFUI.Communication.DfuiBridge;

/// <summary>
/// 宿主退出时关闭内置桥接的通知入口。
/// <para>Stop the built-in bridge from accepting notifications on host shutdown.</para>
/// </summary>
/// <param name="bridge">当前宿主注入的观察服务。 / Observation service for this host.</param>
internal sealed class DfuiCommunicationNotificationLifetime(IDfuiCommunicationObservabilityBridge bridge) : IHostedService
{
    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    /// <remarks>
    /// 取消等待后可再次等待同一派发任务，取消不会中断调用方实现的显示回调。
    /// <para>A cancelled wait can be retried. Cancellation cannot interrupt a user-provided display callback.</para>
    /// </remarks>
    public Task StopAsync(CancellationToken cancellationToken) =>
        bridge is DfuiCommunicationObservabilityBridge builtIn
            ? builtIn.StopNotificationsAsync(cancellationToken)
            : Task.CompletedTask;
}
