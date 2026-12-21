// ============================================================================
// 文件名称 / File Name   : App.NativeInputChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 NativeInputChecks.cs / Renamed from NativeInputChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查原生输入控件与模型的绑定。
//                          Checks native input bindings in the package consumer.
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using WinUI.DFUI.Hosting;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 在 NativeInputChecks 中隔离 App 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for App within NativeInputChecks.</para>
/// </summary>
public partial class App
{
    private void LaunchNativeInputs(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Width = 680, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Left };
        var status = new TextBlock { Text = "Native input checks running" };
        root.Children.Add(status);
        var window = new Window { Title = "DFUI Native Input Package Smoke", Content = new ScrollViewer { Content = root, Padding = new Thickness(20) } };
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try
            {
                var checks = await VerifyNativeInputs(root, token);
                status.Text = "NATIVE INPUTS PASSED";
                WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale,
                    SystemHighContrast = new AccessibilitySettings().HighContrast });
            }
            catch (Exception error) { status.Text = "NATIVE INPUTS FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }

    private async Task<string[]> VerifyNativeInputs(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>();
        var text = new TextBox();
        var number = new NumberBox { Value = 25, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
        var suggest = new AutoSuggestBox();
        var check = new CheckBox { Content = "Selected", IsChecked = true };
        var toggle = new ToggleSwitch { IsOn = true };
        var slider = new Slider { Value = 60 };
        var radioGroup = new RadioButtons { MaxColumns = 2 };
        radioGroup.Items.Add("Normal"); radioGroup.Items.Add("Priority"); radioGroup.SelectedIndex = 0;
        var combo = new ComboBox(); combo.Items.Add("Standard"); combo.Items.Add("Maintenance"); combo.SelectedIndex = 0;
        Control[] controls = [text, new PasswordBox(), number, suggest, new DatePicker(), new CalendarDatePicker(), new TimePicker(),
            check, new RadioButton { Content = "Radio" }, radioGroup, toggle, combo, slider];
        foreach (var control in controls)
        {
            string key = "Df" + control.GetType().Name;
            Require(Resources.TryGetValue(key, out var value) && value is Style, "Missing native style " + key);
            control.Style = (Style)value;
            root.Children.Add(control);
            await WaitForLoaded(control, control, token);
            control.ApplyTemplate();
            await WaitForCondition(() => Descendants(control).Any(), token);
            Require(control.FontSize == 14 && control.MinHeight == 36 && control.Template is not null, "Native template or preset lost: " + key);
            Require(control.Style.Setters.OfType<Setter>().All(item => item.Property != Control.TemplateProperty), "Preset replaced a native template: " + key);
            checks.Add(key + " resolves and retains its native template");
        }
        var model = new NativeInputModel();
        text.SetBinding(TextBox.TextProperty, new Binding { Source = model, Path = new PropertyPath(nameof(NativeInputModel.Text)), Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        model.Text = "model update";
        await WaitForCondition(() => text.Text == "model update", token);
        text.Text = "view update";
        await WaitForCondition(() => model.Text == "view update", token);
        checks.Add("styled text editor preserves two-way bindings");

        var theme = _lifecycle.GetRequiredService<IDfuiThemeService>();
        foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        {
            theme.SetTheme(mode);
            await WaitForCondition(() => text.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light)
                && BrushColor(text.Foreground, "text foreground") == BrushColor(DfuiThemeResources.GetBrush(text, "DfInk"), "industrial ink"), token);
            Require(text.GetBindingExpression(TextBox.TextProperty) is not null && text.Text == model.Text, "Theme refresh replaced an input binding.");
            checks.Add(mode + " native input foreground follows the industrial palette without replacing bindings");
        }
        if (!new AccessibilitySettings().HighContrast)
        {
            theme.SetAccentColor(DfuiAccentPresets.SafetyOrange);
            await Task.Delay(150, token);
            var warm = ReadFills();
            theme.SetAccentColor(DfuiAccentPresets.ProtocolCyan);
            await Task.Delay(150, token);
            var cool = ReadFills();
            Require(warm.Zip(cool).All(pair => pair.First.R > pair.First.B && pair.Second.B > pair.Second.R),
                "Styled native toggle/check/slider fills did not follow the accent palette: " + string.Join(", ", warm.Zip(cool).Select(pair => $"{pair.First}→{pair.Second}")));
            checks.Add("styled checkbox toggle and slider retain live native accent states");
        }
        else checks.Add("active system high contrast retains native selection colors");
        var disabled = new TextBox { Style = (Style)Resources["DfTextBox"], IsEnabled = false, Text = "Locked" };
        root.Children.Add(disabled);
        await WaitForLoaded(disabled, disabled, token);
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(disabled);
        Require(!peer.IsEnabled() && !disabled.Focus(FocusState.Programmatic), "Disabled editor still accepts focus.");
        checks.Add("disabled native editor keeps its automation and focus behavior");
        Require(Descendants(number).OfType<TextBox>().Any() && Descendants(suggest).OfType<TextBox>().Any()
            && !number.IsTabStop && number.SelectionFlyout is not null && !suggest.IsTabStop && suggest.TextBoxStyle is not null
            && suggest.HorizontalContentAlignment == HorizontalAlignment.Stretch && !radioGroup.IsTabStop
            && radioGroup.TabNavigation == Microsoft.UI.Xaml.Input.KeyboardNavigationMode.Once,
            "Compound native editors lost their editor, tab-stop or selection defaults.");
        checks.Add("number and suggestion controls retain native inner editors");
        root.Width = 320;
        await WaitForCondition(() => Math.Abs(root.ActualWidth - 320) < 1 && controls.All(item => item.ActualWidth <= 320.5), token);
        checks.Add("native presets fit a 320 DIP layout without fixed field widths");
        root.Width = 680;
        theme.SetAccentColor(DfuiAccentPresets.SignalYellow);
        return checks.ToArray();

        Windows.UI.Color[] ReadFills() => [
            BrushColor(Part<Rectangle>(toggle, "SwitchKnobBounds")?.Fill, "toggle"),
            BrushColor(Part<Rectangle>(check, "NormalRectangle")?.Fill, "checkbox"),
            BrushColor(Part<Rectangle>(slider, "HorizontalDecreaseRect")?.Fill, "slider")];
    }

    /// <summary>
    /// 在 NativeInputChecks 中隔离 NativeInputModel 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for NativeInputModel within NativeInputChecks.</para>
    /// </summary>
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class NativeInputModel : INotifyPropertyChanged
    {
        private string _text = "Initial";
        /// <summary>
        /// 由当前实例的 <c>_text; set { _text = value; PropertyChanged?.Invoke(this, new(nameof(Text))); } }</c> 计算，读取时以 NativeInputModel 的状态为准。
        /// <para>Derived from <c>_text; set { _text = value; PropertyChanged?.Invoke(this, new(nameof(Text))); } }</c> in the current NativeInputModel context.</para>
        /// </summary>
        public string Text { get => _text; set { _text = value; PropertyChanged?.Invoke(this, new(nameof(Text))); } }
        /// <summary>
        /// 在 NativeInputModel 的 Property Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies NativeInputModel subscribers of Property Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
#endif
