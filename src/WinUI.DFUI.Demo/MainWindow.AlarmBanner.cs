// ============================================================================
// 文件名称 / File Name   : MainWindow.AlarmBanner.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Demo 中组织 MainWindow.AlarmBanner 的报警列表和确认状态。
//                          Coordinates alarm display and acknowledgement for MainWindow.AlarmBanner in Demo.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 MainWindow.AlarmBanner。
//                          Map view data and interaction results to MainWindow.AlarmBanner.
// 关键约束 / Constraints : 报警切换时按报警标识关联操作，避免将确认发给另一条记录。
//                          Match actions by alarm identity so a selection change cannot redirect an acknowledgement.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Demo.Localization;
using Microsoft.Extensions.Logging;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 在 Demo 中组织 MainWindow.AlarmBanner 的报警列表和确认状态。
/// <para>Coordinates alarm display and acknowledgement for MainWindow.AlarmBanner in Demo.</para>
/// </summary>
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
