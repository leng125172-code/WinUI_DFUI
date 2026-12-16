// ============================================================================
// 文件名称 / File Name   : CommunicationSessionCapability.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
// 功能说明 / Description : 描述宿主可选择的会话角色和传输方式。
//                          Describes the session roles and transports a host can select.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 通过能力标识匹配工厂及其操作角色。
//                          Matches a capability key to a factory and its operational role.
// 关键约束 / Constraints : 注册信息不能代替协议、平台或 SDK 的验收记录。
//                          Registration alone cannot certify protocol, platform or SDK support.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 声明工厂提供的会话类型，仅供匹配和配置检查。
/// <para>Declares a factory session type for matching and configuration checks only.</para>
/// </summary>
public sealed class CommunicationSessionCapability
{
    /// <summary>
    /// 校验三个标识的长度和字符，不在此处探测设备。
    /// <para>Validates identifier lengths and characters without probing devices.</para>
    /// </summary>
    /// <param name="id">工厂能力键，最长 256 个字符。 / Factory capability key up to 256 characters.</param>
    /// <param name="role">会话操作角色，最长 128 个字符。 / Session operation role up to 128 characters.</param>
    /// <param name="transport">传输方式标识，最长 128 个字符。 / Transport identifier up to 128 characters.</param>
    /// <exception cref="ArgumentNullException">任一标识为空引用。 / An identifier is null.</exception>
    /// <exception cref="ArgumentException">标识为空白、未去除首尾空白、含控制字符、编码无效或过长。 / An identifier is blank, untrimmed, contains control characters, has invalid encoding or is too long.</exception>
    public CommunicationSessionCapability(string id, string role, string transport)
    {
        Id = CommunicationDeviceDefinition.ValidateIdentity(id, 256, nameof(id));
        Role = CommunicationDeviceDefinition.ValidateIdentity(role, 128, nameof(role));
        Transport = CommunicationDeviceDefinition.ValidateIdentity(transport, 128, nameof(transport));
    }

    /// <summary>
    /// 与设备定义中的能力标识精确匹配。
    /// <para>Matches the capability identifier in the device definition.</para>
    /// </summary>
    public string Id { get; }
    /// <summary>
    /// 区分主动采集、协议监听等不同操作契约。
    /// <para>Distinguishes operations such as active polling and protocol listening.</para>
    /// </summary>
    public string Role { get; }
    /// <summary>
    /// 用于选择与设备资源一致的传输方式。
    /// <para>Selects a transport compatible with the device resources.</para>
    /// </summary>
    public string Transport { get; }
}
