// ============================================================================
// 文件名称 / File Name   : IndustrialLogView.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 LogView 的日志记录与显示。
//                          Coordinates log capture and display for LogView in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 LogView。
//                          Map view data and interaction results to LogView.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Logging;
namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 LogView 的日志记录与显示。
/// <para>Native virtualizing log list and selectable detail text. The application owns collection, filters and clipboard access.</para>
/// </summary>
public class IndustrialLogView : IndustrialDataList
{
    /// <summary>
    /// CopyCommand 的元数据默认值为 <c>null</c>，有效值变化时调用 OnChanged。
    /// <para>CopyCommand defaults to <c>null</c> in metadata. Effective changes invoke OnChanged.</para>
    /// </summary>
    public static readonly DependencyProperty CopyCommandProperty = DependencyProperty.Register(nameof(CopyCommand), typeof(object), typeof(IndustrialLogView), new PropertyMetadata(null, OnChanged));
    /// <summary>
    /// 供 IndustrialLogView 的绑定和样式定位 DetailText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLogView.DetailText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty DetailTextProperty = DependencyProperty.Register(nameof(DetailText), typeof(string), typeof(IndustrialLogView), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialLogView 的绑定和样式定位 CopyLabel 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLogView.CopyLabel. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty CopyLabelProperty = DependencyProperty.Register(nameof(CopyLabel), typeof(string), typeof(IndustrialLogView), new PropertyMetadata(""));
    private readonly RelayCommand _copy;
    private ICommand? _observed;
    private Button? _button;
    private TextBox? _detail;
    private bool _attached;
    /// <summary>
    /// 建立 IndustrialLogView 的初始状态，供日志记录与显示使用。
    /// <para>Prepares the initial IndustrialLogView state for log capture and display.</para>
    /// </summary>
    public IndustrialLogView()
    {
        DefaultStyleKey = typeof(IndustrialLogView);
        _copy = new(() => { if (CanCopy()) CopyCommand!.Execute(SelectedItem); }, CanCopy);
        RegisterPropertyChangedCallback(SelectedItemProperty, (_, _) => Refresh());
        RegisterPropertyChangedCallback(StateProperty, (_, _) => Refresh());
        Loaded += (_, _) => { _attached = true; Refresh(); };
        Unloaded += (_, _) => { _attached = false; Refresh(); };
        IsEnabledChanged += (_, _) => Refresh();
        SetValue(CopyLabelProperty, ControlsText.Get("LogCopy"));
    }
    /// <summary>
    /// 将 Copy 交给绑定命令，触发前应检查能否执行。
    /// <para>Delegates copy to a bound command subject to execution availability.</para>
    /// </summary>
    public ICommand? CopyCommand { get => (ICommand?)GetValue(CopyCommandProperty); set => SetValue(CopyCommandProperty, value); }
    /// <summary>
    /// 呈现 IndustrialLogView 的 Detail Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialLogView detail text.</para>
    /// </summary>
    public string DetailText => (string)GetValue(DetailTextProperty);
    /// <summary>
    /// 呈现 IndustrialLogView 的 Copy Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialLogView copy label.</para>
    /// </summary>
    public string CopyLabel => (string)GetValue(CopyLabelProperty);
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        var oldButton = _button; var oldDetail = _detail;
        base.OnApplyTemplate(); _button = GetTemplateChild("PART_Copy") as Button; _detail = GetTemplateChild("PART_Detail") as TextBox;
        if (oldButton is not null && !ReferenceEquals(oldButton, _button)) { oldButton.ClearValue(Button.CommandProperty); oldButton.IsEnabled = false; }
        if (oldDetail is not null && !ReferenceEquals(oldDetail, _detail)) oldDetail.ClearValue(TextBox.TextProperty);
        if (_button is not null) _button.Command = _copy;
        Refresh();
    }
    private bool CanCopy() => _attached && IsLoaded && IsEnabled && State == IndustrialViewState.Content && SelectedItem is DfuiLogEntry entry && CopyCommand is { } command && command.CanExecute(entry);
    private static void OnChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((IndustrialLogView)owner).Refresh();
    private void OnCanExecuteChanged(object? sender, EventArgs args) => Refresh();
    private void Refresh()
    {
        var command = _attached ? CopyCommand : null;
        if (!ReferenceEquals(command, _observed))
        { if (_observed is not null) _observed.CanExecuteChanged -= OnCanExecuteChanged; _observed = command; if (_observed is not null) _observed.CanExecuteChanged += OnCanExecuteChanged; }
        SetValue(DetailTextProperty, SelectedItem is DfuiLogEntry entry ? entry.Detail : "");
        _copy?.NotifyCanExecuteChanged();
    }
}
