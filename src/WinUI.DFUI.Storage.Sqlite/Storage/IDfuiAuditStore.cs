// ============================================================================
// 文件名称 / File Name   : IDfuiAuditStore.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiSqliteStore.cs 拆分 / Extracted from IDfuiSqliteStore.cs
// 功能说明 / Description : 为 IDfuiSqliteStore 提供 EnqueueAudit, QueryRecentAuditAsync, VerifyIntegrityAsync 操作，调用范围由 IDfuiAuditStore 限定。
//                          Provides EnqueueAudit, QueryRecentAuditAsync, VerifyIntegrityAsync operations for IDfuiSqliteStore through IDfuiAuditStore.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 SqliteStore 的数据边界。
//                          Coordinates data exchanged with SqliteStore in Storage.
// 关键约束 / Constraints : 以事务提交作为持久化边界，释放连接前结束读写。
//                          Use commit as the durability boundary and finish outstanding work before closing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Data.Sqlite;

namespace WinUI.DFUI.Storage;

/// <summary>
/// 在 SqliteStore 中隔离 IDfuiAuditStore 的SQLite 读写与事务。
/// <para>Isolates SQLite access and transactions for IDfuiAuditStore within SqliteStore.</para>
/// </summary>
public interface IDfuiAuditStore
{
    /// <summary>
    /// 为 IDfuiAuditStore 约定 Enqueue Audit 的调用边界，依据SQLite 读写与事务的当前状态处理。
    /// <para>Admits a record to the non-dropping in-memory audit queue. Flush confirms SQLite commit or reports a delivery failure.</para>
    /// </summary>
    /// <param name="account">传给 EnqueueAudit 的 string 输入。 / string input to EnqueueAudit.</param>
    /// <param name="role">传给 EnqueueAudit 的 string 输入。 / string input to EnqueueAudit.</param>
    /// <param name="action">传给 EnqueueAudit 的 string 输入。 / string input to EnqueueAudit.</param>
    /// <param name="target">传给 EnqueueAudit 的 string 输入。 / string input to EnqueueAudit.</param>
    /// <param name="detail">传给 EnqueueAudit 的 string 输入。省略时为 <c>""</c>。 / string input to EnqueueAudit. Defaults to <c>""</c>.</param>
    /// <param name="timestampUtc">用于跨时区比较事件先后的 UTC 时间。省略时为 <c>null</c>。 / UTC event time for ordering records across time zones. Defaults to <c>null</c>.</param>
    /// <returns>满足 EnqueueAudit 判定条件时为真。 / True when the enqueue audit condition holds.</returns>
    bool EnqueueAudit(string account, string role, string action, string target, string detail = "", DateTimeOffset? timestampUtc = null);
    /// <summary>
    /// 在 IDfuiAuditStore 中调度 Query Recent Audit，调用方需要观察异步结果及异常。
    /// <para>Coordinates query recent audit in IDfuiAuditStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="limit">传给 QueryRecentAuditAsync 的 int 输入。省略时为 <c>50</c>。 / int input to QueryRecentAuditAsync. Defaults to <c>50</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 QueryRecentAuditAsync 的处理结果。 / Await for the result of query recent audit.</returns>
    Task<IReadOnlyList<DfuiAuditRecord>> QueryRecentAuditAsync(int limit = 50, CancellationToken cancellationToken = default);
    /// <summary>
    /// 在 IDfuiAuditStore 中调度 Verify Integrity，调用方需要观察异步结果及异常。
    /// <para>Coordinates verify integrity in IDfuiAuditStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 VerifyIntegrityAsync 的处理结果。 / Await for the result of verify integrity.</returns>
    Task<DfuiAuditIntegrityReport> VerifyIntegrityAsync(CancellationToken cancellationToken = default);
}
