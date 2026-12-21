// ============================================================================
// 文件名称 / File Name   : CommunicationPublishDefinition.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationPublishDefinition 中的消息发布与应答。
//                          Handles publication and acknowledgement in CommunicationPublishDefinition.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationPublishDefinition 的数据边界。
//                          Coordinates data exchanged with CommunicationPublishDefinition in Communication.
// 关键约束 / Constraints : 本地发送完成不表示下游已接收。
//                          A completed local send cannot establish downstream receipt.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationPublishDefinition 中的消息发布与应答。
/// <para>Immutable startup publisher configuration for one registered device.</para>
/// </summary>
public sealed class CommunicationPublishDefinition
{
    /// <summary>
    /// 为 CommunicationPublishDefinition 绑定本次使用的依赖与初始条件（deviceId, options, ioKind）。
    /// <para>Initializes CommunicationPublishDefinition with the supplied deviceId, options, ioKind context.</para>
    /// </summary>
    /// <param name="deviceId">用于关联配置和会话的设备标识。不可为空。 / Device key linking configuration and session. Required.</param>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    /// <param name="ioKind">用于初始化 IoKind 的 CommunicationIoKind 值。省略时为 <c>CommunicationIoKind.SynchronousFallback</c>。 / CommunicationIoKind value used to initialize IoKind. Defaults to <c>CommunicationIoKind.SynchronousFallback</c>.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>deviceId.Length &gt; 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl)</c>。 / Rejected when a guard holds, including <c>deviceId.Length &gt; 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl)</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(ioKind)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(ioKind)</c>.</exception>
    public CommunicationPublishDefinition(string deviceId, CommunicationPublishQueueOptions? options = null,
        CommunicationIoKind ioKind = CommunicationIoKind.SynchronousFallback)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        if (deviceId.Length > 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl))
            throw new ArgumentException("Invalid publisher device identity.", nameof(deviceId));
        try { _ = new UTF8Encoding(false, true).GetByteCount(deviceId); }
        catch (EncoderFallbackException) { throw new ArgumentException("Publisher identity must contain valid Unicode.", nameof(deviceId)); }
        if (!Enum.IsDefined(ioKind)) throw new ArgumentOutOfRangeException(nameof(ioKind));
        DeviceId = deviceId;
        Options = options ?? new();
        IoKind = ioKind;
    }

    /// <summary>
    /// 关联同一设备的配置和运行状态，显示名称变化不应改变该键。
    /// <para>Joins configuration and runtime state for one device independently of display labels.</para>
    /// </summary>
    public string DeviceId { get; }
    /// <summary>
    /// 供 CommunicationPublishDefinition 处理消息发布与应答时使用的 Options，按 CommunicationPublishQueueOptions 契约传递。
    /// <para>Carries options as CommunicationPublishQueueOptions for publication and acknowledgement in CommunicationPublishDefinition.</para>
    /// </summary>
    public CommunicationPublishQueueOptions Options { get; }
    /// <summary>
    /// 决定调用是否还需占用同步 I/O 名额。
    /// <para>Determines whether the operation also consumes a synchronous I/O slot.</para>
    /// </summary>
    public CommunicationIoKind IoKind { get; }
}
