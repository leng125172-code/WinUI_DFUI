using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Localization;

namespace WinUI.DFUI.Demo;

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
