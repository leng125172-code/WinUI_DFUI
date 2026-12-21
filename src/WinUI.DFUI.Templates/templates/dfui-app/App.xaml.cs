// ============================================================================
// 文件名称 / File Name   : App.xaml.cs
// 项目/模块 / Module      : DFUI_APP_NAMESPACE
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 DFUI_APP_NAMESPACE 中组织 dfui-app App 的界面状态和数据绑定。
//                          Coordinates view state and data binding for dfui-app App in DFUI_APP_NAMESPACE.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 dfui-app App。
//                          Map view data and interaction results to dfui-app App.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Logging;
using WinUI.DFUI.Security;
using WinUI.DFUI.Tasks;
// #if (with-communication)
using DFUI_APP_NAMESPACE.Communication;
// #endif
// #if (with-sqlite)
using WinUI.DFUI.Storage;
// #endif

namespace DFUI_APP_NAMESPACE;

/// <summary>
/// 在 DFUI_APP_NAMESPACE 中组织 dfui-app App 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for dfui-app App in DFUI_APP_NAMESPACE.</para>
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
            // Independent of the localized display name; generated uniquely for this app.
            options.AppId = "Dfui.App.13e7f025-2a65-4a62-8ccc-783dc882f042";
            options.DisplayName = "DfuiStarter";
        });
        builder.Services.AddDfuiControls();
        builder.Services.AddDfuiLogBuffer();
        // #if (with-communication)
        builder.Services.AddTemplateCommunication();
        // #endif
        builder.Services.AddDfuiTask<SampleTask>("sample.task");
        builder.Services.AddDfuiPage<Pages.HomePage, Pages.HomeViewModel>("home");
        builder.Services.AddDfuiPage<Pages.ActivityPage>("activity");
        builder.Services.AddDfuiWindow<MainWindow>();
        // #if (with-sqlite)
        builder.AddDfuiSqlite();
        builder.Services.AddDfuiSqliteTelemetry().AddDfuiSqliteAudit();
        // #endif
        // #if (with-hmi)
        builder.Services.AddDfuiPage<Pages.HmiPage>("hmi");
        // #endif
        // #if (demo-auth)
        builder.Services.AddDfuiAuthenticator<SampleAuthenticator>();
        // #endif
        // Without demo-auth, register your own IDfuiAuthenticator here. Login fails closed.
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
            {
                await _lifecycle.DisposeAsync();
                Exit();
                return;
            }
            await _lifecycle.LaunchWindowAsync<MainWindow>(
                onWindowStarted: (window, token) => window.StartAsync(token),
                onHostStartFailed: (window, _) => window.ShowStartupFailure());
        }
        catch (Exception error)
        {
            _lifecycle.GetRequiredService<ILogger<App>>().LogCritical(error, "Application launch failed");
            await _lifecycle.DisposeAsync();
            Exit();
        }
    }
}
