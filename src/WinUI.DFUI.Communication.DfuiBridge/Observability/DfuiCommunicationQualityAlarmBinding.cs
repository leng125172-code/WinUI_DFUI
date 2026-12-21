// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationQualityAlarmBinding.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationObservabilityContracts.cs 拆分 / Extracted from DfuiCommunicationObservabilityContracts.cs
// 功能说明 / Description : 为 DfuiCommunicationObservabilityContracts 提供 ArgumentOutOfRangeException 操作，调用范围由 DfuiCommunicationQualityAlarmBinding 限定。
//                          Provides ArgumentOutOfRangeException operations for DfuiCommunicationObservabilityContracts through DfuiCommunicationQualityAlarmBinding.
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
/// 在 CommunicationObservabilityContracts 中隔离 DfuiCommunicationQualityAlarmBinding 的通讯健康状态与告警。
/// <para>Maps one non-good communication quality to one existing DFUI alarm definition.</para>
/// </summary>
public sealed class DfuiCommunicationQualityAlarmBinding
{
    /// <summary>
    /// 为 DfuiCommunicationQualityAlarmBinding 绑定本次使用的依赖与初始条件（quality, definition）。
    /// <para>Initializes DfuiCommunicationQualityAlarmBinding with the supplied quality, definition context.</para>
    /// </summary>
    /// <param name="quality">用于初始化 Quality 的 CommunicationQuality 值。 / CommunicationQuality value used to initialize Quality.</param>
    /// <param name="definition">设备或服务初始化使用的配置快照。不可为空。 / Configuration used to initialize the device or service. Required.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>quality == CommunicationQuality.Good || !Enum.IsDefined(quality)</c>。 / Rejected when a guard holds, including <c>quality == CommunicationQuality.Good || !Enum.IsDefined(quality)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiCommunicationQualityAlarmBinding(CommunicationQuality quality, DfuiAlarmDefinition definition)
    {
        if (quality == CommunicationQuality.Good || !Enum.IsDefined(quality))
            throw new ArgumentOutOfRangeException(nameof(quality));
        ArgumentNullException.ThrowIfNull(definition);
        Quality = quality;
        Definition = definition;
    }

    /// <summary>
    /// 供 DfuiCommunicationQualityAlarmBinding 处理通讯健康状态与告警时使用的 Quality，按 CommunicationQuality 契约传递。
    /// <para>Carries quality as CommunicationQuality for communication health and alarms in DfuiCommunicationQualityAlarmBinding.</para>
    /// </summary>
    public CommunicationQuality Quality { get; }
    /// <summary>
    /// 供 DfuiCommunicationQualityAlarmBinding 处理通讯健康状态与告警时使用的 Definition，按 DfuiAlarmDefinition 契约传递。
    /// <para>Carries definition as DfuiAlarmDefinition for communication health and alarms in DfuiCommunicationQualityAlarmBinding.</para>
    /// </summary>
    public DfuiAlarmDefinition Definition { get; }
}
