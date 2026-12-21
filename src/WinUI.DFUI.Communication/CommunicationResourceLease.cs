// ============================================================================
// 文件名称 / File Name   : CommunicationResourceLease.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationResourceLeases.cs 拆分 / Extracted from CommunicationResourceLeases.cs
// 功能说明 / Description : 为 CommunicationResourceLeases 提供 Dispose 操作，调用范围由 CommunicationResourceLease 限定。
//                          Provides Dispose operations for CommunicationResourceLeases through CommunicationResourceLease.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationResourceLeases 的数据边界。
//                          Coordinates data exchanged with CommunicationResourceLeases in Communication.
// 关键约束 / Constraints : 资源查找和释放必须对应同一作用域。
//                          Resolve and release each resource in its original scope.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 在 CommunicationResourceLeases 中隔离 CommunicationResourceLease 的资源标识与作用域。
/// <para>Isolates resource identity and scope for CommunicationResourceLease within CommunicationResourceLeases.</para>
/// </summary>
public sealed class CommunicationResourceLease : IDisposable
{
    private readonly CommunicationResourceLeases _registry;
    private readonly Guid _token;
    private int _released;
    internal CommunicationResourceLease(CommunicationResourceLeases registry, CommunicationResourceIdentity resource,
        CommunicationSessionId owner, Guid token) { _registry = registry; Resource = resource; Owner = owner; _token = token; }
    /// <summary>
    /// 供 CommunicationResourceLease 处理资源标识与作用域时使用的 Resource，按 CommunicationResourceIdentity 契约传递。
    /// <para>Carries resource as CommunicationResourceIdentity for resource identity and scope in CommunicationResourceLease.</para>
    /// </summary>
    public CommunicationResourceIdentity Resource { get; }
    /// <summary>
    /// 当前连接代次的会话快照，尚未建立或已移除时可为空。
    /// <para>Snapshot of the current session generation, absent before creation or after removal.</para>
    /// </summary>
    public CommunicationSessionId Owner { get; }
    /// <summary>
    /// 供 CommunicationResourceLease 核对 Is Released 的当前观测值，并发更新后应重新读取。
    /// <para>Observed is released in CommunicationResourceLease. Read again after concurrent updates.</para>
    /// </summary>
    public bool IsReleased => Volatile.Read(ref _released) != 0;
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose() { if (Interlocked.Exchange(ref _released, 1) == 0) _registry.Release(Resource, _token); }
}
