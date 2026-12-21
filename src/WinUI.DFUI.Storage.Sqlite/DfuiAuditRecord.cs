// ============================================================================
// 文件名称 / File Name   : DfuiAuditRecord.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiSqliteStore.cs 拆分 / Extracted from IDfuiSqliteStore.cs
// 功能说明 / Description : 将 Id, TimestampUtc, Account, Role 等关联数据传给 IDfuiSqliteStore，保持同一份上下文。
//                          Groups Id, TimestampUtc, Account, Role in a single DfuiAuditRecord context for IDfuiSqliteStore.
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
/// 将 SqliteStore 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related SqliteStore fields together for a single invocation.</para>
/// </summary>
/// <param name="Id">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
/// <param name="TimestampUtc">用于跨时区比较事件先后的 UTC 时间。 / UTC event time for ordering records across time zones.</param>
/// <param name="Account">用于身份匹配的账号标识，显示名称不能替代该值。 / Account identity used for matching independently of the display name.</param>
/// <param name="Role">本次调用的 Role 输入，按 string 约定处理。 / string input for role in this operation.</param>
/// <param name="Action">本次调用的 Action 输入，按 string 约定处理。 / string input for action in this operation.</param>
/// <param name="Target">本次调用的 Target 输入，按 string 约定处理。 / string input for target in this operation.</param>
/// <param name="Detail">本次调用的 Detail 输入，按 string 约定处理。 / string input for detail in this operation.</param>
public sealed record DfuiAuditRecord(
    long Id,
    DateTimeOffset TimestampUtc,
    string Account,
    string Role,
    string Action,
    string Target,
    string Detail);
