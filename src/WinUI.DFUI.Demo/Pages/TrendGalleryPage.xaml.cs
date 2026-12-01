using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Trends;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Trends;
namespace WinUI.DFUI.Demo.Pages;
public sealed partial class TrendGalleryPage:Page,IWorkbenchPage,IDfuiNavigationAware
{
    private readonly IDfuiTrendStore _store;private readonly DispatcherQueueTimer _timer;private IDfuiNavigationService? _navigation;private DateTimeOffset? _next;private int _batch;
    public TrendGalleryViewModel ViewModel{get;}
    public TrendGalleryPage(TrendGalleryViewModel model,IDfuiTrendStore store,IDfuiThemeService theme)
    {
        ViewModel=model;_store=store;InitializeComponent();theme.RegisterElement(this);_timer=DispatcherQueue.CreateTimer();_timer.Interval=TimeSpan.FromMilliseconds(250);_timer.Tick+=(_,_)=>ViewModel.Refresh();Loaded+=(_,_)=>{ViewModel.Refresh();_timer.Start();};Unloaded+=(_,_)=>_timer.Stop();
    }
    public void SetViewportWidth(double width)=>GalleryWrap.Padding=IWorkbenchPage.PaddingFor(width);
    public void OnNavigatedTo(DfuiNavigationContext context){_navigation=context.Navigation;BackButton.IsEnabled=_navigation.CanGoBack;}
    public void OnNavigatedFrom(DfuiNavigationContext context){_navigation=null;_timer.Stop();}
    public IndustrialViewState ToState(bool hasSamples)=>hasSamples?IndustrialViewState.Content:IndustrialViewState.Empty;
    private async void OnParameters(object sender,RoutedEventArgs args){if(_navigation is {} navigation)await navigation.NavigateAsync(WorkbenchRoutes.Parameters);}
    private void OnBack(object sender,RoutedEventArgs args)=>_navigation?.GoBack();
    private async void OnSeed(object sender,RoutedEventArgs args)
    {
        int batch=++_batch;SeedButton.IsEnabled=GapButton.IsEnabled=SampleButton.IsEnabled=false;ViewModel.SeriesSelection=0;Operation.Text="后台注入中…";
        try{var start=_next??DateTimeOffset.UtcNow.AddMinutes(-4);await Task.Run(()=>{for(int i=0;i<10000;i++)_store.Write("wave",start.AddMilliseconds(i*20),i%997==0?null:i==4999?-1000:i==5000?1000:50+20*Math.Sin(i*.02));});_next=start.AddMilliseconds(200000);ViewModel.Refresh();Operation.Text=$"注入完成：10000 点；批次 {batch}。";}
        catch(Exception error){Operation.Text="注入失败："+error.Message;}
        finally{SeedButton.IsEnabled=GapButton.IsEnabled=SampleButton.IsEnabled=true;}
    }
    private void Append(double? value){var now=_next??DateTimeOffset.UtcNow;var result=_store.Write("wave",now,value);_next=now.AddMilliseconds(20);ViewModel.Refresh();Operation.Text=(value.HasValue?"追加采样：":"写入缺口：")+result;}
    private void OnGap(object sender,RoutedEventArgs args)=>Append(null);
    private void OnSample(object sender,RoutedEventArgs args)=>Append(42);
}
