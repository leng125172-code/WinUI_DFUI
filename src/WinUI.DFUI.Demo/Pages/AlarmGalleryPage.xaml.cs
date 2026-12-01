using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Alarms;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
namespace WinUI.DFUI.Demo.Pages;
public sealed partial class AlarmGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private readonly IDfuiAlarmService _alarms;
    private readonly IDfuiAuthService _auth;
    private readonly ILogger<AlarmGalleryPage> _logger;
    private readonly DispatcherQueueTimer _timer;
    private IDfuiNavigationService? _navigation;
    private long _sourceRevision;
    private int _batch;
    public AlarmGalleryViewModel ViewModel { get; }
    public IRelayCommand<DfuiAlarmOccurrence> AcknowledgeCommand { get; }
    public AlarmGalleryPage(AlarmGalleryViewModel model, IDfuiAlarmService alarms, IDfuiAuthService auth, ILogger<AlarmGalleryPage> logger)
    {
        ViewModel = model; _alarms = alarms; _auth = auth; _logger = logger;
        AcknowledgeCommand = new RelayCommand<DfuiAlarmOccurrence>(Acknowledge, CanAcknowledge);
        InitializeComponent();
        _timer = DispatcherQueue.CreateTimer(); _timer.Interval = TimeSpan.FromMilliseconds(250); _timer.Tick += (_, _) => { ViewModel.Refresh(); AcknowledgeCommand.NotifyCanExecuteChanged(); };
        Loaded += (_, _) => { ViewModel.Refresh(); _timer.Start(); };
        Unloaded += (_, _) => _timer.Stop();
    }
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    public void OnNavigatedTo(DfuiNavigationContext context) { _navigation = context.Navigation; BackButton.IsEnabled = _navigation.CanGoBack; }
    public void OnNavigatedFrom(DfuiNavigationContext context) { _navigation = null; _timer.Stop(); }
    public IndustrialViewState ToState(bool hasRows) => hasRows ? IndustrialViewState.Content : IndustrialViewState.Empty;
    private void OnTrends(object sender, RoutedEventArgs args) => _ = _navigation?.NavigateAsync(WorkbenchRoutes.Trends);
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private bool CanAcknowledge(DfuiAlarmOccurrence? entry) => entry is { IsAcknowledged: false } && _auth.IsAuthenticated && !_auth.IsLocked && _auth.CurrentSession is not null;
    private void Acknowledge(DfuiAlarmOccurrence? entry)
    {
        var session = _auth.CurrentSession;
        if (session is null || !CanAcknowledge(entry)) return;
        string actor = session.Account;
        var result = ViewModel.Acknowledge(entry!, actor);
        Operation.Text = result == DfuiAlarmAcknowledgeStatus.Acknowledged ? "已确认所选发生记录；设备状态保持原值。" : "确认结果：" + result;
        _logger.LogInformation("Operator {Account} acknowledged alarm occurrence {OccurrenceId}: {Result}", actor, entry!.Id, result);
        AcknowledgeCommand.NotifyCanExecuteChanged();
    }
    private DfuiAlarmUpdateStatus Set(string key, bool active) => _alarms.SetActive(key, active, Interlocked.Increment(ref _sourceRevision));
    private void OnRaise(object sender, RoutedEventArgs args) { var result = Set("ALM-0000", true); ViewModel.Refresh(); Operation.Text = "触发样例：" + result; }
    private void OnRecover(object sender, RoutedEventArgs args) { var result = Set("ALM-0000", false); ViewModel.Refresh(); Operation.Text = "恢复样例：" + result; }
    private void OnRecoverAll(object sender, RoutedEventArgs args) { for(int i=0;i<128;i++) Set($"ALM-{i:0000}", false); ViewModel.Refresh(); Operation.Text = "所有样例点位已恢复；未确认记录仍保留。"; }
    private async void OnFill(object sender, RoutedEventArgs args)
    {
        int batch = ++_batch; FillButton.IsEnabled = false; Operation.Text = "后台触发中…";
        try { await Task.Run(() => { for(int i=0;i<128;i++) Set($"ALM-{i:0000}", true); }); ViewModel.Refresh(); Operation.Text = $"后台触发完成：128 点；批次 {batch}。"; }
        catch (Exception error) { Operation.Text = "后台触发失败：" + error.Message; }
        finally { FillButton.IsEnabled = true; }
    }
}
