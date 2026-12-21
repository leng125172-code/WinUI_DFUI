// ============================================================================
// 文件名称 / File Name   : DfuiParameterWriteResult.cs
// 项目/模块 / Module      : WinUI.DFUI.Parameters
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiParameterContract.cs 拆分 / Extracted from DfuiParameterContract.cs
// 功能说明 / Description : 将 Status, Snapshot, Message 等关联数据传给 DfuiParameterContract，保持同一份上下文。
//                          Groups Status, Snapshot, Message in a single DfuiParameterWriteResult context for DfuiParameterContract.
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
/// 在 ParameterContract 中隔离 DfuiParameterWriteResult 的参数编辑、校验与提交。
/// <para>Isolates parameter editing, validation and submission for DfuiParameterWriteResult within ParameterContract.</para>
/// </summary>
public sealed class DfuiParameterWriteResult
{
    /// <summary>
    /// 为 DfuiParameterWriteResult 绑定本次使用的依赖与初始条件（status, snapshot, message）。
    /// <para>Initializes DfuiParameterWriteResult with the supplied status, snapshot, message context.</para>
    /// </summary>
    /// <param name="status">用于初始化 Status 的 DfuiParameterWriteStatus 值。 / DfuiParameterWriteStatus value used to initialize Status.</param>
    /// <param name="snapshot">用于初始化 Snapshot 的 DfuiParameterSnapshot? 值。省略时为 <c>null</c>。 / DfuiParameterSnapshot? value used to initialize Snapshot. Defaults to <c>null</c>.</param>
    /// <param name="message">本次投递或记录的消息。省略时为 <c>""</c>。 / Message to deliver or record. Defaults to <c>""</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(status)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(status)</c>.</exception>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>status == DfuiParameterWriteStatus.Applied &amp;&amp; snapshot is null</c>。 / Rejected when a guard holds, including <c>status == DfuiParameterWriteStatus.Applied &amp;&amp; snapshot is null</c>.</exception>
    public DfuiParameterWriteResult(DfuiParameterWriteStatus status, DfuiParameterSnapshot? snapshot = null, string message = "")
    {
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        if (status == DfuiParameterWriteStatus.Applied && snapshot is null) throw new ArgumentException("Applied requires authoritative readback.", nameof(snapshot));
        Status = status; Snapshot = snapshot; Message = ParameterGuard.Text(message, 1024, true);
    }
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public DfuiParameterWriteStatus Status { get; }
    /// <summary>
    /// 供使用方核对当前观测结果，不能用于推断后续变化。
    /// <para>Exposes the observed state without predicting later transitions.</para>
    /// </summary>
    public DfuiParameterSnapshot? Snapshot { get; }
    /// <summary>
    /// 供 DfuiParameterWriteResult 呈现 Message，不作为持久化标识。
    /// <para>Presentation text for DfuiParameterWriteResult message. Do not use it as a persisted key.</para>
    /// </summary>
    public string Message { get; }
}
