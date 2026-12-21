// ============================================================================
// 文件名称 / File Name   : CommunicationResourceLeases.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationResourceLeases 中的资源标识与作用域。
//                          Handles resource identity and scope in CommunicationResourceLeases.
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
/// 处理 CommunicationResourceLeases 中的资源标识与作用域。
/// <para>Host-local resource leases. Not an OS/process-wide serial lock or DNS alias resolver.</para>
/// </summary>
public sealed class CommunicationResourceLeases
{
    private readonly object _gate = new();
    private readonly Dictionary<CommunicationResourceIdentity, (Guid Token, CommunicationSessionId Owner)> _entries = [];
    /// <summary>
    /// 供 CommunicationResourceLeases 核对 Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed count in CommunicationResourceLeases. Read again after concurrent updates.</para>
    /// </summary>
    public int Count { get { lock (_gate) return _entries.Count; } }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 尝试在 CommunicationResourceLeases 中执行 Acquire，调用方须检查返回结果再推进状态。
    /// <para>Attempts to acquire in CommunicationResourceLeases. Check the outcome before advancing state.</para>
    /// </summary>
    /// <param name="resource">传给 Add 的 CommunicationResourceIdentity 输入。不可为空。 / CommunicationResourceIdentity input to Add. Required.</param>
    /// <param name="owner">限定本次操作所属的连接或会话。不可为空。 / Session or connection owning the operation. Required.</param>
    /// <param name="lease">持有期间占用对应资源，使用结束后由持有方释放。 / Reservation held until its owner releases the resource.</param>
    /// <returns>满足 TryAcquire 判定条件时为真。 / True when the try acquire condition holds.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public bool TryAcquire(CommunicationResourceIdentity resource, CommunicationSessionId owner, out CommunicationResourceLease? lease)
    {
        ArgumentNullException.ThrowIfNull(resource); ArgumentNullException.ThrowIfNull(owner);
        lock (_gate)
        {
            if (_entries.ContainsKey(resource)) { lease = null; return false; }
            var token = Guid.NewGuid(); _entries.Add(resource, (token, owner));
            lease = new(this, resource, owner, token); return true;
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 尝试在 CommunicationResourceLeases 中执行 Acquire All，调用方须检查返回结果再推进状态。
    /// <para>Attempts to acquire all in CommunicationResourceLeases. Check the outcome before advancing state.</para>
    /// </summary>
    /// <param name="resources">本次处理使用的 resources 集合，调用期间保持内容稳定。不可为空。 / Input sequence for resources. Keep it stable during the call. Required.</param>
    /// <param name="owner">限定本次操作所属的连接或会话。不可为空。 / Session or connection owning the operation. Required.</param>
    /// <param name="leases">本次处理使用的 leases 集合，调用期间保持内容稳定。 / Input sequence for leases. Keep it stable during the call.</param>
    /// <returns>满足 TryAcquireAll 判定条件时为真。 / True when the try acquire all condition holds.</returns>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>copy.Length is &lt; 1 or &gt; 16 || copy.Any(r =&gt; r is null) || copy.Distinct().Count() != copy.Length</c>。 / Rejected when a guard holds, including <c>copy.Length is &lt; 1 or &gt; 16 || copy.Any(r =&gt; r is null) || copy.Distinct().Count() != copy.Length</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public bool TryAcquireAll(IReadOnlyCollection<CommunicationResourceIdentity> resources, CommunicationSessionId owner,
        out IReadOnlyList<CommunicationResourceLease> leases)
    {
        ArgumentNullException.ThrowIfNull(resources); ArgumentNullException.ThrowIfNull(owner);
        var copy = resources.ToArray();
        if (copy.Length is < 1 or > 16 || copy.Any(r => r is null) || copy.Distinct().Count() != copy.Length)
            throw new ArgumentException("A resource group must contain 1..16 distinct identities.", nameof(resources));
        lock (_gate)
        {
            if (copy.Any(_entries.ContainsKey)) { leases = []; return false; }
            var result = new List<CommunicationResourceLease>();
            foreach (var resource in copy)
            {
                var token = Guid.NewGuid(); _entries.Add(resource, (token, owner)); result.Add(new(this, resource, owner, token));
            }
            leases = result.AsReadOnly(); return true;
        }
    }

    internal void Release(CommunicationResourceIdentity resource, Guid token)
    {
        lock (_gate)
            if (_entries.TryGetValue(resource, out var entry) && entry.Token == token) _entries.Remove(resource);
    }
}
