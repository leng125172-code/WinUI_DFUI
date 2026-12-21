// ============================================================================
// 文件名称 / File Name   : App.NumPadChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 NumPadChecks.cs / Renamed from NumPadChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查数字键盘录入。
//                          Checks numeric keypad input in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对数字键盘。
//                          Checks numeric entry using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.ComponentModel;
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
/// 验证 NumPad 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for NumPad.</para>
/// </summary>
public partial class App
{
    private void LaunchNumPad(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Spacing = 12 };
        var title = new TextBlock { Text = "Numeric keypad checks running" }; root.Children.Add(title);
        var scroll = new ScrollViewer { Content = root, Padding = new Thickness(20) }; AutomationProperties.SetAutomationId(scroll, "NumPadNativeScroll");
        var window = new Window { Title = "DFUI Numeric Keypad Package Smoke", Content = scroll };
        PrepareSystemAcceptance(window);
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try { var checks = await VerifyNumPad(root, token); title.Text = "NUMPAD PASSED"; WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast }); }
            catch (Exception error) { title.Text = "NUMPAD FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private static void NumKey(IndustrialNumPad pad, string name)
    {
        var key = Part<Button>(pad, "PART_" + name) ?? throw new InvalidOperationException("Numeric key missing: " + name);
        ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(key).GetPattern(PatternInterface.Invoke)).Invoke();
    }
    private static void NumEntry(IndustrialNumPad pad, params string[] keys) { NumKey(pad, "Clear"); foreach (string key in keys) NumKey(pad, key); }
    private async Task<string[]> VerifyNumPad(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>();
        void Mark(string text) { checks.Add(text); WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "numpad-progress.json"), checks.ToArray()); }
        var pad = new IndustrialNumPad { Minimum = -100, Maximum = 100, Value = 12.5, CultureName = "en-US" };
        AutomationProperties.SetAutomationId(pad, "NumPadNativeEmbedded"); root.Children.Add(pad);
        await WaitForCondition(() => pad.IsLoaded && Part<Button>(pad, "PART_Confirm") is { IsLoaded: true }, token);
        Require(FrameworkElementAutomationPeer.CreatePeerForElement(pad).GetAutomationControlType() == AutomationControlType.Group && pad.CanConfirm, "Numeric group accessibility missing");
        foreach (string name in new[] { "0", "1", "Decimal", "Sign", "Backspace", "Clear", "Confirm", "Cancel" })
        { var key = Part<Button>(pad, "PART_" + name)!; Require(key.ActualHeight >= 44 && key.ActualWidth >= 44 && !string.IsNullOrEmpty(FrameworkElementAutomationPeer.CreatePeerForElement(key).GetName()), "Touch key or accessible label missing: " + name); }
        Mark("templated numeric editor exposes named native buttons with at least 44-DIP targets");
        int commits = 0; bool recursive = true;
        pad.ValueCommitted += (_, _) => { commits++; recursive = pad.TryConfirm(); };
        NumEntry(pad, "Sign", "1", "2", "Decimal"); Require(!pad.CanConfirm && pad.Value == 12.5 && commits == 0, "Incomplete draft changed the committed value");
        NumKey(pad, "5"); Require(pad.CanConfirm, "Valid signed decimal not ready"); NumKey(pad, "Confirm");
        Require(pad.Value == -12.5 && commits == 1 && !recursive && !pad.CanConfirm && !pad.TryConfirm(), "Numeric confirmation repeated or lost its value");
        Mark("signed decimal drafts commit exactly once and synchronous recursive confirmation is rejected");
        NumEntry(pad, "1", "0", "1"); Require(!pad.CanConfirm && !pad.TryConfirm() && pad.Value == -12.5, "Out-of-range draft was clamped or committed");
        NumKey(pad, "Backspace"); Require(pad.CanConfirm && pad.DisplayText == "10", "Backspace did not repair range error"); NumKey(pad, "Cancel"); Require(pad.DisplayText == "-12.5" && pad.Value == -12.5, "Cancel did not restore committed seed");
        Mark("range errors never clamp values and cancel restores the committed seed");
        pad.AllowDecimal = false; Require(!pad.CanConfirm && !Part<Button>(pad, "PART_Decimal")!.IsEnabled, "Integer restriction did not revalidate fractional seed");
        NumEntry(pad, "4", "2"); NumKey(pad, "Confirm"); Require(pad.Value == 42, "Whole-number confirmation failed");
        pad.AllowNegative = false; Require(!Part<Button>(pad, "PART_Sign")!.IsEnabled, "Unsigned mode still exposes a sign key"); pad.AllowNegative = true; pad.AllowDecimal = true;
        pad.CultureName = "de-DE"; pad.Value = -1.5; Require(pad.DisplayText == "-1,5" && (string)Part<Button>(pad, "PART_Decimal")!.Content == ",", "Locale separator did not reach display and key label");
        NumKey(pad, "Backspace"); Require(pad.DisplayText == "-1," && !pad.CanConfirm, "Localized trailing fraction was accepted");
        pad.CultureName = "bad/culture"; Require(!pad.CanConfirm && !pad.TryConfirm(), "Invalid culture silently admitted a value"); pad.CultureName = "en-US";
        Mark("integer, sign and locale policies update keys and validation without silently changing values");
        pad.Value = 5; double before = pad.Value;
        long callback = pad.RegisterPropertyChangedCallback(IndustrialNumPad.CanConfirmProperty, (_, _) => { if (!pad.CanConfirm) pad.Minimum = 10; });
        Require(!pad.TryConfirm() && pad.Value == before, "Presentation callback invalidation still changed the value"); pad.UnregisterPropertyChangedCallback(IndustrialNumPad.CanConfirmProperty, callback); pad.Minimum = -100;
        pad.Reset();
        callback = pad.RegisterPropertyChangedCallback(IndustrialNumPad.CanConfirmProperty, (_, _) => { if (!pad.CanConfirm) pad.IsEnabled = false; });
        Require(!pad.TryConfirm() && pad.Value == before, "Disabled admission changed the value"); pad.UnregisterPropertyChangedCallback(IndustrialNumPad.CanConfirmProperty, callback); pad.IsEnabled = true;
        await WaitForCondition(() => pad.IsEnabled && pad.CanConfirm, token); Require(pad.TryConfirm(), "A cancelled admission permanently consumed its draft");
        NumEntry(pad, "6");
        int notificationsBefore = commits;
        callback = pad.RegisterPropertyChangedCallback(IndustrialNumPad.ValueProperty, (_, _) => pad.Minimum = 10);
        Require(pad.TryConfirm() && pad.Value == 6 && commits == notificationsBefore + 1, "Post-commit policy callback suppressed an already-published value"); pad.UnregisterPropertyChangedCallback(IndustrialNumPad.ValueProperty, callback); pad.Minimum = -100;
        EventHandler<IndustrialNumberCommittedEventArgs> throwing = (_, _) => throw new InvalidOperationException("Expected subscriber exception");
        pad.ValueCommitted += throwing; bool caught = false; try { pad.Reset(); pad.TryConfirm(); } catch (InvalidOperationException) { caught = true; } finally { pad.ValueCommitted -= throwing; }
        pad.Reset(); Require(caught && pad.TryConfirm(), "Subscriber exception permanently locked confirmation");
        Mark("presentation reentrancy prevents stale writes and a throwing subscriber cannot lock later sessions");
        var original = pad.Template; var oldKey = Part<Button>(pad, "PART_1")!; pad.Reset(); string oldDraft = pad.DisplayText;
        pad.Template = (ControlTemplate)XamlReader.Load("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialNumPad"><TextBlock Text="Replacement template without optional parts"/></ControlTemplate>
        """); pad.ApplyTemplate();
        ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(oldKey).GetPattern(PatternInterface.Invoke)).Invoke(); Require(pad.DisplayText == oldDraft, "Obsolete template key still edited a draft");
        pad.Template = original; pad.ApplyTemplate(); await WaitForCondition(() => Part<Button>(pad, "PART_1") is { IsLoaded: true }, token);
        NumEntry(pad, "9"); root.Children.Remove(pad); await WaitForCondition(() => !pad.IsLoaded, token); Require(!pad.TryConfirm(), "Unloaded editor accepted its old draft"); root.Children.Add(pad); await WaitForCondition(() => pad.IsLoaded, token); Require(pad.DisplayText == pad.Value.ToString(System.Globalization.CultureInfo.GetCultureInfo("en-US")), "Reload retained uncommitted draft");
        Mark("replacement templates detach obsolete buttons and unload discards pending drafts");
        root.Width = 280; await Task.Delay(100, token);
        foreach (string name in new[] { "0", "Sign", "Decimal", "Confirm", "Backspace" })
        { var key = Part<Button>(pad, "PART_" + name)!; var point = key.TransformToVisual(pad).TransformPoint(new()); Require(point.X >= 0 && point.X + key.ActualWidth <= pad.ActualWidth + 1, "Narrow keypad overflowed"); }
        root.Width = double.NaN;
        foreach (var theme in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        { _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(theme); await WaitForCondition(() => pad.ActualTheme == (theme == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token); Require(BrushColor(pad.Background, "pad") == BrushColor(DfuiThemeResources.GetBrush(pad, "DfSurface"), "surface"), "Keypad theme did not update"); }
        Mark("280-DIP layout and live light/dark resources retain native keys");
        var model = new NumPadSmokeModel();
        var target = new NumberBox { Minimum = -100, Maximum = 100, DataContext = model, Style = (Style)Resources["DfNumberBox"] };
        target.SetBinding(NumberBox.ValueProperty, new Binding { Path = new PropertyPath(nameof(NumPadSmokeModel.Value)), Mode = BindingMode.TwoWay });
        root.Children.Insert(1, target); await WaitForCondition(() => target.IsLoaded && target.Value == 25, token);
        var flyout = DfuiNumPad.ShowFor(target); var editor = (IndustrialNumPad)flyout.Content;
        await WaitForCondition(() => editor.IsLoaded, token); NumEntry(editor, "4", "2"); Require(model.Value == 25 && target.Value == 25, "Popup edited its target before confirmation"); NumKey(editor, "Confirm");
        await WaitForCondition(() => !editor.IsLoaded && target.Value == 42 && model.Value == 42, token);
        Require(!editor.IsEnabled && !editor.TryConfirm(), "Closed single-use popup retained editable content");
        model.Value = 31; await WaitForCondition(() => target.Value == 31, token); Require(target.GetBindingExpression(NumberBox.ValueProperty) is not null, "Popup confirmation replaced two-way binding");
        Mark("real NumberBox popup updates a two-way binding only on confirmation and preserves later source updates");
        flyout = DfuiNumPad.ShowFor(target); editor = (IndustrialNumPad)flyout.Content;
        await WaitForCondition(() => editor.IsLoaded, token); Require(editor.Value == 31, "Reopen did not seed latest target"); NumEntry(editor, "8"); NumKey(editor, "Cancel"); await WaitForCondition(() => !editor.IsLoaded, token); Require(model.Value == 31, "Popup cancellation overwrote target");
        flyout = DfuiNumPad.ShowFor(target); editor = (IndustrialNumPad)flyout.Content; await WaitForCondition(() => editor.IsLoaded, token); NumEntry(editor, "9"); model.Value = 32;
        await WaitForCondition(() => !editor.IsEnabled && !editor.IsLoaded, token); Require(!editor.TryConfirm() && model.Value == 32, "Stale popup overwrote external target change");
        flyout = DfuiNumPad.ShowFor(target); editor = (IndustrialNumPad)flyout.Content; await WaitForCondition(() => editor.IsLoaded, token);
        var replaced = editor; NumEntry(replaced, "9");
        flyout = DfuiNumPad.ShowFor(target); editor = (IndustrialNumPad)flyout.Content; await WaitForCondition(() => editor.IsLoaded, token);
        Require(!replaced.IsEnabled && !replaced.TryConfirm() && model.Value == 32, "Opening another session left the replaced session writable"); flyout.Hide(); await WaitForCondition(() => !editor.IsLoaded, token);
        Mark("cancel preserves the target and an external value change invalidates the old popup session");
        flyout = DfuiNumPad.ShowFor(target); editor = (IndustrialNumPad)flyout.Content; await WaitForCondition(() => editor.IsLoaded, token); target.Maximum = 30;
        await WaitForCondition(() => !editor.IsLoaded, token); Require(!editor.TryConfirm(), "Changed bounds retained a writable popup"); target.Maximum = 100;
        flyout = DfuiNumPad.ShowFor(target); editor = (IndustrialNumPad)flyout.Content; await WaitForCondition(() => editor.IsLoaded, token); root.Children.Remove(target);
        await WaitForCondition(() => !editor.IsLoaded, token); Require(!editor.TryConfirm(), "Unloaded target retained a writable popup");
        Mark("target range changes and target unload close and detach popup sessions");
        root.Children.Clear();
        pad = new IndustrialNumPad { Minimum = -100, Maximum = 100, Value = 12.5, CultureName = "en-US" }; AutomationProperties.SetAutomationId(pad, "NumPadNativeEmbedded");
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap }; AutomationProperties.SetAutomationId(status, "NumPadNativeStatus");
        int inputCommits = 0; void Status() => status.Text = $"commits={inputCommits};value={pad.Value.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}";
        pad.ValueCommitted += (_, _) => { inputCommits++; Status(); }; root.Children.Add(pad); root.Children.Add(status); Status();
        target = new NumberBox { Minimum = -100, Maximum = 100, Value = 25, Style = (Style)Resources["DfNumberBox"] }; AutomationProperties.SetAutomationId(target, "NumPadNativeTarget"); root.Children.Add(target);
        var open = new Button { Content = "Open associated keypad" }; AutomationProperties.SetAutomationId(open, "NumPadNativeOpen"); open.Click += (_, _) => DfuiNumPad.ShowFor(target); root.Children.Add(open);
        await WaitForCondition(() => pad.IsLoaded && target.IsLoaded, token);
        await CaptureIndustrialPresentation(pad, "embedded numeric keypad");
        return checks.ToArray();
    }
    private sealed class NumPadSmokeModel : INotifyPropertyChanged
    {
        private double _value = 25;
        /// <summary>
        /// 由当前实例的 <c>_value; set { _value = value; PropertyChanged?.Invoke(this, new(nameof(Value))); } }</c> 计算，读取时以 NumPadSmokeModel 的状态为准。
        /// <para>Derived from <c>_value; set { _value = value; PropertyChanged?.Invoke(this, new(nameof(Value))); } }</c> in the current NumPadSmokeModel context.</para>
        /// </summary>
        public double Value { get => _value; set { _value = value; PropertyChanged?.Invoke(this, new(nameof(Value))); } }
        /// <summary>
        /// 在 NumPadSmokeModel 的 Property Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies NumPadSmokeModel subscribers of Property Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
#endif
