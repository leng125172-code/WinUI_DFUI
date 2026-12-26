// ============================================================================
// 文件名称 / File Name   : CommunicationQueryDefinition.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-27
// 修改记录 / History     : 2026-12-27 Codex 初始创建 / Initial creation
// 功能说明 / Description : 限定单台设备可读取的状态和等待时间。
//                          Restrict status queries and deadlines per device.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-27
// 核心职责 / Core Duty   : 限定单台设备可读取的状态和等待时间。
//                          Restrict status queries and deadlines per device.
// 关键约束 / Constraints : 按序号比较名称，配置冻结后不可变更。
//                          Use ordinal comparison and freeze names before startup.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication;

using WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 显式列出允许按需读取的设备状态，每个会话最多处理一次在途查询。
/// <para>Explicitly list allowed status reads. Each session handles at most one outstanding query.</para>
/// </summary>
public sealed class CommunicationQueryDefinition
{
    /// <summary>
    /// 固化 1 至 64 个操作名。超时从宿主收到查询开始计算，包含等待共享预算的时间。
    /// <para>Freeze 1 to 64 names. The deadline starts at host entry and includes waiting for shared capacity.</para>
    /// </summary>
    /// <param name="deviceId">已注册的设备标识。 / Registered device identity.</param>
    /// <param name="names">驱动支持的只读操作名。 / Read-only keys supported by the driver.</param>
    /// <param name="timeout">默认 10 秒，最长 10 分钟。 / Defaults to ten seconds, capped at ten minutes.</param>
    /// <exception cref="ArgumentNullException">缺少操作名集合。 / The operation list is missing.</exception>
    /// <exception cref="ArgumentException">标识无效、操作名重复或数量越界。 / Invalid identity, duplicate keys or invalid count.</exception>
    /// <exception cref="ArgumentOutOfRangeException">超时必须为 1 毫秒至 10 分钟。 / Timeout must be between one millisecond and ten minutes.</exception>
    public CommunicationQueryDefinition(string deviceId, IEnumerable<string> names, TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        if (deviceId.Length > 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl))
            throw new ArgumentException("Invalid device identity.", nameof(deviceId));
        _ = new System.Text.UTF8Encoding(false, true).GetByteCount(deviceId);
        DeviceId = deviceId;
        Timeout = timeout ?? TimeSpan.FromSeconds(10);
        if (Timeout < TimeSpan.FromMilliseconds(1) || Timeout > TimeSpan.FromMinutes(10))
            throw new ArgumentOutOfRangeException(nameof(timeout));

        var copy = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in names)
            if (copy.Count == 64 || !CommunicationQueryRequest.IsValidName(name) || !copy.Add(name))
                throw new ArgumentException("Invalid, duplicate or excessive query keys.", nameof(names));
        if (copy.Count == 0) throw new ArgumentException("At least one query key is required.", nameof(names));
        Names = Array.AsReadOnly(copy.ToArray());
    }

    /// <summary>
    /// 仅此设备可使用该清单。
    /// <para>The allowlist applies only to this device.</para>
    /// </summary>
    public string DeviceId { get; }

    /// <summary>
    /// 名称区分大小写，不接受参数或整帧报文。
    /// <para>Case-sensitive keys without arguments or raw frames.</para>
    /// </summary>
    public IReadOnlyList<string> Names { get; }

    /// <summary>
    /// 到期后丢弃应答，驱动真正退出之前保留资源。
    /// <para>Discard late replies while retaining resources until the driver exits.</para>
    /// </summary>
    public TimeSpan Timeout { get; }
}
