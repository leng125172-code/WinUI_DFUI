// ============================================================================
// 文件名称 / File Name   : DemoCommunicationDiagnostics.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo / Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 按会话汇总命令和订阅计数。
//                          Summarize command and subscription counters for a single session.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 按会话汇总命令和订阅计数。
//                          Summarize command and subscription counters for a single session.
// 关键约束 / Constraints : 只保留当前会话的统计，投递延迟从样本接收时刻起算。
//                          Keep only current-session counters and measure delivery delay from sample receipt.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;

namespace WinUI.DFUI.Demo.Communication;

internal sealed record DemoCommunicationDiagnostics(long SessionGeneration, int Retries,
    CommunicationSessionFailure? Failure, CommunicationFailureKind? FailureKind,
    int? CommandsQueued, long? CommandsRejected, DemoSubscriptionDiagnostics? Subscription,
    DemoNotificationCounts Notifications)
{
    internal static DemoCommunicationDiagnostics From(CommunicationManagedSessionSnapshot device,
        DfuiCommunicationObservabilitySnapshot observation, DemoSubscriptionDiagnostics? subscription)
    {
        var fault = device.LastFaults.LastOrDefault();
        return new(device.Session.Generation, device.RetriesUsed, fault?.Failure, fault?.Kind,
            device.Commands?.Queued, device.Commands?.Rejected, subscription,
            new(observation.NotificationsAccepted, observation.NotificationsRejected));
    }
}
