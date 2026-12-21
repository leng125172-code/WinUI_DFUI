// ============================================================================
// 文件名称 / File Name   : ProbeHostedService.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 HostingTests.cs 拆分 / Extracted from HostingTests.cs
// 功能说明 / Description : 为 HostingTests 提供 ExecuteAsync 操作，调用范围由 ProbeHostedService 限定。
//                          Provides ExecuteAsync operations for HostingTests through ProbeHostedService.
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

sealed class ProbeHostedService : BackgroundService
{
    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    /// <summary>
    /// 供等待方观察 ProbeHostedService 的 Started 时点，避免依赖固定延时。
    /// <para>Lets callers observe the Started milestone in ProbeHostedService without relying on fixed delays.</para>
    /// </summary>
    public Task Started => _started.Task;
    /// <summary>
    /// 供 ProbeHostedService 在处理 Is Running 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is running in ProbeHostedService. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsRunning { get; private set; }

    /// <inheritdoc />
    /// <remarks>
    /// 在 ProbeHostedService 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the execute scenario in ProbeHostedService within the supplied test conditions.</para>
    /// </remarks>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        IsRunning = true;
        _started.TrySetResult();
        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        finally { IsRunning = false; }
    }
}
