using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Demo.Pages;

public sealed partial class NavigationGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    public NavigationGalleryViewModel ViewModel { get; }
    private readonly List<(DependencyObject Owner, DependencyProperty Property, long Token)> _overflowCallbacks = [];
    public NavigationGalleryPage(NavigationGalleryViewModel model)
    {
        ViewModel = model; InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }
    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (_overflowCallbacks.Count != 0) return;
        foreach (var item in Commands.PrimaryCommands)
        {
            DependencyObject? owner = item as DependencyObject;
            var property = item is AppBarButton ? AppBarButton.IsInOverflowProperty
                : item is AppBarToggleButton ? AppBarToggleButton.IsInOverflowProperty : null;
            if (owner is null || property is null) continue;
            _overflowCallbacks.Add((owner, property, owner.RegisterPropertyChangedCallback(property, UpdateOverflowStyle)));
            UpdateOverflowStyle(owner, property);
        }
    }
    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        foreach (var registration in _overflowCallbacks) registration.Owner.UnregisterPropertyChangedCallback(registration.Property, registration.Token);
        _overflowCallbacks.Clear();
    }
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    public void OnNavigatedTo(DfuiNavigationContext context) { _navigation = context.Navigation; BackButton.IsEnabled = _navigation.CanGoBack; }
    public void OnNavigatedFrom(DfuiNavigationContext context) { Commands.IsOpen = false; _navigation = null; }
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private void OnAddTab(TabView sender, object args) => ViewModel.AddDocument();
    private void OnCloseTab(TabView sender, TabViewTabCloseRequestedEventArgs args)
    { if ((args.Item as NavigationDocument ?? args.Tab.DataContext as NavigationDocument) is { } document) ViewModel.CloseDocument(document); }
    private void OnPathClicked(BreadcrumbBar sender, BreadcrumbBarItemClickedEventArgs args) => ViewModel.NavigatePath(args.Index);
    private void OnResetPath(object sender, RoutedEventArgs args) => ViewModel.ResetPath();
    private static void UpdateOverflowStyle(DependencyObject owner, DependencyProperty property)
    {
        if (owner is AppBarButton button) button.Style = (Style)Application.Current.Resources[button.IsInOverflow ? "DfAppBarButtonOverflow" : "DfAppBarButton"];
        else if (owner is AppBarToggleButton toggle) toggle.Style = (Style)Application.Current.Resources[toggle.IsInOverflow ? "DfAppBarToggleButtonOverflow" : "DfAppBarToggleButton"];
    }
}
