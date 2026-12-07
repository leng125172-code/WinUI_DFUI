using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

public sealed partial class PaginationGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    public PagedDevicesViewModel ViewModel { get; }
    public PaginationGalleryPage(PagedDevicesViewModel model) { ViewModel = model; InitializeComponent(); }
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    public void OnNavigatedTo(DfuiNavigationContext context) { _navigation = context.Navigation; BackButton.IsEnabled = _navigation.CanGoBack; }
    public void OnNavigatedFrom(DfuiNavigationContext context) => _navigation = null;
    public IndustrialViewState ToViewState(DevicePageState state) => state switch
    { DevicePageState.Content => IndustrialViewState.Content, DevicePageState.Busy => IndustrialViewState.Busy, DevicePageState.Error => IndustrialViewState.Error, _ => IndustrialViewState.Empty };
    private async void OnDataList(object sender, RoutedEventArgs args)
    { if (_navigation is not null) await _navigation.NavigateAsync(WorkbenchRoutes.DataList, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private async void OnFailure(object sender, RoutedEventArgs args) => await ViewModel.FailNextAsync();
    private async void OnEmpty(object sender, RoutedEventArgs args) => await ViewModel.SelectDataAsync(true);
    private async void OnRestore(object sender, RoutedEventArgs args) => await ViewModel.SelectDataAsync(false);
    private async void OnRace(object sender, RoutedEventArgs args) => await ViewModel.RaceAsync();
}
