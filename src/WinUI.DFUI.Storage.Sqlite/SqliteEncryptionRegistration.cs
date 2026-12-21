// ============================================================================
// 文件名称 / File Name   : SqliteEncryptionRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiSqliteRegistration.cs 拆分 / Extracted from DfuiSqliteRegistration.cs
// 功能说明 / Description : 将 IServiceProvider, GetPassword 等关联数据传给 DfuiSqliteRegistration，保持同一份上下文。
//                          Groups IServiceProvider, GetPassword in a single SqliteEncryptionRegistration context for DfuiSqliteRegistration.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 SqliteRegistration 的数据边界。
//                          Coordinates data exchanged with SqliteRegistration in Storage.
// 关键约束 / Constraints : 以事务提交作为持久化边界，释放连接前结束读写。
//                          Use commit as the durability boundary and finish outstanding work before closing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Diagnostics;

namespace WinUI.DFUI.Storage;

internal sealed record SqliteEncryptionRegistration(Func<IServiceProvider, string> GetPassword);
