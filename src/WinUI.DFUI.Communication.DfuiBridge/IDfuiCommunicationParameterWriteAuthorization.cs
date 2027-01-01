// ============================================================================
// 文件名称 / File Name   : IDfuiCommunicationParameterWriteAuthorization.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationParameterContracts.cs 拆分 / Extracted from DfuiCommunicationParameterContracts.cs
//                          2027-01-01 Codex 说明执行前复核的并发约束 / Document constraints on the execution check
// 功能说明 / Description : 为 DfuiCommunicationParameterContracts 提供 IsAuthorizedAsync 操作，调用范围由 IDfuiCommunicationParameterWriteAuthorization 限定。
//                          Provides IsAuthorizedAsync operations for DfuiCommunicationParameterContracts through IDfuiCommunicationParameterWriteAuthorization.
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
/// 按设备、操作者和参数变更检查当前权限。适配器在意图审计前后检查，内置宿主网关还在驱动接手前复核。
/// <para>Check current permission for the device, actor and changes. The adapter checks before and after intent audit. The built-in Host gateway also checks immediately before dispatch.</para>
/// </summary>
public interface IDfuiCommunicationParameterWriteAuthorization
{
    /// <summary>
    /// 每次调用均须读取当前权限。执行前复核在后台持有设备串行门和 I/O 配额，须限制耗时、响应取消，不能等待同一队列、配额或宿主停机。
    /// <para>Evaluate current permission on every call. The final check runs on a worker holding serial access and an I/O permit. Bound its duration, honor cancellation and never wait on the same queue, budget or Host shutdown.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>只有明确允许才返回真。拒绝或异常时不提交给驱动。 / Only explicit approval returns true. Denial or failure prevents dispatch.</returns>
    Task<bool> IsAuthorizedAsync(DfuiParameterWriteRequest request, CancellationToken cancellationToken = default);
}
