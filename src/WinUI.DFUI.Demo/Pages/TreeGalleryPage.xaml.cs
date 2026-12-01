using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Hierarchy;
using WinUI.DFUI.Demo.Paging;
using WinUI.DFUI.Hosting;
namespace WinUI.DFUI.Demo.Pages;
public sealed partial class TreeGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    public HierarchyViewModel ViewModel { get; }
    public TreeGalleryPage(HierarchyViewModel model) { ViewModel = model; InitializeComponent(); }
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    public void OnNavigatedTo(DfuiNavigationContext context) { _navigation = context.Navigation; BackButton.IsEnabled = _navigation.CanGoBack; }
    public void OnNavigatedFrom(DfuiNavigationContext context) => _navigation = null;
    public IndustrialViewState ToViewState(DevicePageState state) => state switch
    { DevicePageState.Content => IndustrialViewState.Content, DevicePageState.Busy => IndustrialViewState.Busy, DevicePageState.Error => IndustrialViewState.Error, _ => IndustrialViewState.Empty };
    private void OnOpenForm(object sender, RoutedEventArgs args) => _ = _navigation?.NavigateAsync(WorkbenchRoutes.Form);
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private async void OnExpanding(object sender, TreeViewExpandingEventArgs args) { if (args.Item is HierarchyItem item) await ViewModel.ExpandAsync(item); }
    private void OnCollapsed(object sender, TreeViewCollapsedEventArgs args) { if (args.Item is HierarchyItem item) ViewModel.Collapse(item); }
    private async void OnFailDetail(object sender, RoutedEventArgs args) => await ViewModel.FailDetailAsync();
}
