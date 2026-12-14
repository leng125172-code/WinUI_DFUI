using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Windowing;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Demo.Localization;
using Windows.Graphics;

namespace WinUI.DFUI.Demo;

public sealed partial class TelemetryWindow : Window
{
    private readonly LineTelemetryService _telemetry;
    private readonly IDfuiAuthService _auth;
    private readonly TextBlock _heartbeat;
    private readonly IDfuiMessageScope _messages;

    public TelemetryWindow(LineTelemetryService telemetry, IDfuiAuthService auth, IDfuiMessageBus messages, IDfuiTaskService tasks)
    {
        _telemetry = telemetry;
        _auth = auth;
        InitializeComponent();
        Title = TelemetryTitleBar.Title = DemoText.Get("TelemetryWindowTitle");
        TelemetryHeader.Title = DemoText.Get("TelemetryTitle");
        TelemetryHeader.Subtitle = DemoText.Get("TelemetrySubtitle");
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TelemetryTitleBar);
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        _heartbeat = Heartbeat;
        RuntimeTasks.TaskService = tasks;
        RuntimeTasks.MessageBus = messages;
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
        ? string.Format(System.Globalization.CultureInfo.CurrentCulture,
            DemoText.Get("TelemetryHeartbeat"), _telemetry.HeartbeatCount)
        : DemoText.Get("TelemetryLocked");

    private void OnClosed(object sender, WindowEventArgs args)
    {
        _messages.Dispose();
        _auth.SessionChanged -= OnSessionChanged;
        _auth.LockStateChanged -= OnLockChanged;
    }
}
