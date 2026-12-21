// ============================================================================
// 文件名称 / File Name   : App.PopupChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 PopupChecks.cs / Renamed from PopupChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查弹出层的打开和关闭。
//                          Checks popup opening and dismissal in the package consumer.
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
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Input;
using WinUI.DFUI.Hosting;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 在 PopupChecks 中隔离 App 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for App within PopupChecks.</para>
/// </summary>
public partial class App
{
    private void LaunchPopups(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Width = 520, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Left };
        var status = new TextBlock { Text = "Popup checks running" };
        var anchor = new Button { Content = "Owned popup anchor" };
        root.Children.Add(status); root.Children.Add(anchor);
        var window = new Window { Title = "DFUI Popup Package Smoke", Content = new ScrollViewer { Content = root, Padding = new Thickness(20) } };
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try
            {
                var checks = await VerifyPopups(root, anchor, token);
                status.Text = "POPUPS PASSED";
                WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale,
                    SystemHighContrast = new AccessibilitySettings().HighContrast });
            }
            catch (Exception error) { status.Text = "POPUPS FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<string[]> VerifyPopups(StackPanel root, Button anchor, CancellationToken token)
    {
        await WaitForLoaded(root, anchor, token);
        var checks = new List<string>();
        var compact = new Button { Content = "Compact toolbar action", Style = (Style)Resources["DfCompactButton"], Height = 32 };
        var standard = new Button { Content = "Standard action", Style = (Style)Resources["DfPlainButton"], Height = 32 };
        root.Children.Add(compact); root.Children.Add(standard);
        await WaitForLoaded(compact, compact, token);
        root.UpdateLayout();
        Require(Math.Abs(compact.ActualHeight - 32) < 0.1 && standard.ActualHeight >= 38,
            "Compact Button must fit its 32 DIP toolbar slot without changing standard Button density.");
        checks.Add("compact toolbar button fits its slot while standard actions retain their minimum height");
        var compactPeer = FrameworkElementAutomationPeer.CreatePeerForElement(compact);
        Require(compactPeer.GetPattern(PatternInterface.Invoke) is IInvokeProvider && compact.Focus(FocusState.Keyboard),
            "Compact Button lost native invocation or keyboard focus.");
        checks.Add("compact button preserves native invocation and keyboard focus");
        root.Children.Remove(compact); root.Children.Remove(standard);
        Control[] controls = [new ContentDialog(), new FlyoutPresenter(), new MenuFlyoutPresenter(), new MenuFlyoutItem(),
            new MenuFlyoutSubItem(), new ToggleMenuFlyoutItem(), new MenuFlyoutSeparator(), new ToolTip()];
        foreach (var control in controls)
        {
            string key = "Df" + control.GetType().Name;
            Require(Resources.TryGetValue(key, out var value) && value is Style, "Missing popup preset " + key);
            control.Style = (Style)value;
            Require(control.Style.Setters.OfType<Setter>().All(s => s.Property != Control.TemplateProperty), "Replaced native template: " + key);
            Require(control is MenuFlyoutSeparator || control.Style.BasedOn is not null, "Missing native base: " + key);
            checks.Add(key + " resolves without replacing its native template");
        }
        Require(Resources["DfContentDialogTitleTemplate"] is DataTemplate
            && ((Style)Resources["DfContentDialog"]).Setters.OfType<Setter>().All(s => s.Property != ContentDialog.TitleTemplateProperty), "String title template must be optional");
        checks.Add("optional string title template preserves the native arbitrary-title contract");
        var model = new PopupStateModel();
        var dialog = (ContentDialog)controls[0];
        dialog.XamlRoot = root.XamlRoot;
        dialog.RequestedTheme = root.ActualTheme;
        dialog.SetBinding(ContentDialog.TitleProperty, new Binding { Source = model, Path = new PropertyPath(nameof(PopupStateModel.Note)) });
        dialog.Content = new TextBox { Text = "Device", Style = (Style)Resources["DfTextBox"] };
        dialog.PrimaryButtonText = "Save"; dialog.CloseButtonText = "Cancel"; dialog.IsPrimaryButtonEnabled = false;
        dialog.DefaultButton = ContentDialogButton.Primary;
        object argument = new(); int calls = 0;
        var command = new RelayCommand<object?>(value => { Require(ReferenceEquals(value, argument), "Menu/dialog argument lost"); calls++; });
        dialog.PrimaryButtonCommand = command; dialog.PrimaryButtonCommandParameter = argument;
        try
        {
            var operation = dialog.ShowAsync();
            await WaitForCondition(() => dialog.IsLoaded && Part<Button>(dialog, "PrimaryButton") is not null, token);
            var primary = Part<Button>(dialog, "PrimaryButton")!;
            Require(!primary.IsEnabled && !dialog.IsTabStop && dialog.Template is not null && dialog.PrimaryButtonStyle is not null, "Dialog native defaults lost");
            model.Note = "Bound title";
            await WaitForCondition(() => (string)dialog.Title == model.Note, token);
            dialog.IsPrimaryButtonEnabled = true;
            await WaitForCondition(() => primary.IsEnabled, token);
            ((IInvokeProvider)new ButtonAutomationPeer(primary).GetPattern(PatternInterface.Invoke)).Invoke();
            Require(await operation == ContentDialogResult.Primary && calls == 1 && dialog.GetBindingExpression(ContentDialog.TitleProperty) is not null, "Dialog result, command or binding changed");
            checks.Add("native dialog preserves enabled state, command argument, title binding and primary result");
        }
        finally { dialog.Hide(); }

        var editor = new TextBox { Style = (Style)Resources["DfTextBox"], MinWidth = 200 };
        editor.SetBinding(TextBox.TextProperty, new Binding { Source = model, Path = new PropertyPath(nameof(PopupStateModel.Note)), Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        var flyout = new Flyout { FlyoutPresenterStyle = (Style)Resources["DfFlyoutPresenter"], Content = editor };
        bool flyoutClosed = false;
        flyout.Closed += (_, _) => flyoutClosed = true;
        var theme = _lifecycle.GetRequiredService<IDfuiThemeService>();
        try
        {
            foreach (var mode in new[] { DfuiThemeMode.Light, DfuiThemeMode.Dark })
            {
                theme.SetTheme(mode);
                anchor.Focus(FocusState.Programmatic);
                flyoutClosed = false;
                flyout.ShowAt(anchor);
                await WaitForCondition(() => OwnPopupElements(root).OfType<FlyoutPresenter>().Any(p => p.IsLoaded), token);
                var presenter = OwnPopupElements(root).OfType<FlyoutPresenter>().Single(p => p.IsLoaded);
                await WaitForCondition(() => presenter.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token);
                Require(presenter.Template is not null && !presenter.IsTabStop
                    && presenter.HorizontalContentAlignment == HorizontalAlignment.Stretch
                    && BrushColor(presenter.Background, "flyout surface") == BrushColor(DfuiThemeResources.GetBrush(presenter, "DfSurface"), "industrial surface")
                    && BrushColor(presenter.Foreground, "flyout ink") == BrushColor(DfuiThemeResources.GetBrush(presenter, "DfInk"), "industrial ink"), "Flyout template, focus defaults or theme mismatch");
                editor.Text = "Device " + mode;
                await WaitForCondition(() => model.Note == editor.Text, token);
                flyout.Hide();
                await WaitForCondition(() => flyoutClosed && !editor.IsLoaded, token);
                checks.Add(mode + " cached native flyout retains themed surface, focus defaults and two-way binding");
            }
        }
        finally { flyout.Hide(); }

        var menu = new MenuFlyout { MenuFlyoutPresenterStyle = (Style)Resources["DfMenuFlyoutPresenter"] };
        var item = new MenuFlyoutItem { Text = "Execute", Style = (Style)Resources["DfMenuFlyoutItem"], Command = command, CommandParameter = argument };
        var toggle = new ToggleMenuFlyoutItem { Text = "Simulation", Style = (Style)Resources["DfToggleMenuFlyoutItem"] };
        toggle.SetBinding(ToggleMenuFlyoutItem.IsCheckedProperty, new Binding { Source = model, Path = new PropertyPath(nameof(PopupStateModel.Checked)), Mode = BindingMode.TwoWay });
        var disabled = new MenuFlyoutItem { Text = "Unavailable", IsEnabled = false, Style = (Style)Resources["DfMenuFlyoutItem"] };
        var sub = new MenuFlyoutSubItem { Text = "More", Style = (Style)Resources["DfMenuFlyoutSubItem"] };
        var child = new MenuFlyoutItem { Text = "Child", Style = (Style)Resources["DfMenuFlyoutItem"] };
        sub.Items.Add(child);
        var separator = (MenuFlyoutSeparator)controls[6];
        menu.Items.Add(item); menu.Items.Add(toggle); menu.Items.Add(separator); menu.Items.Add(sub); menu.Items.Add(disabled);
        bool menuClosed = false;
        menu.Closed += (_, _) => menuClosed = true;
        try
        {
            menu.ShowAt(anchor);
            await WaitForLoaded(toggle, toggle, token);
            var presenter = OwnPopupElements(root).OfType<MenuFlyoutPresenter>().First(p => p.IsLoaded);
            Require(presenter.Template is not null && separator.Template is not null && toggle.Template is not null
                && BrushColor(presenter.Background, "menu surface") == BrushColor(DfuiThemeResources.GetBrush(presenter, "DfSurface"), "industrial surface"), "Menu native templates or palette lost");
            ((IToggleProvider)FrameworkElementAutomationPeer.CreatePeerForElement(toggle).GetPattern(PatternInterface.Toggle)).Toggle();
            await WaitForCondition(() => model.Checked, token);
            checks.Add("native toggle menu updates its two-way check binding");
            menu.Hide();
            await WaitForCondition(() => menuClosed && !item.IsLoaded, token);
            menuClosed = false;
            menu.ShowAt(anchor); await WaitForLoaded(item, item, token);
            Require(!FrameworkElementAutomationPeer.CreatePeerForElement(disabled).IsEnabled() && !disabled.Focus(FocusState.Programmatic), "Disabled menu item accepts interaction");
            ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(item).GetPattern(PatternInterface.Invoke)).Invoke();
            await WaitForCondition(() => calls == 2, token);
            checks.Add("native menu retains command parameter, single execution and disabled-item semantics");
            menu.Hide(); await WaitForCondition(() => menuClosed && !item.IsLoaded, token);
            menuClosed = false;
            menu.ShowAt(anchor); await WaitForLoaded(sub, sub, token);
            ((IExpandCollapseProvider)FrameworkElementAutomationPeer.CreatePeerForElement(sub).GetPattern(PatternInterface.ExpandCollapse)).Expand();
            await WaitForLoaded(child, child, token);
            Require(child.Template is not null && sub.Template is not null, "Native submenu failed to expand");
            checks.Add("native submenu expansion and child templates remain available");
            menu.Hide(); await WaitForCondition(() => menuClosed && !item.IsLoaded, token);
        }
        finally { menu.Hide(); }
        var tip = (ToolTip)controls[7];
        tip.XamlRoot = root.XamlRoot; tip.PlacementTarget = anchor; tip.RequestedTheme = root.ActualTheme;
        ToolTipService.SetToolTip(anchor, tip);
        tip.Content = string.Concat(Enumerable.Repeat("Device details wrap within the native tooltip bounds. ", 8));
        anchor.Focus(FocusState.Programmatic);
        var focused = FocusManager.GetFocusedElement(root.XamlRoot);
        try
        {
            tip.IsOpen = true;
            await WaitForLoaded(tip, tip, token);
            Require(tip.Template is not null && tip.ActualWidth <= tip.MaxWidth + 1 && tip.MaxWidth == 320
                && BrushColor(tip.Background, "tooltip surface") == BrushColor(DfuiThemeResources.GetBrush(tip, "DfSurface"), "industrial surface")
                && BrushColor(tip.Foreground, "tooltip ink") == BrushColor(DfuiThemeResources.GetBrush(tip, "DfInk"), "industrial ink")
                && ReferenceEquals(FocusManager.GetFocusedElement(root.XamlRoot), focused)
                && FrameworkElementAutomationPeer.CreatePeerForElement(tip).GetAutomationControlType() == AutomationControlType.ToolTip,
                "Tooltip lost native wrapping, bounds, focus or automation semantics");
            checks.Add("native tooltip wraps within 320 DIP and exposes its peer without stealing focus");
        }
        finally { tip.IsOpen = false; }
        await VerifyDialogService(root, checks, token);
        theme.SetTheme(DfuiThemeMode.Light);
        return checks.ToArray();
    }
    private static IEnumerable<DependencyObject> OwnPopupElements(FrameworkElement root) => VisualTreeHelper.GetOpenPopupsForXamlRoot(root.XamlRoot)
        .Where(p => p.Child is not null).SelectMany(p => Descendants(p.Child).Prepend(p.Child));
    /// <summary>
    /// 在 PopupChecks 中隔离 PopupStateModel 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for PopupStateModel within PopupChecks.</para>
    /// </summary>
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class PopupStateModel : ObservableObject
    {
        private string _note = "Device"; private bool _checked;
        /// <summary>
        /// 由当前实例的 <c>_note; set =&gt; SetProperty(ref _note, value); }</c> 计算，读取时以 PopupStateModel 的状态为准。
        /// <para>Derived from <c>_note; set =&gt; SetProperty(ref _note, value); }</c> in the current PopupStateModel context.</para>
        /// </summary>
        public string Note { get => _note; set => SetProperty(ref _note, value); }
        /// <summary>
        /// 供 PopupStateModel 在处理 Checked 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for checked in PopupStateModel. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Checked { get => _checked; set => SetProperty(ref _checked, value); }
    }
}
#endif
