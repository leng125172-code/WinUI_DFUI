// ============================================================================
// 文件名称 / File Name   : DemoSubscriptionDiagnostics.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo / Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 统计当前设备订阅的积压、合并与投递延迟。
//                          Track backlog, coalescing and delivery delay in the current subscription.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 统计当前设备订阅的积压、合并与投递延迟。
//                          Track backlog, coalescing and delivery delay in the current subscription.
// 关键约束 / Constraints : 仅导出计数和时长，不保留设备数据。
//                          Keep counters and durations only, without device data.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using WinUI.DFUI.Communication;

namespace WinUI.DFUI.Demo.Communication;

internal sealed record DemoSubscriptionDiagnostics(long Offered, long Delivered, long Coalesced,
    long Dropped, int Buffered, int PeakBuffered, double? LatestReceiveToPumpMilliseconds)
{
    internal static DemoSubscriptionDiagnostics From(CommunicationSampleReadResult read, DateTimeOffset observed)
    {
        var stats = read.Statistics;
        // [AI-Note] 墙上时钟回拨时不报告负延迟。这里衡量收到最新样本至送达采集循环的时间，不是设备响应时间。
        // Suppress negative intervals after a wall-clock adjustment. This measures delivery to the pump, not device round-trip time.
        DateTimeOffset? received = read.Samples.Count == 0 ? null : read.Samples.Max(sample => sample.ReceivedAt);
        return new(stats.Offered, stats.Delivered, stats.Coalesced, stats.Dropped,
            stats.BufferedSamples, stats.PeakBufferedSamples,
            received is { } at && observed >= at ? (observed - at).TotalMilliseconds : null);
    }
}
