// ============================================================================
// 文件名称 / File Name   : CommunicationPollingExecution.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2027-01-01 Codex 传入宿主的轮询时段 / Carry the host-assigned polling slot
// 功能说明 / Description : 处理 CommunicationPollingExecution 中的点位轮询。
//                          Handles point polling in CommunicationPollingExecution.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationPollingExecution 的数据边界。
//                          Coordinates data exchanged with CommunicationPollingExecution in Communication.
// 关键约束 / Constraints : 同一连接的在途读取结束前，不能复用其传输资源。
//                          Do not reuse transport resources while a read is in flight.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationPollingExecution 中的点位轮询。
/// <para>Explicit per-owner polling opt-in. Budget and hub are borrowed and must outlive the owner. The owner creates/owns its stream and shares a per-session serial gate with writes. Supervisor builds this from explicit Host polling configuration. It grants no real endpoint authorization and does not force message/server roles to poll.</para>
/// </summary>
public sealed class CommunicationPollingExecution
{
    /// <summary>
    /// 为 CommunicationPollingExecution 绑定本次使用的依赖与初始条件（plan, budget, hub, options）。
    /// <para>Initializes CommunicationPollingExecution with the supplied plan, budget, hub, options context.</para>
    /// </summary>
    /// <param name="plan">用于初始化 Plan 的 CommunicationReadPlan 值。不可为空。 / CommunicationReadPlan value used to initialize Plan. Required.</param>
    /// <param name="budget">用于初始化 Budget 的 CommunicationIoBudget 值。不可为空。 / CommunicationIoBudget value used to initialize Budget. Required.</param>
    /// <param name="hub">用于初始化 Hub 的 CommunicationSampleHub 值。不可为空。 / CommunicationSampleHub value used to initialize Hub. Required.</param>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    /// <param name="kind">用于初始化 Kind 的 CommunicationIoKind 值。省略时为 <c>CommunicationIoKind.SynchronousFallback</c>。 / CommunicationIoKind value used to initialize Kind. Defaults to <c>CommunicationIoKind.SynchronousFallback</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(kind)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(kind)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationPollingExecution(CommunicationReadPlan plan, CommunicationIoBudget budget, CommunicationSampleHub hub,
        CommunicationPollingOptions? options = null, CommunicationIoKind kind = CommunicationIoKind.SynchronousFallback)
    {
        ArgumentNullException.ThrowIfNull(plan); ArgumentNullException.ThrowIfNull(budget); ArgumentNullException.ThrowIfNull(hub);
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        Plan = plan; Budget = budget; Hub = hub; Options = options ?? new(); Kind = kind;
    }
    /// <summary>
    /// 供 CommunicationPollingExecution 处理点位轮询时使用的 Plan，按 CommunicationReadPlan 契约传递。
    /// <para>Carries plan as CommunicationReadPlan for point polling in CommunicationPollingExecution.</para>
    /// </summary>
    public CommunicationReadPlan Plan { get; }
    /// <summary>
    /// 供 CommunicationPollingExecution 处理点位轮询时使用的 Budget，按 CommunicationIoBudget 契约传递。
    /// <para>Carries budget as CommunicationIoBudget for point polling in CommunicationPollingExecution.</para>
    /// </summary>
    public CommunicationIoBudget Budget { get; }
    /// <summary>
    /// 供 CommunicationPollingExecution 处理点位轮询时使用的 Hub，按 CommunicationSampleHub 契约传递。
    /// <para>Carries hub as CommunicationSampleHub for point polling in CommunicationPollingExecution.</para>
    /// </summary>
    public CommunicationSampleHub Hub { get; }
    /// <summary>
    /// 供 CommunicationPollingExecution 处理点位轮询时使用的 Options，按 CommunicationPollingOptions 契约传递。
    /// <para>Carries options as CommunicationPollingOptions for point polling in CommunicationPollingExecution.</para>
    /// </summary>
    public CommunicationPollingOptions Options { get; }
    /// <summary>
    /// 供 CommunicationPollingExecution 处理点位轮询时使用的 Kind，按 CommunicationIoKind 契约传递。
    /// <para>Carries kind as CommunicationIoKind for point polling in CommunicationPollingExecution.</para>
    /// </summary>
    public CommunicationIoKind Kind { get; }
    /// <summary>
    /// 宿主在连接前分配。独立创建的会话保留默认计时方式。
    /// <para>Assigned by the host before connecting. Standalone sessions keep their original timing.</para>
    /// </summary>
    internal CommunicationPollingPhase Phase { get; init; }
}
