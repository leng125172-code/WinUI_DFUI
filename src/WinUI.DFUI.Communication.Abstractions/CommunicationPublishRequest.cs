// ============================================================================
// 文件名称 / File Name   : CommunicationPublishRequest.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationMessageContracts.cs 拆分 / Extracted from CommunicationMessageContracts.cs
// 功能说明 / Description : 构造出站意图时不连接设备或代理。调用方须另行授权并通过有界队列准入。
//                          Constructs an outbound intent without contacting a broker or device. Callers must authorize it and obtain bounded queue admission.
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
