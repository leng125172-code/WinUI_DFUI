// ============================================================================
// 文件名称 / File Name   : DfuiAuditIntegrityReport.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiSqliteStore.cs 拆分 / Extracted from IDfuiSqliteStore.cs
// 功能说明 / Description : 将 Enabled, IsValid, VerifiedRows, FirstInvalidRowId 等关联数据传给 IDfuiSqliteStore，保持同一份上下文。
//                          Groups Enabled, IsValid, VerifiedRows, FirstInvalidRowId in a single DfuiAuditIntegrityReport context for IDfuiSqliteStore.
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
/// <para>The chain check result and a tail digest that consumers may checkpoint externally.</para>
/// </summary>
/// <param name="Enabled">本次调用的 Enabled 输入，按 bool 约定处理。 / bool input for enabled in this operation.</param>
/// <param name="IsValid">本次调用的 IsValid 输入，按 bool? 约定处理。 / bool? input for is valid in this operation.</param>
/// <param name="VerifiedRows">通过当前校验的记录数，未核验部分不计入。 / Rows verified so far, excluding unexamined records.</param>
/// <param name="FirstInvalidRowId">校验中发现的首条异常记录标识，供回查原始行。 / First row that failed verification, used to locate the original record.</param>
/// <param name="TailHash">已核对链尾的摘要，供后续记录校验前后衔接。 / Digest at the verified tail for checking subsequent chain continuity.</param>
/// <param name="GuardsPresent">本次调用的 GuardsPresent 输入，按 bool 约定处理。 / bool input for guards present in this operation.</param>
public sealed record DfuiAuditIntegrityReport(
    bool Enabled, bool? IsValid, long VerifiedRows, long? FirstInvalidRowId, string? TailHash, bool GuardsPresent);
