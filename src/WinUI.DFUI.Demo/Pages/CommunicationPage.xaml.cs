using System.Globalization;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Communication;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Demo.Pages;

public sealed partial class CommunicationPage : Page, IWorkbenchPage
{
    private readonly DemoCommunicationConnectionService _connection;
    private readonly IDfuiAuditStore _audit;
    private readonly IDfuiAuthService _auth;
    private readonly DispatcherQueueTimer _refresh;
    private bool _busy;

    public CommunicationPage(DemoCommunicationConnectionService connection, IDfuiAuditStore audit, IDfuiAuthService auth)
    {
        _connection = connection;
        _audit = audit;
        _auth = auth;
        InitializeComponent();
        _refresh = DispatcherQueue.CreateTimer();
        _refresh.Interval = TimeSpan.FromMilliseconds(250);
        _refresh.Tick += OnRefresh;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        Refresh();
    }

    public void SetViewportWidth(double width) => CommunicationWrap.Padding = IWorkbenchPage.PaddingFor(width);

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        _refresh.Start();
        Refresh();
    }

    private void OnUnloaded(object sender, RoutedEventArgs args) => _refresh.Stop();

    private void OnRefresh(DispatcherQueueTimer sender, object args) => Refresh();

    private async void OnConnect(object sender, RoutedEventArgs args) =>
        await RunAsync("Communication.Connect", "Operator explicitly started the managed-memory profile.",
            token => _connection.ConnectAsync(token));

    private async void OnDisconnect(object sender, RoutedEventArgs args) =>
        await RunAsync("Communication.Disconnect", "Operator explicitly stopped the managed-memory profile.",
            token => _connection.DisconnectAsync(token));

    private async void OnReconnect(object sender, RoutedEventArgs args) =>
        await RunAsync("Communication.Reconnect", "Operator explicitly replaced the managed-memory session.",
            token => _connection.ReconnectAsync(token));

    private async Task RunAsync(string action, string detail, Func<CancellationToken, Task> operation)
    {
        if (_busy) return;
        _busy = true;
        Refresh();
        if (!RecordAudit(action, detail))
        {
            _busy = false;
            Refresh();
            OperationStatus.Text = "审计队列不可用，连接操作未获准执行。";
            return;
        }
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        try
        {
            await operation(timeout.Token);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            OperationStatus.Text = "操作未在限定时间内完成；状态保持保守，未执行写入。";
            _ = RecordAudit(action + ".TimedOut", "The optional profile operation timed out; writes remained disabled.");
        }
        catch
        {
            OperationStatus.Text = "操作失败；未创建现场端点，也未执行写入。";
            _ = RecordAudit(action + ".Failed", "The optional profile operation failed before any write capability was enabled.");
        }
        finally
        {
            _busy = false;
            Refresh();
        }
    }

    private bool RecordAudit(string action, string detail)
    {
        var session = _auth.CurrentSession;
        return _audit.EnqueueAudit(session?.Account ?? "system", session?.Role.ToString() ?? "None",
            action, "OptionalCommunication", detail);
    }

    private void Refresh()
    {
        var snapshot = _connection.Snapshot;
        bool transitioning = _busy || snapshot.Transitioning;
        ConnectButton.IsEnabled = !transitioning && !snapshot.Connected;
        DisconnectButton.IsEnabled = !transitioning && snapshot.Connected;
        ReconnectButton.IsEnabled = !transitioning && snapshot.Connected;

        ConnectionBadge.Label = transitioning ? "处理中" : snapshot.Connected ? "已连接（模拟）" : "未连接";
        ConnectionBadge.Status = transitioning ? IndustrialStatus.Attention : snapshot.Connected ? IndustrialStatus.Ready : IndustrialStatus.Neutral;
        TemperatureMetric.Value = snapshot.Temperature?.ToString("F1", CultureInfo.CurrentCulture) ?? "—";
        CycleMetric.Value = snapshot.CycleCount?.ToString(CultureInfo.CurrentCulture) ?? "—";
        SampleMetric.Value = snapshot.SamplesObserved.ToString(CultureInfo.CurrentCulture);
        TemperatureMetric.Status = CycleMetric.Status = SampleMetric.Status = snapshot.Connected ? IndustrialStatus.Ready : IndustrialStatus.Neutral;
        SupervisorStateText.Text = $"{snapshot.SupervisorState} · generation {snapshot.Generation}";
        DeviceStateText.Text = snapshot.DeviceState;
        ObservabilityText.Text = $"趋势点 {snapshot.TrendPoints} · 活动告警 {snapshot.ActiveAlarms} · 样本 {snapshot.SamplesObserved}";
        if (string.IsNullOrWhiteSpace(OperationStatus.Text) || !transitioning)
            OperationStatus.Text = snapshot.Status;
    }
}
