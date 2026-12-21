// ============================================================================
// 文件名称 / File Name   : IDfuiCommunicationParameterAuditSink.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationParameterContracts.cs 拆分 / Extracted from DfuiCommunicationParameterContracts.cs
// 功能说明 / Description : 为 DfuiCommunicationParameterContracts 提供 RecordAsync 操作，调用范围由 IDfuiCommunicationParameterAuditSink 限定。
//                          Provides RecordAsync operations for DfuiCommunicationParameterContracts through IDfuiCommunicationParameterAuditSink.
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
/// 在 CommunicationParameterContracts 中隔离 IDfuiCommunicationParameterAuditSink 的参数编辑、校验与提交。
/// <para>A write is not admitted unless the mandatory audit sink accepts its authorized-intent record.</para>
/// </summary>
public interface IDfuiCommunicationParameterAuditSink
{
    /// <summary>
    /// 在 IDfuiCommunicationParameterAuditSink 中调度 Record，调用方需要观察异步结果及异常。
    /// <para>Coordinates record in IDfuiCommunicationParameterAuditSink. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="record">传给 RecordAsync 的 DfuiCommunicationParameterAuditRecord 输入。 / DfuiCommunicationParameterAuditRecord input to RecordAsync.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task RecordAsync(DfuiCommunicationParameterAuditRecord record, CancellationToken cancellationToken = default);
}
