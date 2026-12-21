// ============================================================================
// 文件名称 / File Name   : IndustrialAlarmList.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 AlarmList 的报警列表和确认状态。
//                          Coordinates alarm display and acknowledgement for AlarmList in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 AlarmList。
//                          Map view data and interaction results to AlarmList.
// 关键约束 / Constraints : 报警切换时按报警标识关联操作，避免将确认发给另一条记录。
//                          Match actions by alarm identity so a selection change cannot redirect an acknowledgement.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Alarms;
namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 AlarmList 的报警列表和确认状态。
/// <para>Native virtualizing alarm list with details and explicit application-owned acknowledgment.</para>
/// </summary>
public class IndustrialAlarmList : IndustrialDataList
{
    /// <summary>
    /// AcknowledgeCommand 的元数据默认值为 <c>null</c>，有效值变化时调用 OnChanged。
    /// <para>AcknowledgeCommand defaults to <c>null</c> in metadata. Effective changes invoke OnChanged.</para>
    /// </summary>
    public static readonly DependencyProperty AcknowledgeCommandProperty = DependencyProperty.Register(nameof(AcknowledgeCommand), typeof(object), typeof(IndustrialAlarmList), new PropertyMetadata(null, OnChanged));
    /// <summary>
    /// 供 IndustrialAlarmList 的绑定和样式定位 DetailText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialAlarmList.DetailText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty DetailTextProperty = DependencyProperty.Register(nameof(DetailText), typeof(string), typeof(IndustrialAlarmList), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialAlarmList 的绑定和样式定位 AcknowledgeLabel 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialAlarmList.AcknowledgeLabel. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty AcknowledgeLabelProperty = DependencyProperty.Register(nameof(AcknowledgeLabel), typeof(string), typeof(IndustrialAlarmList), new PropertyMetadata(""));
    private readonly RelayCommand _acknowledge;
    private ICommand? _observed;
    private Button? _button;
    private TextBox? _detail;
    private bool _attached;
    /// <summary>
    /// 建立 IndustrialAlarmList 的初始状态，供报警列表和确认状态使用。
    /// <para>Prepares the initial IndustrialAlarmList state for alarm display and acknowledgement.</para>
    /// </summary>
    public IndustrialAlarmList()
    {
        DefaultStyleKey = typeof(IndustrialAlarmList);
        _acknowledge = new(() => { if (CanAcknowledge()) AcknowledgeCommand!.Execute(SelectedItem); }, CanAcknowledge);
        RegisterPropertyChangedCallback(SelectedItemProperty, (_, _) => Refresh());
        RegisterPropertyChangedCallback(StateProperty, (_, _) => Refresh());
        Loaded += (_, _) => { _attached = true; Refresh(); };
        Unloaded += (_, _) => { _attached = false; Refresh(); };
        IsEnabledChanged += (_, _) => Refresh();
        SetValue(AcknowledgeLabelProperty, ControlsText.Get("AlarmAcknowledge"));
    }
    /// <summary>
    /// 针对当前报警发起确认，不等同于清除故障。
    /// <para>Acknowledges the current alarm without clearing the underlying fault.</para>
    /// </summary>
    public ICommand? AcknowledgeCommand { get => (ICommand?)GetValue(AcknowledgeCommandProperty); set => SetValue(AcknowledgeCommandProperty, value); }
    /// <summary>
    /// 呈现 IndustrialAlarmList 的 Detail Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialAlarmList detail text.</para>
    /// </summary>
    public string DetailText => (string)GetValue(DetailTextProperty);
    /// <summary>
    /// 呈现 IndustrialAlarmList 的 Acknowledge Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialAlarmList acknowledge label.</para>
    /// </summary>
    public string AcknowledgeLabel => (string)GetValue(AcknowledgeLabelProperty);
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        var oldButton = _button; var oldDetail = _detail;
        base.OnApplyTemplate(); _button = GetTemplateChild("PART_Acknowledge") as Button; _detail = GetTemplateChild("PART_Detail") as TextBox;
        if (oldButton is not null && !ReferenceEquals(oldButton, _button)) { oldButton.ClearValue(Button.CommandProperty); oldButton.IsEnabled = false; }
        if (oldDetail is not null && !ReferenceEquals(oldDetail, _detail)) oldDetail.ClearValue(TextBox.TextProperty);
        if (_button is not null) _button.Command = _acknowledge;
        Refresh();
    }
    private bool CanAcknowledge() => _attached && IsLoaded && IsEnabled && State == IndustrialViewState.Content && SelectedItem is DfuiAlarmOccurrence { IsAcknowledged: false } entry && AcknowledgeCommand is { } command && command.CanExecute(entry);
    private static void OnChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((IndustrialAlarmList)owner).Refresh();
    private void OnCanExecuteChanged(object? sender, EventArgs args) => Refresh();
    private void Refresh()
    {
        var command = _attached ? AcknowledgeCommand : null;
        if (!ReferenceEquals(command, _observed))
        { if (_observed is not null) _observed.CanExecuteChanged -= OnCanExecuteChanged; _observed = command; if (_observed is not null) _observed.CanExecuteChanged += OnCanExecuteChanged; }
        SetValue(DetailTextProperty, SelectedItem is DfuiAlarmOccurrence entry ? entry.Detail : "");
        _acknowledge?.NotifyCanExecuteChanged();
    }
}
