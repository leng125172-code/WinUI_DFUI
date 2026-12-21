// ============================================================================
// 文件名称 / File Name   : App.AlarmChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 AlarmChecks.cs / Renamed from AlarmChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查告警列表的呈现和交互。
//                          Checks alarm list rendering and interaction in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对报警列表和确认状态。
//                          Checks alarm display and acknowledgement using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Alarms;
using Windows.UI.ViewManagement;
namespace WinUI.DFUI.PackageSmoke;
/// <summary>
/// 在 AlarmChecks 中隔离 App 的报警列表和确认状态。
/// <para>Isolates alarm display and acknowledgement for App within AlarmChecks.</para>
/// </summary>
public partial class App
{
    private void LaunchAlarms(string report)
    {
        _lifecycle.InitializeResources(this); var root = new StackPanel { Width = 640, Spacing = 8 }; var title = new TextBlock { Text = "Alarm checks running" }; root.Children.Add(title);
        var window = new Window { Title = "DFUI Alarms Package Smoke", Content = new ScrollViewer { Content = root, Padding = new Thickness(20) } };
        PrepareSystemAcceptance(window);
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try { var result = await VerifyAlarms(root, token); title.Text = "ALARMS PASSED"; WriteReport(report, new { Result = "PASS", Checks = result.Checks, SourceItems = 10000, InitialRealizedContainers = result.Realized, RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast }); }
            catch (Exception error) { title.Text = "ALARMS FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<(string[] Checks, int Realized)> VerifyAlarms(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>(); void Mark(string text) { checks.Add(text); WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "alarms-progress.json"), checks.ToArray()); }
        using var provider = new ServiceCollection().AddDfuiAlarms(options => { options.Capacity = 10000; for(int i=0;i<10000;i++) options.Definitions.Add(new($"ALM-{i:00000}", $"ALM-{i:00000} device alarm", "Device alarms")); }).BuildServiceProvider();
        var service = provider.GetRequiredService<IDfuiAlarmService>();
        for(int i=0;i<10000;i++) service.SetActive($"ALM-{i:00000}", true, 1);
        var model = new AlarmSmokeModel { Rows = service.Read().Entries }; var command = new AlarmSmokeCommand();
        var alarms = new IndustrialAlarmList { Height = 580, AcknowledgeCommand = command, Header = new TextBlock { Text = "Alarm header slot" }, Footer = new TextBlock { Text = "Alarm footer slot" } };
        alarms.SetBinding(IndustrialAlarmList.ItemsSourceProperty, new Binding { Source = model, Path = new(nameof(AlarmSmokeModel.Rows)) });
        alarms.SetBinding(IndustrialAlarmList.SelectedItemProperty, new Binding { Source = model, Path = new(nameof(AlarmSmokeModel.Selected)), Mode = BindingMode.TwoWay });
        alarms.SetBinding(IndustrialAlarmList.StateProperty, new Binding { Source = model, Path = new(nameof(AlarmSmokeModel.State)) });
        root.Children.Add(alarms);
        // Previous template visuals may survive a transition. Resolve the active namescope, not the first matching descendant.
        var getPart = typeof(Control).GetMethod("GetTemplateChild", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        T? ActivePart<T>(string name) where T : class => getPart.Invoke(alarms, [name]) as T;
        ListView View() => ActivePart<ListView>("PART_List")!; Button Ack() => ActivePart<Button>("PART_Acknowledge")!; TextBox Detail() => ActivePart<TextBox>("PART_Detail")!;
        await WaitForCondition(() => View() is { IsLoaded: true } view && view.ContainerFromIndex(0) is ListViewItem, token);
        int realized = Descendants(View()).OfType<ListViewItem>().Count();
        Require(FrameworkElementAutomationPeer.CreatePeerForElement(alarms).GetAutomationControlType() == AutomationControlType.Group && View().SelectionMode == ListViewSelectionMode.Single && FrameworkElementAutomationPeer.CreatePeerForElement(View()).GetAutomationControlType() == AutomationControlType.List, "Alarm view replaced native list semantics"); Require(FrameworkElementAutomationPeer.CreatePeerForElement((ListViewItem)View().ContainerFromIndex(0)).GetName().Contains("ALM-00000"), "Alarm row announces an implementation type instead of its message"); Mark("alarms retain native group list and single-selection semantics");
        Require(View().Items.Count == 10000 && realized is > 0 and < 250 && View().ContainerFromIndex(9999) is null && Descendants(View()).OfType<ItemsStackPanel>().Any(), "Alarm rows lost finite virtualization"); Mark("ten thousand alarm occurrences realize bounded native rows");
        model.Selected = model.Rows[0]; await WaitForCondition(() => ReferenceEquals(View().SelectedItem, model.Selected) && AlarmNewlines(Detail().Text) == AlarmNewlines(((DfuiAlarmOccurrence)model.Selected!).Detail) && alarms.DetailText == ((DfuiAlarmOccurrence)model.Selected!).Detail, token);
        Require(Detail().IsReadOnly && AlarmNewlines(Detail().Text).Contains("Device alarms") && AlarmNewlines(Detail().Text).Contains("Raised:"), "Native detail changed original newlines or editability"); Mark("selection exposes the original typed entry in read-only selectable details");
        View().SelectedItem = model.Rows[1]; await WaitForCondition(() => ReferenceEquals(model.Selected, model.Rows[1]), token);
        Require(alarms.GetBindingExpression(IndustrialAlarmList.SelectedItemProperty) is not null, "Selection replaced its consumer binding"); Mark("native selection updates the preserved consumer binding");
        void InvokeAck() => ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Ack()).GetPattern(PatternInterface.Invoke)).Invoke();
        InvokeAck(); await WaitForCondition(() => command.Count == 1, token); Require(ReferenceEquals(command.Last, model.Selected) && !service.Read().Entries[1].IsAcknowledged, "Acknowledgment request changed identity or committed state before the application"); Mark("explicit acknowledgment delegates the original occurrence without committing state");
        command.Allowed = false; command.Raise(); await WaitForCondition(() => !Ack().IsEnabled, token); Require(command.Count == 1, "Disabled acknowledgment executed"); command.Allowed = true; command.Raise(); Mark("acknowledgment honors application command availability");
        var acknowledgedId = model.Rows[1].Id; service.Acknowledge(acknowledgedId,"operator"); model.Rows = service.Read().Entries; model.Selected = model.Rows[1]; await WaitForCondition(() => alarms.SelectedItem is DfuiAlarmOccurrence { IsAcknowledged: true } && ReferenceEquals(View().SelectedItem, model.Selected) && !Ack().IsEnabled, token); Require(((DfuiAlarmOccurrence)model.Selected!).IsActive, "Acknowledgment recovered equipment"); model.Selected = model.Rows[0];
        Mark("already acknowledged occurrences disable repeat requests while still active");
        model.Selected = null; await WaitForCondition(() => !Ack().IsEnabled && Detail().Text == "", token); Mark("empty selection clears detail and disables acknowledgment");
        alarms.SelectedItem = "foreign row"; await Task.Delay(80, token); Require(alarms.DetailText == "" && !Ack().IsEnabled, "Untyped row was treated as an alarm occurrence"); model.Selected = model.Rows[0];
        alarms.SetBinding(IndustrialAlarmList.SelectedItemProperty, new Binding { Source = model, Path = new(nameof(AlarmSmokeModel.Selected)), Mode = BindingMode.TwoWay }); Mark("non-alarm selections have no diagnostic detail or acknowledgment action");
        Require(Descendants(alarms).OfType<TextBlock>().Any(t => t.Text == "Alarm header slot") && Descendants(alarms).OfType<TextBlock>().Any(t => t.Text == "Alarm footer slot"), "Alarm slots missing"); Mark("application filtering and retention status fit header and footer slots");
        View().ScrollIntoView(model.Rows[^1]); await WaitForCondition(() => View().ContainerFromIndex(9999) is ListViewItem, token); Require(Descendants(View()).OfType<ListViewItem>().Count() < 250, "Scrolling materialized entire alarm buffer"); View().ScrollIntoView(model.Rows[0]); await WaitForCondition(() => View().ContainerFromIndex(0) is ListViewItem, token); Mark("far-end alarms remain accessible without realizing the entire source");
        var selected = model.Selected; model.State = IndustrialViewState.Busy; await WaitForCondition(() => !Ack().IsEnabled, token); Require(ReferenceEquals(model.Selected, selected) && View().Items.Count == 10000, "Busy alarm state discarded rows or selection"); Mark("busy presentation preserves data while blocking acknowledgment interactions");
        int retries = 0; alarms.RetryCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(() => retries++); model.State = IndustrialViewState.Error; await WaitForCondition(() => Part<Button>(alarms, "PART_Retry") is { IsEnabled: true }, token); ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Part<Button>(alarms, "PART_Retry")!).GetPattern(PatternInterface.Invoke)).Invoke(); await WaitForCondition(() => retries == 1, token); model.State = IndustrialViewState.Content; Mark("failed alarm sources expose application-owned retry behavior");
        var original = alarms.Template; var oldList = View(); var oldAck = Ack(); var oldDetail = Detail();
        alarms.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialAlarmList"><Grid><Grid.RowDefinitions><RowDefinition Height="*"/><RowDefinition Height="Auto"/><RowDefinition Height="Auto"/></Grid.RowDefinitions><ListView x:Name="PART_List" ItemsSource="{TemplateBinding ItemsSource}" ItemTemplate="{TemplateBinding ItemTemplate}" SelectedItem="{Binding SelectedItem, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}"/><TextBox Grid.Row="1" x:Name="PART_Detail" Text="{TemplateBinding DetailText}" IsReadOnly="True"/><Button Grid.Row="2" x:Name="PART_Acknowledge" Content="Ack"/></Grid></ControlTemplate>
            """); alarms.ApplyTemplate(); await WaitForCondition(() => !ReferenceEquals(View(), oldList) && Ack().IsLoaded, token);
        Require(oldList.ItemsSource is null && oldList.GetBindingExpression(ListView.SelectedItemProperty) is null && oldAck.Command is null && !oldAck.IsEnabled && oldDetail.Text == "", "Old template retained alarm bindings or interactions"); Mark("replacement templates release old alarm sources details and acknowledgment commands");
        typeof(IndustrialAlarmList).GetMethod("OnApplyTemplate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(alarms, null); model.Selected = null; model.Selected = model.Rows[0]; await WaitForCondition(() => Ack().IsEnabled, token, () => $"Ack unavailable after template reapplication: loaded={alarms.IsLoaded}, selected={alarms.SelectedItem is DfuiAlarmOccurrence}, modelSelected={model.Selected is DfuiAlarmOccurrence}, state={alarms.State}, observers={command.Subscribers}"); int before = command.Count; InvokeAck(); await WaitForCondition(() => command.Count == before + 1, token); Require(command.Subscribers == 1, "Template reapplication duplicated command observation"); Mark("same-template reapplication executes one acknowledgment request");
        alarms.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialAlarmList"><TextBlock Text="Optional parts absent"/></ControlTemplate>
            """); alarms.ApplyTemplate(); alarms.Template = original; alarms.ApplyTemplate(); model.Selected = null; model.Selected = model.Rows[0]; await WaitForCondition(() => View().IsLoaded && Ack().IsLoaded && AlarmNewlines(Detail().Text) == AlarmNewlines(((DfuiAlarmOccurrence)model.Selected!).Detail) && alarms.DetailText == ((DfuiAlarmOccurrence)model.Selected!).Detail, token); Mark("missing template parts are safe and the default alarm template restores bindings");
        var detachedAck = Ack(); root.Children.Remove(alarms); await WaitForCondition(() => !alarms.IsLoaded && command.Subscribers == 0, token); Require(command.Subscribers == 0 && !detachedAck.Command.CanExecute(null), "Unloaded alarm view retained command listeners"); root.Children.Add(alarms); await WaitForCondition(() => alarms.IsLoaded && Ack().IsEnabled, token); Require(command.Subscribers == 1, "Reload lost or duplicated acknowledgment observation"); Mark("unloading detaches commands and reloading reconciles one observer");
        foreach(var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light }) { _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(mode); await WaitForCondition(() => alarms.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token); Require(BrushColor(alarms.Background, "alarms") == BrushColor(DfuiThemeResources.GetBrush(alarms,"DfSurface"),"surface"), "Alarm palette ignored theme"); await CaptureSystemPalette(alarms,mode+" alarms"); Mark(mode + " alarm palette uses theme resources"); }
        root.Width = 320; await WaitForCondition(() => alarms.ActualWidth <= 320, token); Require(Detail().TransformToVisual(alarms).TransformPoint(new()).X + Detail().ActualWidth <= alarms.ActualWidth + 1, "Narrow detail overflowed alarm viewport"); root.Width = 640; Mark("narrow logical layout keeps details inside the alarm viewport");
        alarms.IsEnabled = false; Require(!Ack().IsEnabled && !View().IsEnabled && !Detail().IsEnabled, "Disabled alarms retained enabled actions"); alarms.IsEnabled = true; Mark("disabled alarms expose disabled native list detail and command semantics");
        return (checks.ToArray(), realized);
    }
    private static string AlarmNewlines(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');
    /// <summary>
    /// 在 AlarmChecks 中隔离 AlarmSmokeModel 的报警列表和确认状态。
    /// <para>Isolates alarm display and acknowledgement for AlarmSmokeModel within AlarmChecks.</para>
    /// </summary>
    [Bindable]
    public sealed class AlarmSmokeModel : ObservableObject
    {
        private object? _selected; private IndustrialViewState _state = IndustrialViewState.Content;
        private IReadOnlyList<DfuiAlarmOccurrence> _rows = Array.Empty<DfuiAlarmOccurrence>();
        /// <summary>
        /// 由当前实例的 <c>_rows; set =&gt; SetProperty(ref _rows, value); }</c> 计算，读取时以 AlarmSmokeModel 的状态为准。
        /// <para>Derived from <c>_rows; set =&gt; SetProperty(ref _rows, value); }</c> in the current AlarmSmokeModel context.</para>
        /// </summary>
        public IReadOnlyList<DfuiAlarmOccurrence> Rows { get => _rows; set => SetProperty(ref _rows, value); }
        /// <summary>
        /// 由当前实例的 <c>_selected; set =&gt; SetProperty(ref _selected, value); }</c> 计算，读取时以 AlarmSmokeModel 的状态为准。
        /// <para>Derived from <c>_selected; set =&gt; SetProperty(ref _selected, value); }</c> in the current AlarmSmokeModel context.</para>
        /// </summary>
        public object? Selected { get => _selected; set => SetProperty(ref _selected, value); }
        /// <summary>
        /// 当前生命周期或显示阶段，使用前核对是否发生转换。
        /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
        /// </summary>
        public IndustrialViewState State { get => _state; set => SetProperty(ref _state, value); }
    }
    private sealed class AlarmSmokeCommand : ICommand
    {
        private EventHandler? _changed;
        /// <summary>
        /// 记录 AlarmSmokeCommand 场景中的 Subscribers，用于核对预期和实际行为。
        /// <para>Captures subscribers for comparing expected and observed behavior in AlarmSmokeCommand.</para>
        /// </summary>
        public int Subscribers { get; private set; }
        /// <summary>
        /// 在 AlarmSmokeCommand 的 Can Execute Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies AlarmSmokeCommand subscribers of Can Execute Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler? CanExecuteChanged { add { _changed += value; Subscribers++; } remove { _changed -= value; Subscribers--; } }
        /// <summary>
        /// 供 AlarmSmokeCommand 在处理 Allowed 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for allowed in AlarmSmokeCommand. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Allowed { get; set; } = true;
        /// <summary>
        /// 供 AlarmSmokeCommand 核对 Count 的当前观测值，并发更新后应重新读取。
        /// <para>Observed count in AlarmSmokeCommand. Read again after concurrent updates.</para>
        /// </summary>
        public int Count { get; private set; }
        /// <summary>
        /// 记录 AlarmSmokeCommand 场景中的 Last，用于核对预期和实际行为。
        /// <para>Captures last for comparing expected and observed behavior in AlarmSmokeCommand.</para>
        /// </summary>
        public object? Last { get; private set; }
        /// <inheritdoc />
        /// <remarks>
        /// 判断当前上下文能否触发命令，结果仅对检查时刻有效。
        /// <para>Checks command availability for the current context at the time of the call.</para>
        /// </remarks>
        public bool CanExecute(object? value) => Allowed && value is DfuiAlarmOccurrence;
        /// <inheritdoc />
        /// <remarks>
        /// 执行当前命令，调用前应核对参数和可执行状态。
        /// <para>Invokes the command with its current context after checking availability and input.</para>
        /// </remarks>
        public void Execute(object? value) { Count++; Last = value; }
        /// <summary>
        /// AlarmSmokeCommand 处理 Raise 时使用 Invoke，结果受本次调用上下文约束。
        /// <para>Uses Invoke in the AlarmSmokeCommand path for raise.</para>
        /// </summary>
        public void Raise() => _changed?.Invoke(this, EventArgs.Empty);
    }
}
#endif
