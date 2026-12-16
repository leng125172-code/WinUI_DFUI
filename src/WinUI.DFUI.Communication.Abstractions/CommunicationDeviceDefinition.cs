// ============================================================================
// 文件名称 / File Name   : CommunicationDeviceDefinition.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
// 功能说明 / Description : 保存设备配置、驱动选择和资源占用声明。
//                          Captures device settings, driver selection and resource claims.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 复制参数与资源集合，阻止调用方在校验后改变配置。
//                          Copies parameters and resources to prevent changes after validation.
// 关键约束 / Constraints : 参数值不得出现在默认诊断和配置异常中。
//                          Exclude parameter values from default diagnostics and configuration errors.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Collections.ObjectModel;
using System.Text;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 供宿主建立会话的不可变配置，创建时不占用端口。
/// <para>Immutable session configuration that does not acquire a port at construction.</para>
/// </summary>
public sealed class CommunicationDeviceDefinition
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    /// <summary>
    /// 声明不含附加参数和显式资源的设备。
    /// <para>Declares a device without additional parameters or explicit resource claims.</para>
    /// </summary>
    /// <param name="deviceId">宿主内的设备键，最长 128 个字符。 / Host-local device key up to 128 characters.</param>
    /// <param name="displayName">供界面显示的名称，最长 256 个字符。 / Display label up to 256 characters.</param>
    /// <param name="capabilityId">匹配驱动工厂的标识，最长 256 个字符。 / Driver factory key up to 256 characters.</param>
    /// <exception cref="ArgumentNullException">任一必需标识为空引用。 / A required identifier is null.</exception>
    /// <exception cref="ArgumentException">文本为空白、含首尾空白或控制字符、无效编码或超长。 / Text is blank, untrimmed, has control characters or invalid encoding, or exceeds a limit.</exception>
    public CommunicationDeviceDefinition(string deviceId, string displayName, string capabilityId)
        : this(deviceId, displayName, capabilityId, null) { }

    /// <summary>
    /// 复制驱动参数，不声明独占资源。
    /// <para>Copies driver parameters without claiming exclusive resources.</para>
    /// </summary>
    /// <param name="deviceId">宿主内的设备键，最长 128 个字符。 / Host-local device key up to 128 characters.</param>
    /// <param name="displayName">供界面显示的名称，最长 256 个字符。 / Display label up to 256 characters.</param>
    /// <param name="capabilityId">匹配驱动工厂的标识，最长 256 个字符。 / Driver factory key up to 256 characters.</param>
    /// <param name="parameters">最多 64 组参数，键值 UTF-8 总长不超过 65536 字节。 / Up to 64 entries with a combined UTF-8 key and value limit of 65536 bytes.</param>
    /// <exception cref="ArgumentNullException">必需标识、参数键或值为空引用。 / A required identifier, parameter key or value is null.</exception>
    /// <exception cref="ArgumentException">标识或编码无效、键重复或超出配置上限。 / Invalid identity or encoding, duplicate key or excessive configuration size.</exception>
    public CommunicationDeviceDefinition(string deviceId, string displayName, string capabilityId,
        IEnumerable<KeyValuePair<string, string>>? parameters)
        : this(deviceId, displayName, capabilityId, parameters, (CommunicationResourceIdentity?)null) { }

    /// <summary>
    /// 为单资源会话声明可选的租约标识。
    /// <para>Declares an optional lease identity for a single-resource session.</para>
    /// </summary>
    /// <param name="deviceId">宿主内的设备键，最长 128 个字符。 / Host-local device key up to 128 characters.</param>
    /// <param name="displayName">供界面显示的名称，最长 256 个字符。 / Display label up to 256 characters.</param>
    /// <param name="capabilityId">匹配驱动工厂的标识，最长 256 个字符。 / Driver factory key up to 256 characters.</param>
    /// <param name="parameters">最多 64 组参数，键值 UTF-8 总长不超过 65536 字节。 / Up to 64 entries with a combined UTF-8 key and value limit of 65536 bytes.</param>
    /// <param name="resource">需独占的资源，空值表示不声明资源。 / Exclusive resource, or null for no claim.</param>
    /// <exception cref="ArgumentNullException">必需标识、参数键或值为空引用。 / A required identifier, parameter key or value is null.</exception>
    /// <exception cref="ArgumentException">标识或编码无效、键重复或超出配置上限。 / Invalid identity or encoding, duplicate key or excessive configuration size.</exception>
    public CommunicationDeviceDefinition(string deviceId, string displayName, string capabilityId,
        IEnumerable<KeyValuePair<string, string>>? parameters, CommunicationResourceIdentity? resource)
        : this(deviceId, displayName, capabilityId, parameters, resource is null ? [] : [resource]) { }

    /// <summary>
    /// 为同一设备声明多个资源，拒绝重复声明。
    /// <para>Declares multiple resources for one device and rejects duplicate claims.</para>
    /// </summary>
    /// <param name="deviceId">宿主内的设备键，最长 128 个字符。 / Host-local device key up to 128 characters.</param>
    /// <param name="displayName">供界面显示的名称，最长 256 个字符。 / Display label up to 256 characters.</param>
    /// <param name="capabilityId">匹配驱动工厂的标识，最长 256 个字符。 / Driver factory key up to 256 characters.</param>
    /// <param name="resources">最多 16 个互不重复的资源。 / Up to 16 distinct resources.</param>
    /// <param name="parameters">最多 64 组参数，键值 UTF-8 总长不超过 65536 字节。 / Up to 64 entries with a combined UTF-8 key and value limit of 65536 bytes.</param>
    /// <returns>保留资源及参数快照的设备定义。 / Device definition containing snapshots of resources and parameters.</returns>
    /// <exception cref="ArgumentNullException">资源集合、资源项、必需标识、参数键或值为空。 / Null resource collection, resource, required identity, parameter key or value.</exception>
    /// <exception cref="ArgumentException">资源或键重复、标识或编码无效、超出配置上限。 / Duplicate resource or key, invalid identity or encoding, or excessive configuration size.</exception>
    public static CommunicationDeviceDefinition ForResources(string deviceId, string displayName, string capabilityId,
        IEnumerable<CommunicationResourceIdentity> resources, IEnumerable<KeyValuePair<string, string>>? parameters = null)
        => new(deviceId, displayName, capabilityId, parameters, resources);

    private CommunicationDeviceDefinition(string deviceId, string displayName, string capabilityId,
        IEnumerable<KeyValuePair<string, string>>? parameters, IEnumerable<CommunicationResourceIdentity> resources)
    {
        DeviceId = ValidateIdentity(deviceId, 128, nameof(deviceId));
        DisplayName = ValidateIdentity(displayName, 256, nameof(displayName));
        CapabilityId = ValidateIdentity(capabilityId, 256, nameof(capabilityId));
        ArgumentNullException.ThrowIfNull(resources);
        var resourceCopy = new HashSet<CommunicationResourceIdentity>();
        foreach (var item in resources)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (resourceCopy.Count == 16 || !resourceCopy.Add(item))
                throw new ArgumentException("Resource identities must be unique and at most 16 per device.", nameof(resources));
        }
        Resources = Array.AsReadOnly(resourceCopy.ToArray());
        var copy = new Dictionary<string, string>(StringComparer.Ordinal);
        long size = 0;
        if (parameters is not null)
            foreach (var pair in parameters)
            {
                if (copy.Count == 64) throw new ArgumentException("Device parameter count exceeded.", nameof(parameters));
                ValidateIdentity(pair.Key, 128, nameof(parameters));
                ArgumentNullException.ThrowIfNull(pair.Value);
                // [AI-Note] 参数可能包含敏感连接信息，报错只指出约束。
                // [AI-Note] Parameters may contain sensitive connection information. Report only the violated constraint.
                size += (long)ByteCount(pair.Key) + ByteCount(pair.Value);
                if (size > 65_536) throw new ArgumentException("Device parameter byte budget exceeded.", nameof(parameters));
                if (!copy.TryAdd(pair.Key, pair.Value)) throw new ArgumentException("Duplicate parameter name.", nameof(parameters));
            }
        Parameters = new ReadOnlyDictionary<string, string>(copy);
    }

    /// <summary>
    /// 宿主关联会话与设备配置的稳定键。
    /// <para>Stable key linking sessions to host configuration.</para>
    /// </summary>
    public string DeviceId { get; }
    /// <summary>
    /// 供界面显示，不能替代设备标识参与匹配。
    /// <para>Display label unsuitable as a device identity.</para>
    /// </summary>
    public string DisplayName { get; }
    /// <summary>
    /// 限定本设备使用的会话工厂能力。
    /// <para>Selects the factory capability for this device.</para>
    /// </summary>
    public string CapabilityId { get; }
    /// <summary>
    /// 单资源兼容入口，无声明时为空。多资源调用方应遍历完整集合。
    /// <para>Single-resource compatibility view, null without claims. Multi-resource consumers must use the full collection.</para>
    /// </summary>
    public CommunicationResourceIdentity? Resource => Resources.FirstOrDefault();
    /// <summary>
    /// 声明的完整资源集合，不能仅凭集合内容判定租约已取得。
    /// <para>All requested resources. Presence here does not prove that a lease was acquired.</para>
    /// </summary>
    public IReadOnlyList<CommunicationResourceIdentity> Resources { get; }
    /// <summary>
    /// 按序号区分大小写的参数快照，禁止将值写入默认诊断。
    /// <para>Case-sensitive ordinal parameter snapshot. Never include values in default diagnostics.</para>
    /// </summary>
    public IReadOnlyDictionary<string, string> Parameters { get; }

    internal static string ValidateIdentity(string value, int maximumLength, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);
        if (value.Length > maximumLength || value.Trim() != value || value.Any(char.IsControl))
            throw new ArgumentException("Identity must be trimmed and within its length budget, without control characters.", parameterName);
        _ = ByteCount(value);
        return value;
    }

    private static int ByteCount(string value)
    {
        try { return StrictUtf8.GetByteCount(value); }
        catch (EncoderFallbackException error)
        { throw new ArgumentException("Configuration must contain valid Unicode.", error); }
    }
}
