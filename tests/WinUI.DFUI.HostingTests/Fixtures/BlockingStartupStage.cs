// ============================================================================
// 文件名称 / File Name   : BlockingStartupStage.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 HostingTests.cs 拆分 / Extracted from HostingTests.cs
// 功能说明 / Description : 为 HostingTests 提供 ExecuteAsync, TimeoutException 操作，调用范围由 BlockingStartupStage 限定。
//                          Provides ExecuteAsync, TimeoutException operations for HostingTests through BlockingStartupStage.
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

sealed class BlockingStartupStage : IDfuiStartupTask
{
    /// <summary>
    /// 记录 BlockingStartupStage 场景中的 Name，用于核对预期和实际行为。
    /// <para>Captures name for comparing expected and observed behavior in BlockingStartupStage.</para>
    /// </summary>
    public string Name => "BootProbe";
    /// <summary>
    /// 由当前实例的 <c>10</c> 计算，读取时以 BlockingStartupStage 的状态为准。
    /// <para>Derived from <c>10</c> in the current BlockingStartupStage context.</para>
    /// </summary>
    public int Order => 10;
    /// <summary>
    /// 由当前实例的 <c>3</c> 计算，读取时以 BlockingStartupStage 的状态为准。
    /// <para>Derived from <c>3</c> in the current BlockingStartupStage context.</para>
    /// </summary>
    public double Weight => 3;
    /// <summary>
    /// 标记测试调用已到达指定位置，供并发用例同步。
    /// <para>Signals arrival at the test checkpoint for concurrency coordination.</para>
    /// </summary>
    public TaskCompletionSource<int> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    /// <summary>
    /// 供测试端解除等待，以便核对后续状态转换。
    /// <para>Lets the fixture release blocked work and observe subsequent transitions.</para>
    /// </summary>
    public ManualResetEventSlim Release { get; } = new();

    /// <inheritdoc />
    /// <remarks>
    /// 在 BlockingStartupStage 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the execute scenario in BlockingStartupStage within the supplied test conditions.</para>
    /// </remarks>
    /// <exception cref="TimeoutException">不满足调用要求，触发条件包括 <c>!Release.Wait(TimeSpan.FromSeconds(8), cancellationToken)</c>。 / Rejected when a guard holds, including <c>!Release.Wait(TimeSpan.FromSeconds(8), cancellationToken)</c>.</exception>
    public Task ExecuteAsync(IProgress<DfuiStartupProgress> progress, CancellationToken cancellationToken)
    {
        progress.Report(new(.5, "blocking-half"));
        Entered.TrySetResult(Environment.CurrentManagedThreadId);
        if (!Release.Wait(TimeSpan.FromSeconds(8), cancellationToken))
            throw new TimeoutException("Startup probe was never released.");
        return Task.CompletedTask;
    }
}
