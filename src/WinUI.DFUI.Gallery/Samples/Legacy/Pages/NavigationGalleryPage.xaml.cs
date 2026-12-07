using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

public sealed partial class NavigationGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    public NavigationGalleryViewModel ViewModel { get; }
    private bool _observingOverflow;
    public NavigationGalleryPage(NavigationGalleryViewModel model)
    {
        ViewModel = model; InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }
    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (_observingOverflow) return;
        _observingOverflow = true;
        Commands.LayoutUpdated += OnCommandLayoutUpdated;
        OnCommandLayoutUpdated(null, null!);
    }
    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        Commands.LayoutUpdated -= OnCommandLayoutUpdated;
        _observingOverflow = false;
    }
    private void OnCommandLayoutUpdated(object? sender, object args)
    {
        // The native overflow getter changes without a dependency-property callback
        // on the pinned SDK. Read the settled layout and change only mismatched styles.
        foreach (var item in Commands.PrimaryCommands)
        {
            if (item is AppBarButton button) UpdateOverflowStyle(button, button.IsInOverflow ? "DfAppBarButtonOverflow" : "DfAppBarButton");
            else if (item is AppBarToggleButton toggle) UpdateOverflowStyle(toggle, toggle.IsInOverflow ? "DfAppBarToggleButtonOverflow" : "DfAppBarToggleButton");
        }
    }
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    public void OnNavigatedTo(DfuiNavigationContext context) { _navigation = context.Navigation; BackButton.IsEnabled = _navigation.CanGoBack; }
    public void OnNavigatedFrom(DfuiNavigationContext context) { Commands.IsOpen = false; _navigation = null; }
    private async void OnPagination(object sender, RoutedEventArgs args)
    { if (_navigation is not null) await _navigation.NavigateAsync(WorkbenchRoutes.Pagination, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private void OnAddTab(TabView sender, object args) => ViewModel.AddDocument();
    private void OnCloseTab(TabView sender, TabViewTabCloseRequestedEventArgs args)
    { if ((args.Item as NavigationDocument ?? args.Tab.DataContext as NavigationDocument) is { } document) ViewModel.CloseDocument(document); }
    private void OnPathClicked(BreadcrumbBar sender, BreadcrumbBarItemClickedEventArgs args) => ViewModel.NavigatePath(args.Index);
    private void OnResetPath(object sender, RoutedEventArgs args) => ViewModel.ResetPath();
    private static void UpdateOverflowStyle(Control control, string key)
    {
        var style = (Style)Application.Current.Resources[key];
        if (!ReferenceEquals(control.Style, style)) control.Style = style;
    }
}
