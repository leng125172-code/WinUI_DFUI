// ============================================================================
// 文件名称 / File Name   : IDfuiParameterAdapter.cs
// 项目/模块 / Module      : WinUI.DFUI.Parameters
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiParameterContract.cs 拆分 / Extracted from DfuiParameterContract.cs
// 功能说明 / Description : 处理 ParameterContract 中的参数编辑、校验与提交。
//                          Application-owned device boundary. Implement authorization and atomic revision checks at the actual commit point.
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
/// 处理 ParameterContract 中的参数编辑、校验与提交。
/// <para>Application-owned device boundary. Implement authorization and atomic revision checks at the actual commit point.</para>
/// </summary>
public interface IDfuiParameterAdapter
{
    /// <summary>
    /// 在 IDfuiParameterAdapter 中调度 Read，调用方需要观察异步结果及异常。
    /// <para>Reconciliation must fence prior queued writes. If their final ordering is unknown, fail the read rather than claim synchronization.</para>
    /// </summary>
    /// <param name="deviceId">用于关联配置和会话的设备标识。 / Device key linking configuration and session.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 ReadAsync 的处理结果。 / Await for the result of read.</returns>
    Task<DfuiParameterSnapshot> ReadAsync(string deviceId, CancellationToken cancellationToken);
    /// <summary>
    /// 在 IDfuiParameterAdapter 中调度 Write，调用方需要观察异步结果及异常。
    /// <para>Coordinates write in IDfuiParameterAdapter. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 WriteAsync 的处理结果。 / Await for the result of write.</returns>
    Task<DfuiParameterWriteResult> WriteAsync(DfuiParameterWriteRequest request, CancellationToken cancellationToken);
}
