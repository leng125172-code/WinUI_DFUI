// ============================================================================
// 文件名称 / File Name   : App.FeedbackChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 FeedbackChecks.cs / Renamed from FeedbackChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查操作反馈的显示。
//                          Checks visual feedback for actions in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将 PackageSmoke 的实际输出与场景预期比对。
//                          Compare the observed PackageSmoke output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 在 FeedbackChecks 中隔离 App 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for App within FeedbackChecks.</para>
/// </summary>
public partial class App
{
    private void LaunchFeedback(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Width = 640, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Left };
        var status = new TextBlock { Text = "Feedback package checks running" };
        root.Children.Add(status);
        var window = new Window { Title = "DFUI Feedback Package Smoke", Content = new ScrollViewer { Content = root, Padding = new Thickness(20) } };
        PrepareSystemAcceptance(window);
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try
            {
                var checks = await VerifyFeedback(root, token);
                status.Text = "FEEDBACK PASSED";
                WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale,
                    SystemHighContrast = new AccessibilitySettings().HighContrast });
            }
            catch (Exception error) { status.Text = "FEEDBACK FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<string[]> VerifyFeedback(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>();
        var bar = new ProgressBar { Value = 45 };
        var ring = new ProgressRing { Value = 45, IsActive = true, IsIndeterminate = false };
        var notice = new InfoBar { IsOpen = true, Title = "Device feedback", Message = "Ready" };
        foreach (Control control in new Control[] { notice, bar, ring })
        {
            string key = "Df" + control.GetType().Name;
            Require(Resources.TryGetValue(key, out var resource) && resource is Style, "Missing preset " + key);
            control.Style = (Style)resource;
            root.Children.Add(control);
            await WaitForLoaded(control, control, token);
            control.ApplyTemplate();
            await WaitForCondition(() => control.Template is not null && Descendants(control).Any(), token);
            Require(control.Style.Setters.OfType<Setter>().All(s => s.Property != Control.TemplateProperty), "Replaced native template: " + key);
            checks.Add(key + " resolves and retains its native template");
        }
        foreach (var severity in Enum.GetValues<InfoBarSeverity>())
        {
            notice.Severity = severity;
            await Task.Delay(30, token);
            Require(notice.IsOpen && notice.Severity == severity, "Severity lost");
        }
        var close = Descendants(notice).OfType<Button>().First(b => b.Name == "CloseButton");
        InvokeFeedback(close);
        await WaitForCondition(() => !notice.IsOpen, token);
        notice.IsOpen = true;
        await WaitForCondition(() => notice.IsOpen, token);
        checks.Add("native InfoBar severity, close and reopen behavior retained");
        Require(bar.Maximum == 100 && bar.Value == 45 && ring.Maximum == 100 && ring.Value == 45 && !ring.IsHitTestVisible, "Native progress defaults changed");
        bar.IsIndeterminate = true; bar.ShowPaused = true; bar.ShowError = true;
        Require(bar.IsIndeterminate && bar.ShowPaused && bar.ShowError, "Native progress flags changed");
        bar.IsIndeterminate = bar.ShowPaused = bar.ShowError = false;
        checks.Add("progress value, range and native paused/error/indeterminate flags retained");

        var model = new FeedbackStateModel();
        var content = new TextBox { Text = "Retained device record" };
        var state = new IndustrialStateView { Content = content, Description = "Device read status" };
        state.SetBinding(IndustrialStateView.StateProperty, new Binding { Source = model, Path = new PropertyPath(nameof(FeedbackStateModel.State)) });
        root.Children.Add(state);
        await WaitForLoaded(state, state, token);
        state.ApplyTemplate();
        await WaitForCondition(() => Part<Button>(state, "PART_Retry") is not null, token);
        var retry = Part<Button>(state, "PART_Retry")!;
        var busy = Part<ProgressRing>(state, "PART_BusyRing")!;
        Require(state.State == IndustrialViewState.Empty && !string.IsNullOrEmpty(state.EffectiveTitle) && !state.CanRetry && retry.Visibility == Visibility.Collapsed, "Empty state invalid");
        checks.Add("empty state is localized and has no active retry");
        model.State = IndustrialViewState.Busy;
        await WaitForCondition(() => state.IsBusy && busy.IsActive && busy.Visibility == Visibility.Visible, token);
        root.Children.Remove(state);
        await WaitForCondition(() => !state.IsLoaded && !state.IsBusy && !busy.IsActive, token);
        root.Children.Add(state);
        await WaitForCondition(() => state.IsLoaded && state.IsBusy && busy.IsActive, token);
        checks.Add("busy indicator stops on unload and resumes on reload");
        model.State = IndustrialViewState.Error;
        await WaitForCondition(() => retry.Visibility == Visibility.Visible && !retry.IsEnabled, token);
        checks.Add("error state without a command or listener cannot retry");
        int commandCalls = 0, events = 0;
        object argument = new();
        bool allowed = false;
        var command = new RelayCommand<object?>(value => { Require(ReferenceEquals(value, argument), "Retry argument changed"); commandCalls++; }, _ => allowed);
        EventHandler handler = (_, _) => events++;
        state.RetryRequested += handler;
        state.RetryCommand = command;
        state.RetryCommandParameter = argument;
        await WaitForCondition(() => !retry.IsEnabled, token);
        allowed = true; command.NotifyCanExecuteChanged();
        await WaitForCondition(() => retry.IsEnabled, token);
        InvokeFeedback(retry);
        await WaitForCondition(() => commandCalls == 1, token);
        Require(events == 0 && state.State == IndustrialViewState.Error && state.GetBindingExpression(IndustrialStateView.StateProperty) is not null, "Retry changed state binding or invoked both paths");
        checks.Add("native retry respects CanExecute and parameter and invokes only the command");
        state.IsRetryEnabled = false;
        await WaitForCondition(() => !retry.IsEnabled, token);
        state.IsRetryEnabled = true;
        state.RetryCommand = null;
        await WaitForCondition(() => retry.IsEnabled, token);
        InvokeFeedback(retry);
        await WaitForCondition(() => events == 1, token);
        state.RetryRequested -= handler;
        await WaitForCondition(() => !retry.IsEnabled, token);
        checks.Add("retry enable flag and event-only fallback update without replacing bindings");
        model.State = IndustrialViewState.Content;
        await WaitForCondition(() => Part<ContentPresenter>(state, "PART_Content")?.Visibility == Visibility.Visible, token);
        Require(ReferenceEquals(state.Content, content) && content.Text == "Retained device record", "Content replaced across states");
        model.State = IndustrialViewState.Empty;
        await WaitForCondition(() => Part<ContentPresenter>(state, "PART_Content")?.Visibility == Visibility.Collapsed, token);
        checks.Add("content instance and edited values survive state transitions");
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(state);
        Require(peer.GetAutomationControlType() == AutomationControlType.Group && peer.GetName() == state.EffectiveTitle && peer.GetHelpText() == state.Description, "State peer missing status semantics");
        AutomationProperties.SetName(state, "Device status"); AutomationProperties.SetHelpText(state, "Read and retry");
        Require(peer.GetName() == "Device status" && peer.GetHelpText() == "Read and retry" && AutomationProperties.GetLiveSetting(state) == AutomationLiveSetting.Polite, "Automation overrides lost");
        checks.Add("state peer exposes status name, help, live region and application overrides");
        var theme = _lifecycle.GetRequiredService<IDfuiThemeService>();
        foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        {
            theme.SetTheme(mode);
            await WaitForCondition(() => state.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token);
            Require(state.GetBindingExpression(IndustrialStateView.StateProperty) is not null, "Theme removed state binding");
            await Task.Delay(80, token);
            var background = BrushColor(Part<Border>(notice, "ContentRoot")?.Background, "notice background");
            var foreground = BrushColor(Part<TextBlock>(notice, "Title")?.Foreground, "notice title");
            File.AppendAllText(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "feedback-colors.txt"),
                $"{mode} actual={notice.ActualTheme} background={background} foreground={foreground} resource={BrushColor(DfuiThemeResources.GetBrush(notice, "InfoBarErrorSeverityBackgroundBrush"), "semantic brush")}\n");
            Require(FeedbackContrast(background, foreground) >= 4.5, "InfoBar contrast failed in " + mode);
            await CaptureSystemPalette(state,mode+" feedback");
            checks.Add(mode + " InfoBar text retains at least 4.5:1 contrast on its severity background");
        }
        checks.Add("light and dark theme switches preserve the state binding");
        root.Children.Remove(notice);
        await WaitForCondition(() => !notice.IsLoaded, token);
        theme.SetTheme(DfuiThemeMode.Dark);
        root.Children.Add(notice);
        await WaitForLoaded(notice, notice, token);
        await Task.Delay(100, token);
        var cachedBackground = BrushColor(Part<Border>(notice, "ContentRoot")?.Background, "cached notice background");
        var cachedForeground = BrushColor(Part<TextBlock>(notice, "Title")?.Foreground, "cached notice title");
        File.AppendAllText(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "feedback-colors.txt"),
            $"Cached actual={notice.ActualTheme} background={cachedBackground} foreground={cachedForeground}\n");
        Require(FeedbackContrast(cachedBackground, cachedForeground) >= 4.5, "Cached InfoBar lost contrast after detached theme change");
        Require(notice.IsOpen && notice.Severity == InfoBarSeverity.Error, "Cached theme refresh changed native notice state");
        checks.Add("cached InfoBar preserves severity contrast after theme changes while detached");
        theme.SetTheme(DfuiThemeMode.Light);
        var lightNotice = new InfoBar { Style = (Style)Resources["DfInfoBar"], IsOpen = true, Severity = InfoBarSeverity.Error, Title = "Light window", RequestedTheme = ElementTheme.Light };
        var darkNotice = new InfoBar { Style = (Style)Resources["DfInfoBar"], IsOpen = true, Severity = InfoBarSeverity.Error, Title = "Dark window", RequestedTheme = ElementTheme.Dark };
        root.Children.Add(lightNotice); root.Children.Add(darkNotice);
        await WaitForLoaded(lightNotice, lightNotice, token);
        await WaitForLoaded(darkNotice, darkNotice, token);
        foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        {
            theme.SetTheme(mode);
            await Task.Delay(80, token);
            var lightBackground = BrushColor(Part<Border>(lightNotice, "ContentRoot")?.Background, "light subtree background");
            var darkBackground = BrushColor(Part<Border>(darkNotice, "ContentRoot")?.Background, "dark subtree background");
            Require(lightNotice.ActualTheme == ElementTheme.Light && darkNotice.ActualTheme == ElementTheme.Dark
                && (new AccessibilitySettings().HighContrast
                    ? lightBackground == new UISettings().UIElementColor(UIElementType.Window) && darkBackground == new UISettings().UIElementColor(UIElementType.Window)
                    : lightBackground != darkBackground)
                && FeedbackContrast(lightBackground, BrushColor(Part<TextBlock>(lightNotice, "Title")?.Foreground, "light title")) >= 4.5
                && FeedbackContrast(darkBackground, BrushColor(Part<TextBlock>(darkNotice, "Title")?.Foreground, "dark title")) >= 4.5,
                "Mixed-theme native notices changed one another's shared brush colors");
        }
        root.Children.Remove(lightNotice); root.Children.Remove(darkNotice);
        checks.Add("simultaneous light and dark native notices preserve independent severity colors");
        root.Width = 320;
        await WaitForCondition(() => Math.Abs(root.ActualWidth - 320) < 1 && new Control[] { state, notice, bar }.All(c => c.ActualWidth <= 320.5), token);
        checks.Add("feedback controls fit a 320 DIP layout");
        root.Width = 640;
        state.RetryCommand = command;
        model.State = IndustrialViewState.Error;
        state.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"><Button x:Name="PART_Retry" Content="Custom retry" /></ControlTemplate>
            """);
        state.ApplyTemplate();
        await WaitForCondition(() => Part<Button>(state, "PART_Retry") is { } button && !ReferenceEquals(button, retry), token);
        Require(!retry.IsEnabled && retry.Command is null && retry.CommandParameter is null, "Old template retained an active command");
        InvokeFeedback(Part<Button>(state, "PART_Retry")!);
        await WaitForCondition(() => commandCalls == 2, token);
        checks.Add("replacement template wires retry once and clears the obsolete button command");
        root.Children.Remove(state);
        await WaitForCondition(() => !state.IsLoaded && !state.CanRetry && !Part<Button>(state, "PART_Retry")!.IsEnabled, token);
        checks.Add("unloaded custom template cannot invoke retry");
        return checks.ToArray();
    }
    private static void InvokeFeedback(Button button) => ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();
    private static double FeedbackContrast(Windows.UI.Color background, Windows.UI.Color foreground)
    {
        static double Luminance(Windows.UI.Color color)
        {
            static double Linear(byte value) { double c = value / 255d; return c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4); }
            return .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
        }
        double first = Luminance(background), second = Luminance(foreground);
        return (Math.Max(first, second) + .05) / (Math.Min(first, second) + .05);
    }
    /// <summary>
    /// 在 FeedbackChecks 中隔离 FeedbackStateModel 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for FeedbackStateModel within FeedbackChecks.</para>
    /// </summary>
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class FeedbackStateModel : INotifyPropertyChanged
    {
        private IndustrialViewState _state = IndustrialViewState.Empty;
        /// <summary>
        /// 当前生命周期或显示阶段，使用前核对是否发生转换。
        /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
        /// </summary>
        public IndustrialViewState State { get => _state; set { _state = value; PropertyChanged?.Invoke(this, new(nameof(State))); } }
        /// <summary>
        /// 在 FeedbackStateModel 的 Property Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies FeedbackStateModel subscribers of Property Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
#endif
