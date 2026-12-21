// ============================================================================
// 文件名称 / File Name   : CommunicationMessageDefinition.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationMessageDefinition 中的消息接收和投递。
//                          Handles message reception and delivery in CommunicationMessageDefinition.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationMessageDefinition 的数据边界。
//                          Coordinates data exchanged with CommunicationMessageDefinition in Communication.
// 关键约束 / Constraints : 队列接纳与对端处理是不同阶段。
//                          Separate local admission from remote processing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationMessageDefinition 中的消息接收和投递。
/// <para>Immutable startup message receiver configuration for one registered device.</para>
/// </summary>
public sealed class CommunicationMessageDefinition
{
    /// <summary>
    /// 为 CommunicationMessageDefinition 绑定本次使用的依赖与初始条件（deviceId, inboxOptions）。
    /// <para>Initializes CommunicationMessageDefinition with the supplied deviceId, inboxOptions context.</para>
    /// </summary>
    /// <param name="deviceId">用于关联配置和会话的设备标识。不可为空。 / Device key linking configuration and session. Required.</param>
    /// <param name="inboxOptions">用于初始化 InboxOptions 的 CommunicationMessageInboxOptions? 值。省略时为 <c>null</c>。 / CommunicationMessageInboxOptions? value used to initialize InboxOptions. Defaults to <c>null</c>.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>deviceId.Length &gt; 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl)</c>。 / Rejected when a guard holds, including <c>deviceId.Length &gt; 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl)</c>.</exception>
    public CommunicationMessageDefinition(string deviceId, CommunicationMessageInboxOptions? inboxOptions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        if (deviceId.Length > 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl))
            throw new ArgumentException("Invalid message device identity.", nameof(deviceId));
        try { _ = new UTF8Encoding(false, true).GetByteCount(deviceId); }
        catch (EncoderFallbackException) { throw new ArgumentException("Message identity must contain valid Unicode.", nameof(deviceId)); }
        DeviceId = deviceId;
        InboxOptions = inboxOptions ?? new();
    }

    /// <summary>
    /// 关联同一设备的配置和运行状态，显示名称变化不应改变该键。
    /// <para>Joins configuration and runtime state for one device independently of display labels.</para>
    /// </summary>
    public string DeviceId { get; }
    /// <summary>
    /// 供 CommunicationMessageDefinition 处理消息接收和投递时使用的 InboxOptions，按 CommunicationMessageInboxOptions 契约传递。
    /// <para>Carries inbox options as CommunicationMessageInboxOptions for message reception and delivery in CommunicationMessageDefinition.</para>
    /// </summary>
    public CommunicationMessageInboxOptions InboxOptions { get; }
}
