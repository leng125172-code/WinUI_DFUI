using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

public sealed partial class FeedbackGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    public void OnNavigatedTo(DfuiNavigationContext context) => _navigation = context.Navigation;
    public void OnNavigatedFrom(DfuiNavigationContext context) => _navigation = null;
    private async void OnOpenPopups(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.Popups, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenNavigation(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.Navigation, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenInteractions(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.Interactions, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenConfirmation(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.Confirmation, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenNumPad(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.NumPad, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenHmi(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.Hmi, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenLedMatrix(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.LedMatrix, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenSteps(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.Steps, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenWorkspace(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.Workspace, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    public FeedbackGalleryPage() => InitializeComponent();
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    private void OnRestoreNotices(object sender, RoutedEventArgs args)
    { Information.IsOpen = Success.IsOpen = Warning.IsOpen = Error.IsOpen = true; }
    private void OnSelectState(object sender, RoutedEventArgs args)
    {
        if (DataContext is FeedbackGalleryViewModel model && sender is Button { Tag: string text }
            && Enum.TryParse<IndustrialViewState>(text, out var state)) model.Select(state);
    }
}
