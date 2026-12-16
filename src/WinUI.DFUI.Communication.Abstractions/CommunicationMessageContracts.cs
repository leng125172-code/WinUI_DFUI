// ============================================================================
// 文件名称 / File Name   : CommunicationMessageContracts.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
// 功能说明 / Description : 规定消息接收、发布和订阅就绪的会话契约。
//                          Defines session contracts for receiving, publishing and subscription readiness.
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
/// 保存接收到的应用消息，与寄存器样本分开处理。
/// <para>Captures one inbound application message separately from register samples.</para>
/// </summary>
public sealed class CommunicationMessageEnvelope
{
    private readonly byte[] _payload;

    /// <summary>
    /// 按路由预算检查消息体并保留来源和接收时间。
    /// <para>Checks the route budget and records source and receiver times.</para>
    /// </summary>
    /// <param name="session">绑定消息的连接代次。 / Connection generation bound to this message.</param>
    /// <param name="routeId">最长 256 个字符的应用路由键。 / Application route key up to 256 characters.</param>
    /// <param name="sequence">非负接收序号。 / Nonnegative receive sequence.</param>
    /// <param name="payload">允许零字节，构造时复制。 / Copied on construction and may be empty.</param>
    /// <param name="receivedAt">接收端到达时间。 / Arrival time at the receiver.</param>
    /// <param name="sourceTimestamp">来源提供的时间，未提供时为空。 / Optional timestamp supplied by the source.</param>
    /// <param name="maximumPayloadBytes">本路由的非负载荷上限，默认 65536 字节。 / Nonnegative route limit, default 65536 bytes.</param>
    /// <exception cref="ArgumentNullException">必需的引用参数为空。 / A required reference argument is null.</exception>
    /// <exception cref="ArgumentException">设备或路由标识无效。 / The device or route identifier is invalid.</exception>
    /// <exception cref="ArgumentOutOfRangeException">序号或预算为负，或消息超限。 / Negative sequence or budget, or an oversized body.</exception>
    public CommunicationMessageEnvelope(CommunicationSessionId session, string routeId, long sequence,
        byte[] payload, DateTimeOffset receivedAt, DateTimeOffset? sourceTimestamp = null,
        int maximumPayloadBytes = 65_536)
    {
        ArgumentNullException.ThrowIfNull(session);
        _ = CommunicationDeviceDefinition.ValidateIdentity(session.DeviceId, 128, nameof(session));
        RouteId = CommunicationDeviceDefinition.ValidateIdentity(routeId, 256, nameof(routeId));
        if (sequence < 0) throw new ArgumentOutOfRangeException(nameof(sequence));
        ArgumentNullException.ThrowIfNull(payload);
        if (maximumPayloadBytes < 0 || payload.Length > maximumPayloadBytes)
            throw new ArgumentOutOfRangeException(nameof(maximumPayloadBytes), "Message payload exceeds its configured budget.");
        Session = session;
        Sequence = sequence;
        ReceivedAt = receivedAt;
        SourceTimestamp = sourceTimestamp;
        _payload = payload.ToArray();
        PayloadSizeBytes = (long)Encoding.UTF8.GetByteCount(session.DeviceId)
            + Encoding.UTF8.GetByteCount(RouteId) + _payload.Length;
    }

    /// <summary>
    /// 接收所属连接，用于拒收旧会话消息。
    /// <para>Identifies the receiving connection so old-session messages can be discarded.</para>
    /// </summary>
    public CommunicationSessionId Session { get; }
    /// <summary>
    /// 供应用匹配的路由键，禁止将原始主题和端点作为日志标签。
    /// <para>Application routing key. Do not log raw topics or endpoints as labels.</para>
    /// </summary>
    public string RouteId { get; }
    /// <summary>
    /// 供接收方执行会话内顺序检查的序号。
    /// <para>Sequence used by the receiver to enforce ordering within a session.</para>
    /// </summary>
    public long Sequence { get; }
    /// <summary>
    /// 接收端记录的到达时刻，独立于来源时钟。
    /// <para>Arrival time measured independently of the source clock.</para>
    /// </summary>
    public DateTimeOffset ReceivedAt { get; }
    /// <summary>
    /// 对端提供的可选时间，不能推定与本机同步。
    /// <para>Optional remote time without an assumption of synchronized clocks.</para>
    /// </summary>
    public DateTimeOffset? SourceTimestamp { get; }
    /// <summary>
    /// 消息体字节数，不计设备和路由标识。
    /// <para>Body bytes excluding device and route identifiers.</para>
    /// </summary>
    public int PayloadLength => _payload.Length;
    /// <summary>
    /// 接收预算计入设备与路由的 UTF-8 字节及消息体，不含协议帧头。
    /// <para>Receive budget includes UTF-8 device and route identifiers and the body, excluding frame headers.</para>
    /// </summary>
    public long PayloadSizeBytes { get; }
    /// <summary>
    /// 复制消息体，调用方可以独立处理返回的数组。
    /// <para>Copies the message body so callers can process the array independently.</para>
    /// </summary>
    /// <returns>与原始缓冲区隔离的字节副本。 / Byte copy isolated from the original buffer.</returns>
    public byte[] GetPayloadCopy() => _payload.ToArray();
}

/// <summary>
/// 构造出站意图时不连接设备或代理。调用方须另行授权并通过有界队列准入。
/// <para>Constructs an outbound intent without contacting a broker or device. Callers must authorize it and obtain bounded queue admission.</para>
/// </summary>
public sealed class CommunicationPublishRequest
{
    private readonly byte[] _payload;

    /// <summary>
    /// 复制待发布内容并按路由校验大小，不推定协议本身的长度限制。
    /// <para>Copies outbound data under a route budget without assuming a universal protocol size limit.</para>
    /// </summary>
    /// <param name="session">绑定消息的连接代次。 / Connection generation bound to this message.</param>
    /// <param name="operationId">用于去重的非空操作标识。 / Nonempty operation ID for deduplication.</param>
    /// <param name="actorId">最长 256 个字符的发起方标识。 / Initiator ID up to 256 characters.</param>
    /// <param name="routeId">最长 256 个字符的应用路由键。 / Application route key up to 256 characters.</param>
    /// <param name="payload">允许零字节，构造时复制。 / Copied on construction and may be empty.</param>
    /// <param name="maximumPayloadBytes">本路由的非负载荷上限，默认 65536 字节。 / Nonnegative route limit, default 65536 bytes.</param>
    /// <exception cref="ArgumentNullException">必需的引用参数为空。 / A required reference argument is null.</exception>
    /// <exception cref="ArgumentException">标识无效或操作标识为空。 / Invalid identifier or empty operation ID.</exception>
    /// <exception cref="ArgumentOutOfRangeException">预算为负或消息超限。 / Negative budget or oversized body.</exception>
    public CommunicationPublishRequest(CommunicationSessionId session, Guid operationId, string actorId,
        string routeId, byte[] payload, int maximumPayloadBytes = 65_536)
    {
        ArgumentNullException.ThrowIfNull(session);
        _ = CommunicationDeviceDefinition.ValidateIdentity(session.DeviceId, 128, nameof(session));
        if (operationId == Guid.Empty) throw new ArgumentException("An operation identity is required.", nameof(operationId));
        ActorId = CommunicationDeviceDefinition.ValidateIdentity(actorId, 256, nameof(actorId));
        RouteId = CommunicationDeviceDefinition.ValidateIdentity(routeId, 256, nameof(routeId));
        ArgumentNullException.ThrowIfNull(payload);
        if (maximumPayloadBytes < 0 || payload.Length > maximumPayloadBytes)
            throw new ArgumentOutOfRangeException(nameof(maximumPayloadBytes), "Publish payload exceeds its configured budget.");
        Session = session;
        OperationId = operationId;
        _payload = payload.ToArray();
        PayloadSizeBytes = (long)Encoding.UTF8.GetByteCount(session.DeviceId)
            + Encoding.UTF8.GetByteCount(ActorId) + Encoding.UTF8.GetByteCount(RouteId) + _payload.Length;
    }

    /// <summary>
    /// 发布时必须仍由该连接持有发送权。
    /// <para>Connection that must still own the send at publication.</para>
    /// </summary>
    public CommunicationSessionId Session { get; }
    /// <summary>
    /// 宿主拒绝重复提交时使用的操作键。
    /// <para>Operation key used by the host to reject repeated submissions.</para>
    /// </summary>
    public Guid OperationId { get; }
    /// <summary>
    /// 需由调用方核验权限的发起方标识。
    /// <para>Initiator whose permissions the caller must verify.</para>
    /// </summary>
    public string ActorId { get; }
    /// <summary>
    /// 供应用匹配的路由键，禁止将原始主题和端点作为日志标签。
    /// <para>Application routing key. Do not log raw topics or endpoints as labels.</para>
    /// </summary>
    public string RouteId { get; }
    /// <summary>
    /// 消息体字节数，不计设备和路由标识。
    /// <para>Body bytes excluding device and route identifiers.</para>
    /// </summary>
    public int PayloadLength => _payload.Length;
    /// <summary>
    /// 消息体和设备、发起方、路由标识共用的逻辑字节预算。
    /// <para>Logical byte charge for the message body, device, initiator and route.</para>
    /// </summary>
    public long PayloadSizeBytes { get; }
    /// <summary>
    /// 复制消息体，调用方可以独立处理返回的数组。
    /// <para>Copies the message body so callers can process the array independently.</para>
    /// </summary>
    /// <returns>与原始缓冲区隔离的字节副本。 / Byte copy isolated from the original buffer.</returns>
    public byte[] GetPayloadCopy() => _payload.ToArray();
}

/// <summary>
/// 描述发布证据能确认到哪一步，不承诺业务交付。
/// <para>Distinguishes levels of publication evidence without guaranteeing application delivery.</para>
/// </summary>
public enum CommunicationPublishStage
{
    /// <summary>尚未进入发送阶段，不能据此认定已入队。 / Local intent awaiting send, without proof of queue admission.</summary>
    PendingSend,
    /// <summary>已明确拒绝，未开始对外发送。 / Rejected before any external send.</summary>
    RejectedBeforeSend,
    /// <summary>已进入可能产生外部影响的阶段，送达情况待核实。 / External effects are possible, but delivery is unconfirmed.</summary>
    Sent,
    /// <summary>协议应答已到达，下游处理仍未确认。 / Protocol acknowledgement received without proof of downstream processing.</summary>
    ProtocolAcknowledged,
    /// <summary>发送后证据不足，重试前须核查实际结果。 / Unresolved after send. Verify the outcome before retrying.</summary>
    Indeterminate,
    /// <summary>无应答模式下本地传输已接受，远端接收未确认。 / A local send succeeded in a mode without acknowledgements. Remote receipt remains unconfirmed.</summary>
    TransportAccepted
}

/// <summary>
/// 解释发布被拒绝或结果无法核实的原因。
/// <para>Explains rejection or lack of conclusive publication evidence.</para>
/// </summary>
public enum CommunicationPublishFailure
{
    /// <summary>当前阶段没有记录失败原因。 / No failure recorded at this stage.</summary>
    None,
    /// <summary>调用方请求取消，已经发送的操作不能撤回。 / Caller requested cancellation without undoing prior sends.</summary>
    Cancelled,
    /// <summary>等待超过期限，不能据此判断对端执行情况。 / Deadline expired without establishing remote execution.</summary>
    TimedOut,
    /// <summary>队列已达容量上限，不再接收本次请求。 / No queue capacity remains for this request.</summary>
    QueueFull,
    /// <summary>所有者正在停机，停止接收新请求。 / The owner is shutting down and admission is closed.</summary>
    Stopping,
    /// <summary>发起方没有本次操作权限。 / The initiator lacks permission for this operation.</summary>
    PermissionDenied,
    /// <summary>传输失败，须结合发送阶段判断影响。 / Transport failed. Assess possible effects using the send stage.</summary>
    TransportFailure,
    /// <summary>请求绑定的连接与当前所有者不符。 / The request belongs to a different connection.</summary>
    WrongSession,
    /// <summary>操作标识已登记，不能重复提交。 / An existing operation ID prevents duplicate submission.</summary>
    DuplicateOperation,
    /// <summary>会话尚未达到可执行状态。 / The session is not ready for the operation.</summary>
    NotReady,
    /// <summary>当前驱动或模式不提供所需操作。 / The driver or mode lacks the required operation.</summary>
    UnsupportedOperation,
    /// <summary>执行所需的资源预算暂不可用。 / Required execution capacity is unavailable.</summary>
    BudgetUnavailable,
    /// <summary>缺少判定最终状态所需的证据。 / Evidence is insufficient to establish the final state.</summary>
    IncompleteEvidence,
    /// <summary>取消回调出现异常，仍须确认底层任务结束。 / A cancellation callback failed. Verify completion of the underlying work.</summary>
    CancellationCallbackFailed,
    /// <summary>去重记录已满，不能安全登记新标识。 / Deduplication storage cannot safely admit another ID.</summary>
    DeduplicationCapacityReached
}

/// <summary>
/// 保留同一时刻的发布阶段和失败原因。
/// <para>Captures the publication stage and failure reason at the same instant.</para>
/// </summary>
/// <param name="Stage">当前可证实的阶段。 / Current evidenced stage.</param>
/// <param name="Failure">与该阶段对应的结果原因。 / Reason associated with that stage.</param>
public sealed record CommunicationPublishProgress(CommunicationPublishStage Stage, CommunicationPublishFailure Failure);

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

/// <summary>
/// 已打开会话的可选发布接口。授权、队列准入和操作去重由所有者负责。
/// <para>Optional publisher on an open session. The owner handles authorization, admission and operation deduplication.</para>
/// </summary>
public interface ICommunicationMessagePublisher
{
    /// <summary>
    /// 发布已获准的消息，按协议模式登记实际应答。
    /// <para>Publishes an admitted message and records evidence appropriate to the protocol mode.</para>
    /// </summary>
    /// <param name="attempt">跟踪发送前后状态的发布记录。 / Tracks evidence before and after sending.</param>
    /// <param name="cancellationToken">请求结束操作，仍须等待在途工作结束。 / Requests cancellation while retaining ownership of pending work.</param>
    /// <returns>原始读写实际结束后才完成的任务。 / Task completing only after the original I/O ends.</returns>
    Task PublishAsync(CommunicationPublishAttempt attempt, CancellationToken cancellationToken);
}

/// <summary>
/// 供单个所有者消费的有界消息流。适配器不得隐藏无界回调队列或遗留接收任务。
/// <para>Bounded stream for one owner. Adapters must not hide unbounded callback queues or leave detached receive tasks.</para>
/// </summary>
public interface ICommunicationMessageReceiver
{
    /// <summary>
    /// 按会话接收消息，由所有者执行序号检查和下游容量控制。
    /// <para>Receives messages under owner-enforced sequence and downstream capacity limits.</para>
    /// </summary>
    /// <param name="session">绑定消息的连接代次。 / Connection generation bound to this message.</param>
    /// <param name="cancellationToken">请求结束操作，仍须等待在途工作结束。 / Requests cancellation while retaining ownership of pending work.</param>
    /// <returns>随会话停止而结束的有界消息流。 / Bounded stream that terminates with the session.</returns>
    IAsyncEnumerable<CommunicationMessageEnvelope> ReceiveAsync(CommunicationSessionId session,
        CancellationToken cancellationToken);
}

/// <summary>
/// 适用于宿主先接纳再应答的协议。重复帧由驱动在有限状态内处理，不能重复递交消息。
/// <para>For protocols acknowledging only after admission. Drivers handle duplicate frames with bounded state without resubmitting their payloads.</para>
/// </summary>
public interface ICommunicationMessageAdmissionReceiver
{
    /// <summary>
    /// 每条新消息调用一次准入回调。拒绝时不得应答，必须停止接收并关闭会话。
    /// <para>Call admission once per new message. On rejection withhold acknowledgement, stop receiving and close the session.</para>
    /// </summary>
    /// <param name="session">绑定消息的连接代次。 / Connection generation bound to this message.</param>
    /// <param name="tryAdmit">仅返回真时允许向对端确认。 / Only a true result permits acknowledging the peer.</param>
    /// <param name="cancellationToken">请求结束操作，仍须等待在途工作结束。 / Requests cancellation while retaining ownership of pending work.</param>
    /// <returns>所有回调与应答读写结束后才完成的任务。 / Task completing only after all callbacks and acknowledgement I/O finish.</returns>
    Task ReceiveWithAdmissionAsync(CommunicationSessionId session,
        Func<CommunicationMessageEnvelope, bool> tryAdmit, CancellationToken cancellationToken);
}

/// <summary>
/// 对需要订阅确认的会话，宿主先启动接收任务和有界收件箱，以接纳订阅应答前到达的消息。
/// <para>For subscriptions requiring confirmation, the host starts its receive worker and bounded inbox first to admit early messages.</para>
/// </summary>
public interface ICommunicationMessageStartupGate
{
    /// <summary>
    /// 等到协议实际确认订阅后才可报告就绪，停机时不得遗留任务。
    /// <para>Waits for actual subscription confirmation before reporting readiness. No work may outlive shutdown.</para>
    /// </summary>
    /// <param name="cancellationToken">请求结束操作，仍须等待在途工作结束。 / Requests cancellation while retaining ownership of pending work.</param>
    /// <returns>与协议订阅结果一致的可取消任务。 / Cancellable task reflecting the protocol subscription outcome.</returns>
    Task WaitForMessageReadyAsync(CancellationToken cancellationToken);
}
