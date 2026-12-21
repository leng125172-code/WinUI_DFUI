// ============================================================================
// 文件名称 / File Name   : DfuiParameterWriteRequest.cs
// 项目/模块 / Module      : WinUI.DFUI.Parameters
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiParameterContract.cs 拆分 / Extracted from DfuiParameterContract.cs
// 功能说明 / Description : 将 DeviceId, ExpectedRevision, OperationId, Actor 等关联数据传给 DfuiParameterContract，保持同一份上下文。
//                          Groups DeviceId, ExpectedRevision, OperationId, Actor in a single DfuiParameterWriteRequest context for DfuiParameterContract.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Parameters 内协调调用方和 ParameterContract 的数据边界。
//                          Coordinates data exchanged with ParameterContract in Parameters.
// 关键约束 / Constraints : 将编辑草稿与已提交值分开，提交前重新核对约束。
//                          Keep drafts separate from committed values and validate before applying changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using Microsoft.UI.Xaml.Data;

namespace WinUI.DFUI.Parameters;

/// <summary>
/// 在 ParameterContract 中隔离 DfuiParameterWriteRequest 的参数编辑、校验与提交。
/// <para>Isolates parameter editing, validation and submission for DfuiParameterWriteRequest within ParameterContract.</para>
/// </summary>
public sealed class DfuiParameterWriteRequest
{
    /// <summary>
    /// 为 DfuiParameterWriteRequest 绑定本次使用的依赖与初始条件（deviceId, expectedRevision, operationId, actor）。
    /// <para>Initializes DfuiParameterWriteRequest with the supplied deviceId, expectedRevision, operationId, actor context.</para>
    /// </summary>
    /// <param name="deviceId">用于关联配置和会话的设备标识。 / Device key linking configuration and session.</param>
    /// <param name="expectedRevision">用于初始化 ExpectedRevision 的 long 值。 / long value used to initialize ExpectedRevision.</param>
    /// <param name="operationId">用于初始化 OperationId 的 Guid 值。 / Guid value used to initialize OperationId.</param>
    /// <param name="actor">传给 Text 的 string 输入。 / string input to Text.</param>
    /// <param name="changes">本次处理使用的 changes 集合，调用期间保持内容稳定。不可为空。 / Input sequence for changes. Keep it stable during the call. Required.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>expectedRevision &lt; 0 || operationId == Guid.Empty</c>。 / Rejected when a guard holds, including <c>expectedRevision &lt; 0 || operationId == Guid.Empty</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>changes.Count is &lt; 1 or &gt; 128</c>。 / Rejected when a guard holds, including <c>changes.Count is &lt; 1 or &gt; 128</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiParameterWriteRequest(string deviceId, long expectedRevision, Guid operationId, string actor, IReadOnlyDictionary<string, DfuiParameterValue> changes)
    {
        DeviceId = ParameterGuard.Text(deviceId, 128); Actor = ParameterGuard.Text(actor, 128);
        if (expectedRevision < 0 || operationId == Guid.Empty) throw new ArgumentException("A source revision and operation identity are required.");
        ArgumentNullException.ThrowIfNull(changes);
        if (changes.Count is < 1 or > 128) throw new ArgumentOutOfRangeException(nameof(changes));
        var copy = new Dictionary<string, DfuiParameterValue>(StringComparer.Ordinal);
        foreach (var pair in changes) { ParameterGuard.Text(pair.Key, 128); ArgumentNullException.ThrowIfNull(pair.Value); copy.Add(pair.Key, pair.Value); }
        ExpectedRevision = expectedRevision; OperationId = operationId; Changes = new ReadOnlyDictionary<string, DfuiParameterValue>(copy);
    }
    /// <summary>
    /// 关联同一设备的配置和运行状态，显示名称变化不应改变该键。
    /// <para>Joins configuration and runtime state for one device independently of display labels.</para>
    /// </summary>
    public string DeviceId { get; }
    /// <summary>
    /// 提交前用于检测并发修改的原版本号。
    /// <para>Original revision checked for conflicting changes before commit.</para>
    /// </summary>
    public long ExpectedRevision { get; }
    /// <summary>
    /// 关联同一次请求的处理结果和审计记录。
    /// <para>Correlates one request with its outcome and audit trail.</para>
    /// </summary>
    public Guid OperationId { get; }
    /// <summary>
    /// 供 DfuiParameterWriteRequest 处理参数编辑、校验与提交时使用的 Actor，按 string 契约传递。
    /// <para>Carries actor as string for parameter editing, validation and submission in DfuiParameterWriteRequest.</para>
    /// </summary>
    public string Actor { get; }
    /// <summary>
    /// 供 DfuiParameterWriteRequest 处理参数编辑、校验与提交时使用的 Changes，按 IReadOnlyDictionary&lt;string, DfuiParameterValue&gt; 契约传递。
    /// <para>Carries changes as IReadOnlyDictionary&lt;string, DfuiParameterValue&gt; for parameter editing, validation and submission in DfuiParameterWriteRequest.</para>
    /// </summary>
    public IReadOnlyDictionary<string, DfuiParameterValue> Changes { get; }
}
