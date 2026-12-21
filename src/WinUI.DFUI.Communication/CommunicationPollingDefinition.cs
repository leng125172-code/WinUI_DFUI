// ============================================================================
// 文件名称 / File Name   : CommunicationPollingDefinition.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationPollingDefinition 中的点位轮询。
//                          Handles point polling in CommunicationPollingDefinition.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationPollingDefinition 的数据边界。
//                          Coordinates data exchanged with CommunicationPollingDefinition in Communication.
// 关键约束 / Constraints : 同一连接的在途读取结束前，不能复用其传输资源。
//                          Do not reuse transport resources while a read is in flight.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationPollingDefinition 中的点位轮询。
/// <para>Immutable startup polling configuration for one registered device, not a live connection.</para>
/// </summary>
public sealed class CommunicationPollingDefinition
{
    /// <summary>
    /// 为 CommunicationPollingDefinition 绑定本次使用的依赖与初始条件（deviceId, plan, options）。
    /// <para>Initializes CommunicationPollingDefinition with the supplied deviceId, plan, options context.</para>
    /// </summary>
    /// <param name="deviceId">用于关联配置和会话的设备标识。不可为空。 / Device key linking configuration and session. Required.</param>
    /// <param name="plan">用于初始化 Plan 的 CommunicationReadPlan 值。不可为空。 / CommunicationReadPlan value used to initialize Plan. Required.</param>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>deviceId.Length &gt; 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl)</c>。 / Rejected when a guard holds, including <c>deviceId.Length &gt; 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationPollingDefinition(string deviceId, CommunicationReadPlan plan, CommunicationPollingOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId); ArgumentNullException.ThrowIfNull(plan);
        if (deviceId.Length > 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl))
            throw new ArgumentException("Invalid polling device identity.", nameof(deviceId));
        try { _ = new UTF8Encoding(false, true).GetByteCount(deviceId); }
        catch (EncoderFallbackException) { throw new ArgumentException("Polling identity must contain valid Unicode.", nameof(deviceId)); }
        DeviceId = deviceId; Plan = plan; Options = options ?? new();
    }
    /// <summary>
    /// 关联同一设备的配置和运行状态，显示名称变化不应改变该键。
    /// <para>Joins configuration and runtime state for one device independently of display labels.</para>
    /// </summary>
    public string DeviceId { get; }
    /// <summary>
    /// 供 CommunicationPollingDefinition 处理点位轮询时使用的 Plan，按 CommunicationReadPlan 契约传递。
    /// <para>Carries plan as CommunicationReadPlan for point polling in CommunicationPollingDefinition.</para>
    /// </summary>
    public CommunicationReadPlan Plan { get; }
    /// <summary>
    /// 供 CommunicationPollingDefinition 处理点位轮询时使用的 Options，按 CommunicationPollingOptions 契约传递。
    /// <para>Carries options as CommunicationPollingOptions for point polling in CommunicationPollingDefinition.</para>
    /// </summary>
    public CommunicationPollingOptions Options { get; }
}
