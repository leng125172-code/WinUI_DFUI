using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Gallery.Models;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Pages;

public sealed partial class GalleryHomePage : Page, IDfuiNavigationAware
{
    private readonly GallerySession _session;
    private string? _category;
    public GalleryHomePage(GallerySession session)
    {
        _session = session; InitializeComponent();
        Loaded += (_, _) => { _session.LanguageChanged += OnLanguage; Render(); };
        Unloaded += (_, _) => _session.LanguageChanged -= OnLanguage;
    }
    private void OnLanguage(object? sender, EventArgs args) => Render();
    private void Render()
    {
        Heading.Title = _session.Get(_category is null ? "Home" : "Category_" + _category);
        Heading.Subtitle = _session.Get("Intro"); Intro.Text = _session.Get("Intro");
        GettingStarted.Content = _session.Get("Sample_getting-started");
        Cards.ItemsSource = GalleryCatalog.Search(null, _category, GallerySession.SearchText).Select(e => new GalleryTile(e, _session)).ToArray();
    }
    private async void OnCard(object sender, ItemClickEventArgs args)
    {
        if (args.ClickedItem is GalleryTile item && _session.Navigation is { } nav)
        {
            var entry = GalleryCatalog.Find(item.Id);
            await nav.NavigateAsync(entry.Route, entry.Route == "sample" ? entry.Id : null);
        }
    }
    private async void OnGettingStarted(object sender, RoutedEventArgs args)
    { if (_session.Navigation is { } nav) await nav.NavigateAsync("sample", "getting-started"); }
    public void OnNavigatedTo(DfuiNavigationContext context) { _category = context.Parameter as string; if (IsLoaded) Render(); }
    public void OnNavigatedFrom(DfuiNavigationContext context) { }
}
