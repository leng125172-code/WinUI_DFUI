// ============================================================================
// 文件名称 / File Name   : App.NavigationChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 NavigationChecks.cs / Renamed from NavigationChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查页面导航和返回。
//                          Checks page navigation and back actions in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 通过独立用例核对页面导航与选中状态。
//                          Checks page navigation and selection using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Controls;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 在 NavigationChecks 中隔离 App 的页面导航与选中状态。
/// <para>Isolates page navigation and selection for App within NavigationChecks.</para>
/// </summary>
public partial class App
{
    private void LaunchNavigation(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Width = 640, Spacing = 12, HorizontalAlignment = HorizontalAlignment.Left };
        var status = new TextBlock { Text = "Navigation checks running" };
        root.Children.Add(status);
        var window = new Window { Title = "DFUI Navigation Package Smoke", Content = new ScrollViewer { Content = root, Padding = new Thickness(20) } };
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try
            {
                var checks = await VerifyNavigation(root, token);
                status.Text = "NAVIGATION PASSED";
                WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale,
                    SystemHighContrast = new AccessibilitySettings().HighContrast });
            }
            catch (Exception error) { status.Text = "NAVIGATION FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<string[]> VerifyNavigation(StackPanel root, CancellationToken token)
    {
        await WaitForLoaded(root, root, token);
        var checks = new List<string>();
        Control[] controls = [new TabView(), new TabViewItem(), new BreadcrumbBar(), new BreadcrumbBarItem(), new CommandBar(),
            new CommandBarOverflowPresenter(), new AppBarButton(), new AppBarToggleButton(), new AppBarSeparator()];
        foreach (var control in controls)
        {
            string key = "Df" + control.GetType().Name;
            Require(Resources.TryGetValue(key, out var resource) && resource is Style, "Missing style " + key);
            control.Style = (Style)resource;
            Require(control.Style.Setters.OfType<Setter>().All(s => s.Property != Control.TemplateProperty), "Replaced native template " + key);
            Require(control is TabView or TabViewItem or BreadcrumbBar or BreadcrumbBarItem || control.Style.BasedOn is not null, "Native base lost " + key);
            checks.Add(key + " resolves without replacing its native template");
        }
        foreach (Control control in new Control[] { new AppBarButton(), new AppBarToggleButton() })
        {
            control.Style = (Style)Resources["Df" + control.GetType().Name + "Overflow"];
            Require(double.IsNaN(control.Width) && control.HorizontalAlignment == HorizontalAlignment.Stretch, "Overflow item retained primary fixed width");
        }
        checks.Add("explicit overflow variants retain automatic width and stretch alignment");
        Require(Resources["DfBreadcrumbBarItemTemplate"] is DataTemplate, "Missing optional breadcrumb item template");
        checks.Add("optional breadcrumb item template resolves");
        var model = new NavigationStateModel();
        var documents = new ObservableCollection<NavigationStateModel> { new() { Title = "Pinned" }, new() { Title = "Device" } };
        var tabs = (TabView)controls[0];
        tabs.TabItemsSource = documents;
        tabs.TabItemTemplate = (DataTemplate)XamlReader.Load("""
            <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><TabViewItem Header="{Binding Title}" AutomationProperties.Name="{Binding Title}" Style="{StaticResource DfTabViewItem}"><TextBox Text="{Binding Note, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}" Style="{StaticResource DfTextBox}" /></TabViewItem></DataTemplate>
            """);
        tabs.SetBinding(TabView.SelectedIndexProperty, new Binding { Source = model, Path = new PropertyPath(nameof(NavigationStateModel.Index)), Mode = BindingMode.TwoWay });
        Require(!NativeTabNavigation.GetIsEnabled(tabs) && NativeTabNavigation.GetCloseCommand(tabs) is null, "Tab shortcuts unexpectedly enabled without application policy");
        checks.Add("document shortcut behavior is explicitly opt-in and has no default close policy");
        model.CloseCommand = new RelayCommand<object?>(item => { if (item is NavigationStateModel document) documents.Remove(document); }, item => item is NavigationStateModel document && document.Title != "Pinned");
        tabs.SetBinding(NativeTabNavigation.CloseCommandProperty, new Binding { Source = model, Path = new PropertyPath(nameof(NavigationStateModel.CloseCommand)) });
        NativeTabNavigation.SetIsEnabled(tabs, true);
        root.Children.Add(tabs);
        await WaitForCondition(() => Descendants(tabs).OfType<TabViewItem>().Count() >= 2, token);
        tabs.SelectedIndex = 1;
        await WaitForCondition(() => model.Index == 1 && Descendants(tabs).OfType<TextBox>().Any(t => t.IsLoaded), token);
        var editor = Descendants(tabs).OfType<TextBox>().Single(t => t.IsLoaded);
        editor.Text = "retained note";
        await WaitForCondition(() => documents[1].Note == "retained note", token);
        Require(!tabs.IsTabStop && tabs.Template is not null && FrameworkElementAutomationPeer.CreatePeerForElement(tabs).GetAutomationControlType() == AutomationControlType.Tab, "Tab native template or peer lost");
        checks.Add("native tab selection and content preserve two-way bindings and automation");
        int closeRequests = 0;
        tabs.TabCloseRequested += (_, args) => { closeRequests++; if (args.Item is NavigationStateModel document) documents.Remove(document); };
        documents.Add(new() { Title = "Extra" }); tabs.SelectedIndex = 2;
        await WaitForCondition(() => Descendants(tabs).OfType<TabViewItem>().Any(t => (string)t.Header == "Extra"), token);
        var extra = Descendants(tabs).OfType<TabViewItem>().Single(t => (string)t.Header == "Extra");
        var close = Part<Button>(extra, "CloseButton")!;
        ((IInvokeProvider)new ButtonAutomationPeer(close).GetPattern(PatternInterface.Invoke)).Invoke();
        await WaitForCondition(() => documents.Count == 2 && closeRequests == 1, token);
        checks.Add("native close request lets the application update its bound document collection once");

        var path = new ObservableCollection<string> { "Factory", "Line", "Device" };
        var breadcrumb = (BreadcrumbBar)controls[2];
        breadcrumb.ItemsSource = path;
        breadcrumb.ItemTemplate = (DataTemplate)Resources["DfBreadcrumbBarItemTemplate"];
        breadcrumb.ItemClicked += (_, args) => { while (path.Count > args.Index + 1) path.RemoveAt(path.Count - 1); };
        root.Children.Add(breadcrumb);
        await WaitForCondition(() => Descendants(breadcrumb).OfType<BreadcrumbBarItem>().Any(i => i.Content as string == "Factory"), token);
        var first = Descendants(breadcrumb).OfType<BreadcrumbBarItem>().First(i => i.Content as string == "Factory");
        ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(first).GetPattern(PatternInterface.Invoke)).Invoke();
        await WaitForCondition(() => path.Count == 1, token);
        Require(!breadcrumb.IsTabStop && breadcrumb.Template is not null && AutomationProperties.GetLandmarkType(breadcrumb) == AutomationLandmarkType.Navigation, "Breadcrumb defaults changed");
        checks.Add("native breadcrumb invocation updates the application path and retains navigation semantics");

        var bar = (CommandBar)controls[4]; bar.Width = 500;
        int calls = 0; object argument = new();
        var command = new RelayCommand<object?>(value => { Require(ReferenceEquals(value, argument), "Command parameter changed"); calls++; });
        var primary = (AppBarButton)controls[6]; primary.Label = "Execute"; primary.Command = command; primary.CommandParameter = argument;
        var toggle = (AppBarToggleButton)controls[7]; toggle.Label = "Auto";
        toggle.SetBinding(AppBarToggleButton.IsCheckedProperty, new Binding { Source = model, Path = new PropertyPath(nameof(NavigationStateModel.Auto)), Mode = BindingMode.TwoWay });
        var disabled = new AppBarButton { Label = "Disabled", IsEnabled = false, Style = (Style)Resources["DfAppBarButton"] };
        var secondary = new AppBarButton { Label = "Long secondary command", Style = (Style)Resources["DfAppBarButtonOverflow"], Command = command, CommandParameter = argument };
        var trailing = new AppBarButton { Label = "Trailing command", Style = (Style)Resources["DfAppBarButton"] };
        bar.PrimaryCommands.Add(primary); bar.PrimaryCommands.Add(toggle); bar.PrimaryCommands.Add((AppBarSeparator)controls[8]);
        bar.PrimaryCommands.Add(disabled); bar.PrimaryCommands.Add(trailing);
        bar.SecondaryCommands.Add(secondary);
        void AdaptOverflow(object? sender, object args)
        {
            foreach (var item in bar.PrimaryCommands)
            {
                Control? control = item as Control;
                string? key = item is AppBarButton button ? (button.IsInOverflow ? "DfAppBarButtonOverflow" : "DfAppBarButton")
                    : item is AppBarToggleButton buttonToggle ? (buttonToggle.IsInOverflow ? "DfAppBarToggleButtonOverflow" : "DfAppBarToggleButton") : null;
                if (control is not null && key is not null && !ReferenceEquals(control.Style, Resources[key])) control.Style = (Style)Resources[key];
            }
        }
        bar.LayoutUpdated += AdaptOverflow;
        bar.Unloaded += (_, _) => bar.LayoutUpdated -= AdaptOverflow;
        root.Children.Add(bar); await WaitForLoaded(bar, primary, token);
        ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(primary).GetPattern(PatternInterface.Invoke)).Invoke();
        await WaitForCondition(() => calls == 1, token);
        Require(!disabled.Focus(FocusState.Programmatic) && !bar.IsTabStop && bar.Template is not null, "Native command defaults changed");
        checks.Add("native primary command retains its parameter and disabled/focus behavior");
        ((IToggleProvider)FrameworkElementAutomationPeer.CreatePeerForElement(toggle).GetPattern(PatternInterface.Toggle)).Toggle();
        await WaitForCondition(() => model.Auto == true, token);
        checks.Add("native command toggle updates its two-way binding");
        try
        {
            bar.IsOpen = true;
            await WaitForLoaded(secondary, secondary, token);
            await WaitForCondition(() => secondary.ActualWidth >= 160, token);
            ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(secondary).GetPattern(PatternInterface.Invoke)).Invoke();
            await WaitForCondition(() => calls == 2, token);
            checks.Add("native secondary command stretches and invokes once in overflow");
            bar.IsOpen = false;
            await Task.Delay(350, token);
            bar.Width = 240;
            await WaitForCondition(() => trailing.IsInOverflow && double.IsNaN(trailing.Width), token);
            Require(double.IsNaN(trailing.Width) && trailing.HorizontalAlignment == HorizontalAlignment.Stretch, "Dynamic overflow style was not adapted");
            bar.Width = 500;
            await WaitForCondition(() => !trailing.IsInOverflow && trailing.Width == 68, token);
            Require(trailing.Width == 68, "Primary width was not restored");
            checks.Add("native dynamic overflow adopts the matching variant and restores primary sizing");
        }
        finally { bar.IsOpen = false; }
        var theme = _lifecycle.GetRequiredService<IDfuiThemeService>();
        foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        {
            theme.SetTheme(mode);
            await WaitForCondition(() => bar.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token);
            Require(BrushColor(bar.Background, "command surface") == BrushColor(DfuiThemeResources.GetBrush(bar, "DfSurface"), "industrial surface")
                && tabs.GetBindingExpression(TabView.SelectedIndexProperty) is not null && documents[1].Note == "retained note", "Theme changed bindings or command palette");
            checks.Add(mode + " navigation theme retains command palette and document bindings");
        }
        var originalTemplate = tabs.Template;
        for (int cycle = 0; cycle < 3; cycle++)
        {
            NativeTabNavigation.SetIsEnabled(tabs, false); NativeTabNavigation.SetIsEnabled(tabs, true);
            root.Children.Remove(tabs); await WaitForCondition(() => !tabs.IsLoaded, token);
            root.Children.Add(tabs); await WaitForCondition(() => tabs.IsLoaded, token);
        }
        Require(ReferenceEquals(tabs.Template, originalTemplate) && tabs.GetBindingExpression(TabView.SelectedIndexProperty) is not null
            && tabs.GetBindingExpression(NativeTabNavigation.CloseCommandProperty) is not null && ReferenceEquals(NativeTabNavigation.GetCloseCommand(tabs), model.CloseCommand)
            && documents[1].Note == "retained note", "Shortcut lifecycle replaced native template, command or document bindings");
        checks.Add("shortcut enable and unload cycles retain the native template and application command and selection bindings");
        NativeTabNavigation.SetIsEnabled(tabs, false); NativeTabNavigation.SetCloseCommand(tabs, null);
        Require(!NativeTabNavigation.GetIsEnabled(tabs) && NativeTabNavigation.GetCloseCommand(tabs) is null && tabs.GetBindingExpression(TabView.SelectedIndexProperty) is not null, "Explicit shortcut removal damaged selection binding");
        checks.Add("removing opt-in shortcuts and close policy preserves native selection binding");
        return checks.ToArray();
    }
    /// <summary>
    /// 在 NavigationChecks 中隔离 NavigationStateModel 的页面导航与选中状态。
    /// <para>Isolates page navigation and selection for NavigationStateModel within NavigationChecks.</para>
    /// </summary>
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class NavigationStateModel : ObservableObject
    {
        private int _index; private bool? _auto = false; private string _note = "Initial";
        /// <summary>
        /// 面向用户的标题，不能用于标识持久化记录。
        /// <para>User-facing heading independent of persistent identity.</para>
        /// </summary>
        public string Title { get; set; } = "Title";
        /// <summary>
        /// 将 NavigationStateModel 的 Close 操作交给命令处理，执行前核对可用状态。
        /// <para>Routes Close through the command bound to NavigationStateModel. Check availability before invocation.</para>
        /// </summary>
        public System.Windows.Input.ICommand? CloseCommand { get; set; }
        /// <summary>
        /// 由当前实例的 <c>_index; set =&gt; SetProperty(ref _index, value); }</c> 计算，读取时以 NavigationStateModel 的状态为准。
        /// <para>Derived from <c>_index; set =&gt; SetProperty(ref _index, value); }</c> in the current NavigationStateModel context.</para>
        /// </summary>
        public int Index { get => _index; set => SetProperty(ref _index, value); }
        /// <summary>
        /// 由当前实例的 <c>_auto; set =&gt; SetProperty(ref _auto, value); }</c> 计算，读取时以 NavigationStateModel 的状态为准。
        /// <para>Derived from <c>_auto; set =&gt; SetProperty(ref _auto, value); }</c> in the current NavigationStateModel context.</para>
        /// </summary>
        public bool? Auto { get => _auto; set => SetProperty(ref _auto, value); }
        /// <summary>
        /// 由当前实例的 <c>_note; set =&gt; SetProperty(ref _note, value); }</c> 计算，读取时以 NavigationStateModel 的状态为准。
        /// <para>Derived from <c>_note; set =&gt; SetProperty(ref _note, value); }</c> in the current NavigationStateModel context.</para>
        /// </summary>
        public string Note { get => _note; set => SetProperty(ref _note, value); }
    }
}
#endif
