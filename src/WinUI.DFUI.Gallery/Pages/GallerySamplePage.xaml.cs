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
    private readonly ILogger<GallerySamplePage> _logger;
    private readonly GalleryCodeView _code;
    private ControlLabPreview? _preview;
    private CancellationTokenSource? _lifetime;
    private CancellationTokenSource? _selection;
    private GalleryEntry _entry = GalleryCatalog.Find("gauge");
    private string _state = "Default", _xaml = "", _csharp = "";
    private bool _syncing = true, _busy;
    private CodeLanguage _language;
    public GallerySamplePage(IServiceProvider services, GallerySession session, ILogger<GallerySamplePage> logger)
    {
        _services = services; _session = session; _logger = logger;
        InitializeComponent(); _code = new(session); CodeHost.Content = _code; _syncing = false;
        Loaded += OnLoaded; Unloaded += OnUnloaded;
    }
    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        _lifetime = new(); _session.LanguageChanged += OnLanguage;
        Localize(); ShowPreview();
    }
    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        _session.LanguageChanged -= OnLanguage;
        _lifetime?.Cancel(); _lifetime?.Dispose(); _lifetime = null; ReleasePreview();
    }
    private void ReleasePreview()
    {
        _selection?.Cancel(); _selection?.Dispose(); _selection = null;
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
        CodeSection.Header = _session.Get("Code"); Copy.Content = _session.Get("Copy");
        Run.Visibility = _entry.Id is "tasks" or "notifications" or "dialogs" or "diagnostics" or "configuration" or "reauth" or "navigation" ? Visibility.Visible : Visibility.Collapsed;
        State.Items.Clear();
        var states = LegacyId is { } id ? ControlLabCatalog.Find(id).States : (IReadOnlyList<string>)new[] { "Default", "Disabled" };
        foreach (string state in states) State.Items.Add(new ComboBoxItem { Content = _session.Get("State" + state), Tag = state });
        State.SelectedIndex = Math.Max(0, states.ToList().IndexOf(_state));
        Role.Items.Clear(); foreach (string role in new[] { "None", "Operator", "Engineer", "Administrator" }) Role.Items.Add(_session.Get("Role" + role));
        Role.SelectedIndex = (int)(_services.GetRequiredService<IDfuiAuthService>().CurrentSession?.Role ?? DfuiRole.None);
        Value.Visibility = _entry.Id == "gauge" ? Visibility.Visible : Visibility.Collapsed;
        _syncing = false;
    }
    private void OnLanguage(object? sender, EventArgs args) { Localize(); ShowPreview(); }
    private async void ShowPreview()
    {
        ReleasePreview(); Copied.Text = "";
        if (_lifetime is null) return;
        var selection = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token); _selection = selection;
        try
        {
            if (LegacyId is { } id)
            {
                var example = ControlLabCatalog.Find(id);
                if (!example.Supports(_state)) _state = example.States[0];
                _preview = ControlLabPreview.Create(example, _state, _services, () => Outcome.Text = _session.Get("Confirmed"));
                PreviewHost.Content = _preview.View; _xaml = _preview.Xaml; _csharp = _preview.CSharp;
                if (_preview.View is IndustrialNotificationCenter center) center.WindowContext = DfuiNotifications.FindWindowContext(this);
                if (_preview.View is IndustrialLoginView login) login.BindAuthService(_services.GetRequiredService<IDfuiAuthService>());
                await _preview.InitializeAsync(selection.Token);
            }
            else CreateSupplement();
            if (selection.IsCancellationRequested || !ReferenceEquals(_selection, selection)) return;
            PreviewHost.IsEnabled = _state != "Disabled";
            if (_preview?.View is IndustrialRadialGauge gauge && _state is "Warning" or "Fault" or "NoValue")
            { _syncing = true; Value.Value = double.IsFinite(gauge.Value) ? gauge.Value : 0; _syncing = false; }
            UpdateGauge(); ShowCode();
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
        string body = _entry.Id switch
        {
            "metric" => "<c:IndustrialMetricCard Title=\"LINE-A\" Value=\"35\" Unit=\"MPa\"/>",
            "status" => "<c:IndustrialStatusBadge Label=\"LINE-A\" Status=\"Ready\"/>",
            "heading" => "<c:IndustrialSectionHeader Title=\"DFUI\" Code=\"SECTION / 01\"/>",
            "inputs" => "<StackPanel Spacing=\"12\"><TextBox Text=\"LINE-A\"/><NumberBox Value=\"35\"/><ToggleSwitch/><CheckBox Content=\"LINE-A\"/><ComboBox SelectedIndex=\"0\"><x:String>LINE-A</x:String><x:String>LINE-B</x:String></ComboBox></StackPanel>",
            "tabs" => "<TabView IsAddTabButtonVisible=\"False\"><TabViewItem Header=\"LINE-A\" IsClosable=\"False\"><TextBox Text=\"LINE-A\"/></TabViewItem><TabViewItem Header=\"LINE-B\" IsClosable=\"False\"><TextBox Text=\"LINE-B\"/></TabViewItem></TabView>",
            "feedback" => "<StackPanel Spacing=\"12\"><ProgressBar Value=\"65\"/><InfoBar IsOpen=\"True\" Title=\"DFUI\" Severity=\"Informational\"/></StackPanel>",
            "access" => "<Button x:Name=\"Protected\" Content=\"Parameters.Write\"/>",
            _ => "<TextBlock x:Name=\"Guide\" TextWrapping=\"Wrap\"/>"
        };
        _xaml = "<Grid xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:c=\"using:WinUI.DFUI.Controls\">\n" + body + "\n</Grid>";
        var root = (Grid)XamlReader.Load(_xaml); PreviewHost.Content = root;
        if (root.FindName("Protected") is Button protectedButton)
        { Access.SetRequiredRole(protectedButton, DfuiRole.Engineer); Access.SetRequiredPermission(protectedButton, "Parameters.Write"); }
        if (root.FindName("Guide") is TextBlock guide) guide.Text = _session.Get(_entry.Id == "getting-started" ? "GettingStartedGuide" : "ServiceGuide");
        _csharp = _entry.Id switch
        {
            "dialogs" => "var window = DfuiDialogs.FindWindowContext(this);\nvar result = await window.ShowAsync(new DfuiDialogRequest { Title = \"DFUI\" });",
            "reauth" => "var window = DfuiDialogs.FindWindowContext(this);\nvar result = await services.GetRequiredService<IDfuiReAuthService>().VerifyAsync(window.WindowId,\n    new() { Title = \"DFUI\", Action = \"Gallery.Review\", Target = \"Gallery\", RequiredRole = DfuiRole.Engineer });",
            "configuration" => "var store = services.GetRequiredService<IDfuiConfigStore>();\nvar snapshot = store.Snapshot;\n// Use UpdateAsync to persist changes.",
            "getting-started" => "dotnet new install WinUI.DFUI.Templates::2.0.0\ndotnet new dfui-app -n MyApp --with-sqlite --with-hmi\n// dfui-workbench is being added in stage 3; not yet available.",
            _ => "using Microsoft.UI.Xaml.Markup;\nusing WinUI.DFUI.Controls;\n\nvar sample = (Microsoft.UI.Xaml.FrameworkElement)XamlReader.Load(\n    \"\"\"\n" + _xaml + "\n\"\"\");"
        };
    }
    private void ShowCode() => _code.SetCode(_language == CodeLanguage.Xaml ? _xaml : _csharp, _language);
    private void UpdateGauge()
    {
        if (_preview?.View is not IndustrialRadialGauge gauge) return;
        if (_state is "Warning" or "Fault" or "NoValue") return;
        gauge.Value = Value.Value;
        string old = _xaml;
        _xaml = new System.Text.RegularExpressions.Regex(" Value=\"[^\"]*\"").Replace(_xaml, " Value=\"" + Value.Value.ToString(CultureInfo.InvariantCulture) + "\"", 1);
        _csharp = _csharp.Replace(old, _xaml, StringComparison.Ordinal);
    }
    private void OnState(object sender, SelectionChangedEventArgs args)
    { if (!_syncing && State.SelectedItem is ComboBoxItem { Tag: string state }) { _state = state; ShowPreview(); } }
    private void OnValue(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs args)
    { if (!_syncing)
        {
            _state = "Default";
            _syncing = true; State.SelectedIndex = 0; _syncing = false;
            UpdateGauge(); ShowCode();
        } }
    private async void OnRole(object sender, SelectionChangedEventArgs args)
    {
        if (_syncing || Role.SelectedIndex < 0) return;
        var auth = _services.GetRequiredService<IDfuiAuthService>();
        try
        {
            if (Role.SelectedIndex == 0) auth.SignOut();
            else await auth.SignInAsync(new(DfuiLoginKind.Password, new[] { "", "gallery-operator", "gallery-engineer", "gallery-admin" }[Role.SelectedIndex], "gallery"));
            _preview?.RefreshAccess();
        }
        catch (Exception error) { _logger.LogWarning(error, "Gallery role preview failed"); if (IsLoaded) Outcome.Text = _session.Get("Failed"); }
    }
    private void OnXaml(object sender, RoutedEventArgs args) { _language = CodeLanguage.Xaml; ShowCode(); }
    private void OnCSharp(object sender, RoutedEventArgs args) { _language = CodeLanguage.CSharp; ShowCode(); }
    private void OnCopy(object sender, RoutedEventArgs args)
    {
        try { Copy.Focus(FocusState.Programmatic); var data = new DataPackage(); data.SetText(_code.Source); Clipboard.SetContent(data); Copied.Text = _session.Get("Copied"); }
        catch (Exception error) { _logger.LogWarning(error, "Gallery clipboard failed"); Copied.Text = _session.Get("Failed"); }
    }
    private async void OnRun(object sender, RoutedEventArgs args)
    {
        if (_busy || _lifetime is not { } lifetime) return;
        _busy = true; Run.IsEnabled = false;
        try
        {
            var window = DfuiDialogs.FindWindowContext(this);
            if (_entry.Id == "navigation" && _session.Navigation is { } nav) await nav.NavigateAsync("home");
            else if (_entry.Id == "tasks")
            { _services.GetRequiredService<IDfuiTaskService>().Enqueue("gallery.task"); Outcome.Text = _session.Get("Confirmed"); }
            else if (_entry.Id == "notifications" && DfuiNotifications.FindWindowContext(this) is { } context)
                Outcome.Text = _services.GetRequiredService<IDfuiNotificationService>().Show(new() { Title = _session.Get(_entry.TitleKey), Message = _session.Get(_entry.DescriptionKey) }, context.WindowId).Status.ToString();
            else if (_entry.Id == "reauth" && window is not null)
            {
                var result = await _services.GetRequiredService<IDfuiReAuthService>().VerifyAsync(window.WindowId, new() { Title = _session.Get(_entry.TitleKey), Message = _session.Get("ReviewHint"), Action = "Gallery.Review", Target = "Gallery", RequiredRole = DfuiRole.Engineer }, lifetime.Token);
                if (!lifetime.IsCancellationRequested) Outcome.Text = $"{result.Status} / {result.Operator?.Account} / {result.Reviewer?.Account}";
            }
            else if (_entry.Id == "diagnostics" && window is not null)
            {
                var diagnosticsContext = new DfuiDiagnosticsContext { RasterizationScale = XamlRoot.RasterizationScale, IsHighContrast = new AccessibilitySettings().HighContrast };
                var picked = await window.PickAsync(new() { Kind = DfuiFilePickerKind.SaveFilePath, Extensions = [".zip"], SuggestedFileName = "dfui-gallery-support.zip", FileTypeDescription = "ZIP" }, lifetime.Token);
                if (picked.Status == DfuiDialogStatus.Accepted)
                {
                    DfuiDiagnosticsBundleResult? result = null;
                    await window.RunBusyAsync(new() { Title = _session.Get(_entry.TitleKey) }, async token => { result = await _services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(picked.Paths[0], diagnosticsContext, overwrite: true, cancellationToken: token).ConfigureAwait(false); }, lifetime.Token);
                    if (!lifetime.IsCancellationRequested && result is not null) Outcome.Text = _session.Get("Confirmed") + " / " + result.EntryCount;
                }
            }
            else if (_entry.Id == "configuration") Outcome.Text = _services.GetRequiredService<IDfuiConfigStore>().Snapshot.ThemeMode.ToString();
            else if (window is not null)
            {
                var result = await window.ShowAsync(new() { Title = _session.Get(_entry.TitleKey), Message = _session.Get(_entry.DescriptionKey) }, lifetime.Token);
                if (!lifetime.IsCancellationRequested) Outcome.Text = result.Status.ToString();
            }
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (Exception error) { _logger.LogWarning(error, "Gallery sample action failed: {Entry}", _entry.Id); if (!lifetime.IsCancellationRequested) Outcome.Text = _session.Get("Failed"); }
        finally { _busy = false; if (!lifetime.IsCancellationRequested) Run.IsEnabled = true; }
    }
    private void OnSizeChanged(object sender, SizeChangedEventArgs args)
    {
        bool compact = args.NewSize.Width < 820;
        Grid.SetColumn(PropertiesPanel, compact ? 0 : 1); Grid.SetRow(PropertiesPanel, compact ? 1 : 0);
        PropertiesColumn.Width = compact ? new GridLength(0) : new GridLength(280);
    }
    public void OnNavigatedTo(DfuiNavigationContext context) { _entry = GalleryCatalog.Find((string)context.Parameter!); if (IsLoaded) { Localize(); ShowPreview(); } }
    public void OnNavigatedFrom(DfuiNavigationContext context) { }
}
