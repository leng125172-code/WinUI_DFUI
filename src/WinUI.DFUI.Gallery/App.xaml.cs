// ============================================================================
// 文件名称 / File Name   : App.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 复用窗口调度器刷新模拟页 / Refresh simulation snapshots on the window dispatcher
//                          2026-12-29 Codex 关联宿主内的模拟设备读数 / Share session readings within one simulation Host
// 功能说明 / Description : 在 Gallery 中组织 Gallery App 的界面状态和数据绑定。
//                          Coordinates view state and data binding for Gallery App in Gallery.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 Gallery App。
//                          Map view data and interaction results to Gallery App.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Logging;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Gallery.Pages;
using WinUI.DFUI.Gallery.Models;
using WinUI.DFUI.Gallery.Communication;

namespace WinUI.DFUI.Gallery;

/// <summary>
/// 在 Gallery 中组织 Gallery App 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for Gallery App in Gallery.</para>
/// </summary>
public partial class App : Application
{
    private readonly DfuiHostLifecycle _lifecycle;
    /// <summary>
    /// 载入 App 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for App. Access named elements only after initialization.</para>
    /// </summary>
    public App()
    {
        InitializeComponent();
        var builder = DfuiHost.CreateApplicationBuilder(configure: options =>
        {
            options.AppId = "WinUI.DFUI.Gallery";
            options.DisplayName = "DFUI Gallery";
        });
        builder.Services.AddDfuiControls();
        builder.Services.AddDfuiLogBuffer();
        builder.Services.AddDfuiDiagnosticsBundles();
        builder.AddDfuiSqlite();
        builder.Services.Configure<DfuiSqliteOptions>(o => o.EnableAuditHashChain = true);
        builder.AddDfuiWritableOptions<GallerySampleOptions>("GallerySample");
        builder.Services.AddDfuiSqliteAudit();
        builder.Services.AddDfuiAuthenticator<GalleryAuthenticator>();
        builder.Services.Configure<DfuiAuthorizationOptions>(o => o.Grant(DfuiRole.Engineer, "Parameters.Write"));
        builder.Services.AddSingleton(provider => new GallerySession
        {
            Dispatcher = provider.GetRequiredService<IDfuiDispatcher>(),
            Simulation = provider.GetRequiredService<GallerySimulationReadings>()
        });
        builder.Services.AddDfuiTask<GalleryTask>("gallery.task");
        builder.Services.AddGalleryCommunicationSimulation();
        builder.Services.AddDfuiPage<GalleryHomePage>("home");
        builder.Services.AddDfuiPage<GallerySamplePage>("sample");
        builder.Services.AddDfuiPage<GalleryCommunicationSimulationPage>("communication-simulation");
        builder.Services.AddDfuiWindow<MainWindow>();
        builder.Services.AddDfuiWindow<GalleryExperienceWindow>(ServiceLifetime.Transient);
        _lifecycle = new DfuiHostLifecycle(builder.Build(), this);
    }
    /// <inheritdoc />
    /// <remarks>
    /// 处理框架启动回调，按应用生命周期初始化窗口和所需服务。
    /// <para>Handles application activation and prepares the window and its services.</para>
    /// </remarks>
    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            if (!await _lifecycle.UseSingleInstance())
            { await _lifecycle.DisposeAsync(); Exit(); return; }
            await _lifecycle.LaunchWindowAsync<MainWindow>(
                onWindowStarted: (window, token) => window.StartAsync(token));
        }
        catch (Exception error)
        {
            _lifecycle.GetRequiredService<ILogger<App>>().LogCritical(error, "Gallery launch failed");
            await _lifecycle.DisposeAsync(); Exit();
        }
    }
}
