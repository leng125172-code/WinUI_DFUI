using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using Windows.Graphics;

namespace WinUI.DFUI.Demo;

public sealed class TelemetryWindow : Window
{
    private readonly LineTelemetryService _telemetry;
    private readonly IDfuiAuthService _auth;
    private readonly TextBlock _heartbeat;

    public TelemetryWindow(LineTelemetryService telemetry, IDfuiAuthService auth)
    {
        _telemetry = telemetry;
        _auth = auth;
        Title = "装配线 A · 设备看板";
        var title = new TextBlock { Text = "设备看板", FontSize = 24 };
        _heartbeat = new TextBlock { FontSize = 16 };
        AutomationProperties.SetAutomationId(_heartbeat, "SecondaryTelemetryHeartbeat");
        Content = new StackPanel
        {
            Padding = new Thickness(24),
            Spacing = 16,
            Children = { title, _heartbeat }
        };
        AppWindow.Resize(new SizeInt32(510, 250));
        _telemetry.HeartbeatUpdated += OnHeartbeatChanged;
        _auth.SessionChanged += OnSessionChanged;
        _auth.LockStateChanged += OnLockChanged;
        Closed += OnClosed;
        Refresh();
    }

    private void OnHeartbeatChanged(object? sender, long heartbeat) => Refresh();
    private void OnSessionChanged(object? sender, DfuiUserSession? session) => Refresh();
    private void OnLockChanged(object? sender, bool locked) => Refresh();

    private void Refresh() => _heartbeat.Text = _auth.HasRole(DfuiRole.Operator)
        ? $"IHost 遥测心跳 #{_telemetry.HeartbeatCount:D4}"
        : "工作台已锁定";

    private void OnClosed(object sender, WindowEventArgs args)
    {
        _telemetry.HeartbeatUpdated -= OnHeartbeatChanged;
        _auth.SessionChanged -= OnSessionChanged;
        _auth.LockStateChanged -= OnLockChanged;
    }
}
