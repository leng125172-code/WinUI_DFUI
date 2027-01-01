// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationSupervisorCommandGateway.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2027-01-01 Codex 在宿主队列中复核参数写入权限 / Recheck parameter writes in the Host queue
// 功能说明 / Description : 处理 CommunicationSupervisorCommandGateway 中的设备会话协调。
//                          Handles device supervision in CommunicationSupervisorCommandGateway.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-10
// 核心职责 / Core Duty   : 在 DfuiBridge 内协调调用方和 CommunicationSupervisorCommandGateway 的数据边界。
//                          Coordinates data exchanged with CommunicationSupervisorCommandGateway in DfuiBridge.
// 关键约束 / Constraints : 按设备和连接代次处理事件，防止旧连接覆盖新状态。
//                          Fence events by device and generation to reject stale updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.DfuiBridge;

/// <summary>
/// 处理 CommunicationSupervisorCommandGateway 中的设备会话协调。
/// <para>Production command gateway backed by one host-local communication supervisor.</para>
/// </summary>
public sealed class DfuiCommunicationSupervisorCommandGateway : IDfuiCommunicationParameterCommandGateway
{
    private readonly CommunicationSupervisor _supervisor;

    /// <summary>
    /// 为 DfuiCommunicationSupervisorCommandGateway 绑定本次使用的依赖与初始条件（supervisor）。
    /// <para>Initializes DfuiCommunicationSupervisorCommandGateway with the supplied supervisor context.</para>
    /// </summary>
    /// <param name="supervisor">负责各设备会话的启停和重连，调用时须核对当前代次。不可为空。 / Coordinates device lifetimes and reconnects. Check the current generation before use. Required.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiCommunicationSupervisorCommandGateway(CommunicationSupervisor supervisor)
    {
        ArgumentNullException.ThrowIfNull(supervisor);
        _supervisor = supervisor;
    }

    /// <summary>
    /// 在 DfuiCommunicationSupervisorCommandGateway 中执行 Submit，等待 ConfigureAwait 返回后再继续后续处理。
    /// <para>Coordinates submit in DfuiCommunicationSupervisorCommandGateway, awaiting ConfigureAwait before continuing.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。不可为空。 / Request data and context for this invocation. Required.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 SubmitAsync 的处理结果。 / Await for the result of submit.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public Task<CommunicationCommandResult> SubmitAsync(CommunicationWriteRequest request,
        CancellationToken cancellationToken = default)
        => SubmitAsync(request, null, cancellationToken);

    internal async Task<CommunicationCommandResult> SubmitAsync(CommunicationWriteRequest request,
        Func<CancellationToken, Task<bool>>? authorizeExecutionAsync, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        var submission = authorizeExecutionAsync is null
            ? _supervisor.TryEnqueue(request, cancellationToken)
            : _supervisor.TryEnqueueAuthorized(request, authorizeExecutionAsync, cancellationToken);
        // [AI-Note] 接纳后的取消不能丢掉点位证据。等待队列区分未发送、已发送和不确定结果。
        // [AI-Note] Keep point evidence after cancellation. Wait for the queue to distinguish unsent, sent and uncertain writes.
        return await submission.Ticket.Completion.ConfigureAwait(false);
    }
}
