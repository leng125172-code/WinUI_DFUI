// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationPointObservationBinding.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationObservabilityContracts.cs 拆分 / Extracted from DfuiCommunicationObservabilityContracts.cs
// 功能说明 / Description : 为 DfuiCommunicationObservabilityContracts 提供 ValidateIdentity, ArgumentOutOfRangeException, ArgumentException 操作，调用范围由 DfuiCommunicationPointObservationBinding 限定。
//                          Provides ValidateIdentity, ArgumentOutOfRangeException, ArgumentException operations for DfuiCommunicationObservabilityContracts through DfuiCommunicationPointObservationBinding.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-10
// 核心职责 / Core Duty   : 在 DfuiBridge 内协调调用方和 CommunicationObservabilityContracts 的数据边界。
//                          Coordinates data exchanged with CommunicationObservabilityContracts in DfuiBridge.
// 关键约束 / Constraints : 超时和坏质量分开处理，不能补造有效读数。
//                          Distinguish timeouts from bad quality without fabricating readings.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Communication.DfuiBridge;

/// <summary>
/// 在 CommunicationObservabilityContracts 中隔离 DfuiCommunicationPointObservationBinding 的通讯健康状态与告警。
/// <para>Maps one device point to an optional trend and quality alarms without exposing a vendor address.</para>
/// </summary>
public sealed class DfuiCommunicationPointObservationBinding
{
    /// <summary>
    /// 为 DfuiCommunicationPointObservationBinding 绑定本次使用的依赖与初始条件（deviceId, pointId, valueKind, trend）。
    /// <para>Initializes DfuiCommunicationPointObservationBinding with the supplied deviceId, pointId, valueKind, trend context.</para>
    /// </summary>
    /// <param name="deviceId">用于关联配置和会话的设备标识。 / Device key linking configuration and session.</param>
    /// <param name="pointId">当前点表内的稳定标识。 / Stable identity within the point map.</param>
    /// <param name="valueKind">用于初始化 ValueKind 的 CommunicationValueKind 值。 / CommunicationValueKind value used to initialize ValueKind.</param>
    /// <param name="trend">用于初始化 Trend 的 DfuiTrendDefinition? 值。省略时为 <c>null</c>。 / DfuiTrendDefinition? value used to initialize Trend. Defaults to <c>null</c>.</param>
    /// <param name="qualityAlarms">本次处理使用的 qualityAlarms 集合，调用期间保持内容稳定。省略时为 <c>null</c>。 / Input sequence for quality alarms. Keep it stable during the call. Defaults to <c>null</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(valueKind) || valueKind == CommunicationValueKind.Bytes</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(valueKind) || valueKind == CommunicationValueKind.Bytes</c>.</exception>
    /// <exception cref="ArgumentException">DfuiCommunicationPointObservationBinding 的输入不符合范围或格式要求。 / Invalid input range or format for DfuiCommunicationPointObservationBinding.</exception>
    public DfuiCommunicationPointObservationBinding(string deviceId, string pointId, CommunicationValueKind valueKind,
        DfuiTrendDefinition? trend = null, IEnumerable<DfuiCommunicationQualityAlarmBinding>? qualityAlarms = null)
    {
        ValidateIdentity(deviceId, 128, nameof(deviceId));
        ValidateIdentity(pointId, 256, nameof(pointId));
        if (!Enum.IsDefined(valueKind) || valueKind == CommunicationValueKind.Bytes)
            throw new ArgumentOutOfRangeException(nameof(valueKind));
        if (trend is not null && valueKind is not (CommunicationValueKind.Int64 or CommunicationValueKind.UInt64 or
            CommunicationValueKind.Float64 or CommunicationValueKind.Decimal))
            throw new ArgumentException("Trend bindings require a numeric communication value kind.", nameof(valueKind));
        var alarms = qualityAlarms?.ToArray() ?? [];
        if (alarms.Length > 3 || alarms.Any(item => item is null) ||
            alarms.Select(item => item.Quality).Distinct().Count() != alarms.Length ||
            alarms.Select(item => item.Definition.Key).Distinct(StringComparer.Ordinal).Count() != alarms.Length)
            throw new ArgumentException("Quality alarm bindings must be unique and bounded.", nameof(qualityAlarms));
        DeviceId = deviceId;
        PointId = pointId;
        ValueKind = valueKind;
        Trend = trend;
        QualityAlarms = Array.AsReadOnly(alarms);
    }

    /// <summary>
    /// 关联同一设备的配置和运行状态，显示名称变化不应改变该键。
    /// <para>Joins configuration and runtime state for one device independently of display labels.</para>
    /// </summary>
    public string DeviceId { get; }
    /// <summary>
    /// 用于在 DfuiCommunicationPointObservationBinding 范围内关联 Point Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates point id records within DfuiCommunicationPointObservationBinding independently of display text.</para>
    /// </summary>
    public string PointId { get; }
    /// <summary>
    /// 约束点位编码和解码使用的逻辑类型。
    /// <para>Constrains the logical type used for point encoding and decoding.</para>
    /// </summary>
    public CommunicationValueKind ValueKind { get; }
    /// <summary>
    /// 供 DfuiCommunicationPointObservationBinding 处理通讯健康状态与告警时使用的 Trend，按 DfuiTrendDefinition? 契约传递。
    /// <para>Carries trend as DfuiTrendDefinition? for communication health and alarms in DfuiCommunicationPointObservationBinding.</para>
    /// </summary>
    public DfuiTrendDefinition? Trend { get; }
    /// <summary>
    /// 供 DfuiCommunicationPointObservationBinding 处理通讯健康状态与告警时使用的 QualityAlarms，按 IReadOnlyList&lt;DfuiCommunicationQualityAlarmBinding&gt; 契约传递。
    /// <para>Carries quality alarms as IReadOnlyList&lt;DfuiCommunicationQualityAlarmBinding&gt; for communication health and alarms in DfuiCommunicationPointObservationBinding.</para>
    /// </summary>
    public IReadOnlyList<DfuiCommunicationQualityAlarmBinding> QualityAlarms { get; }

    internal static void ValidateIdentity(string value, int maximum, string parameter)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameter);
        if (value.Length > maximum || value.Trim() != value) throw new ArgumentException("Invalid communication identity.", parameter);
    }
}
