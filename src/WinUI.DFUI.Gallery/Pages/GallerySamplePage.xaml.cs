using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.ControlLab;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Gallery.Code;
using WinUI.DFUI.Gallery.Models;
using WinUI.DFUI.Gallery.Samples;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.Gallery.Pages;

public sealed partial class GallerySamplePage : Page, IDfuiNavigationAware
{
    private readonly IServiceProvider _services;
    private readonly GallerySession _session;
    private readonly IDfuiAuthService _auth;
    private readonly ILogger<GallerySamplePage> _logger;
    private readonly GalleryCodeView _code;
    private IDfuiNavigationService? _navigation;
    private ControlLabPreview? _preview;
    private CancellationTokenSource? _lifetime;
    private CancellationTokenSource? _selection;
    private GalleryEntry _entry = GalleryCatalog.Find("gauge");
    private string _state = "Default", _xaml = "", _csharp = "";
    private bool _syncing = true;
    private readonly GalleryOperationScope _operations = new();
    private bool _busy => _operations.IsRunning;
    private CodeLanguage _language;
    public GallerySamplePage(IServiceProvider services, GallerySession session, ILogger<GallerySamplePage> logger)
    {
        _services = services; _session = session; _logger = logger; _auth = services.GetRequiredService<IDfuiAuthService>();
        InitializeComponent(); _code = new(session); CodeHost.Content = _code; _syncing = false;
        ServiceValue.RegisterPropertyChangedCallback(NumberBox.TextProperty, (_, _) => RefreshServiceInput());
        ServiceValue.Loaded += (_, _) => AttachServiceInput();
        ServiceValue.Unloaded += (_, _) => DetachServiceInput();
        Loaded += OnLoaded; Unloaded += OnUnloaded;
    }
    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        _lifetime = new(); _session.LanguageChanged += OnLanguage;
        _auth.SessionChanged += OnAuthSession;
        Localize(); ShowPreview();
    }
    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        _session.LanguageChanged -= OnLanguage;
        _auth.SessionChanged -= OnAuthSession;
        _lifetime?.Cancel(); _lifetime?.Dispose(); _lifetime = null; ReleasePreview();
    }
    private void ReleasePreview()
    {
        bool interrupted = _operations.IsRunning;
        _operations.Invalidate();
        if (interrupted) Outcome.Text = "";
        _selection?.Cancel(); _selection?.Dispose(); _selection = null;
        ReleaseTablePreview();
        PreviewHost.Content = null; _preview?.Dispose(); _preview = null;
    }
    private string? LegacyId => _entry.Id switch
    {
        "layout" => "shell", "banner" => "alarm-banner",
        _ => ControlLabCatalog.Examples.Any(e => e.Id == _entry.Id) ? _entry.Id : null
    };
    private void Localize()
    {
        _syncing = true;
        Heading.Title = _session.Get(_entry.TitleKey); Heading.Code = _entry.TypeName; Heading.Subtitle = _session.Get(_entry.DescriptionKey);
        PackageLabel.Text = "WinUI.DFUI." + _entry.Package;
        PropertiesTitle.Text = _session.Get("Properties"); State.Header = _session.Get("State"); Role.Header = _session.Get("Role");
        RoleHint.Text = _session.Get("RoleHint"); Run.Content = _session.Get("TrySample");
        CancelRun.Content = _session.Get("CancelSample");
        CodeSection.Header = _session.Get("Code"); Copy.Content = _session.Get("Copy");
        Run.Visibility = _entry.Id is "tasks" or "notifications" or "dialogs" or "diagnostics" or "configuration" or "reauth" or "navigation" or "sqlite" or "startup" or "login" ? Visibility.Visible : Visibility.Collapsed;
        State.Items.Clear();
        var states = LegacyId is { } id ? ControlLabCatalog.Find(id).States : (IReadOnlyList<string>)new[] { "Default", "Disabled" };
        foreach (string state in states) State.Items.Add(new ComboBoxItem { Content = _session.Get("State" + state), Tag = state });
        State.SelectedIndex = Math.Max(0, states.ToList().IndexOf(_state));
        Role.Items.Clear(); foreach (string role in new[] { "None", "Operator", "Engineer", "Administrator" }) Role.Items.Add(_session.Get("Role" + role));
        Role.SelectedIndex = (int)(_services.GetRequiredService<IDfuiAuthService>().CurrentSession?.Role ?? DfuiRole.None);
        Role.Visibility = RoleHint.Visibility = _entry.Category == "Security" || _entry.Id == "parameters" ? Visibility.Visible : Visibility.Collapsed;
        State.Visibility = _entry.Id == "getting-started" ? Visibility.Collapsed : Visibility.Visible;
        CSharpTab.Content = _entry.Id == "getting-started" ? "CLI" : "C#";
        LocalizeServiceOptions();
        LocalizeTableOptions();
        LocalizeActivityOptions();
        LocalizeSecurityOptions();
        LocalizeLiveOptions();
        UpdateServiceAvailability();
        UpdatePreviewLayout();
        _syncing = false;
    }
    private void OnAuthSession(object? sender, DfuiUserSession? session)
    {
        if (!IsLoaded) return;
        _syncing = true; Role.SelectedIndex = (int)(session?.Role ?? DfuiRole.None); _syncing = false;
        _preview?.RefreshAccess();
    }
    private void OnLanguage(object? sender, EventArgs args) { Outcome.Text = ""; Localize(); ShowPreview(); }
    private async void ShowPreview()
    {
        ReleasePreview(); Copied.Text = ""; Copy.IsEnabled = true;
        if (_lifetime is null) return;
        var selection = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token); _selection = selection;
        try
        {
            if (GalleryLivePreviewCode.Supports(_entry.Id)) CreateLivePreview();
            else if (_entry.Id == "table") CreateTablePreview();
            else if (LegacyId is { } id)
            {
                var example = ControlLabCatalog.Find(id);
                if (!example.Supports(_state)) _state = example.States[0];
                _preview = ControlLabPreview.Create(example, _state, _services, () => Outcome.Text = _session.Get("Confirmed"));
                PreviewHost.Content = _preview.View; _xaml = _preview.Xaml; _csharp = _preview.CSharp;
                if (_preview.View is IndustrialNotificationCenter center) center.WindowContext = DfuiNotifications.FindWindowContext(this);
                if (_preview.View is IndustrialLoginView login) login.BindAuthService(_services.GetRequiredService<IDfuiAuthService>());
                await _preview.InitializeAsync(selection.Token);
                if (_entry.Id == "parameters") _csharp = GalleryParameterCode.CSharp(WinUI.DFUI.Demo.Localization.DemoText.Get);
            }
            else CreateSupplement();
            if (_entry.Id == "getting-started") CreateCommandGenerator();
            if (selection.IsCancellationRequested || !ReferenceEquals(_selection, selection)) return;
            ApplyActivityOptions(); UpdateServiceCode();
            PreviewHost.IsEnabled = _state != "Disabled";
            ShowCode();
        }
        catch (OperationCanceledException) when (selection.IsCancellationRequested) { }
        catch (Exception error)
        {
            _logger.LogError(error, "Gallery preview failed for {Entry}", _entry.Id);
            if (ReferenceEquals(_selection, selection)) { Outcome.Text = _session.Get("Failed"); ReleasePreview(); }
        }
    }
    private void CreateSupplement()
    {
        if (_entry.Id == "access") { CreateAccessPreview(); return; }
        string body = _entry.Id switch
        {
            "heading" => "<c:IndustrialSectionHeader" + (_state == "Disabled" ? " IsEnabled=\"False\"" : "") + " Title=\"DFUI\" Code=\"SECTION / 01\"/>",
            "inputs" => GalleryNativeInputCode.Xaml(_session.Get("ToggleOn"), _session.Get("ToggleOff"), _state == "Disabled"),
            "tabs" => "<TabView" + (_state == "Disabled" ? " IsEnabled=\"False\"" : "") + " Style=\"{StaticResource DfTabView}\" IsAddTabButtonVisible=\"False\"><TabViewItem Style=\"{StaticResource DfTabViewItem}\" Header=\"LINE-A\" IsClosable=\"False\"><TextBox Style=\"{StaticResource DfTextBox}\" Text=\"LINE-A\"/></TabViewItem><TabViewItem Style=\"{StaticResource DfTabViewItem}\" Header=\"LINE-B\" IsClosable=\"False\"><TextBox Style=\"{StaticResource DfTextBox}\" Text=\"LINE-B\"/></TabViewItem></TabView>",
            _ => "<TextBlock x:Name=\"Guide\" TextWrapping=\"Wrap\"/>"
        };
        _xaml = "<Grid xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:c=\"using:WinUI.DFUI.Controls\">\n" + body + "\n</Grid>";
        var root = (Grid)XamlReader.Load(_xaml); PreviewHost.Content = root;
        if (root.FindName("Guide") is TextBlock guide) guide.Text = _session.Get(_entry.Id == "getting-started" ? "GettingStartedGuide" : "ServiceGuide");
        _csharp = _entry.Id switch
        {
            "dialogs" => GalleryWindowCode.Context + "var result = await window.ShowAsync(new DfuiDialogRequest { Title = \"DFUI\" });",
            "reauth" => GallerySecurityCode.ReviewCSharp(_session.Get(_entry.TitleKey), _session.Get("ReviewHint")),
            "diagnostics" => GalleryWindowServiceCode.Diagnostics(_session.Get(_entry.TitleKey), _session.Get(_entry.DescriptionKey)),
            "navigation" => GalleryWindowServiceCode.Navigation,
            "configuration" => "var store = services.GetRequiredService<IDfuiConfigStore>();\nvar snapshot = store.Snapshot;\n// Use UpdateAsync to persist changes.",
            "getting-started" => "dotnet new install WinUI.DFUI.Templates::2.0.0\ndotnet new dfui-app -n MyApp --with-sqlite --with-hmi\n// dfui-workbench is being added in stage 3; not yet available.",
            _ => "using Microsoft.UI.Xaml.Markup;\nusing WinUI.DFUI.Controls;\n\nvar sample = (Microsoft.UI.Xaml.FrameworkElement)XamlReader.Load(\n    \"\"\"\n" + _xaml + "\n\"\"\");"
        };
    }
    private void ShowCode() => _code.SetCode(_language == CodeLanguage.Xaml ? _xaml : _csharp, _language);
    private void OnState(object sender, SelectionChangedEventArgs args)
    { if (!_syncing && State.SelectedItem is ComboBoxItem { Tag: string state }) { _state = state; ApplyLiveState(); ShowPreview(); } }
    private void OnValue(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs args)
    { if (!_syncing)
        {
            if (_entry.Id == "gauge")
            {
                _state = _state == "Disabled" ? "Disabled" : "Default";
                _syncing = true; State.SelectedIndex = _state == "Disabled" ? 1 : 0; _syncing = false;
                _liveOptions = _liveOptions with { GaugeValue = Value.Value };
            }
            else if (_entry.Id == "feedback") _liveOptions = _liveOptions with { Progress = Value.Value };
            UpdateLivePreview();
        } }
    private async void OnRole(object sender, SelectionChangedEventArgs args)
    {
        if (_syncing || _busy || Role.SelectedIndex < 0) return;
        var auth = _auth;
        try
        {
            if (Role.SelectedIndex == 0) auth.SignOut();
            else await auth.SignInAsync(new(DfuiLoginKind.Password, new[] { "", "gallery-operator", "gallery-engineer", "gallery-admin" }[Role.SelectedIndex], "gallery"));
            _preview?.RefreshAccess();
        }
        catch (Exception error) { _logger.LogWarning(error, "Gallery role preview failed"); if (IsLoaded) Outcome.Text = _session.Get("Failed"); }
    }
    private void OnXaml(object sender, RoutedEventArgs args) { _language = CodeLanguage.Xaml; Copied.Text = ""; ShowCode(); }
    private void OnCSharp(object sender, RoutedEventArgs args) { _language = CodeLanguage.CSharp; Copied.Text = ""; ShowCode(); }
    private void OnCopy(object sender, RoutedEventArgs args)
    {
        if (!Copy.IsEnabled || !ServiceInputValid) return;
        try { Copy.Focus(FocusState.Programmatic); var data = new DataPackage(); data.SetText(_code.Source); Clipboard.SetContent(data); Copied.Text = _session.Get("Copied"); }
        catch (Exception error) { _logger.LogWarning(error, "Gallery clipboard failed"); Copied.Text = _session.Get("Failed"); }
    }
    private async void OnRun(object sender, RoutedEventArgs args)
    {
        if (_busy || _state == "Disabled" || !ServiceInputValid || _lifetime is not { } lifetime) return;
        using var operation = _operations.TryBegin(lifetime.Token, _selection?.Token ?? lifetime.Token);
        if (operation is null) return;
        var token = operation.Token;
        var entry = _entry;
        string action = _action;
        int count = GalleryServiceNumber.IsRequired(action) ? SampleCount() : 0;
        UpdateServiceAvailability();
        try
        {
            var window = DfuiDialogs.FindWindowContext(this);
            if (entry.Id is "dialogs" or "configuration" or "sqlite")
            {
                Outcome.Text = _session.Get("Working");
                string result = await RunServiceActionAsync(window, entry.Id, action, count, token);
                if (operation.CanPublish && IsLoaded) Outcome.Text = result;
            }
            else if (entry.Id is "startup" or "login")
            {
                var experience = _services.GetRequiredService<IDfuiWindowManager>().OpenSecondary<GalleryExperienceWindow>();
                experience.ShowSample(entry.Id);
            }
            else if (entry.Id == "navigation")
            {
                if (_navigation is not { } nav) Outcome.Text = _session.Get("NavigationUnavailable");
                else
                {
                    Outcome.Text = _session.Get("Working");
                    bool accepted = await nav.NavigateAsync("home");
                    if (operation.CanPublish && IsLoaded) Outcome.Text = _session.Get(accepted ? "NavigationCompleted" : "NavigationRejected");
                }
            }
            else if (entry.Id == "tasks")
            {
                var execution = _services.GetRequiredService<IDfuiTaskService>().Enqueue("gallery.task");
                Outcome.Text = string.Format(CultureInfo.CurrentCulture, _session.Get("TaskSubmitted"), execution.ExecutionId);
            }
            else if (entry.Id == "notifications")
            {
                var context = DfuiNotifications.FindWindowContext(this);
                if (context is null) Outcome.Text = _session.Get("NotificationWindowUnavailable");
                else
                {
                    var result = _services.GetRequiredService<IDfuiNotificationService>().Show(new()
                        { Title = _session.Get(entry.TitleKey), Message = _session.Get(entry.DescriptionKey), Duration = null }, context.WindowId);
                    Outcome.Text = _session.Get("Notification" + result.Status);
                }
            }
            else if (entry.Id == "reauth")
            {
                if (window is null) Outcome.Text = _session.Get("ReviewUnavailable");
                else
                {
                    var result = await _services.GetRequiredService<IDfuiReAuthService>().VerifyAsync(window.WindowId, new() { Title = _session.Get(entry.TitleKey), Message = _session.Get("ReviewHint"), Action = "Gallery.Review", Target = "Gallery", RequiredRole = DfuiRole.Engineer }, token);
                    if (operation.CanPublish && IsLoaded) Outcome.Text = GallerySecurityCode.ReviewResult(_session.Get, result.Status.ToString(), result.Operator?.Account, result.Reviewer?.Account);
                }
            }
            else if (entry.Id == "diagnostics")
            {
                Outcome.Text = _session.Get("Working");
                if (window is null) Outcome.Text = _session.Get("DiagnosticsUnavailable");
                else
                {
                    var result = await GalleryDiagnosticsSample.ExportAsync(window,
                        _services.GetRequiredService<IDfuiDiagnosticsBundleService>(),
                        () => new() { RasterizationScale = XamlRoot.RasterizationScale, IsHighContrast = new AccessibilitySettings().HighContrast },
                        _session.Get(entry.TitleKey), _session.Get(entry.DescriptionKey), token);
                    // A current page must report an already committed file even if cancellation arrived just after commit.
                    if (operation.IsCurrent && IsLoaded && (operation.CanPublish || result.Bundle is not null))
                        Outcome.Text = result.Bundle is { } bundle
                            ? string.Format(CultureInfo.CurrentCulture, _session.Get("DiagnosticsExported"), bundle.EntryCount, bundle.SizeBytes, bundle.Warnings.Count)
                                + (result.Status == DfuiDialogStatus.Accepted ? "" : " / " + _session.Get("Dialog" + result.Status))
                            : _session.Get("Dialog" + result.Status);
                }
            }
            else if (window is not null)
            {
                var result = await window.ShowAsync(new() { Title = _session.Get(entry.TitleKey), Message = _session.Get(entry.DescriptionKey) }, token);
                if (operation.CanPublish && IsLoaded) Outcome.Text = result.Status.ToString();
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        { if (operation.IsCurrent && IsLoaded) Outcome.Text = _session.Get("SampleCancelled"); }
        catch (Exception error)
        { _logger.LogWarning(error, "Gallery sample action failed: {Entry}", entry.Id); if (operation.CanPublish && IsLoaded) Outcome.Text = _session.Get("Failed"); }
        finally
        {
            bool current = operation.IsCurrent; operation.Dispose();
            if (current && IsLoaded && _lifetime is { IsCancellationRequested: false })
                UpdateServiceAvailability();
        }
    }
    private void OnCancelRun(object sender, RoutedEventArgs args)
    {
        _operations.Cancel(); CancelRun.IsEnabled = false;
        if (_busy) Outcome.Text = _session.Get("SampleCancelling");
    }
    private void OnSizeChanged(object sender, SizeChangedEventArgs args)
        => UpdatePreviewLayout();
    private void UpdatePreviewLayout()
    {
        bool hasProperties = PropertiesContent.Children.OfType<FrameworkElement>().Any(element =>
            element != PropertiesTitle && element.Visibility == Visibility.Visible &&
            (element is not TextBlock text || !string.IsNullOrWhiteSpace(text.Text)));
        bool compact = PreviewLayout.ActualWidth < 820;
        PropertiesPanel.Visibility = hasProperties ? Visibility.Visible : Visibility.Collapsed;
        Grid.SetColumn(PropertiesPanel, compact ? 0 : 1); Grid.SetRow(PropertiesPanel, compact ? 1 : 0);
        PropertiesColumn.Width = !hasProperties || compact ? new GridLength(0) : new GridLength(280);
        PreviewLayout.ColumnSpacing = hasProperties && !compact ? 20 : 0;
        PreviewLayout.RowSpacing = hasProperties ? 16 : 0;
    }
    public void OnNavigatedTo(DfuiNavigationContext context)
    {
        _navigation = context.Navigation;
        var entry = GalleryCatalog.Find((string)context.Parameter!);
        if (_entry.Id != entry.Id) { _state = "Default"; _serviceValue = double.NaN; _serviceValueInitialized = false; _action = ""; Outcome.Text = ""; _liveOptions = new(Label: entry.Id == "feedback" ? "DFUI" : "LINE-A"); }
        _entry = entry;
        if (_entry.Id == "getting-started") _language = CodeLanguage.CSharp;
        if (IsLoaded) { Localize(); ShowPreview(); }
    }
    public void OnNavigatedFrom(DfuiNavigationContext context) { _navigation = null; ReleasePreview(); }
}
