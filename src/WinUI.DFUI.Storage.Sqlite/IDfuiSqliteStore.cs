// ============================================================================
// 文件名称 / File Name   : IDfuiSqliteStore.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 SqliteStore 中的SQLite 读写与事务。
//                          Handles SQLite access and transactions in SqliteStore.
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
/// 处理 SqliteStore 中的SQLite 读写与事务。
/// <para>WAL-tuned SQLite client storage engine with batched background writes, schema migrations, key-value cache, and industrial telemetry/audit queries.</para>
/// </summary>
public interface IDfuiSqliteStore
{
    /// <summary>
    /// 当前存储实例使用的数据库文件位置。
    /// <para>Database file selected for this store instance.</para>
    /// </summary>
    string DatabasePath { get; }
    /// <summary>
    /// 供 IDfuiSqliteStore 在处理 Is Initialized 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is initialized in IDfuiSqliteStore. Re-evaluate after a state change.</para>
    /// </summary>
    bool IsInitialized { get; }

    /// <summary>
    /// 在 IDfuiSqliteStore 中调度 Initialize，调用方需要观察异步结果及异常。
    /// <para>Coordinates initialize in IDfuiSqliteStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task InitializeAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// 在 IDfuiSqliteStore 中调度 Open Connection，调用方需要观察异步结果及异常。
    /// <para>Opens the connection off the caller thread. Consumers must schedule subsequent SQLite commands themselves.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 OpenConnectionAsync 的处理结果。 / Await for the result of open connection.</returns>
    Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
    /// <para>Queues a record for the registered batch writer of its type. The return value confirms admission to memory.</para>
    /// </summary>
    /// <typeparam name="T">约束 EnqueueAsync 所用的 T 类型。 / Type used for the T contract in EnqueueAsync.</typeparam>
    /// <param name="record">本次调用的 record 输入，按 T 约定处理。 / T input for record in this operation.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 EnqueueAsync 的处理结果。 / Await for the result of enqueue.</returns>
    ValueTask<bool> EnqueueAsync<T>(T record, CancellationToken cancellationToken = default);

    /// <summary>
    /// 在 IDfuiSqliteStore 中调度 Flush，调用方需要观察异步结果及异常。
    /// <para>Waits for all earlier queued commands. Reports batch delivery errors, including audits saved for replay. Cache and checkpoint commands report their own errors. Telemetry dropped under backpressure is counted separately.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task FlushAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 在 IDfuiSqliteStore 中调度 Set Cache，调用方需要观察异步结果及异常。
    /// <para>Queues a cache update and completes when it commits. Also available before host startup.</para>
    /// </summary>
    /// <param name="key">传给 SetCacheAsync 的 string 输入。 / string input to SetCacheAsync.</param>
    /// <param name="valueJson">传给 SetCacheAsync 的 string 输入。 / string input to SetCacheAsync.</param>
    /// <param name="timeToLive">本次处理的 timeToLive 字节区间，不得超出可用长度。省略时为 <c>null</c>。 / Byte range for time to live, bounded by the available length. Defaults to <c>null</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task SetCacheAsync(string key, string valueJson, TimeSpan? timeToLive = null, CancellationToken cancellationToken = default);
    /// <summary>
    /// 在 IDfuiSqliteStore 中调度 Get Cache，调用方需要观察异步结果及异常。
    /// <para>Coordinates get cache in IDfuiSqliteStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="key">传给 GetCacheAsync 的 string 输入。 / string input to GetCacheAsync.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 GetCacheAsync 的处理结果。 / Await for the result of get cache.</returns>
    Task<string?> GetCacheAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// 在 IDfuiSqliteStore 中调度 Get Stats，调用方需要观察异步结果及异常。
    /// <para>Coordinates get stats in IDfuiSqliteStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 GetStatsAsync 的处理结果。 / Await for the result of get stats.</returns>
    Task<DfuiSqliteStats> GetStatsAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// 在 IDfuiSqliteStore 中调度 Checkpoint，调用方需要观察异步结果及异常。
    /// <para>Runs a WAL checkpoint in the writer after earlier queued commands. Also available before host startup.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task CheckpointAsync(CancellationToken cancellationToken = default);
}
