using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Communication.Simulator;
using WinUI.DFUI.Gallery.Communication;
using WinUI.DFUI.Gallery.Models;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Gallery.Pages;

public sealed partial class GalleryCommunicationSimulationPage : Page, IDfuiNavigationAware
{
    private readonly GallerySession _session;
    private readonly CommunicationSupervisor _supervisor;
    private readonly SimulatorCatalog _catalog;
    private readonly IDfuiCommunicationObservabilityBridge _observability;
    private readonly IDfuiTrendStore _trends;
    private readonly IDfuiAlarmService _alarms;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(500) };

    public GalleryCommunicationSimulationPage(GallerySession session, CommunicationSupervisor supervisor,
        SimulatorCatalog catalog, IDfuiCommunicationObservabilityBridge observability,
        IDfuiTrendStore trends, IDfuiAlarmService alarms)
    {
        _session = session;
        _supervisor = supervisor;
        _catalog = catalog;
        _observability = observability;
        _trends = trends;
        _alarms = alarms;
        InitializeComponent();
        _timer.Tick += OnTick;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        _session.LanguageChanged += OnLanguageChanged;
        RenderStaticText();
        Refresh();
        _timer.Start();
    }

    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        _timer.Stop();
        _session.LanguageChanged -= OnLanguageChanged;
    }

    private void OnLanguageChanged(object? sender, EventArgs args)
    {
        RenderStaticText();
        Refresh();
    }

    private void OnTick(object? sender, object args) => Refresh();

    private void RenderStaticText()
    {
        Heading.Title = _session.Get("CommunicationSimulationTitle");
        Heading.Subtitle = _session.Get("CommunicationSimulationSubtitle");
        SimulationNotice.Title = _session.Get("CommunicationSimulationNoticeTitle");
        SimulationNotice.Message = _session.Get("CommunicationSimulationNoticeMessage");
        SupervisorLabel.Text = _session.Get("CommunicationSupervisorLabel");
        TemperatureLabel.Text = _session.Get("CommunicationTemperatureLabel");
        ReadCountLabel.Text = _session.Get("CommunicationReadCountLabel");
        PipelineHeading.Text = _session.Get("CommunicationPipelineHeading");
        AlarmHeading.Text = _session.Get("CommunicationAlarmHeading");
        BoundaryHeading.Text = _session.Get("CommunicationBoundaryHeading");
        BoundaryText.Text = _session.Get("CommunicationBoundaryText");
        DisconnectButton.Content = _session.Get("CommunicationSimulateDisconnect");
        if (string.IsNullOrEmpty(OperationStatus.Text)) OperationStatus.Text = _session.Get("CommunicationSimulationReady");
    }

    private void Refresh()
    {
        var supervisor = _supervisor.GetSnapshot();
        var simulation = _catalog.GetSnapshot(GalleryCommunicationSimulation.DeviceId);
        var observation = _observability.GetSnapshot();
        var trend = _trends.ReadRecent(GalleryCommunicationSimulation.TemperatureTrend, TimeSpan.FromMinutes(1));
        var alarm = _alarms.Read();
        var latest = trend.Points.LastOrDefault(point => point.Value.HasValue);

        SupervisorValue.Text = _session.Get("CommunicationState" + supervisor.State);
        TemperatureValue.Text = latest?.Value is { } value
            ? value.ToString("0.0", CultureInfo.CurrentCulture) + " °C"
            : _session.Get("CommunicationNoSample");
        ReadCountValue.Text = simulation.SuccessfulReads.ToString("N0", CultureInfo.CurrentCulture);
        PipelineSummary.Text = string.Format(CultureInfo.CurrentCulture,
            _session.Get("CommunicationPipelineSummary"), observation.SamplesObserved, observation.TrendAccepted,
            observation.TrendGaps, observation.SamplesIgnored);
        TrendPoints.ItemsSource = trend.Points.TakeLast(8).Reverse().Select(point => point.Value is { } number
            ? $"{point.Timestamp.ToLocalTime():HH:mm:ss}  {number:0.0} °C"
            : $"{point.Timestamp.ToLocalTime():HH:mm:ss}  {_session.Get("CommunicationTrendGap")}").ToArray();
        var active = alarm.Entries.Where(item => item.IsActive).OrderByDescending(item => item.Sequence).ToArray();
        AlarmSummary.Text = string.Format(CultureInfo.CurrentCulture,
            _session.Get("CommunicationAlarmSummary"), active.Length, alarm.Entries.Count, observation.AlarmApplied);
        AlarmEntries.ItemsSource = active.Length == 0
            ? [_session.Get("CommunicationNoActiveAlarm")]
            : active.Select(item => $"{item.Definition.Severity}: {item.Definition.Title}").ToArray();
    }

    private void OnSimulateDisconnect(object sender, RoutedEventArgs args)
    {
        _catalog.Disconnect(GalleryCommunicationSimulation.DeviceId);
        OperationStatus.Text = _session.Get("CommunicationDisconnectRequested");
        Refresh();
    }

    public void OnNavigatedTo(DfuiNavigationContext context) => Refresh();
    public void OnNavigatedFrom(DfuiNavigationContext context) { }
}
