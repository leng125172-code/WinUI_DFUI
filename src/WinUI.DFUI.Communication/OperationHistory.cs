// ============================================================================
// 文件名称 / File Name   : OperationHistory.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-15
// 修改记录 / History     : 2026-12-15 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-27 Codex 按设备共用跨代去重记录 / Share operation history across device sessions
// 功能说明 / Description : 处理 OperationHistory 中的模块服务与调用契约。
//                          Handles module contracts and services in OperationHistory.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-15
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 OperationHistory 的数据边界。
//                          Coordinates data exchanged with OperationHistory in Communication.
// 关键约束 / Constraints : 保持服务生命周期和调用方作用域一致，禁止隐式启动额外宿主。
//                          Match service lifetime to its owner without implicitly starting another host.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication;

/// <summary>
/// 同一设备的写命令和消息发布共用去重范围，分别执行容量限制。
/// <para>Writes and publishes share a device's duplicate check with separate capacity limits.</para>
/// </summary>
internal sealed class OperationHistory
{
    // [AI-Note] 监管器持有准入锁时才允许受管队列登记标识。后台执行和释放流程不访问集合。
    // [AI-Note] Managed queues register IDs only under supervisor admission. Workers and teardown never use the sets.
    internal HashSet<Guid> Writes { get; } = [];
    internal HashSet<Guid> Publishes { get; } = [];

    internal bool Contains(Guid id) => Writes.Contains(id) || Publishes.Contains(id);

    // [AI-Note] 先核对上限再为下一次接纳留出空间，确保提交时登记标识不触发扩容。
    // [AI-Note] Reserve after checking the limit so committing an admitted ID cannot resize the set.
    internal static void ReserveNext(HashSet<Guid> operations, int limit)
    {
        if (operations.Count == operations.Capacity)
            operations.EnsureCapacity(Math.Min(limit, Math.Max(16, operations.Count * 2)));
    }
}
