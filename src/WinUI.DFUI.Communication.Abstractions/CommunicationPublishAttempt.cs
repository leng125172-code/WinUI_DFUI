// ============================================================================
// 文件名称 / File Name   : CommunicationPublishAttempt.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationMessageContracts.cs 拆分 / Extracted from CommunicationMessageContracts.cs
// 功能说明 / Description : 在锁内推进单条消息的发布状态。开始发送后，取消不能抹去潜在的外部影响。
//                          Serializes stage transitions for one message. Cancellation cannot erase possible effects once sending starts.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 按连接和操作标识跟踪消息准入及应答。
//                          Tracks admission and acknowledgements by connection and operation identity.
// 关键约束 / Constraints : 只有宿主接纳新消息后才能确认，协议应答不证明下游已处理。
//                          Acknowledge new messages only after host admission. Protocol replies do not prove downstream processing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Text;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 在锁内推进单条消息的发布状态。开始发送后，取消不能抹去潜在的外部影响。
/// <para>Serializes stage transitions for one message. Cancellation cannot erase possible effects once sending starts.</para>
/// </summary>
public sealed class CommunicationPublishAttempt
{
    private readonly object _gate = new();
    private CommunicationPublishProgress _progress = new(CommunicationPublishStage.PendingSend,
        CommunicationPublishFailure.None);

    /// <summary>
    /// 初始化为待发送，实际入队由宿主决定。
    /// <para>Starts pending. The host decides whether to admit the request.</para>
    /// </summary>
    /// <param name="request">待跟踪的发布意图。 / Publication intent to track.</param>
    /// <exception cref="ArgumentNullException">必需的引用参数为空。 / A required reference argument is null.</exception>
    public CommunicationPublishAttempt(CommunicationPublishRequest request)
    {
        Request = request ?? throw new ArgumentNullException(nameof(request));
    }

    /// <summary>
    /// 本次发布始终绑定同一消息和连接。
    /// <para>Original message and connection bound to this attempt.</para>
    /// </summary>
    public CommunicationPublishRequest Request { get; }

    /// <summary>
    /// 在锁内读取一致的发布状态。
    /// <para>Reads a consistent progress snapshot under the lock.</para>
    /// </summary>
    /// <returns>已记录的阶段和原因，不代表读写已结束。 / Recorded stage and reason without certifying I/O completion.</returns>
    public CommunicationPublishProgress GetSnapshot()
    {
        lock (_gate) return _progress;
    }

    /// <summary>
    /// 必须在产生外部影响前调用。返回假时禁止发送。
    /// <para>Call immediately before any possible external effect. Never send on a false result.</para>
    /// </summary>
    /// <param name="ownerSession">持有当前传输通道的会话。 / Session owning the active transport.</param>
    /// <returns>仅当前会话首次登记待发送消息时为真。 / True only on the first transition from pending by the matching session.</returns>
    /// <exception cref="ArgumentNullException">必需的引用参数为空。 / A required reference argument is null.</exception>
    public bool TryBeginSend(CommunicationSessionId ownerSession)
    {
        ArgumentNullException.ThrowIfNull(ownerSession);
        lock (_gate)
        {
            // [AI-Note] 会话核对和状态推进必须共用同一把锁，避免取消与发送同时获准。
            // [AI-Note] Check ownership and advance state under the same lock so cancellation and sending cannot both win.
            if (ownerSession != Request.Session || _progress.Stage != CommunicationPublishStage.PendingSend)
                return false;
            _progress = new(CommunicationPublishStage.Sent, CommunicationPublishFailure.None);
            return true;
        }
    }

    /// <summary>
    /// 仅拒绝未开始发送的请求，不覆盖发送后的证据。
    /// <para>Rejects a pending request without overwriting later evidence.</para>
    /// </summary>
    /// <param name="reason">已定义且非 None 的失败原因。 / Defined failure reason other than None.</param>
    /// <returns>仍在等待且成功记录拒绝时为真。 / True only when a pending request was rejected.</returns>
    /// <exception cref="ArgumentOutOfRangeException">原因为 None 或未定义。 / The reason is None or undefined.</exception>
    public bool TryRejectBeforeSend(CommunicationPublishFailure reason)
    {
        RequireFailure(reason);
        lock (_gate)
        {
            if (_progress.Stage != CommunicationPublishStage.PendingSend) return false;
            _progress = new(CommunicationPublishStage.RejectedBeforeSend, reason);
            return true;
        }
    }

    /// <summary>
    /// 仅在收到实际协议应答后调用，不能据此确认下游已处理。
    /// <para>Call only after a protocol acknowledgement. Downstream processing remains unconfirmed.</para>
    /// </summary>
    /// <param name="ownerSession">持有当前传输通道的会话。 / Session owning the active transport.</param>
    /// <returns>当前会话成功确认已发送消息时为真。 / True for a matching sent message newly acknowledged.</returns>
    /// <exception cref="ArgumentNullException">必需的引用参数为空。 / A required reference argument is null.</exception>
    public bool TryAcknowledgeProtocol(CommunicationSessionId ownerSession)
        => CompleteSent(ownerSession, CommunicationPublishStage.ProtocolAcknowledged, CommunicationPublishFailure.None);

    /// <summary>
    /// 仅适用于无发布应答的模式。MQTT QoS 1 或 2 的本地发送成功不满足条件。
    /// <para>Only for modes without publication acknowledgements. Local MQTT QoS 1 or 2 send success does not qualify.</para>
    /// </summary>
    /// <param name="ownerSession">持有当前传输通道的会话。 / Session owning the active transport.</param>
    /// <returns>当前会话成功记录本地传输接收时为真。 / True when local transport acceptance was recorded for the matching send.</returns>
    /// <exception cref="ArgumentNullException">必需的引用参数为空。 / A required reference argument is null.</exception>
    public bool TryAcceptTransport(CommunicationSessionId ownerSession)
        => CompleteSent(ownerSession, CommunicationPublishStage.TransportAccepted, CommunicationPublishFailure.None);

    /// <summary>
    /// 记录无法核实的发送结果，实际读写仍由所有者负责等待。
    /// <para>Records an unresolved send. The owner must still drain the actual I/O.</para>
    /// </summary>
    /// <param name="ownerSession">持有当前传输通道的会话。 / Session owning the active transport.</param>
    /// <param name="reason">已定义且非 None 的失败原因。 / Defined failure reason other than None.</param>
    /// <returns>当前会话的已发送消息转为结果未知时为真。 / True for a matching send newly marked indeterminate.</returns>
    /// <exception cref="ArgumentNullException">必需的引用参数为空。 / A required reference argument is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">原因为 None 或未定义。 / The reason is None or undefined.</exception>
    public bool TryMarkIndeterminate(CommunicationSessionId ownerSession, CommunicationPublishFailure reason)
    {
        RequireFailure(reason);
        return CompleteSent(ownerSession, CommunicationPublishStage.Indeterminate, reason);
    }

    private bool CompleteSent(CommunicationSessionId ownerSession, CommunicationPublishStage stage,
        CommunicationPublishFailure reason)
    {
        ArgumentNullException.ThrowIfNull(ownerSession);
        lock (_gate)
        {
            if (ownerSession != Request.Session || _progress.Stage != CommunicationPublishStage.Sent)
                return false;
            _progress = new(stage, reason);
            return true;
        }
    }

    private static void RequireFailure(CommunicationPublishFailure reason)
    {
        if (reason == CommunicationPublishFailure.None || !Enum.IsDefined(reason))
            throw new ArgumentOutOfRangeException(nameof(reason));
    }
}
