// ============================================================================
// 文件名称 / File Name   : App.ControlLabChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 ControlLabChecks.cs / Renamed from ControlLabChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查控件示例页的导航与资源。
//                          Checks control lab navigation and resources in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将 PackageSmoke 的实际输出与场景预期比对。
//                          Compare the observed PackageSmoke output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.Xml.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.ControlLab;
using WinUI.DFUI.Gallery.Samples.Legacy.Pages;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 验证 ControlLab 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for ControlLab.</para>
/// </summary>
public partial class App
{
    private void LaunchControlLab(string report)
    {
        _lifecycle.InitializeResources(this);
        var frame = new Frame();
        var window = new Window { Title = "DFUI Control Lab Package Smoke", Content = frame };
        PrepareSystemAcceptance(window);
        window.AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(20, 10, 1200, 900));
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try
            {
                var checks = await VerifyControlLab(frame, Path.GetDirectoryName(report)!, token);
                WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = frame.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast });
            }
            catch (Exception error) { WriteReport(report, new { Result = "FAIL", Error = error.ToString(), Logs = _lifecycle.Host.Services.GetRequiredService<WinUI.DFUI.Logging.IDfuiLogBuffer>().Read().Entries.Select(e => e.Detail).ToArray() }); }
        });
    }

    private async Task<string[]> VerifyControlLab(Frame frame, string results, CancellationToken token)
    {
        var services = _lifecycle.Host.Services;
        var auth = services.GetRequiredService<IDfuiAuthService>();
        Require((await auth.SignInAsync(new(DfuiLoginKind.Password, "OP-01", "123456"), token)).Succeeded, "Demo sign-in failed");
        using var navigation = services.GetRequiredService<IDfuiNavigationServiceFactory>().Create(frame);
        var entrySession = auth.CurrentSession;
        await navigation.NavigateAsync("ControlLab");
        var page = (ControlLabPage)navigation.CurrentView!;
        T Element<T>(string name) where T : FrameworkElement => (T)page.FindName(name);
        var examples = Element<ComboBox>("Example");
        var states = Element<ComboBox>("State");
        var host = Element<ContentControl>("PreviewHost");
        // TabView removes inactive content from the page namescope after its first selection change.
        var xamlCode = Element<TextBox>("XamlCode");
        var csharpCode = Element<TextBox>("CSharpCode");
        var codeTabs = Element<TabView>("CodeTabs");
        var checks = new List<string>();
        var snippets = new List<object>();
        static bool HasItems(object? source) => source is System.Collections.IEnumerable items && items.Cast<object>().Any();
        void Mark(string value)
        {
            checks.Add(value);
            WriteReport(Path.Combine(results, "lab-progress.json"), checks.ToArray());
        }
        await WaitForCondition(() => page.IsLoaded && host.Content is FrameworkElement { IsLoaded: true }, token);
        await Task.Delay(300, token);
        Require(ReferenceEquals(entrySession, auth.CurrentSession), "Opening the lab unexpectedly signed in again");
        var labScroll = Element<ScrollViewer>("LabScroll");
        Require(labScroll.VerticalOffset < 0.5 && SearchIsVisible(), $"Entry hid the search: offset={labScroll.VerticalOffset}");
        bool SearchIsVisible()
        {
            var search = Element<TextBox>("Search");
            var point = search.TransformToVisual(labScroll).TransformPoint(new Windows.Foundation.Point());
            return point.Y >= -0.5 && point.Y + search.ActualHeight <= labScroll.ActualHeight + 0.5;
        }
        Require(Element<Grid>("Selectors").RowDefinitions.Count == (Element<Grid>("Selectors").ActualWidth < 650 ? 6 : 2), "Unused selector rows retain layout gaps");
        Require(examples.Items.Count == ControlLabCatalog.Examples.Count, "Gallery coverage differs from catalog");
        foreach (var example in ControlLabCatalog.Examples)
        {
            examples.SelectedItem = examples.Items.Cast<ComboBoxItem>().Single(item => ((ControlLabExample)item.Tag).Id == example.Id);
            foreach (string state in example.States)
            {
                states.SelectedItem = states.Items.Cast<ComboBoxItem>().Single(item => (string)item.Tag == state);
                await Task.Delay(example.Id == "parameters" ? 450 : 100, token);
                frame.UpdateLayout();
                Require(host.Content is FrameworkElement { IsLoaded: true }, $"{example.Id}/{state}: {Element<TextBlock>("Operation").Text}");
                var preview = (FrameworkElement)host.Content;
                if (state == "Default" && example.Id is "tasks" or "notifications")
                {
                    var peer = FrameworkElementAutomationPeer.CreatePeerForElement(Element<Button>("PreviewAction"));
                    ((Microsoft.UI.Xaml.Automation.Provider.IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)).Invoke();
                    await WaitForCondition(() => preview is IndustrialTaskPanel p ? HasItems(p.Items) : HasItems(((IndustrialNotificationCenter)preview).PresentedItems), token);
                }
                Require(preview.ActualWidth > 0 && preview.ActualHeight > 0 && double.IsFinite(preview.ActualHeight), $"Unmeasured preview: {example.Id}/{state}");
                Require(((Control)preview).IsEnabled == (state != "Disabled"), $"Disabled state missing: {example.Id}");
                string xaml = xamlCode.Text;
                Require(XElement.Parse(xaml).Name.LocalName == preview.GetType().Name, "Copied markup differs from preview root");
                Require(XamlReader.Load(xaml) is FrameworkElement, $"Copied markup cannot load: {example.Id}/{state}");
                string csharp = csharpCode.Text;
                Require(csharp.Contains(xaml, StringComparison.Ordinal), "C# sample omits actual preview markup");
                snippets.Add(new { example.Id, State = state, Xaml = xaml, CSharp = csharp });
                if (state is "Busy" or "Empty" or "Error")
                {
                    IndustrialViewState actual = preview switch
                    {
                        IndustrialDataList list => list.State,
                        IndustrialDataTable table => table.State,
                        IndustrialTreeDetails tree => tree.State,
                        IndustrialStateView view => view.State,
                        IndustrialPagination pager => pager.IsBusy ? IndustrialViewState.Busy : IndustrialViewState.Content,
                        _ => IndustrialViewState.Content
                    };
                    if (example.Id != "form") Require(actual.ToString() == state, $"State is cosmetic: {example.Id}/{state}");
                }
                if (preview is IndustrialTrendView trend) Require(trend.State == IndustrialViewState.Content && trend.Snapshot?.Points.Count > 0, "Trend preview hides its data");
                if (preview is IndustrialParameterEditor editor) Require(editor.Session?.Rows.Count > 0, "Parameter preview did not finish reading");
                if (preview is IndustrialStateView form && example.Id == "form") Require(form.State == IndustrialViewState.Content, "Form hidden by state wrapper");
                Mark(example.Id + "/" + state);
            }
        }
        WriteReport(Path.Combine(results, "lab-snippets.json"), snippets);
        var search = Element<TextBox>("Search");
        search.Text = "industrialcolumnresizegrip";
        await WaitForCondition(() => examples.Items.Count == 1 && ((ControlLabExample)((ComboBoxItem)examples.SelectedItem).Tag).Id == "table", token);
        Require(examples.Items.Count == 1 && ((ControlLabExample)((ComboBoxItem)examples.SelectedItem).Tag).Id == "table", "Template-part search failed");
        // Give the scroll regression an explicit overflowing viewport at any desktop height or font scale.
        labScroll.MaxHeight = 420;
        frame.UpdateLayout();
        await WaitForCondition(() => labScroll.ScrollableHeight > 0, token);
        Require(Element<Button>("CopyXaml").Focus(FocusState.Programmatic), "Could not focus the code action before scrolling");
        await Task.Delay(200, token);
        bool scrollRequested = labScroll.ChangeView(null, labScroll.ScrollableHeight, null, true);
        await WaitForCondition(() => labScroll.VerticalOffset > 0, token,
            () => $"requested={scrollRequested}, height={labScroll.ActualHeight}, viewport={labScroll.ViewportHeight}, extent={labScroll.ExtentHeight}, scrollable={labScroll.ScrollableHeight}, offset={labScroll.VerticalOffset}");
        double codeOffset = labScroll.VerticalOffset;
        Require(codeOffset > 0, $"Code-tab scroll regression needs an overflowing viewport: height={labScroll.ActualHeight}, extent={labScroll.ExtentHeight}, offset={codeOffset}");
        codeTabs.SelectedIndex = 1;
        await Task.Delay(200, token);
        Require(Math.Abs(labScroll.VerticalOffset - codeOffset) < 1, "Selecting C# moved the outer page");
        codeTabs.SelectedIndex = 0;
        await Task.Delay(200, token);
        Require(Math.Abs(labScroll.VerticalOffset - codeOffset) < 1, "Selecting XAML moved the outer page");
        search.Text = "not-a-control";
        await WaitForCondition(() => examples.Items.Count == 0 && host.Content is null, token);
        Require(examples.Items.Count == 0 && host.Content is null && !Element<Button>("CopyXaml").IsEnabled, "Empty search retains stale preview or copy");
        search.Text = "";
        await WaitForCondition(() => examples.Items.Count == ControlLabCatalog.Examples.Count && host.Content is not null, token);
        var themes = services.GetRequiredService<IDfuiThemeService>();
        var originalMode = themes.CurrentMode; var originalAccent = themes.AccentColor;
        try
        {
            var theme = Element<ComboBox>("Theme");
            for (int i = 0; i < 3; i++)
            { theme.SelectedIndex = i; await WaitForCondition(() => themes.CurrentMode == (i == 0 ? DfuiThemeMode.System : i == 1 ? DfuiThemeMode.Light : DfuiThemeMode.Dark), token); Require(themes.CurrentMode == (i == 0 ? DfuiThemeMode.System : i == 1 ? DfuiThemeMode.Light : DfuiThemeMode.Dark), "Theme selector is cosmetic"); }
            var accent = Element<ComboBox>("Accent");
            Windows.UI.Color[] palette = [DfuiAccentPresets.SignalYellow, DfuiAccentPresets.SafetyOrange, DfuiAccentPresets.ProtocolCyan, DfuiAccentPresets.PrecisionGreen, DfuiAccentPresets.CobaltBlue];
            for (int i = 0; i < palette.Length; i++) { accent.SelectedIndex = i; await WaitForCondition(() => themes.AccentColor == palette[i], token); Require(themes.AccentColor == palette[i], "Accent selector is cosmetic"); }
        }
        finally { themes.SetTheme(originalMode); themes.SetAccentColor(originalAccent); }
        Mark("search/no-results and actual theme/accent changes");
        var roles = Element<ComboBox>("Role");
        roles.SelectedIndex = 1;
        await WaitForCondition(() => auth.CurrentSession?.Role == DfuiRole.Engineer && roles.IsEnabled && Access.GetIsAuthorized(Element<Button>("ProtectedAction")), token);
        Require(Element<Button>("ProtectedAction").IsEnabled, "Engineer permission did not update");
        roles.SelectedIndex = 2;
        await WaitForCondition(() => auth.CurrentSession?.Role == DfuiRole.Administrator && roles.IsEnabled && Access.GetIsAuthorized(Element<Button>("ProtectedAction")), token);
        Require(Element<Button>("ProtectedAction").IsEnabled, "Administrator permission did not update");
        roles.SelectedIndex = 0;
        await WaitForCondition(() => auth.CurrentSession?.Role == DfuiRole.Operator && roles.IsEnabled && !Access.GetIsAuthorized(Element<Button>("ProtectedAction")), token);
        Require(!Element<Button>("ProtectedAction").IsEnabled, "Operator retains engineer permission");
        Mark("actual Demo session switching and permission result");
        search.Text = "gauge";
        await WaitForCondition(() => examples.Items.Count == 1 && ((ControlLabExample)((ComboBoxItem)examples.SelectedItem).Tag).Id == "gauge"
            && states.Items.Cast<ComboBoxItem>().Any(item => (string)item.Tag == "Warning"), token);
        states.SelectedItem = states.Items.Cast<ComboBoxItem>().Single(item => (string)item.Tag == "Warning");
        codeTabs.SelectedIndex = 1;
        await WaitForCondition(() => host.Content is IndustrialRadialGauge { Value: 65 }, token);
        string selectedXaml = xamlCode.Text;
        string selectedCSharp = csharpCode.Text;
        var previousPreview = host.Content;
        await navigation.NavigateAsync("Overview");
        await WaitForCondition(() => !page.IsLoaded && host.Content is null, token);
        await navigation.NavigateAsync("ControlLab");
        await WaitForCondition(() => page.IsLoaded && host.Content is FrameworkElement { IsLoaded: true }, token);
        Require(ReferenceEquals(page, navigation.CurrentView), "Lab navigation did not reuse the cached page");
        Require(search.Text == "gauge" && ((ControlLabExample)((ComboBoxItem)examples.SelectedItem).Tag).Id == "gauge", "Cached lab lost its example or search");
        Require((string)((ComboBoxItem)states.SelectedItem).Tag == "Warning" && host.Content is IndustrialRadialGauge { Value: 65 }, "Cached lab reset the selected non-default state");
        Require(codeTabs.SelectedIndex == 1 && xamlCode.Text == selectedXaml && csharpCode.Text == selectedCSharp, "Cached lab changed its code tab or snippets");
        Require(!ReferenceEquals(previousPreview, host.Content), "Cached lab retained a released preview instance");
        Mark("leave releases preview; cached lab retains non-default state, example, search and code tab with fresh content");
        return checks.ToArray();
    }
}
#endif
