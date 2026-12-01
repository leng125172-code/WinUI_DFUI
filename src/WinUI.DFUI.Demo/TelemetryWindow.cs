using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;
using Windows.Graphics;

namespace WinUI.DFUI.Demo;

public sealed class TelemetryWindow : Window
{
    private readonly LineTelemetryService _telemetry;
    private readonly IDfuiAuthService _auth;
    private readonly TextBlock _heartbeat;
    private readonly IDfuiMessageScope _messages;

    public TelemetryWindow(LineTelemetryService telemetry, IDfuiAuthService auth, IDfuiMessageBus messages, IDfuiTaskService tasks)
    {
        _telemetry = telemetry;
        _auth = auth;
        Title = "装配线 A · 设备看板";
        var title = new TextBlock { Text = "设备看板", FontSize = 24 };
        _heartbeat = new TextBlock { FontSize = 16 };
        AutomationProperties.SetAutomationId(_heartbeat, "SecondaryTelemetryHeartbeat");
        var panel = new IndustrialTaskPanel { TaskService = tasks, MessageBus = messages, MaximumItems = 2, MaxHeight = 390 };
        AutomationProperties.SetAutomationId(panel, "SecondaryTasks");
        Content = new StackPanel
        {
            Padding = new Thickness(24),
            Spacing = 16,
            Children = { title, _heartbeat, panel }
        };
        AppWindow.Resize(new SizeInt32(600, 600));
        _messages = messages.CreateScope();
        _messages.Subscribe<LineHeartbeatMessage>(_ => Refresh(), delivery: DfuiMessageDelivery.UiThread);
        _auth.SessionChanged += OnSessionChanged;
        _auth.LockStateChanged += OnLockChanged;
        Closed += OnClosed;
        Refresh();
    }

    private void OnSessionChanged(object? sender, DfuiUserSession? session) => Refresh();
    private void OnLockChanged(object? sender, bool locked) => Refresh();

    private void Refresh() => _heartbeat.Text = _auth.HasRole(DfuiRole.Operator)
        ? $"IHost 遥测心跳 #{_telemetry.HeartbeatCount:D4}"
        : "工作台已锁定";

    private void OnClosed(object sender, WindowEventArgs args)
    {
        _messages.Dispose();
        _auth.SessionChanged -= OnSessionChanged;
        _auth.LockStateChanged -= OnLockChanged;
    }
}
