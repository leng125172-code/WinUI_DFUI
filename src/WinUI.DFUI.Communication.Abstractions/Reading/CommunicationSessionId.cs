// ============================================================================
// 文件名称 / File Name   : CommunicationSessionId.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationSample.cs 拆分 / Extracted from CommunicationSample.cs
// 功能说明 / Description : 同时核对设备、代次和连接标识，防止不同宿主的同代次样本混用。
//                          Combines device, generation and connection identities to separate equal generations from different hosts.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 区分连接代次，并按逻辑载荷为样本计费。
//                          Distinguishes connection generations and accounts for logical sample bytes.
// 关键约束 / Constraints : 设备时钟可能不同步，时效由接收端判定。
//                          Determine freshness at the receiver because device clocks may differ.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 同时核对设备、代次和连接标识，防止不同宿主的同代次样本混用。
/// <para>Combines device, generation and connection identities to separate equal generations from different hosts.</para>
/// </summary>
public sealed record CommunicationSessionId
{
    /// <summary>
    /// 构造可跨宿主区分的连接标识。
    /// <para>Identifies a connection across host instances.</para>
    /// </summary>
    /// <param name="deviceId">不含首尾空白的设备标识，最长 128 个 UTF-16 代码单元。 / Trimmed device ID of at most 128 UTF-16 code units.</param>
    /// <param name="generation">当前宿主内的正数代次。 / Positive generation within the host.</param>
    /// <param name="connectionId">本次连接的非空标识。 / Nonempty identifier of this connection.</param>
    /// <exception cref="ArgumentNullException">设备标识为空引用。 / The device ID is null.</exception>
    /// <exception cref="ArgumentException">设备标识无效或连接标识为空。 / Invalid device ID or empty connection ID.</exception>
    /// <exception cref="ArgumentOutOfRangeException">代次不为正数。 / The generation is not positive.</exception>
    public CommunicationSessionId(string deviceId, long generation, Guid connectionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        if (deviceId.Length > 128 || deviceId.Trim() != deviceId)
            throw new ArgumentException("Device identity must be trimmed and at most 128 characters.", nameof(deviceId));
        if (generation <= 0) throw new ArgumentOutOfRangeException(nameof(generation));
        if (connectionId == Guid.Empty) throw new ArgumentException("A connection identity is required.", nameof(connectionId));
        DeviceId = deviceId;
        Generation = generation;
        ConnectionId = connectionId;
    }

    /// <summary>
    /// 关联点表配置的设备键。
    /// <para>Device key used to locate the point configuration.</para>
    /// </summary>
    public string DeviceId { get; }
    /// <summary>
    /// 只在所属宿主内比较的连接代次。
    /// <para>Connection generation comparable only within the owning host.</para>
    /// </summary>
    public long Generation { get; }
    /// <summary>
    /// 在宿主重建后仍可区分旧连接的唯一标识。
    /// <para>Distinguishes prior connections after the host is recreated.</para>
    /// </summary>
    public Guid ConnectionId { get; }
}
