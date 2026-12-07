using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Parameters;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;
public sealed partial class ParameterGalleryPage:Page,IWorkbenchPage,IDfuiNavigationAware
{
    private readonly DispatcherQueueTimer _timer;
    private IDfuiNavigationService? _navigation;
    public ParameterGalleryViewModel ViewModel{get;}
    public ParameterGalleryPage(ParameterGalleryViewModel model,IDfuiThemeService theme)
    {
        ViewModel=model;InitializeComponent();theme.RegisterElement(this);_timer=DispatcherQueue.CreateTimer();_timer.Interval=TimeSpan.FromMilliseconds(300);_timer.Tick+=(_,_)=>ViewModel.Session.RefreshAccess();
        Loaded+=(_,_)=>_timer.Start();Unloaded+=(_,_)=>_timer.Stop();
    }
    public void SetViewportWidth(double width)=>GalleryWrap.Padding=IWorkbenchPage.PaddingFor(width);
    public void OnNavigatedTo(DfuiNavigationContext context){_navigation=context.Navigation;BackButton.IsEnabled=_navigation.CanGoBack;}
    public void OnNavigatedFrom(DfuiNavigationContext context){_navigation=null;_timer.Stop();}
    private void OnBack(object sender,RoutedEventArgs args)=>_navigation?.GoBack();
}
