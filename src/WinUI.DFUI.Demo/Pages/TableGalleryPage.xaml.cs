using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Paging;
using WinUI.DFUI.Hosting;
namespace WinUI.DFUI.Demo.Pages;
public sealed partial class TableGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    public TableGalleryViewModel ViewModel { get; }
    public TableGalleryPage(TableGalleryViewModel model) { ViewModel = model; InitializeComponent(); }
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    public void OnNavigatedTo(DfuiNavigationContext context) { _navigation = context.Navigation; BackButton.IsEnabled = _navigation.CanGoBack; }
    public void OnNavigatedFrom(DfuiNavigationContext context) => _navigation = null;
    public IndustrialViewState ToViewState(DevicePageState state) => state switch { DevicePageState.Content => IndustrialViewState.Content, DevicePageState.Busy => IndustrialViewState.Busy, DevicePageState.Error => IndustrialViewState.Error, _ => IndustrialViewState.Empty };
    private void OnLogs(object sender, RoutedEventArgs args) => _ = _navigation?.NavigateAsync(WorkbenchRoutes.Logs);
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private async void OnSort(object sender, IndustrialTableSortRequest request) => await ViewModel.Data.ChangeColumnSortAsync(request.Key, request.Descending);
    private async void OnFailure(object sender, RoutedEventArgs args) => await ViewModel.Data.LoadAsync(ViewModel.Data.PageIndex, true);
}
