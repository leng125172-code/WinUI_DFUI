// ============================================================================
// 文件名称 / File Name   : CommunicationMessageEnvelope.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationMessageContracts.cs 拆分 / Extracted from CommunicationMessageContracts.cs
// 功能说明 / Description : 保存接收到的应用消息，与寄存器样本分开处理。
//                          Captures one inbound application message separately from register samples.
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
