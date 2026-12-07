using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Localization;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

public sealed partial class WorkspaceGalleryPage : Page, IDfuiNavigationAware
{
    private readonly IndustrialWorkspaceModel _model = new();
    private readonly IndustrialWorkspaceDocument[] _documents;
    private readonly WorkspaceGalleryPersistence _persistence;
    private readonly ILogger<WorkspaceGalleryPage> _logger;
    private IDfuiNavigationService? _navigation;
    private Task? _initialization;
    private bool _persist;
    private string _status = LegacyText.Get("WorkspaceLoading");
    public WorkspaceGalleryPage(WorkspaceGalleryPersistence persistence, ILogger<WorkspaceGalleryPage> logger)
    {
        _persistence = persistence; _logger = logger;
        InitializeComponent(); IsEnabled = false;
        _documents = new[] { "Overview", "DeviceA", "DeviceB", "Notes" }.Select(id => new IndustrialWorkspaceDocument(id, LegacyText.Get("Workspace" + id), new WorkspaceDocumentDetails(id, LegacyText.Get("Workspace" + id), LegacyText.Get("WorkspaceDocumentHint")), canClose: id != "Overview")).ToArray();
        Workspace.Model = _model; Defaults();
        _model.Changed += (_, _) => { if (_persist) _persistence.TryQueueSave(_model.CaptureLayout()); };
        Loaded += OnLoaded;
    }
    private async void OnLoaded(object sender, RoutedEventArgs args)
    { _initialization ??= InitializeAsync(); await _initialization; if (IsLoaded) { Status.Text = _status; IsEnabled = true; } }
    private async Task InitializeAsync()
    {
        try
        {
            var saved = await _persistence.LoadAsync();
            if (saved is not null && !_model.TryRestoreLayout(saved, _documents)) throw new InvalidDataException("Unsupported workspace layout.");
            _persist = true; _status = LegacyText.Get("WorkspacePersistenceReady");
        }
        catch (Exception error) when (error is IOException or InvalidDataException or OperationCanceledException)
        { _persist = false; _status = LegacyText.Get("WorkspacePersistenceError"); _logger.LogWarning(error, "Workspace gallery layout was preserved after a load failure"); }
    }
    private void Defaults()
    {
        var layout = new IndustrialWorkspaceLayout { IsSplit = true, ActivePane = IndustrialWorkspacePane.Primary, PrimarySelectedId = "DeviceA", SecondarySelectedId = "DeviceB", Documents = new[] { new IndustrialWorkspacePlacement { Id = "Overview", IsPinned = true }, new IndustrialWorkspacePlacement { Id = "DeviceA" }, new IndustrialWorkspacePlacement { Id = "DeviceB", Pane = IndustrialWorkspacePane.Secondary } } };
        _model.TryRestoreLayout(layout, _documents);
    }
    private void OnOpen(object sender, RoutedEventArgs args)
    { if (sender is Button { Tag: string id } && _documents.FirstOrDefault(d => d.Id == id) is { } doc) _model.Open(doc, _model.ActivePane); }
    private void OnReset(object sender, RoutedEventArgs args) => Defaults();
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    public void OnNavigatedTo(DfuiNavigationContext context) => _navigation = context.Navigation;
    public void OnNavigatedFrom(DfuiNavigationContext context) => _navigation = null;
}

[Microsoft.UI.Xaml.Data.Bindable]
public sealed class WorkspaceDocumentDetails(string id, string title, string hint) : ObservableObject
{
    private string _notes = "";
    public string Id { get; } = id;
    public string Title { get; } = title;
    public string Hint { get; } = hint;
    public string Notes { get => _notes; set => SetProperty(ref _notes, value); }
}
