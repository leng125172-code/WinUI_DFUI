// ============================================================================
// 文件名称 / File Name   : CommunicationManagedSessionSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSupervisor.cs 拆分 / Extracted from CommunicationSupervisor.cs
// 功能说明 / Description : 按设备和会话代次记录资源占用、重连与队列状态。
//                          Resource, retry and queue observations for one device and session generation.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 区分首次就绪、后台退出和资源释放三个完成条件。
//                          Track initial readiness, worker termination and resource release separately.
// 关键约束 / Constraints : 按设备和连接代次处理事件，防止旧连接覆盖新状态。
//                          Fence events by device and generation to reject stale updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 按设备和会话代次记录资源占用、重连与队列状态。
/// <para>Resource, retry and queue observations for one device and session generation.</para>
/// </summary>
/// <param name="DeviceId">用于关联配置和会话的设备标识。 / Device key linking configuration and session.</param>
/// <param name="Session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
/// <param name="HasScope">采样时该设备是否仍持有依赖注入作用域。 / Whether the device still held its dependency scope at sampling time.</param>
/// <param name="HasLease">采样时是否仍占用传输资源，断线后也可能尚未释放。 / Whether the resource was still leased, even if the connection had dropped.</param>
/// <param name="ScopeDisposalAttempted">已经尝试释放作用域，释放结果还需核对故障记录。 / Indicates a disposal attempt. Check fault records for the outcome.</param>
/// <param name="Owner">当前连接代次的会话快照，尚未建立或已移除时可为空。 / Snapshot of the current session generation, absent before creation or after removal.</param>
public sealed record CommunicationManagedSessionSnapshot(string DeviceId, CommunicationSessionId Session,
    bool HasScope, bool HasLease, bool ScopeDisposalAttempted, CommunicationSessionSnapshot? Owner)
{
    /// <summary>
    /// 对应会话的写入队列统计，无队列时为空。
    /// <para>Write queue statistics when the session owns a command queue.</para>
    /// </summary>
    public CommunicationCommandQueueSnapshot? Commands { get; init; }
    /// <summary>
    /// 轮询调度与读取统计，未建立轮询循环时为空。
    /// <para>Polling and read observations when a polling loop exists.</para>
    /// </summary>
    public CommunicationPollingSnapshot? Polling { get; init; }
    /// <summary>
    /// 会话收件箱的容量和投递统计，未创建收件箱时为空。
    /// <para>Inbox capacity and delivery observations when the session owns an inbox.</para>
    /// </summary>
    public CommunicationMessageInboxSnapshot? Messages { get; init; }
    /// <summary>
    /// 会话发布队列的积压和执行统计，未创建队列时为空。
    /// <para>Backlog and execution statistics when the session owns a publish queue.</para>
    /// </summary>
    public CommunicationPublishQueueSnapshot? Publishing { get; init; }
    /// <summary>
    /// 该连接代次的运行阶段，重连期间不能沿用上一代的在线状态。
    /// <para>Phase of this generation. Do not carry an online state over to its replacement.</para>
    /// </summary>
    public CommunicationManagedSessionState State { get; init; }
    /// <summary>
    /// 此设备已经消耗的重连次数，不含首次启动。
    /// <para>Reconnect attempts used by this device, excluding its first start.</para>
    /// </summary>
    public int RetriesUsed { get; init; }
    /// <summary>
    /// 最近一次重连决策，尚未计算时为空。
    /// <para>Most recent retry decision, absent until the first evaluation.</para>
    /// </summary>
    public CommunicationReconnectPlan? LastReconnectPlan { get; init; }
    /// <summary>
    /// 最近保留的会话故障，用于判断是否允许重连。
    /// <para>Retained session faults used to evaluate retry eligibility.</para>
    /// </summary>
    public IReadOnlyList<CommunicationSessionFault> LastFaults { get; init; } = Array.Empty<CommunicationSessionFault>();
    /// <summary>
    /// 仍保留在去重记录中的操作标识数，不能据此计算在途请求数。
    /// <para>Operation identifiers retained for duplicate detection, independent of in-flight count.</para>
    /// </summary>
    public int RememberedOperations { get; init; }
    /// <summary>
    /// 发布历史中用于识别重复提交的操作标识数。
    /// <para>Operation identifiers retained for duplicate publish detection.</para>
    /// </summary>
    public int RememberedPublishedOperations { get; init; }
    /// <summary>
    /// 必需设备离线会暂停新操作，可选设备离线时允许降级运行。
    /// <para>Loss of a required device blocks admission. Optional devices may remain offline in degraded mode.</para>
    /// </summary>
    public CommunicationDeviceRequirement Requirement { get; init; }
}
