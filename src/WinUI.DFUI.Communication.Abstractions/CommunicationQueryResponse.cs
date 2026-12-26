// ============================================================================
// 文件名称 / File Name   : CommunicationQueryResponse.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-27
// 修改记录 / History     : 2026-12-27 Codex 初始创建 / Initial creation
// 功能说明 / Description : 保存驱动已校验的只读响应。
//                          Capture a validated read-only driver response.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-27
// 核心职责 / Core Duty   : 保存驱动已校验的只读响应。
//                          Capture a validated read-only driver response.
// 关键约束 / Constraints : 返回前复制数据，限制单次响应长度。
//                          Snapshot the bounded payload before returning it.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 驱动核对帧类型、长度和设备应答后返回的快照。
/// <para>Snapshot returned after the driver verifies frame type, length and device acknowledgement.</para>
/// </summary>
public sealed class CommunicationQueryResponse
{
    /// <summary>
    /// 单条响应最多 16 KiB。驱动读取报文时也须限制分配。
    /// <para>Each response is capped at 16 KiB. Drivers must also bound allocations during receive.</para>
    /// </summary>
    public const int MaximumPayloadBytes = 16_384;

    /// <summary>
    /// 复制有效数据，驱动随后可复用接收缓冲区。
    /// <para>Copy validated data so the driver can reuse its receive buffer.</para>
    /// </summary>
    /// <param name="request">本次调用收到的原始请求对象。 / Exact request instance received for this call.</param>
    /// <param name="payload">已校验的应答数据。 / Validated response bytes.</param>
    /// <exception cref="ArgumentNullException">缺少关联请求。 / No request was provided.</exception>
    /// <exception cref="ArgumentOutOfRangeException">应答超过单条上限。 / Response exceeds the per-call limit.</exception>
    public CommunicationQueryResponse(CommunicationQueryRequest request, ReadOnlySpan<byte> payload)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (payload.Length > MaximumPayloadBytes) throw new ArgumentOutOfRangeException(nameof(payload));
        Request = request;
        Payload = Array.AsReadOnly(payload.ToArray());
    }

    /// <summary>
    /// 宿主按对象身份区分同一会话中连续两次同名查询。
    /// <para>The host checks object identity to distinguish successive queries with the same name.</para>
    /// </summary>
    public CommunicationQueryRequest Request { get; }

    /// <summary>
    /// 私有副本不随接收缓冲区的下一次写入而改变。
    /// <para>The private snapshot survives subsequent receive-buffer writes.</para>
    /// </summary>
    public IReadOnlyList<byte> Payload { get; }
}
