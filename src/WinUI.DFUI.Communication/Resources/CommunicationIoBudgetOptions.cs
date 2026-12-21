// ============================================================================
// 文件名称 / File Name   : CommunicationIoBudgetOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationIoBudget.cs 拆分 / Extracted from CommunicationIoBudget.cs
// 功能说明 / Description : 将 MaximumConcurrent, MaximumSynchronous, MaximumWaiters 等关联数据传给 CommunicationIoBudget，保持同一份上下文。
//                          Groups MaximumConcurrent, MaximumSynchronous, MaximumWaiters in a single CommunicationIoBudgetOptions context for CommunicationIoBudget.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationIoBudget 的数据边界。
//                          Coordinates data exchanged with CommunicationIoBudget in Communication.
// 关键约束 / Constraints : 异步及同步回退分别计数，在途操作退出后归还配额。
//                          Account for asynchronous and synchronous fallback work separately and release slots on completion.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication;

/// <summary>
/// 在 CommunicationIoBudget 中隔离 CommunicationIoBudgetOptions 的并发读写配额。
/// <para>Isolates concurrent I/O budgets for CommunicationIoBudgetOptions within CommunicationIoBudget.</para>
/// </summary>
public sealed class CommunicationIoBudgetOptions
{
    /// <summary>
    /// 为 CommunicationIoBudgetOptions 绑定本次使用的依赖与初始条件（maximumConcurrent, maximumSynchronous, maximumWaiters）。
    /// <para>Initializes CommunicationIoBudgetOptions with the supplied maximumConcurrent, maximumSynchronous, maximumWaiters context.</para>
    /// </summary>
    /// <param name="maximumConcurrent">用于初始化 MaximumConcurrent 的 int 值。省略时为 <c>8</c>。 / int value used to initialize MaximumConcurrent. Defaults to <c>8</c>.</param>
    /// <param name="maximumSynchronous">用于初始化 MaximumSynchronous 的 int 值。省略时为 <c>2</c>。 / int value used to initialize MaximumSynchronous. Defaults to <c>2</c>.</param>
    /// <param name="maximumWaiters">用于初始化 MaximumWaiters 的 int 值。省略时为 <c>256</c>。 / int value used to initialize MaximumWaiters. Defaults to <c>256</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>maximumConcurrent is &lt; 1 or &gt; 256</c>, <c>maximumSynchronous &lt; 1 || maximumSynchronous &gt; maximumConcurrent</c>, <c>maximumWaiters is &lt; 0 or &gt; 4096</c>。 / Rejected when a guard holds, including <c>maximumConcurrent is &lt; 1 or &gt; 256</c>, <c>maximumSynchronous &lt; 1 || maximumSynchronous &gt; maximumConcurrent</c>, <c>maximumWaiters is &lt; 0 or &gt; 4096</c>.</exception>
    public CommunicationIoBudgetOptions(int maximumConcurrent = 8, int maximumSynchronous = 2, int maximumWaiters = 256)
    {
        if (maximumConcurrent is < 1 or > 256) throw new ArgumentOutOfRangeException(nameof(maximumConcurrent));
        if (maximumSynchronous < 1 || maximumSynchronous > maximumConcurrent) throw new ArgumentOutOfRangeException(nameof(maximumSynchronous));
        if (maximumWaiters is < 0 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumWaiters));
        MaximumConcurrent = maximumConcurrent; MaximumSynchronous = maximumSynchronous; MaximumWaiters = maximumWaiters;
    }
    /// <summary>
    /// 用于 CommunicationIoBudgetOptions 的 Maximum Concurrent 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum concurrent in CommunicationIoBudgetOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumConcurrent { get; }
    /// <summary>
    /// 用于 CommunicationIoBudgetOptions 的 Maximum Synchronous 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum synchronous in CommunicationIoBudgetOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumSynchronous { get; }
    /// <summary>
    /// 用于 CommunicationIoBudgetOptions 的 Maximum Waiters 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum waiters in CommunicationIoBudgetOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumWaiters { get; }
}
