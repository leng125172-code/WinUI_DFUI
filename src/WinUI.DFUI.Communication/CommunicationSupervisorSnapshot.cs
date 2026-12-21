// ============================================================================
// 文件名称 / File Name   : CommunicationSupervisorSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSupervisor.cs 拆分 / Extracted from CommunicationSupervisor.cs
// 功能说明 / Description : 汇总设备状态、启动并发度与故障，逐设备采样期间状态仍可能变化。
//                          Aggregates device states, startup concurrency and failures. Devices may change between reads.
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
/// 汇总设备状态、启动并发度与故障，逐设备采样期间状态仍可能变化。
/// <para>Aggregates device states, startup concurrency and failures. Devices may change between reads.</para>
/// </summary>
/// <param name="State">以必需设备在线情况为准的宿主状态。 / Host state accounting for required device availability.</param>
/// <param name="ActiveStarts">当前占用启动槽位的设备数，不含排队等待的设备。 / Devices holding startup slots, excluding waiters.</param>
/// <param name="PeakConcurrentStarts">本次运行同时占用启动槽位的最高设备数。 / High-water mark of simultaneous startup slot usage during this run.</param>
/// <param name="Devices">本次处理使用的 Devices 集合，调用期间保持内容稳定。 / Input sequence for devices. Keep it stable during the call.</param>
/// <param name="Failures">本次处理使用的 Failures 集合，调用期间保持内容稳定。 / Input sequence for failures. Keep it stable during the call.</param>
public sealed record CommunicationSupervisorSnapshot(CommunicationSupervisorState State, int ActiveStarts,
    int PeakConcurrentStarts, IReadOnlyList<CommunicationManagedSessionSnapshot> Devices,
    IReadOnlyList<CommunicationSupervisorFailure> Failures)
{
    /// <summary>
    /// 所有设备共用的命令条数和载荷字节额度。
    /// <para>Command count and payload quotas shared by all devices.</para>
    /// </summary>
    public CommunicationCommandCapacitySnapshot? CommandCapacity { get; init; }
    /// <summary>
    /// 跨设备采样流的订阅与缓冲统计。
    /// <para>Subscription and buffering totals across device sample streams.</para>
    /// </summary>
    public CommunicationSampleHubSnapshot? Samples { get; init; }
}
