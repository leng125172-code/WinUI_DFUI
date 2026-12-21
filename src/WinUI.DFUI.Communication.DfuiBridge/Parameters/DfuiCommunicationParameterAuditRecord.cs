// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationParameterAuditRecord.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationParameterContracts.cs 拆分 / Extracted from DfuiCommunicationParameterContracts.cs
// 功能说明 / Description : 为 DfuiCommunicationParameterContracts 提供 ArgumentException 操作，调用范围由 DfuiCommunicationParameterAuditRecord 限定。
//                          Provides ArgumentException operations for DfuiCommunicationParameterContracts through DfuiCommunicationParameterAuditRecord.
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
/// 在 CommunicationParameterContracts 中隔离 DfuiCommunicationParameterAuditRecord 的参数编辑、校验与提交。
/// <para>Credential-free parameter write audit. Values are deliberately excluded.</para>
/// </summary>
public sealed class DfuiCommunicationParameterAuditRecord
{
    /// <summary>
    /// 为 DfuiCommunicationParameterAuditRecord 绑定本次使用的依赖与初始条件（operationId, deviceId, actor, expectedRevision）。
    /// <para>Initializes DfuiCommunicationParameterAuditRecord with the supplied operationId, deviceId, actor, expectedRevision context.</para>
    /// </summary>
    /// <param name="operationId">用于初始化 OperationId 的 Guid 值。 / Guid value used to initialize OperationId.</param>
    /// <param name="deviceId">用于关联配置和会话的设备标识。不可为空。 / Device key linking configuration and session. Required.</param>
    /// <param name="actor">用于初始化 Actor 的 string 值。不可为空。 / string value used to initialize Actor. Required.</param>
    /// <param name="expectedRevision">用于初始化 ExpectedRevision 的 long 值。 / long value used to initialize ExpectedRevision.</param>
    /// <param name="parameterKeys">本次处理使用的 parameterKeys 集合，调用期间保持内容稳定。不可为空。 / Input sequence for parameter keys. Keep it stable during the call. Required.</param>
    /// <param name="timestampUtc">用于初始化 TimestampUtc 的 DateTimeOffset 值。 / DateTimeOffset value used to initialize TimestampUtc.</param>
    /// <param name="outcome">用于初始化 Outcome 的 DfuiCommunicationParameterAuditOutcome 值。 / DfuiCommunicationParameterAuditOutcome value used to initialize Outcome.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>operationId == Guid.Empty</c>。 / Rejected when a guard holds, including <c>operationId == Guid.Empty</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>expectedRevision &lt; 0 || !Enum.IsDefined(outcome)</c>。 / Rejected when a guard holds, including <c>expectedRevision &lt; 0 || !Enum.IsDefined(outcome)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiCommunicationParameterAuditRecord(Guid operationId, string deviceId, string actor, long expectedRevision,
        IEnumerable<string> parameterKeys, DateTimeOffset timestampUtc, DfuiCommunicationParameterAuditOutcome outcome)
    {
        if (operationId == Guid.Empty) throw new ArgumentException("An operation identity is required.", nameof(operationId));
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentNullException.ThrowIfNull(parameterKeys);
        if (expectedRevision < 0 || !Enum.IsDefined(outcome)) throw new ArgumentOutOfRangeException(nameof(expectedRevision));
        var keys = parameterKeys.ToArray();
        if (keys.Length is < 1 or > 128 || keys.Any(string.IsNullOrWhiteSpace) || keys.Distinct(StringComparer.Ordinal).Count() != keys.Length)
            throw new ArgumentException("Audit parameter identities must be unique and bounded.", nameof(parameterKeys));
        OperationId = operationId;
        DeviceId = deviceId;
        Actor = actor;
        ExpectedRevision = expectedRevision;
        ParameterKeys = Array.AsReadOnly(keys);
        TimestampUtc = timestampUtc;
        Outcome = outcome;
    }

    /// <summary>
    /// 关联同一次请求的处理结果和审计记录。
    /// <para>Correlates one request with its outcome and audit trail.</para>
    /// </summary>
    public Guid OperationId { get; }
    /// <summary>
    /// 关联同一设备的配置和运行状态，显示名称变化不应改变该键。
    /// <para>Joins configuration and runtime state for one device independently of display labels.</para>
    /// </summary>
    public string DeviceId { get; }
    /// <summary>
    /// 供 DfuiCommunicationParameterAuditRecord 处理参数编辑、校验与提交时使用的 Actor，按 string 契约传递。
    /// <para>Carries actor as string for parameter editing, validation and submission in DfuiCommunicationParameterAuditRecord.</para>
    /// </summary>
    public string Actor { get; }
    /// <summary>
    /// 提交前用于检测并发修改的原版本号。
    /// <para>Original revision checked for conflicting changes before commit.</para>
    /// </summary>
    public long ExpectedRevision { get; }
    /// <summary>
    /// 供 DfuiCommunicationParameterAuditRecord 处理参数编辑、校验与提交时使用的 ParameterKeys，按 IReadOnlyList&lt;string&gt; 契约传递。
    /// <para>Carries parameter keys as IReadOnlyList&lt;string&gt; for parameter editing, validation and submission in DfuiCommunicationParameterAuditRecord.</para>
    /// </summary>
    public IReadOnlyList<string> ParameterKeys { get; }
    /// <summary>
    /// 用于跨时区比较事件先后的 UTC 时间。
    /// <para>UTC event time for ordering records across time zones.</para>
    /// </summary>
    public DateTimeOffset TimestampUtc { get; }
    /// <summary>
    /// 供 DfuiCommunicationParameterAuditRecord 处理参数编辑、校验与提交时使用的 Outcome，按 DfuiCommunicationParameterAuditOutcome 契约传递。
    /// <para>Carries outcome as DfuiCommunicationParameterAuditOutcome for parameter editing, validation and submission in DfuiCommunicationParameterAuditRecord.</para>
    /// </summary>
    public DfuiCommunicationParameterAuditOutcome Outcome { get; }
}
