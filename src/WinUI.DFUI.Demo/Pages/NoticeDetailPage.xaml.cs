using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Demo.Pages;

public sealed partial class NoticeDetailPage : Page, IDfuiNavigationAware, IWorkbenchPage
{
    private IDfuiNavigationService? _navigation;

    public NoticeDetailPage() => InitializeComponent();

    public void SetViewportWidth(double width) => DetailWrap.Padding = IWorkbenchPage.PaddingFor(width);

    public void OnNavigatedTo(DfuiNavigationContext context)
    {
        _navigation = context.Navigation;
        BackButton.IsEnabled = _navigation.CanGoBack;
        WorkbenchFocus.Restore(this, BackButton);
    }

    public void OnNavigatedFrom(DfuiNavigationContext context) => _navigation = null;

    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
}
