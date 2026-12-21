// ============================================================================
// 文件名称 / File Name   : App.ConfirmationChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 ConfirmationChecks.cs / Renamed from ConfirmationChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查操作确认流程。
//                          Checks action confirmation in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对操作确认。
//                          Checks operator confirmation using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using Windows.UI.ViewManagement;
namespace WinUI.DFUI.PackageSmoke;
/// <summary>
/// 验证 Confirmation 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Confirmation.</para>
/// </summary>
public partial class App
{
    private void LaunchConfirmation(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Spacing = 12, MaxWidth = 800, HorizontalAlignment = HorizontalAlignment.Stretch };
        var title = new TextBlock { Text = "Confirmation checks running" }; root.Children.Add(title);
        var scroll = new ScrollViewer { Content = root, Padding = new Thickness(20) }; AutomationProperties.SetAutomationId(scroll, "ConfirmNativeScroll");
        var window = new Window { Title = "DFUI Confirmation Package Smoke", Content = scroll };
        PrepareSystemAcceptance(window);
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try { var checks = await VerifyConfirmation(root, window, token); title.Text = "CONFIRMATION PASSED"; WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast }); }
            catch (Exception error) { title.Text = "CONFIRMATION FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<string[]> VerifyConfirmation(StackPanel root, Window window, CancellationToken token)
    {
        var checks = new List<string>(); void Mark(string text) { checks.Add(text); WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "confirmation-progress.json"), checks.ToArray()); }
        if (SystemAcceptance)
        {
            // A neutral native focus target lets the external driver activate the input
            // island without beginning a guarded action or weakening its policy.
            var activation = new Button { Content = "Activate confirmation input" };
            AutomationProperties.SetAutomationId(activation, "ConfirmNativeActivation"); root.Children.Add(activation);
            string ready = Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "confirmation-input-ready.json");
            for (int attempt = 0; attempt < 200 && !File.Exists(ready); attempt++) await Task.Delay(100, token);
            Require(File.Exists(ready), "External input activation did not finish for this consumer process");
            using var inputActivation = System.Text.Json.JsonDocument.Parse(File.ReadAllText(ready));
            Require(inputActivation.RootElement.GetProperty("ProcessId").GetInt32() == Environment.ProcessId, "External input activation belongs to another consumer process");
        }
        var command = new ConfirmSmokeCommand();
        var action = new IndustrialConfirmAction { Label = "Deliberate hold", HoldDuration = TimeSpan.FromMilliseconds(600), Command = command, CommandParameter = "original" };
        AutomationProperties.SetAutomationId(action, "ConfirmNativeHold"); root.Children.Add(action);
        // External UIA activation may settle later than Loaded during a cold system-theme
        // transition. Keep the real activation requirement and wait for that owner handshake.
        for (int attempt = 0; attempt < 200 && !(action.IsLoaded && action.IsAvailable); attempt++) await Task.Delay(100, token);
        Require(action.IsLoaded && action.IsAvailable, $"Initial confirmation state: loaded={action.IsLoaded}, enabled={action.IsEnabled}, available={action.IsAvailable}, window={action.XamlRoot?.ContentIslandEnvironment?.AppWindowId.Value}, activation={Microsoft.UI.Input.InputActivationListener.GetForWindowId(action.XamlRoot!.ContentIslandEnvironment.AppWindowId).State}");
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(action);
        var invoke = (IInvokeProvider)peer.GetPattern(PatternInterface.Invoke); var range = (IRangeValueProvider)peer.GetPattern(PatternInterface.RangeValue);
        Require(peer.GetAutomationControlType() == AutomationControlType.Button && range.IsReadOnly && range.Minimum == 0 && range.Maximum == 1 && peer.GetHelpText().Contains("Escape"), "Confirmation accessibility contract missing");
        bool rejected = false; try { range.SetValue(1); } catch (InvalidOperationException) { rejected = true; } Require(rejected && command.Count == 0, "Writable UIA progress triggered a command"); Mark("native accessible button exposes help and read-only progress");
        invoke.Invoke(); invoke.Invoke(); Require(command.Count == 0 && action.IsConfirming, "Single or early assisted invocation executed immediately");
        await WaitForCondition(() => action.Progress == 1, token, () => $"Assisted progress={action.Progress}, confirming={action.IsConfirming}, available={action.IsAvailable}, state={action.StatusText}"); Require(command.Count == 0, "Assisted timer executed without another deliberate activation");
        invoke.Invoke(); Require(command.Count == 1 && !action.IsConfirming && action.Progress == 0 && Equals(command.Last, "original"), "Assisted completion lost command parameter or did not reset");
        Mark("assistive activation waits for the duration and a separate final invocation");
        invoke.Invoke(); action.Cancel(); await Task.Delay(750, token); Require(command.Count == 1 && !action.IsConfirming && action.Progress == 0, "Cancelled timer completed a stale attempt"); Mark("explicit cancellation invalidates pending timer work");
        invoke.Invoke(); action.CommandParameter = "changed"; Require(!action.IsConfirming && action.Progress == 0 && command.Count == 1, "Parameter change retained armed intent");
        invoke.Invoke(); action.Mode = IndustrialConfirmationMode.Slide; Require(!action.IsConfirming && action.Progress == 0, "Mode change retained a hold attempt"); action.Mode = IndustrialConfirmationMode.Hold;
        action.Mode = IndustrialConfirmationMode.Slide; invoke.Invoke(); await WaitForCondition(() => action.Progress == 1, token);
        var translation = Part<Border>(action, "PART_SlideHandle")!.RenderTransform as Microsoft.UI.Xaml.Media.TranslateTransform;
        Require(translation is not null && action.SlideOffset > 100 && Math.Abs(translation.X - action.SlideOffset) < .01, "Full progress did not move the actual template handle");
        action.Cancel(); action.Mode = IndustrialConfirmationMode.Hold;
        Mark("parameter and mode changes cancel old intent and the rendered slide handle tracks progress");
        invoke.Invoke(); command.Allowed = false; await Task.Run(command.Raise, token); await WaitForCondition(() => !action.IsConfirming && !action.IsAvailable, token);
        command.Allowed = true; await Task.Run(command.Raise, token); await WaitForCondition(() => action.IsAvailable, token);
        invoke.Invoke(); await Task.Run(() => { command.Allowed = false; command.Raise(); command.Allowed = true; command.Raise(); }, token);
        await WaitForCondition(() => !action.IsConfirming && action.IsAvailable, token);
        Require(command.Count == 1, "Transient availability invalidation completed an old attempt");
        Mark("worker availability notifications cancel even when permission is restored before dispatch");
        invoke.Invoke(); action.IsEnabled = false; await WaitForCondition(() => !action.IsConfirming && !action.IsAvailable, token, () => $"Disabled confirmation state: enabled={action.IsEnabled}, active={action.IsConfirming}, available={action.IsAvailable}"); action.IsEnabled = true; await WaitForCondition(() => action.IsAvailable, token);
        action.HoldDuration = TimeSpan.Zero; Require(!action.IsAvailable, "Invalid duration admitted an immediate operation"); action.HoldDuration = TimeSpan.FromMilliseconds(600);
        Mark("disable and invalid durations fail closed");
        var guarded = new ConfirmSmokeCommand(); action.Command = guarded;
        invoke.Invoke(); await WaitForCondition(() => action.Progress == 1, token);
        int availability = 0; guarded.Check = () => { if (++availability == 3) action.Cancel(); return true; };
        invoke.Invoke(); Require(guarded.Count == 0 && !action.IsConfirming, "Reentrant cancellation during final availability still executed"); guarded.Check = null;
        Mark("final availability reentrancy cannot execute a cancelled request");
        bool cancelStart = false; guarded.Check = () => { if (cancelStart) { cancelStart = false; action.Cancel(); } return true; }; cancelStart = true;
        try { invoke.Invoke(); } catch (ElementNotEnabledException) { }
        Require(!action.IsConfirming && guarded.Count == 0, "Reentrant admission cancellation left a live gesture"); guarded.Check = null;
        long callback = action.RegisterPropertyChangedCallback(IndustrialConfirmAction.IsConfirmingProperty, (_, _) => { if (action.IsConfirming) action.Cancel(); });
        invoke.Invoke(); Require(!action.IsConfirming && guarded.Count == 0, "Presentation reentrancy rearmed a cancelled gesture"); action.UnregisterPropertyChangedCallback(IndustrialConfirmAction.IsConfirmingProperty, callback);
        Mark("admission and presentation callbacks cannot leave cancelled intent armed");
        var original = action.Template; var oldCancel = Part<Button>(action, "PART_Cancel")!;
        invoke.Invoke(); action.Template = (ControlTemplate)XamlReader.Load("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialConfirmAction"><TextBlock Text="Optional parts absent"/></ControlTemplate>
        """); action.ApplyTemplate(); Require(!action.IsConfirming && oldCancel.Command is null && !oldCancel.IsEnabled, "Retemplate retained old command or live gesture"); action.Template = original; action.ApplyTemplate();
        await WaitForCondition(() => Part<Button>(action, "PART_Cancel") is { IsLoaded: true }, token); Require(guarded.Subscribers == 1 && command.Subscribers == 0, "Template/command replacement duplicated observers");
        Mark("template replacement cancels and releases obsolete interactions");
        invoke.Invoke(); root.Children.Remove(action); await WaitForCondition(() => !action.IsLoaded && guarded.Subscribers == 0, token); Require(!action.IsConfirming, "Unloaded control retained gesture"); root.Children.Add(action); await WaitForCondition(() => action.IsAvailable && guarded.Subscribers == 1, token);
        Mark("unload removes command listeners and reload restores one registration");
        invoke.Invoke(); var other = new Window { Title = "DFUI confirmation activation probe", Content = new TextBlock { Text = "Window activation cancels confirmation" } }; other.Activate();
        await WaitForCondition(() => !action.IsConfirming, token); other.Close(); window.Activate(); await WaitForCondition(() => action.IsAvailable, token); Require(guarded.Count == 0, "Window deactivation completed an operation");
        Mark("native window deactivation cancels the attempt");
        root.Width = 320; await Task.Delay(120, token);
        var cancel = Part<Button>(action, "PART_Cancel")!; var point = cancel.TransformToVisual(action).TransformPoint(new()); Require(point.X >= 0 && point.X + cancel.ActualWidth <= action.ActualWidth + 1, "Narrow confirmation action overflowed"); root.Width = double.NaN;
        foreach (var theme in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        { _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(theme); await WaitForCondition(() => action.ActualTheme == (theme == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token); Require(BrushColor(action.Background, "action") == BrushColor(DfuiThemeResources.GetBrush(action, "DfSurface"), "surface"), "Confirmation theme did not update"); }
        Mark("320-DIP and light/dark templates keep semantic resources and native actions");
        int holdCount = 0, slideCount = 0;
        var status = new TextBlock { Text = "hold=0;slide=0", TextWrapping = TextWrapping.Wrap }; AutomationProperties.SetAutomationId(status, "ConfirmNativeStatus");
        void Status() => status.Text = $"hold={holdCount};slide={slideCount};active={action.IsConfirming}";
        action.Command = new ConfirmSmokeCommand(() => { holdCount++; Status(); });
        var slide = new IndustrialConfirmAction { Label = "Deliberate slide", Mode = IndustrialConfirmationMode.Slide, HoldDuration = TimeSpan.FromMilliseconds(600), Command = new ConfirmSmokeCommand(() => { slideCount++; Status(); }) };
        AutomationProperties.SetAutomationId(slide, "ConfirmNativeSlide"); root.Children.Add(slide);
        var read = new Button { Content = "Read confirmation counts" }; AutomationProperties.SetAutomationId(read, "ConfirmNativeRead"); read.Click += (_, _) =>
        {
            Status();
            if (Part<FrameworkElement>(slide, "PART_SlideTrack") is { } track && Part<FrameworkElement>(slide, "PART_SlideHandle") is { } handle)
            {
                var point = track.TransformToVisual((UIElement)window.Content).TransformPoint(new());
                WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "confirmation-geometry.json"), new { X = point.X, Y = point.Y, Width = track.ActualWidth, Height = track.ActualHeight, HandleWidth = handle.ActualWidth, Scale = track.XamlRoot.RasterizationScale });
            }
        }; root.Children.Add(read); root.Children.Add(status);
        var change = new Button { Content = "Change hold target" }; AutomationProperties.SetAutomationId(change, "ConfirmNativeChange"); change.Click += (_, _) => action.CommandParameter = Guid.NewGuid(); root.Children.Add(change);
        await WaitForCondition(() => slide.IsAvailable, token); Mark("independent hold and slide controls expose harmless native input fixtures");
        await CaptureIndustrialPresentation(action, "hold confirmation");
        await CaptureIndustrialPresentation(slide, "slide confirmation");
        return checks.ToArray();
    }
    private sealed class ConfirmSmokeCommand(Action? execute = null) : ICommand
    {
        private EventHandler? _changed;
        /// <summary>
        /// 记录 ConfirmSmokeCommand 场景中的 Subscribers，用于核对预期和实际行为。
        /// <para>Captures subscribers for comparing expected and observed behavior in ConfirmSmokeCommand.</para>
        /// </summary>
        public int Subscribers { get; private set; }
        /// <summary>
        /// 供 ConfirmSmokeCommand 核对 Count 的当前观测值，并发更新后应重新读取。
        /// <para>Observed count in ConfirmSmokeCommand. Read again after concurrent updates.</para>
        /// </summary>
        public int Count { get; private set; }
        /// <summary>
        /// 记录 ConfirmSmokeCommand 场景中的 Last，用于核对预期和实际行为。
        /// <para>Captures last for comparing expected and observed behavior in ConfirmSmokeCommand.</para>
        /// </summary>
        public object? Last { get; private set; }
        /// <summary>
        /// 供 ConfirmSmokeCommand 在处理 Allowed 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for allowed in ConfirmSmokeCommand. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Allowed { get; set; } = true;
        /// <summary>
        /// 记录 ConfirmSmokeCommand 场景中的 Check，用于核对预期和实际行为。
        /// <para>Captures check for comparing expected and observed behavior in ConfirmSmokeCommand.</para>
        /// </summary>
        public Func<bool>? Check { get; set; }
        /// <summary>
        /// 在 ConfirmSmokeCommand 的 Can Execute Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies ConfirmSmokeCommand subscribers of Can Execute Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler? CanExecuteChanged { add { _changed += value; Subscribers++; } remove { _changed -= value; Subscribers--; } }
        /// <inheritdoc />
        /// <remarks>
        /// 判断当前上下文能否触发命令，结果仅对检查时刻有效。
        /// <para>Checks command availability for the current context at the time of the call.</para>
        /// </remarks>
        public bool CanExecute(object? value) => Allowed && (Check?.Invoke() ?? true);
        /// <inheritdoc />
        /// <remarks>
        /// 执行当前命令，调用前应核对参数和可执行状态。
        /// <para>Invokes the command with its current context after checking availability and input.</para>
        /// </remarks>
        public void Execute(object? value) { Count++; Last = value; execute?.Invoke(); }
        /// <summary>
        /// ConfirmSmokeCommand 处理 Raise 时使用 Invoke，结果受本次调用上下文约束。
        /// <para>Uses Invoke in the ConfirmSmokeCommand path for raise.</para>
        /// </summary>
        public void Raise() => _changed?.Invoke(this, EventArgs.Empty);
    }
}
#endif
