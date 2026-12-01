using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Demo.Pages;

public sealed partial class NoticesPage : Page, IDfuiNavigationAware, IWorkbenchPage
{
    private DfuiNavigationContext? _route;
    private Control? _returnFocus;
    private double _returnOffset;

    public NoticesPage() => InitializeComponent();

    public void SetViewportWidth(double width) => NoticesWrap.Padding = IWorkbenchPage.PaddingFor(width);
    public void FocusCategory() => WorkbenchFocus.Restore(this, CategoryFilter);

    public void OnNavigatedTo(DfuiNavigationContext context)
    {
        _route = context;
        if (context.Mode == NavigationMode.Back)
        {
            var focus = _returnFocus ?? CategoryFilter;
            DispatcherQueue.TryEnqueue(() =>
            {
                if (!ReferenceEquals(_route, context) || !IsLoaded)
                    return;
                NoticesScroll.UpdateLayout();
                NoticesScroll.ChangeView(null, _returnOffset, null, disableAnimation: true);
                focus.Focus(FocusState.Programmatic);
            });
        }
        _returnFocus = null;
    }

    public void OnNavigatedFrom(DfuiNavigationContext context) => _route = null;

    private void OnCategoryChanged(object sender, SelectionChangedEventArgs args) =>
        NoticesScroll?.ChangeView(null, 0, null, disableAnimation: true);

    private async void OnNoticeClicked(object sender, ItemClickEventArgs args)
    {
        if (_route is not { } route || args.ClickedItem is not Notice notice)
            return;
        _returnFocus = FocusManager.GetFocusedElement(XamlRoot) as Control;
        _returnOffset = NoticesScroll.VerticalOffset;
        await route.Navigation.NavigateAsync(WorkbenchRoutes.Detail, notice.Id, new(SelectionKey: route.SelectionKey));
    }
}
