// ============================================================================
// 文件名称 / File Name   : CommunicationDevicePolicy.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationDevicePolicy 中的设备连接策略。
//                          Handles device connection policies in CommunicationDevicePolicy.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationDevicePolicy 的数据边界。
//                          Coordinates data exchanged with CommunicationDevicePolicy in Communication.
// 关键约束 / Constraints : 策略按设备匹配，不能沿用其他连接的失败状态。
//                          Apply policy per device without carrying failure state across unrelated connections.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationDevicePolicy 中的设备连接策略。
/// <para>Immutable startup policy. Omitted devices remain Required; this does not enable IO.</para>
/// </summary>
public sealed class CommunicationDevicePolicy
{
    /// <summary>
    /// 为 CommunicationDevicePolicy 绑定本次使用的依赖与初始条件（deviceId, requirement）。
    /// <para>Initializes CommunicationDevicePolicy with the supplied deviceId, requirement context.</para>
    /// </summary>
    /// <param name="deviceId">用于关联配置和会话的设备标识。不可为空。 / Device key linking configuration and session. Required.</param>
    /// <param name="requirement">用于初始化 Requirement 的 CommunicationDeviceRequirement 值。省略时为 <c>CommunicationDeviceRequirement.Required</c>。 / CommunicationDeviceRequirement value used to initialize Requirement. Defaults to <c>CommunicationDeviceRequirement.Required</c>.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>deviceId.Length &gt; 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl)</c>。 / Rejected when a guard holds, including <c>deviceId.Length &gt; 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl)</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(requirement)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(requirement)</c>.</exception>
    public CommunicationDevicePolicy(string deviceId, CommunicationDeviceRequirement requirement = CommunicationDeviceRequirement.Required)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        if (deviceId.Length > 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl))
            throw new ArgumentException("Invalid device policy identity.", nameof(deviceId));
        try { _ = new UTF8Encoding(false, true).GetByteCount(deviceId); }
        catch (EncoderFallbackException) { throw new ArgumentException("Policy identity must contain valid Unicode.", nameof(deviceId)); }
        if (!Enum.IsDefined(requirement)) throw new ArgumentOutOfRangeException(nameof(requirement));
        DeviceId = deviceId; Requirement = requirement;
    }
    /// <summary>
    /// 关联同一设备的配置和运行状态，显示名称变化不应改变该键。
    /// <para>Joins configuration and runtime state for one device independently of display labels.</para>
    /// </summary>
    public string DeviceId { get; }
    /// <summary>
    /// 决定该设备离线是否阻止宿主进入就绪状态。
    /// <para>Determines whether an offline device blocks host readiness.</para>
    /// </summary>
    public CommunicationDeviceRequirement Requirement { get; }
}
