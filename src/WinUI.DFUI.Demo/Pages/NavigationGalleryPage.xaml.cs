using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Demo.Pages;

public sealed partial class NavigationGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    public NavigationGalleryViewModel ViewModel { get; }
    public NavigationGalleryPage(NavigationGalleryViewModel model) { ViewModel = model; InitializeComponent(); }
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    public void OnNavigatedTo(DfuiNavigationContext context) { _navigation = context.Navigation; BackButton.IsEnabled = _navigation.CanGoBack; }
    public void OnNavigatedFrom(DfuiNavigationContext context) { Commands.IsOpen = false; _navigation = null; }
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private void OnAddTab(TabView sender, object args) => ViewModel.AddDocument();
    private void OnCloseTab(TabView sender, TabViewTabCloseRequestedEventArgs args)
    { if ((args.Item as NavigationDocument ?? args.Tab.DataContext as NavigationDocument) is { } document) ViewModel.CloseDocument(document); }
    private void OnPathClicked(BreadcrumbBar sender, BreadcrumbBarItemClickedEventArgs args) => ViewModel.NavigatePath(args.Index);
    private void OnResetPath(object sender, RoutedEventArgs args) => ViewModel.ResetPath();
    private void OnDynamicOverflow(CommandBar sender, DynamicOverflowItemsChangingEventArgs args)
    {
        bool overflow = args.Action == CommandBarDynamicOverflowAction.AddingToOverflow;
        foreach (var item in args.Items)
        {
            if (item is AppBarButton button) button.Style = (Style)Application.Current.Resources[overflow ? "DfAppBarButtonOverflow" : "DfAppBarButton"];
            else if (item is AppBarToggleButton toggle) toggle.Style = (Style)Application.Current.Resources[overflow ? "DfAppBarToggleButtonOverflow" : "DfAppBarToggleButton"];
        }
    }
}
