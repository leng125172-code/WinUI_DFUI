using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Demo.Localization;
using Microsoft.Extensions.Logging;

namespace WinUI.DFUI.Demo;

public sealed partial class MainWindow
{
    private readonly HashSet<Guid> _silencedAlarms = [];
    private RelayCommand<DfuiAlarmOccurrence>? _bannerAcknowledge, _bannerSilence;
    private void InitializeAlarmBanner(IDfuiAlarmService service)
    {
        _bannerAcknowledge = new(row =>
        {
            if (row is null || !CanOperateAlarm(row)) return;
            var result = service.Acknowledge(row.Id, _authService.CurrentSession!.Account);
            _logger.LogInformation("Operator {Account} acknowledged banner occurrence {OccurrenceId}: {Result}", _authService.CurrentSession.Account, row.Id, result);
            RefreshAlarmCommands();
        }, row => CanOperateAlarm(row) && row is { IsAcknowledged: false });
        _bannerSilence = new(row =>
        {
            if (row is null || !CanOperateAlarm(row)) return;
            // This demo models an audible-output request only; it never changes device or acknowledgment state.
            var snapshot = service.Read();
            if (snapshot.Entries.Any(current => current.Id == row.Id && !current.IsClosed))
            {
                var outstanding = snapshot.Entries.Where(current => !current.IsClosed).Select(current => current.Id).ToHashSet();
                _silencedAlarms.RemoveWhere(id => !outstanding.Contains(id));
                _silencedAlarms.Add(row.Id);
                AlarmBannerOperation.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, DemoText.Get("AlarmBannerSilenced"), row.Definition.Key, row.Id);
                _logger.LogInformation("Operator {Account} silenced simulated output for occurrence {OccurrenceId}", _authService.CurrentSession!.Account, row.Id);
            }
            RefreshAlarmCommands();
        }, row => CanOperateAlarm(row) && row is not null && !_silencedAlarms.Contains(row.Id));
        WorkbenchAlarmBanner.AlarmService = service;
        WorkbenchAlarmBanner.AcknowledgeCommand = _bannerAcknowledge;
        WorkbenchAlarmBanner.SilenceCommand = _bannerSilence;
    }
    private bool CanOperateAlarm(DfuiAlarmOccurrence? row) => row is not null && _authService.IsAuthenticated && !_authService.IsLocked && _authService.CurrentSession is not null;
    private void RefreshAlarmCommands() { _bannerAcknowledge?.NotifyCanExecuteChanged(); _bannerSilence?.NotifyCanExecuteChanged(); }
    private void ReleaseAlarmBanner()
    {
        WorkbenchAlarmBanner.AlarmService = null;
        WorkbenchAlarmBanner.AcknowledgeCommand = null;
        WorkbenchAlarmBanner.SilenceCommand = null;
        _silencedAlarms.Clear();
    }
}
