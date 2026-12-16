using System.Globalization;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Communication;
using WinUI.DFUI.Demo.Localization;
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
    private bool _refreshSubscribed;

    internal bool RefreshTimerIsRunning => _refresh.IsRunning;
#if DFUI_DEMO_ACCEPTANCE
    private TextBlock? _acceptanceLoadSummary;

    internal void ShowAcceptanceLoadSummary(string text)
    {
        if (_acceptanceLoadSummary is null)
        {
            _acceptanceLoadSummary = new TextBlock { TextWrapping = TextWrapping.Wrap };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetAutomationId(_acceptanceLoadSummary, "DemoCommunicationLoadSummary");
            ((StackPanel)CommunicationWrap.Children[0]).Children.Add(_acceptanceLoadSummary);
        }
        _acceptanceLoadSummary.Text = text;
    }
#endif

    public CommunicationPage(DemoCommunicationConnectionService connection, IDfuiAuditStore audit, IDfuiAuthService auth)
    {
        _connection = connection;
        _audit = audit;
        _auth = auth;
        InitializeComponent();
        ApplyLocalizedText();
        _refresh = DispatcherQueue.CreateTimer();
        _refresh.Interval = TimeSpan.FromMilliseconds(250);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        Refresh();
    }

    public void SetViewportWidth(double width) => CommunicationWrap.Padding = IWorkbenchPage.PaddingFor(width);

    private void ApplyLocalizedText()
    {
        CommunicationHeader.Title = DemoText.Get("CommunicationTitle");
        CommunicationHeader.Subtitle = DemoText.Get("CommunicationSubtitle");
        ProfileLabel.Text = DemoText.Get("CommunicationProfile");
        BoundaryNotice.Text = DemoText.Get("CommunicationBoundary");
        ConnectButton.Content = DemoText.Get("CommunicationConnect");
        DisconnectButton.Content = DemoText.Get("CommunicationDisconnect");
        ReconnectButton.Content = DemoText.Get("CommunicationReconnect");
        TemperatureMetric.Title = DemoText.Get("CommunicationTemperature");
        CycleMetric.Title = DemoText.Get("CommunicationCycle");
        SampleMetric.Title = DemoText.Get("CommunicationSamples");
        SupervisorCaption.Text = DemoText.Get("CommunicationServiceCaption");
        DeviceCaption.Text = DemoText.Get("CommunicationDeviceCaption");
        ObservationCaption.Text = DemoText.Get("CommunicationObservationCaption");
        LifetimeNotice.Text = DemoText.Get("CommunicationLifetime");
    }

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (!_refreshSubscribed)
        {
            _refresh.Tick += OnRefresh;
            _refreshSubscribed = true;
        }
        _refresh.Start();
        Refresh();
    }

    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        _refresh.Stop();
        if (_refreshSubscribed)
        {
            _refresh.Tick -= OnRefresh;
            _refreshSubscribed = false;
        }
    }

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
            OperationStatus.Text = DemoText.Get("CommunicationAuditUnavailable");
            return;
        }
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        try
        {
            await operation(timeout.Token);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            OperationStatus.Text = DemoText.Get("CommunicationTimedOut");
            _ = RecordAudit(action + ".TimedOut", "The optional profile operation timed out; writes remained disabled.");
        }
        catch
        {
            OperationStatus.Text = DemoText.Get("CommunicationFailed");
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

        ConnectionBadge.Label = DemoText.Get(transitioning ? "CommunicationProcessing" :
            snapshot.Connected ? "CommunicationConnected" : "CommunicationDisconnected");
        ConnectionBadge.Status = transitioning ? IndustrialStatus.Attention : snapshot.Connected ? IndustrialStatus.Ready : IndustrialStatus.Neutral;
        TemperatureMetric.Value = snapshot.Temperature?.ToString("F1", CultureInfo.CurrentCulture) ?? "—";
        CycleMetric.Value = snapshot.CycleCount?.ToString(CultureInfo.CurrentCulture) ?? "—";
        SampleMetric.Value = snapshot.SamplesObserved.ToString(CultureInfo.CurrentCulture);
        TemperatureMetric.Status = CycleMetric.Status = SampleMetric.Status = snapshot.Connected ? IndustrialStatus.Ready : IndustrialStatus.Neutral;
        SupervisorStateText.Text = $"{DemoText.GetOrFallback("CommunicationState" + snapshot.SupervisorState.Replace(" ", ""), snapshot.SupervisorState)} · {DemoText.Get("CommunicationGeneration")} {snapshot.Generation}";
        DeviceStateText.Text = DemoText.GetOrFallback("CommunicationState" + snapshot.DeviceState.Replace(" ", ""), snapshot.DeviceState);
        ObservabilityText.Text = string.Format(CultureInfo.CurrentCulture,
            DemoText.Get("CommunicationObservability"), snapshot.TrendPoints, snapshot.ActiveAlarms, snapshot.SamplesObserved);
        if (string.IsNullOrWhiteSpace(OperationStatus.Text) || !transitioning)
            OperationStatus.Text = DemoText.GetOrFallback(snapshot.Status, snapshot.Status);
    }
}
