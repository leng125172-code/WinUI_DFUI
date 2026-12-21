// ============================================================================
// 文件名称 / File Name   : CommunicationCommandExecution.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationCommandExecution 中的命令执行与状态回报。
//                          Handles command execution and status in CommunicationCommandExecution.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationCommandExecution 的数据边界。
//                          Coordinates data exchanged with CommunicationCommandExecution in Communication.
// 关键约束 / Constraints : 提交成功不代表设备已执行，发送后须保留结果证据。
//                          Submission does not establish device execution. Preserve the observed outcome.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationCommandExecution 中的命令执行与状态回报。
/// <para>Explicit per-owner write scheduling opt-in. The shared budget is borrowed, not owned; it must outlive all participating owners. Unknown drivers conservatively use the synchronous sub-budget. This is not device/actor authorization, audit acceptance or permission to write a real device.</para>
/// </summary>
public sealed class CommunicationCommandExecution
{
    /// <summary>
    /// 为 CommunicationCommandExecution 绑定本次使用的依赖与初始条件（budget, queueOptions, kind）。
    /// <para>Initializes CommunicationCommandExecution with the supplied budget, queueOptions, kind context.</para>
    /// </summary>
    /// <param name="budget">传给 CommunicationCommandExecution 的 CommunicationIoBudget 输入。 / CommunicationIoBudget input to CommunicationCommandExecution.</param>
    /// <param name="queueOptions">传给 CommunicationCommandExecution 的 CommunicationCommandQueueOptions? 输入。 / CommunicationCommandQueueOptions? input to CommunicationCommandExecution.</param>
    /// <param name="kind">本次调用的 kind 输入，按 CommunicationIoKind 约定处理。 / CommunicationIoKind input for kind in this operation.</param>
    public CommunicationCommandExecution(CommunicationIoBudget budget, CommunicationCommandQueueOptions? queueOptions,
        CommunicationIoKind kind)
        : this(budget, queueOptions, kind, null) { }

    /// <summary>
    /// 为 CommunicationCommandExecution 绑定本次使用的依赖与初始条件（budget, queueOptions, kind, capacity）。
    /// <para>Initializes CommunicationCommandExecution with the supplied budget, queueOptions, kind, capacity context.</para>
    /// </summary>
    /// <param name="budget">用于初始化 Budget 的 CommunicationIoBudget 值。不可为空。 / CommunicationIoBudget value used to initialize Budget. Required.</param>
    /// <param name="queueOptions">用于初始化 QueueOptions 的 CommunicationCommandQueueOptions? 值。省略时为 <c>null</c>。 / CommunicationCommandQueueOptions? value used to initialize QueueOptions. Defaults to <c>null</c>.</param>
    /// <param name="kind">用于初始化 Kind 的 CommunicationIoKind 值。省略时为 <c>CommunicationIoKind.SynchronousFallback</c>。 / CommunicationIoKind value used to initialize Kind. Defaults to <c>CommunicationIoKind.SynchronousFallback</c>.</param>
    /// <param name="capacity">用于初始化 Capacity 的 CommunicationCommandCapacity? 值。省略时为 <c>null</c>。 / CommunicationCommandCapacity? value used to initialize Capacity. Defaults to <c>null</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(kind)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(kind)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationCommandExecution(CommunicationIoBudget budget, CommunicationCommandQueueOptions? queueOptions = null,
        CommunicationIoKind kind = CommunicationIoKind.SynchronousFallback, CommunicationCommandCapacity? capacity = null)
    {
        ArgumentNullException.ThrowIfNull(budget);
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        Budget = budget; QueueOptions = queueOptions ?? new(); Kind = kind;
        Capacity = capacity;
    }
    /// <summary>
    /// 供 CommunicationCommandExecution 处理命令执行与状态回报时使用的 Budget，按 CommunicationIoBudget 契约传递。
    /// <para>Carries budget as CommunicationIoBudget for command execution and status in CommunicationCommandExecution.</para>
    /// </summary>
    public CommunicationIoBudget Budget { get; }
    /// <summary>
    /// 供 CommunicationCommandExecution 处理命令执行与状态回报时使用的 QueueOptions，按 CommunicationCommandQueueOptions 契约传递。
    /// <para>Carries queue options as CommunicationCommandQueueOptions for command execution and status in CommunicationCommandExecution.</para>
    /// </summary>
    public CommunicationCommandQueueOptions QueueOptions { get; }
    /// <summary>
    /// 供 CommunicationCommandExecution 处理命令执行与状态回报时使用的 Kind，按 CommunicationIoKind 契约传递。
    /// <para>Carries kind as CommunicationIoKind for command execution and status in CommunicationCommandExecution.</para>
    /// </summary>
    public CommunicationIoKind Kind { get; }
    /// <summary>
    /// 可同时容纳的最大数量，达到此值时应按容量策略处理。
    /// <para>Upper bound used by the capacity policy.</para>
    /// </summary>
    public CommunicationCommandCapacity? Capacity { get; }
}
