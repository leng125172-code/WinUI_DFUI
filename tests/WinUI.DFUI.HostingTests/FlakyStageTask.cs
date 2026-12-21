// ============================================================================
// 文件名称 / File Name   : FlakyStageTask.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 HostingTests.cs 拆分 / Extracted from HostingTests.cs
// 功能说明 / Description : 为 HostingTests 提供 ExecuteAsync, IOException 操作，调用范围由 FlakyStageTask 限定。
//                          Provides ExecuteAsync, IOException operations for HostingTests through FlakyStageTask.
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

sealed class FlakyStageTask : IDfuiStartupTask
{
    /// <summary>
    /// 记录 FlakyStageTask 场景中的 Name，用于核对预期和实际行为。
    /// <para>Captures name for comparing expected and observed behavior in FlakyStageTask.</para>
    /// </summary>
    public string Name => "Flaky";
    /// <summary>
    /// 记录 FlakyStageTask 场景中的 Attempts，用于核对预期和实际行为。
    /// <para>Captures attempts for comparing expected and observed behavior in FlakyStageTask.</para>
    /// </summary>
    public int Attempts { get; private set; }
    /// <inheritdoc />
    /// <remarks>
    /// 在 FlakyStageTask 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the execute scenario in FlakyStageTask within the supplied test conditions.</para>
    /// </remarks>
    /// <exception cref="System.IO.IOException">不满足调用要求，触发条件包括 <c>Attempts == 1</c>。 / Rejected when a guard holds, including <c>Attempts == 1</c>.</exception>
    public Task ExecuteAsync(IProgress<DfuiStartupProgress> progress, CancellationToken cancellationToken)
    {
        Attempts++;
        progress.Report(new(0.3, "attempt"));
        if (Attempts == 1)
            throw new IOException("simulated first-load failure");
        progress.Report(new(1.0, "recovered"));
        return Task.CompletedTask;
    }
}
