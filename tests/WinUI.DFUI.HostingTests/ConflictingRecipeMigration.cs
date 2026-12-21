// ============================================================================
// 文件名称 / File Name   : ConflictingRecipeMigration.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 HostingTests.cs 拆分 / Extracted from HostingTests.cs
// 功能说明 / Description : 为 HostingTests 提供 ApplyAsync 操作，调用范围由 ConflictingRecipeMigration 限定。
//                          Provides ApplyAsync operations for HostingTests through ConflictingRecipeMigration.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 通过独立用例核对宿主服务与生命周期。
//                          Checks host service lifetime using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;


namespace WinUI.DFUI.HostingTests;

sealed class ConflictingRecipeMigration : IDfuiSqliteMigration
{
    /// <summary>
    /// 由当前实例的 <c>2</c> 计算，读取时以 ConflictingRecipeMigration 的状态为准。
    /// <para>Derived from <c>2</c> in the current ConflictingRecipeMigration context.</para>
    /// </summary>
    public int Version => 2;
    /// <summary>
    /// 记录 ConflictingRecipeMigration 场景中的 Name，用于核对预期和实际行为。
    /// <para>Captures name for comparing expected and observed behavior in ConflictingRecipeMigration.</para>
    /// </summary>
    public string Name => "Conflict";
    /// <summary>
    /// 在 ConflictingRecipeMigration 中核对 Apply 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the apply scenario in ConflictingRecipeMigration within the supplied test conditions.</para>
    /// </summary>
    /// <param name="connection">传给 ApplyAsync 的 SqliteConnection 输入。 / SqliteConnection input to ApplyAsync.</param>
    /// <param name="transaction">传给 ApplyAsync 的 SqliteTransaction 输入。 / SqliteTransaction input to ApplyAsync.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 ApplyAsync 所要求的操作。 / The current state prevents completion of apply async.</exception>
    public Task ApplyAsync(SqliteConnection connection, SqliteTransaction transaction, CancellationToken cancellationToken)
        => throw new InvalidOperationException("Conflicting migration must never run.");
}
