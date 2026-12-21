// ============================================================================
// 文件名称 / File Name   : ShutdownProbeService.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 App.xaml.cs 拆分 / Extracted from App.xaml.cs
// 功能说明 / Description : 为 App 提供 AllowShutdown, StartAsync, MarkSignal 操作，调用范围由 ShutdownProbeService 限定。
//                          Provides AllowShutdown, StartAsync, MarkSignal operations for App through ShutdownProbeService.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将 PackageSmoke 的实际输出与场景预期比对。
//                          Compare the observed PackageSmoke output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.Globalization;
using Rectangle = Microsoft.UI.Xaml.Shapes.Rectangle;
using Windows.UI;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Tasks;
#if SMOKE_DIAGNOSTICS
using WinUI.DFUI.Diagnostics;
#endif
using Windows.Foundation;
using Windows.Storage.Streams;
#if SMOKE_CONTROLS
using CommunityToolkit.WinUI.Controls;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Animation;
using WinUI.DFUI.Controls;
#endif

namespace WinUI.DFUI.PackageSmoke;

internal sealed class ShutdownProbeService(IHostApplicationLifetime lifetime
#if SMOKE_SQLITE
    , IDfuiAuditStore audit
#endif
    ) : BackgroundService
{
    private readonly string? _mode = Environment.GetEnvironmentVariable("DFUI_SMOKE_SHUTDOWN");
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _stopCalls;

    /// <summary>
    /// 供 ShutdownProbeService 核对 Stop Calls 的当前观测值，并发更新后应重新读取。
    /// <para>Observed stop calls in ShutdownProbeService. Read again after concurrent updates.</para>
    /// </summary>
    public int StopCalls => Volatile.Read(ref _stopCalls);
    /// <summary>
    /// 供 ShutdownProbeService 在处理 Stop Completed 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for stop completed in ShutdownProbeService. Re-evaluate after a state change.</para>
    /// </summary>
    public bool StopCompleted { get; private set; }
    /// <summary>
    /// 供 ShutdownProbeService 在处理 Sign Out Persisted 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for sign out persisted in ShutdownProbeService. Re-evaluate after a state change.</para>
    /// </summary>
    public bool SignOutPersisted { get; private set; }

    /// <summary>
    /// ShutdownProbeService 处理 Allow Shutdown 时使用 TrySetResult，结果受本次调用上下文约束。
    /// <para>Uses TrySetResult in the ShutdownProbeService path for allow shutdown.</para>
    /// </summary>
    public void AllowShutdown() => _ready.TrySetResult();

    /// <inheritdoc />
    /// <remarks>
    /// 进入宿主启动流程，调用方应等待初始化结果后再使用服务。
    /// <para>Starts the hosted operation. Await initialization before consuming the service.</para>
    /// </remarks>
    public override Task StartAsync(CancellationToken cancellationToken)
    {
        if (_mode == "startup")
        {
            lifetime.StopApplication();
            MarkSignal("startup");
        }
        return base.StartAsync(cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>
    /// 在 ShutdownProbeService 中执行 Execute，等待 WaitAsync 返回后再继续后续处理。
    /// <para>Coordinates execute in ShutdownProbeService, awaiting WaitAsync before continuing.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">当前状态无法完成 ExecuteAsync 所要求的操作。 / The current state prevents completion of execute async.</exception>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _ready.Task.WaitAsync(stoppingToken).ConfigureAwait(false);
        if (_mode == "fault")
        {
            MarkSignal("fault");
            throw new InvalidOperationException("Fixture background service failure.");
        }
        lifetime.StopApplication();
        MarkSignal(_mode ?? "requested");
    }

    /// <inheritdoc />
    /// <remarks>
    /// 发起有序停机，取消等待不表示后台工作已经结束。
    /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
    /// </remarks>
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _stopCalls);
        await base.StopAsync(cancellationToken).ConfigureAwait(false);
#if SMOKE_SQLITE
        var records = await audit.QueryRecentAuditAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        SignOutPersisted = records.Any(row => row.Action == "SignOut" && row.Account == "ShutdownFixture");
#endif
        StopCompleted = true;
        if (_mode == "dispose")
            MarkSignal("dispose");
    }

    private static void MarkSignal(string mode) => File.WriteAllText(
        Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "stopping-signal"), mode);
}
