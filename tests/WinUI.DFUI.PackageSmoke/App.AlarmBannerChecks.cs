// ============================================================================
// 文件名称 / File Name   : App.AlarmBannerChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 AlarmBannerChecks.cs / Renamed from AlarmBannerChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查告警横幅的状态切换。
//                          Checks alarm banner state transitions in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对报警列表和确认状态。
//                          Checks alarm display and acknowledgement using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using Windows.UI.ViewManagement;
namespace WinUI.DFUI.PackageSmoke;
/// <summary>
/// 验证 AlarmBanner 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for AlarmBanner.</para>
/// </summary>
public partial class App
{
    private void LaunchAlarmBanner(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Spacing = 12, MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Stretch };
        var title = new TextBlock { Text = "Alarm banner checks running", FontSize = 20 }; root.Children.Add(title);
        var window = new Window { Title = "DFUI Alarm Banner Package Smoke", Content = new ScrollViewer { Content = root, Padding = new Thickness(20) } };
        PrepareSystemAcceptance(window);
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try
            {
                var checks = await VerifyAlarmBanner(root, token);
                title.Text = "ALARM BANNER PASSED";
                WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast });
            }
            catch (Exception error) { title.Text = "ALARM BANNER FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<string[]> VerifyAlarmBanner(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>();
        void Mark(string text) { checks.Add(text); WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "alarm-banner-progress.json"), checks.ToArray()); }
        using var provider = new ServiceCollection().AddDfuiAlarms(options =>
        {
            options.Definitions.Add(new("W", "Conveyor temperature warning", "Line A", DfuiAlarmSeverity.Warning));
            options.Definitions.Add(new("C", "Guard circuit requires inspection", "Line A", DfuiAlarmSeverity.Critical));
        }).BuildServiceProvider();
        var service = provider.GetRequiredService<IDfuiAlarmService>();
        var ack = new BannerSmokeCommand(row => service.Acknowledge(row.Id, "operator"));
        var silenced = new HashSet<Guid>();
        var silence = new BannerSmokeCommand(row => silenced.Add(row.Id), row => !silenced.Contains(row.Id));
        var banner = new IndustrialAlarmBanner { AlarmService = service, AcknowledgeCommand = ack, SilenceCommand = silence };
        AutomationProperties.SetAutomationId(banner, "SmokeAlarmBanner"); root.Children.Add(banner);
        var getPart = typeof(Control).GetMethod("GetTemplateChild", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        Button Button(string name) => (Button)getPart.Invoke(banner, [name])!;
        void Invoke(string name) => ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Button(name)).GetPattern(PatternInterface.Invoke)).Invoke();
        await WaitForCondition(() => banner.IsLoaded && Button("PART_Next") is { IsLoaded: true }, token);
        Require(banner.CurrentItem is null && !Button("PART_Next").IsEnabled && !Button("PART_Acknowledge").IsEnabled && !Button("PART_Silence").IsEnabled, "Empty banner retained actionable alarm state");
        Require(FrameworkElementAutomationPeer.CreatePeerForElement(banner).GetAutomationControlType() == AutomationControlType.Group, "Banner lost native group semantics");
        Mark("empty banner has localized accessible status and disabled native actions");
        await Task.Run(() => { service.SetActive("W", true, 1); service.SetActive("C", true, 1); }, token);
        await WaitForCondition(() => banner.CurrentItem?.Definition.Key == "C" && banner.UnacknowledgedCount == 2, token);
        Require(banner.SeverityText == "CRITICAL" && banner.StatusText.Contains("Line A") && banner.PositionText.Contains("2"), "Banner omitted severity, count or source context");
        Require(BrushColor(Part<Microsoft.UI.Xaml.Shapes.Rectangle>(banner, "SeverityBar")!.Fill, "critical bar") == BrushColor(DfuiThemeResources.GetBrush(banner, "DfAlarmCritical"), "critical resource"), "Severity visual state was not applied to the template root");
        Mark("background device transitions refresh without service UI events and apply severity visual state");
        Invoke("PART_Next"); await WaitForCondition(() => banner.CurrentItem?.Definition.Key == "W", token);
        Require(banner.PositionText.Contains("highest: CRITICAL") && banner.StatusText.Contains("highest: CRITICAL"), "Browsing a warning hid the highest outstanding severity");
        Invoke("PART_Previous"); await WaitForCondition(() => banner.CurrentItem?.Definition.Key == "C", token);
        Mark("native previous and next retain severity order and occurrence identity");
        long before = service.Read().Revision; var current = banner.CurrentItem!;
        Invoke("PART_Silence"); await WaitForCondition(() => silence.Count == 1 && !Button("PART_Silence").IsEnabled, token);
        Require(service.Read().Revision == before && banner.UnacknowledgedCount == 2 && silence.Last?.Id == current.Id, "Silence mutated alarm or selected another occurrence");
        Mark("application-owned silence preserves device, acknowledgment and occurrence identity");
        Invoke("PART_Acknowledge"); await WaitForCondition(() => banner.CurrentItem is { IsAcknowledged: true } && banner.UnacknowledgedCount == 1 && !Button("PART_Acknowledge").IsEnabled, token);
        Require(banner.CurrentItem!.IsActive && banner.DisplayCount == 2, "Acknowledgment recovered active equipment");
        Mark("explicit acknowledgment leaves active equipment visible");
        Invoke("PART_Next"); await WaitForCondition(() => banner.CurrentItem?.Definition.Key == "W" && Button("PART_Silence").IsEnabled, token);
        silence.Allowed = false; await Task.Run(silence.Raise, token); await WaitForCondition(() => !Button("PART_Silence").IsEnabled, token);
        silence.Allowed = true; await Task.Run(silence.Raise, token); await WaitForCondition(() => Button("PART_Silence").IsEnabled, token);
        Mark("background command availability is marshalled to the owner dispatcher");
        bool replaceDuringCheck = false;
        var replacement = new BannerSmokeCommand(_ => { });
        var reentrant = new BannerSmokeCommand(_ => { }, _ => { if (replaceDuringCheck) { replaceDuringCheck = false; banner.AcknowledgeCommand = replacement; } return true; });
        banner.AcknowledgeCommand = reentrant; await WaitForCondition(() => Button("PART_Acknowledge").IsEnabled, token);
        replaceDuringCheck = true; Button("PART_Acknowledge").Command.Execute(null);
        Require(reentrant.Count == 0 && replacement.Count == 0 && reentrant.Subscribers == 0 && replacement.Subscribers == 1, "Reentrant availability invoked an unchecked command");
        banner.AcknowledgeCommand = ack;
        Require(replacement.Subscribers == 0 && ack.Subscribers == 1, "Command replacement retained obsolete observers");
        Mark("reentrant availability cannot invoke an unchecked replacement or retain old observers");
        var original = banner.Template; var old = Button("PART_Acknowledge");
        banner.Template = (ControlTemplate)XamlReader.Load("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialAlarmBanner"><TextBlock Text="No optional parts"/></ControlTemplate>
        """); banner.ApplyTemplate();
        Require(old.Command is null && !old.IsEnabled, "Replaced template retained live commands");
        banner.Template = original; banner.ApplyTemplate(); await WaitForCondition(() => Button("PART_Acknowledge").IsLoaded, token);
        Require(ack.Subscribers == 1 && silence.Subscribers == 1, "Template replacement duplicated command observers");
        Mark("optional template parts and repeated templates release obsolete interactions");
        root.Children.Remove(banner); await WaitForCondition(() => !banner.IsLoaded && ack.Subscribers == 0 && silence.Subscribers == 0, token);
        Require(banner.CurrentItem is null && !Button("PART_Next").Command.CanExecute(null), "Unloaded banner retained source rows or live actions");
        service.SetActive("W", false, 2); root.Children.Add(banner);
        await WaitForCondition(() => banner.IsLoaded && banner.CurrentItem is not null && ack.Subscribers == 1 && silence.Subscribers == 1, token);
        Mark("unload stops observation and reload reads the current snapshot");
        using var secondProvider = new ServiceCollection().AddDfuiAlarms(o => o.Definitions.Add(new("other", "Other host alarm", "Line B"))).BuildServiceProvider();
        var second = secondProvider.GetRequiredService<IDfuiAlarmService>(); second.SetActive("other", true, 1); banner.AlarmService = second;
        await WaitForCondition(() => banner.CurrentItem?.Definition.Key == "other", token);
        banner.AlarmService = service; await WaitForCondition(() => banner.DisplayCount == 2, token);
        Mark("replacing the host cannot keep another host's occurrence selection");
        root.Width = 320; await WaitForCondition(() => banner.ActualWidth <= 320 && Button("PART_Silence").IsLoaded, token);
        await Task.Delay(120, token);
        foreach (var name in new[] { "PART_Previous", "PART_Next", "PART_Acknowledge", "PART_Silence" })
        { var button = Button(name); var point = button.TransformToVisual(banner).TransformPoint(new()); Require(point.X >= 0 && point.Y >= 0 && point.X + button.ActualWidth <= banner.ActualWidth + 1 && point.Y + button.ActualHeight <= banner.ActualHeight + 1, "Narrow banner action overflowed: " + name); }
        Mark("320-DIP layout wraps controls without clipping actions"); root.Width = double.NaN;
        foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        {
            _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(mode);
            await WaitForCondition(() => banner.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token);
            Require(BrushColor(banner.Background, "banner") == BrushColor(DfuiThemeResources.GetBrush(banner, "DfSurface"), "surface"), "Banner ignored theme palette");
        }
        Mark("light and dark use semantic theme resources");
        banner.IsEnabled = false; Require(!Button("PART_Next").IsEnabled && !Button("PART_Acknowledge").IsEnabled, "Disabled banner retained active actions"); banner.IsEnabled = true;
        // Keep these services and commands alive through closures for native desktop interaction after automatic checks.
        var nativeStatus = new TextBlock { Text = "Ready", TextWrapping = TextWrapping.Wrap }; AutomationProperties.SetAutomationId(nativeStatus, "BannerNativeStatus");
        var nativeReset = new Button { Content = "Raise fresh critical alarm" }; AutomationProperties.SetAutomationId(nativeReset, "BannerNativeRaise");
        long revision = 2;
        nativeReset.Click += (_, _) => { service.SetActive("C", false, ++revision); service.SetActive("C", true, ++revision); nativeStatus.Text = "Raised"; };
        var nativeReport = new Button { Content = "Read live banner state" }; AutomationProperties.SetAutomationId(nativeReport, "BannerNativeRead");
        nativeReport.Click += (_, _) => nativeStatus.Text = $"{banner.CurrentItem?.Definition.Key}|{banner.CurrentItem?.IsActive}|{banner.CurrentItem?.IsAcknowledged}|{banner.UnacknowledgedCount}|{silence.Count}|{ack.Count}";
        var nativeTheme = new Button { Content = "Toggle light / dark" }; AutomationProperties.SetAutomationId(nativeTheme, "BannerNativeTheme");
        bool dark = false; nativeTheme.Click += (_, _) => { dark = !dark; _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(dark ? DfuiThemeMode.Dark : DfuiThemeMode.Light); };
        root.Children.Add(nativeReset); root.Children.Add(nativeReport); root.Children.Add(nativeTheme); root.Children.Add(nativeStatus);
        Mark("disabled control blocks actions and native interaction fixture is ready");
        await CaptureIndustrialPresentation(banner, "alarm banner");
        return checks.ToArray();
    }
    private sealed class BannerSmokeCommand(Action<DfuiAlarmOccurrence> action, Func<DfuiAlarmOccurrence, bool>? allowed = null) : ICommand
    {
        private EventHandler? _changed;
        /// <summary>
        /// 记录 BannerSmokeCommand 场景中的 Subscribers，用于核对预期和实际行为。
        /// <para>Captures subscribers for comparing expected and observed behavior in BannerSmokeCommand.</para>
        /// </summary>
        public int Subscribers { get; private set; }
        /// <summary>
        /// 供 BannerSmokeCommand 核对 Count 的当前观测值，并发更新后应重新读取。
        /// <para>Observed count in BannerSmokeCommand. Read again after concurrent updates.</para>
        /// </summary>
        public int Count { get; private set; }
        /// <summary>
        /// 记录 BannerSmokeCommand 场景中的 Last，用于核对预期和实际行为。
        /// <para>Captures last for comparing expected and observed behavior in BannerSmokeCommand.</para>
        /// </summary>
        public DfuiAlarmOccurrence? Last { get; private set; }
        /// <summary>
        /// 供 BannerSmokeCommand 在处理 Allowed 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for allowed in BannerSmokeCommand. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Allowed { get; set; } = true;
        /// <summary>
        /// 在 BannerSmokeCommand 的 Can Execute Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies BannerSmokeCommand subscribers of Can Execute Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler? CanExecuteChanged { add { _changed += value; Subscribers++; } remove { _changed -= value; Subscribers--; } }
        /// <inheritdoc />
        /// <remarks>
        /// 判断当前上下文能否触发命令，结果仅对检查时刻有效。
        /// <para>Checks command availability for the current context at the time of the call.</para>
        /// </remarks>
        public bool CanExecute(object? value) => Allowed && value is DfuiAlarmOccurrence row && (allowed?.Invoke(row) ?? true);
        /// <inheritdoc />
        /// <remarks>
        /// 执行当前命令，调用前应核对参数和可执行状态。
        /// <para>Invokes the command with its current context after checking availability and input.</para>
        /// </remarks>
        public void Execute(object? value) { if (!CanExecute(value)) return; Last = (DfuiAlarmOccurrence)value!; Count++; action(Last); }
        /// <summary>
        /// BannerSmokeCommand 处理 Raise 时使用 Invoke，结果受本次调用上下文约束。
        /// <para>Uses Invoke in the BannerSmokeCommand path for raise.</para>
        /// </summary>
        public void Raise() => _changed?.Invoke(this, EventArgs.Empty);
    }
}
#endif
