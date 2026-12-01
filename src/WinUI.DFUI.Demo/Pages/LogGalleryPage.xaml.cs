using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Logging;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Logging;
using Windows.ApplicationModel.DataTransfer;
namespace WinUI.DFUI.Demo.Pages;
public sealed partial class LogGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private readonly ILogger<LogGalleryPage> _logger;
    private readonly DispatcherQueueTimer _timer;
    private IDfuiNavigationService? _navigation;
    private int _batch;
    public LogGalleryViewModel ViewModel { get; }
    public IRelayCommand<DfuiLogEntry> CopyCommand { get; }
    public LogGalleryPage(LogGalleryViewModel model, ILogger<LogGalleryPage> logger)
    {
        ViewModel = model; _logger = logger;
        CopyCommand = new RelayCommand<DfuiLogEntry>(Copy, entry => entry is not null);
        InitializeComponent();
        _timer = DispatcherQueue.CreateTimer(); _timer.Interval = TimeSpan.FromMilliseconds(250); _timer.Tick += (_, _) => ViewModel.Refresh();
        Loaded += (_, _) => { ViewModel.Refresh(); _timer.Start(); };
        Unloaded += (_, _) => _timer.Stop();
        _logger.LogInformation("LOG-READY 日志查看已注册；后台生产者使用 ILogger。");
    }
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    public void OnNavigatedTo(DfuiNavigationContext context) { _navigation = context.Navigation; BackButton.IsEnabled = _navigation.CanGoBack; }
    public void OnNavigatedFrom(DfuiNavigationContext context) { _navigation = null; _timer.Stop(); }
    public IndustrialViewState ToState(bool hasRows) => hasRows ? IndustrialViewState.Content : IndustrialViewState.Empty;
    private void OnAlarms(object sender, RoutedEventArgs args) => _ = _navigation?.NavigateAsync(WorkbenchRoutes.Alarms);
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private void Copy(DfuiLogEntry? entry)
    {
        if (entry is null) return;
        try { var data = new DataPackage(); data.SetText(entry.Detail); Clipboard.SetContent(data); Operation.Text = $"已复制日志 {entry.Sequence}。"; }
        catch (Exception error) { Operation.Text = "复制失败：" + error.Message; }
    }
    private async void OnBurst(object sender, RoutedEventArgs args)
    {
        int batch = ++_batch; BurstButton.IsEnabled = false; Operation.Text = "后台写入中…";
        try
        {
            await Task.Run(() => { for(int i=0;i<10000;i++) _logger.Log(i % 3 == 2 ? LogLevel.Error : i % 3 == 1 ? LogLevel.Warning : LogLevel.Information, new EventId(i), i % 128 == 0 ? new InvalidOperationException("模拟设备通信异常\n详情保留换行") : null, "LOG-{Index:D5} 设备周期 {Cycle}", i, i); });
            ViewModel.Refresh(); Operation.Text = $"后台写入完成：10000 条；批次 {batch}。";
        }
        catch (Exception error) { Operation.Text = "写入失败：" + error.Message; }
        finally { BurstButton.IsEnabled = true; }
    }
}
