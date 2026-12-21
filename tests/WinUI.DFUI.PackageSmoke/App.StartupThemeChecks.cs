// ============================================================================
// 文件名称 / File Name   : App.StartupThemeChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 StartupThemeChecks.cs / Renamed from StartupThemeChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查启动时的主题选择。
//                          Checks startup theme selection in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对启动过程。
//                          Checks startup sequencing using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Immutable;
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 验证 StartupTheme 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for StartupTheme.</para>
/// </summary>
public partial class App
{
    private void LaunchStartupThemeProbe(string report)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(report)!);
        var store = (StartupThemeConfigStore)_lifecycle.GetRequiredService<IDfuiConfigStore>();
        var theme = _lifecycle.ThemeService;
        Require(store.Snapshot.ThemeMode == DfuiThemeMode.Light && theme.CurrentMode == DfuiThemeMode.Light,
            "The custom store and host must begin with unsaved defaults.");
        _lifecycle.InitializeResources(this);
        Require(store.Reads == 1 && theme.CurrentMode == DfuiThemeMode.Dark && theme.AccentColor == DfuiAccentPresets.ProtocolCyan,
            "The packed Core must use the custom startup snapshot before constructing the first window.");
        Require(_lifecycle.MainWindow is null && !_lifecycle.IsHostStarted, "The theme was restored after window/host startup.");
        var status = new TextBlock { Text = "Custom startup theme restored before first window", FontSize = 22, TextWrapping = TextWrapping.Wrap };
        AutomationProperties.SetAutomationId(status, "StartupThemeStatus");
        var details = new TextBlock { Text = "Saved: Dark / #FF00D9F5; default: Light. Startup reads: 1.", TextWrapping = TextWrapping.Wrap };
        var verify = new Button { Content = "Verify startup theme", IsEnabled = false };
        AutomationProperties.SetAutomationId(verify, "StartupThemeVerify");
        var toggle = new ToggleSwitch { Header = "Native accent sample", IsOn = true };
        var root = (StackPanel)Microsoft.UI.Xaml.Markup.XamlReader.Load(
            "<StackPanel xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Padding='24' Spacing='16' Background='{ThemeResource ApplicationPageBackgroundThemeBrush}' />");
        root.Children.Add(status); root.Children.Add(details); root.Children.Add(toggle); root.Children.Add(verify);
        var window = new Window { Title = "DFUI Custom Startup Theme", Content = root };
        string? firstTheme = null;
        root.Loaded += (_, _) => firstTheme ??= root.ActualTheme.ToString();
        _lifecycle.LaunchWindow(window, onWindowStarted: (_, _) =>
        {
            verify.IsEnabled = true;
            verify.Click += (_, _) =>
            {
                try
                {
                    _lifecycle.InitializeResources(this);
                    Require(store.Reads == 1 && firstTheme == "Dark" && root.ActualTheme == ElementTheme.Dark,
                        "The first loaded root did not inherit the custom saved theme or startup was reread.");
                    Require(theme.AccentColor == DfuiAccentPresets.ProtocolCyan && _lifecycle.IsHostStarted,
                        "Starting background services changed the saved accent or did not finish.");
                    WriteReport(report, new { Result = "PASS", CustomStore = true, BeforeWindow = true, FirstLoadedTheme = firstTheme,
                        StartupReads = store.Reads, Theme = theme.CurrentMode.ToString(), Accent = DfuiAppSettings.ToHex(theme.AccentColor),
                        RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast });
                    status.Text = "CUSTOM STARTUP THEME PASSED";
                    verify.IsEnabled = false;
                }
                catch (Exception error)
                {
                    WriteReport(report, new { Result = "FAIL", Error = error.ToString() });
                    status.Text = "CUSTOM STARTUP THEME FAILED"; details.Text = error.Message;
                }
            };
            WriteReport(report, new { Result = "READY", CustomStore = true, BeforeWindow = true, StartupReads = store.Reads });
            return Task.CompletedTask;
        });
    }
}
