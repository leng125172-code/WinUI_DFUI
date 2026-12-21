// ============================================================================
// 文件名称 / File Name   : CommunicationSampleSubscriptionSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSampleSubscription.cs 拆分 / Extracted from CommunicationSampleSubscription.cs
// 功能说明 / Description : 为 CommunicationSampleSubscription 提供 BufferedAgeAt 操作，调用范围由 CommunicationSampleSubscriptionSnapshot 限定。
//                          Provides BufferedAgeAt operations for CommunicationSampleSubscription through CommunicationSampleSubscriptionSnapshot.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationSampleSubscription 的数据边界。
//                          Coordinates data exchanged with CommunicationSampleSubscription in Communication.
// 关键约束 / Constraints : 订阅释放后不得继续将回调派发给原使用者。
//                          Stop delivery to a subscriber after it is released.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 将 CommunicationSampleSubscription 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related CommunicationSampleSubscription fields together for a single invocation.</para>
/// </summary>
/// <param name="Session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
/// <param name="Completed">数据源已结束，读取方应结合剩余数据判断何时退出。 / The source has completed. Check remaining buffered data before ending the read loop.</param>
/// <param name="Disposed">资源清理后的终止标志，后续调用不得复用已释放实例。 / Terminal disposal flag guarding against reuse of released resources.</param>
/// <param name="Reading">本次调用的 Reading 输入，按 bool 约定处理。 / bool input for reading in this operation.</param>
/// <param name="BufferedSamples">订阅方尚未取走的采样值数量。 / Buffered samples awaiting consumption.</param>
/// <param name="BufferedBytes">缓冲区已计入容量限制的字节数。 / Buffered bytes charged against the capacity limit.</param>
/// <param name="PeakBufferedSamples">订阅缓冲区同时保留的最大样本数。 / Maximum number of samples buffered at once.</param>
/// <param name="PeakBufferedBytes">缓冲区同时占用的最高字节数。 / Peak simultaneous buffer usage in bytes.</param>
/// <param name="Offered">本次调用的 Offered 输入，按 long 约定处理。 / long input for offered in this operation.</param>
/// <param name="Delivered">已交付给读取方的消息数量。 / Messages handed to the reader.</param>
/// <param name="Coalesced">因同一项已有待处理值而合并的更新数。 / Updates merged with pending data for the same item.</param>
/// <param name="Dropped">未保留在缓冲区的更新数，排查消费滞后时一并核对。 / Updates discarded during buffering, useful for diagnosing consumer lag.</param>
/// <param name="OldestBufferedReceivedAt">当前积压样本中最早的接收时间，可用于估算消费滞后。 / Earliest receipt time among pending samples, used to estimate consumer lag.</param>
public sealed record CommunicationSampleSubscriptionSnapshot(CommunicationSessionId Session, bool Completed, bool Disposed,
    bool Reading, int BufferedSamples, long BufferedBytes, int PeakBufferedSamples, long PeakBufferedBytes,
    long Offered, long Delivered, long Coalesced, long Dropped, DateTimeOffset? OldestBufferedReceivedAt)
{
    /// <summary>
    /// 为 CommunicationSampleSubscriptionSnapshot 约定 Buffered Age At 的调用边界，依据订阅与数据分发的当前状态处理。
    /// <para>Defines the buffered age at operation for subscriptions and delivery within CommunicationSampleSubscriptionSnapshot.</para>
    /// </summary>
    /// <param name="observedAt">传给 BufferedAgeAt 的 DateTimeOffset 输入。 / DateTimeOffset input to BufferedAgeAt.</param>
    /// <returns>供调用方继续处理的 TimeSpan 结果。 / TimeSpan result for the caller of buffered age at.</returns>
    public TimeSpan BufferedAgeAt(DateTimeOffset observedAt) => OldestBufferedReceivedAt is { } oldest && observedAt >= oldest ? observedAt - oldest : TimeSpan.Zero;
}
