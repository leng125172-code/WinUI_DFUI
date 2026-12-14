using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Localization;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Messaging;

namespace WinUI.DFUI.Demo.Pages;

public sealed class OverviewViewModel(LineCatalog catalog, LineTelemetryService telemetry, IDfuiMessageBus messages) : ObservableObject, IDfuiViewModel
{
    private LineCatalogData? _data;
    private IDfuiMessageScope? _messages;
    private string _hostSummary = DemoText.Get("OverviewHostRunning");
    public string HostSummary { get => _hostSummary; private set => SetProperty(ref _hostSummary, value); }

    public string Total => _data?.Stations.Length.ToString() ?? "—";
    public string Active => _data?.Stations.Count(item => item.State == StationState.Running).ToString() ?? "—";
    public string Alerts => _data?.Stations.Count(item => item.State is StationState.Attention or StationState.Fault).ToString() ?? "—";
    public IReadOnlyList<FeatureItem> Featured { get; private set; } = [];

    public void Activate(DfuiNavigationContext context)
    {
        _messages?.Dispose();
        _messages = messages.CreateScope();
        _messages.Subscribe<LineHeartbeatMessage>(message => HostSummary = $"IHost #{message.Count:D4}", delivery: DfuiMessageDelivery.UiThread);
        if (telemetry.HeartbeatCount > 0) HostSummary = $"IHost #{telemetry.HeartbeatCount:D4}";
        if (ReferenceEquals(_data, catalog.Current))
            return;

        _data = catalog.Current;
        Featured = _data?.Notices.Where(item => item.Featured).Select(item => new FeatureItem(
            item.Id, item.Title, item.Meta, item.Summary, NoticeDetailViewModel.ImageUri(item),
            item.Image is not null ? DemoText.Get("OverviewFeaturedStation") : item.Category,
            item.Category is "质量" or "Quality" ? "\uE722" : "\uE7C3")).ToArray() ?? [];
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(Active));
        OnPropertyChanged(nameof(Alerts));
        OnPropertyChanged(nameof(Featured));
    }

    public void Deactivate(DfuiNavigationContext context) { _messages?.Dispose(); _messages = null; }
}

public sealed class StationsViewModel(LineCatalog catalog, LineTelemetryService telemetry, IDfuiMessageBus messages) : ObservableObject, IDfuiViewModel
{
    private LineCatalogData? _data;
    private IDfuiMessageScope? _messages;
    private string _telemetrySummary = DemoText.Get("StationsWaitingForHeartbeat");

    public IReadOnlyList<StationDisplay> Stations { get; private set; } = [];
    public string TelemetrySummary
    {
        get => _telemetrySummary;
        private set => SetProperty(ref _telemetrySummary, value);
    }

    public void Activate(DfuiNavigationContext context)
    {
        if (!ReferenceEquals(_data, catalog.Current))
        {
            _data = catalog.Current;
            Stations = _data?.Stations.Select(StationDisplay.From).ToArray() ?? [];
            OnPropertyChanged(nameof(Stations));
        }

        _messages?.Dispose();
        _messages = messages.CreateScope();
        _messages.Subscribe<LineHeartbeatMessage>(message => OnHeartbeatUpdated(this, message.Count), delivery: DfuiMessageDelivery.UiThread);
        if (telemetry.HeartbeatCount is > 0 and var beat)
            OnHeartbeatUpdated(telemetry, beat);
    }

    public void Deactivate(DfuiNavigationContext context)
    {
        _messages?.Dispose();
        _messages = null;
    }

    private void OnHeartbeatUpdated(object? sender, long beat) =>
        TelemetrySummary = string.Format(System.Globalization.CultureInfo.CurrentCulture,
            DemoText.Get("StationsHeartbeat"), beat);
}

public sealed class NoticesViewModel(LineCatalog catalog) : ObservableObject, IDfuiViewModel
{
    private string _category = DemoText.Get("NoticesAllCategory");
    private LineCatalogData? _data;

    public string Category
    {
        get => _category;
        set
        {
            if (!string.IsNullOrEmpty(value) && SetProperty(ref _category, value))
                Filter();
        }
    }

    public IReadOnlyList<Notice> Filtered { get; private set; } = [];
    public string CountLabel => Filtered.Count == 0 ? DemoText.Get("NoticesEmpty") :
        string.Format(System.Globalization.CultureInfo.CurrentCulture, DemoText.Get("NoticesCount"), Filtered.Count);

    public void Activate(DfuiNavigationContext context)
    {
        if (ReferenceEquals(_data, catalog.Current))
            return;
        _data = catalog.Current;
        Filter();
    }

    public void Deactivate(DfuiNavigationContext context) { }

    private void Filter()
    {
        Filtered = _data?.Notices.Where(item => Category == DemoText.Get("NoticesAllCategory") || item.Category == Category).ToArray() ?? [];
        OnPropertyChanged(nameof(Filtered));
        OnPropertyChanged(nameof(CountLabel));
    }
}

public sealed class NoticeDetailViewModel(LineCatalog catalog) : ObservableObject, IDfuiViewModel
{
    public string Meta { get; private set; } = "";
    public string Title { get; private set; } = "";
    public string Summary { get; private set; } = "";
    public IReadOnlyList<string> Paragraphs { get; private set; } = [];
    public ImageSource? Image { get; private set; }
    public Visibility ImageVisibility => Image is null ? Visibility.Collapsed : Visibility.Visible;

    public void Activate(DfuiNavigationContext context)
    {
        var item = catalog.Current?.Notices.FirstOrDefault(candidate => Equals(candidate.Id, context.Parameter))
            ?? throw new InvalidOperationException($"Unknown notice '{context.Parameter}'.");
        Meta = $"{item.Meta}  /  {item.Id}";
        Title = item.Title;
        Summary = item.Summary;
        Paragraphs = item.Paragraphs;
        Image = ImageUri(item) is { } uri ? new BitmapImage(uri) : null;
        OnPropertyChanged(nameof(Meta));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(Paragraphs));
        OnPropertyChanged(nameof(Image));
        OnPropertyChanged(nameof(ImageVisibility));
    }

    public void Deactivate(DfuiNavigationContext context) { }

    internal static Uri? ImageUri(Notice item) => item.Image is { Length: > 0 } file
        ? new Uri($"ms-appx:///Assets/{Uri.EscapeDataString(file)}")
        : null;
}

public sealed class SettingsViewModel(IDfuiAuthService auth, LineTelemetryService telemetry) : ObservableObject, IDfuiViewModel
{
    private string _operatorSummary = DemoText.Get("SettingsSignedOut");
    private string _telemetrySummary = DemoText.Get("SettingsWaitingForHeartbeat");
    private bool _canCalibrateLine;

    public string OperatorSummary
    {
        get => _operatorSummary;
        private set => SetProperty(ref _operatorSummary, value);
    }

    public string TelemetrySummary
    {
        get => _telemetrySummary;
        private set => SetProperty(ref _telemetrySummary, value);
    }

    public bool CanCalibrateLine
    {
        get => _canCalibrateLine;
        private set => SetProperty(ref _canCalibrateLine, value);
    }

    public void Activate(DfuiNavigationContext context)
    {
        auth.SessionChanged += OnSessionChanged;
        telemetry.HeartbeatUpdated += OnHeartbeatUpdated;
        OnSessionChanged(auth, auth.CurrentSession);
        if (telemetry.HeartbeatCount is > 0 and var beat)
            OnHeartbeatUpdated(telemetry, beat);
    }

    public void Deactivate(DfuiNavigationContext context)
    {
        auth.SessionChanged -= OnSessionChanged;
        telemetry.HeartbeatUpdated -= OnHeartbeatUpdated;
    }

    private void OnSessionChanged(object? sender, DfuiUserSession? session) =>
        OperatorSummary = session is null ? DemoText.Get("SettingsSignedOut") : $"{session.DisplayName} ({session.Account} · {DemoAuthenticator.RoleLabel(session.Role)})";

    private void OnHeartbeatUpdated(object? sender, long beat)
    {
        TelemetrySummary = string.Format(System.Globalization.CultureInfo.CurrentCulture,
            DemoText.Get("SettingsHeartbeat"), beat);
        CanCalibrateLine = telemetry.IsOnline;
    }
}
