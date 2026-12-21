// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationParameterBinding.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationParameterContracts.cs 拆分 / Extracted from DfuiCommunicationParameterContracts.cs
// 功能说明 / Description : 将 _, Definition, PointId, ValueKind 等关联数据传给 DfuiCommunicationParameterContracts，保持同一份上下文。
//                          Groups _, Definition, PointId, ValueKind in a single DfuiCommunicationParameterBinding context for DfuiCommunicationParameterContracts.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-10
// 核心职责 / Core Duty   : 在 DfuiBridge 内协调调用方和 CommunicationParameterContracts 的数据边界。
//                          Coordinates data exchanged with CommunicationParameterContracts in DfuiBridge.
// 关键约束 / Constraints : 将编辑草稿与已提交值分开，提交前重新核对约束。
//                          Keep drafts separate from committed values and validate before applying changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.Communication.DfuiBridge;

/// <summary>
/// 在 CommunicationParameterContracts 中隔离 DfuiCommunicationParameterBinding 的参数编辑、校验与提交。
/// <para>Maps one DFUI parameter identity to one vendor-independent communication point.</para>
/// </summary>
public sealed class DfuiCommunicationParameterBinding
{
    /// <summary>
    /// 为 DfuiCommunicationParameterBinding 绑定本次使用的依赖与初始条件（definition, pointId, valueKind）。
    /// <para>Initializes DfuiCommunicationParameterBinding with the supplied definition, pointId, valueKind context.</para>
    /// </summary>
    /// <param name="definition">设备或服务初始化使用的配置快照。不可为空。 / Configuration used to initialize the device or service. Required.</param>
    /// <param name="pointId">当前点表内的稳定标识。不可为空。 / Stable identity within the point map. Required.</param>
    /// <param name="valueKind">用于初始化 ValueKind 的 CommunicationValueKind 值。 / CommunicationValueKind value used to initialize ValueKind.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>pointId.Length &gt; 256 || pointId.Trim() != pointId</c>, <c>!compatible</c>。 / Rejected when a guard holds, including <c>pointId.Length &gt; 256 || pointId.Trim() != pointId</c>, <c>!compatible</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(valueKind) || valueKind == CommunicationValueKind.Bytes</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(valueKind) || valueKind == CommunicationValueKind.Bytes</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiCommunicationParameterBinding(DfuiParameterDefinition definition, string pointId, CommunicationValueKind valueKind)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentException.ThrowIfNullOrWhiteSpace(pointId);
        if (pointId.Length > 256 || pointId.Trim() != pointId) throw new ArgumentException("Invalid point identity.", nameof(pointId));
        if (!Enum.IsDefined(valueKind) || valueKind == CommunicationValueKind.Bytes) throw new ArgumentOutOfRangeException(nameof(valueKind));
        var compatible = definition.Kind switch
        {
            DfuiParameterKind.Boolean => valueKind == CommunicationValueKind.Boolean,
            DfuiParameterKind.Text or DfuiParameterKind.Choice => valueKind == CommunicationValueKind.Text,
            DfuiParameterKind.Integer or DfuiParameterKind.Decimal => valueKind is CommunicationValueKind.Int64 or CommunicationValueKind.UInt64 or CommunicationValueKind.Float64 or CommunicationValueKind.Decimal,
            _ => false
        };
        if (!compatible) throw new ArgumentException("Parameter and communication value kinds are incompatible.", nameof(valueKind));
        Definition = definition;
        PointId = pointId;
        ValueKind = valueKind;
    }

    /// <summary>
    /// 供 DfuiCommunicationParameterBinding 处理参数编辑、校验与提交时使用的 Definition，按 DfuiParameterDefinition 契约传递。
    /// <para>Carries definition as DfuiParameterDefinition for parameter editing, validation and submission in DfuiCommunicationParameterBinding.</para>
    /// </summary>
    public DfuiParameterDefinition Definition { get; }
    /// <summary>
    /// 用于在 DfuiCommunicationParameterBinding 范围内关联 Point Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates point id records within DfuiCommunicationParameterBinding independently of display text.</para>
    /// </summary>
    public string PointId { get; }
    /// <summary>
    /// 约束点位编码和解码使用的逻辑类型。
    /// <para>Constrains the logical type used for point encoding and decoding.</para>
    /// </summary>
    public CommunicationValueKind ValueKind { get; }
}
