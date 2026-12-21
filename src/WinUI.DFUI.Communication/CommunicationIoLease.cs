// ============================================================================
// 文件名称 / File Name   : CommunicationIoLease.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationIoBudget.cs 拆分 / Extracted from CommunicationIoBudget.cs
// 功能说明 / Description : 为 CommunicationIoBudget 提供 Dispose 操作，调用范围由 CommunicationIoLease 限定。
//                          Provides Dispose operations for CommunicationIoBudget through CommunicationIoLease.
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
/// 在 CommunicationIoBudget 中隔离 CommunicationIoLease 的并发读写配额。
/// <para>Isolates concurrent I/O budgets for CommunicationIoLease within CommunicationIoBudget.</para>
/// </summary>
public sealed class CommunicationIoLease : IDisposable
{
    private readonly CommunicationIoBudget _owner;
    private readonly CommunicationIoKind _kind;
    private int _released;
    internal CommunicationIoLease(CommunicationIoBudget owner, CommunicationIoKind kind) { _owner = owner; _kind = kind; }
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose() { if (Interlocked.Exchange(ref _released, 1) == 0) _owner.Release(_kind); }
}
