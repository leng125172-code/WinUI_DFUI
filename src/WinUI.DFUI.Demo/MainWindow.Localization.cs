// ============================================================================
// 文件名称 / File Name   : MainWindow.Localization.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-30 Codex 页脚显示实际控件版本和当前产线名 / Show the loaded controls version and localized line name
// 功能说明 / Description : 在 Demo 中组织 MainWindow.Localization 的多语言界面。
//                          Coordinates localized UI text for MainWindow.Localization in Demo.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-11
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 MainWindow.Localization。
//                          Map view data and interaction results to MainWindow.Localization.
// 关键约束 / Constraints : 切换语言不得改变业务标识或原始值。
//                          Changing language must preserve identifiers and underlying values.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Localization;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 在 Demo 中组织 MainWindow.Localization 的多语言界面。
/// <para>Coordinates localized UI text for MainWindow.Localization in Demo.</para>
/// </summary>
public sealed partial class MainWindow
{
    private void ApplyLocalizedShellText()
    {
        Title = DemoText.Get("ShellWindowTitle");
        WorkbenchTitleBar.Title = StartupBrandLabel.Text = NarrowTitle.Text = RailBrandTitle.Text = DemoText.Get("ShellTitle");
        WorkbenchTitleBar.Subtitle = RailBrandText.Text = DemoText.Get("ShellLine");
        OperatorBadge.Label = DemoText.Get("ShellSignedOut");
        SimulationStatus.Label = DemoText.Get("ShellSimulatedData");
        NotificationButton.Content = DemoText.Get("ShellNotifications");
        NotificationTitle.Text = DemoText.Get("ShellNotificationCenter");
        NotificationExportButton.Content = DemoText.Get("ShellStartExport");
        ReplayButton.SetValue(ToolTipService.ToolTipProperty, DemoText.Get("ShellReplay"));
        AutomationProperties.SetName(ReplayButton, DemoText.Get("ShellReplay"));
        NavRail.SelectedItemStatusText = DemoText.Get("ShellSelected");
        SetNavText(OverviewNav, "ShellOverview");
        SetNavText(StationNav, "ShellStations");
        SetNavText(NoticeNav, "ShellNotices");
        SetNavText(TaskNav, "ShellTasks");
        SetNavText(SettingsNav, "ShellSettings");
        RailReplayLabel.Text = DemoText.Get("ShellReplay");
        AutomationProperties.SetName(RailReplayButton, DemoText.Get("ShellReplay"));
        RailLockLabel.Text = DemoText.Get("ShellLockShort");
        AutomationProperties.SetName(RailLockButton, DemoText.Get("ShellLock"));
        RailActionCompactLabel.Text = DemoText.Get("ShellMonitorCompact");
        RailActionLabel.Text = DemoText.Get("ShellMonitor");
        AutomationProperties.SetName(RailActionTile, DemoText.Get("ShellMonitor"));
        LoginGate.BrandTitle = LoginBrandTitle.Text = DemoText.Get("ShellPassport");
        // [AI-Note] 与设置页读取同一程序集，语言切换只更新产线名称。
        // [AI-Note] Use the assembly shown in Settings. Only the line name changes with the language.
        var controlsVersion = typeof(IndustrialNavigationRail).Assembly.GetName().Version?.ToString(3) ?? "—";
        LoginGate.FormFooterText = $"WinUI.DFUI {controlsVersion} · {RailBrandText.Text}";
        LoginGate.AgreementText = DemoText.Get("ShellAgreement");
        LoginGate.AgreementRequiredMessage = DemoText.Get("ShellAgreementRequired");
        QuickFillHeader.Text = DemoText.Get("ShellQuickFill");
        QuickFillOperator.Content = DemoText.Get("ShellQuickOperator");
        QuickFillEngineer.Content = DemoText.Get("ShellQuickEngineer");
        QuickFillAdmin.Content = DemoText.Get("ShellQuickAdmin");
    }

    private static void SetNavText(IndustrialNavigationRailItem item, string key)
    {
        var value = DemoText.Get(key);
        item.Content = value;
        AutomationProperties.SetName(item, value);
    }
}
