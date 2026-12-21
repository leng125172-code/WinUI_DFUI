// ============================================================================
// 文件名称 / File Name   : App.WorkspaceChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 WorkspaceChecks.cs / Renamed from WorkspaceChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查工作区布局和交互。
//                          Checks workspace layout and interaction in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对工作区与选项卡布局。
//                          Checks workspace and tab layout using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.Reflection;
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Storage;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.PackageSmoke;
/// <summary>
/// 验证 Workspace 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Workspace.</para>
/// </summary>
public partial class App
{
    private void LaunchWorkspace(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Spacing = 8, Padding = new Thickness(16), Width = 1000 };
        var title = new TextBlock { Text = "Workspace checks running" }; root.Children.Add(title);
        var window = new Window { Title = "DFUI Workspace Package Smoke", Content = root }; PrepareSystemAcceptance(window);
        window.AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(20, 10, 1200, 900));
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try { var checks = await VerifyWorkspace(root, token); title.Text = "WORKSPACE PASSED"; WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast }); }
            catch (Exception error) { title.Text = "WORKSPACE FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<string[]> VerifyWorkspace(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>(); void Mark(string text) { checks.Add(text); WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "workspace-progress.json"), checks.ToArray()); }
        var a = new TextBox { Text = "A retained notes", AcceptsReturn = true, MinHeight = 100 }; AutomationProperties.SetAutomationId(a, "WorkspaceEditorA");
        var b = new TextBox { Text = "B comparison", AcceptsReturn = true, MinHeight = 100 }; AutomationProperties.SetAutomationId(b, "WorkspaceEditorB");
        var overview = new TextBlock { Text = "Protected overview" };
        var documents = new[] { new IndustrialWorkspaceDocument("Overview", "Overview", overview, false), new IndustrialWorkspaceDocument("A", "Device A", a), new IndustrialWorkspaceDocument("B", "Device B", b) };
        IndustrialWorkspaceModel Initial()
        { var m = new IndustrialWorkspaceModel(); m.Open(documents[0]); m.SetPinned("Overview", true); m.Open(documents[1]); m.Open(documents[2], IndustrialWorkspacePane.Secondary); m.Select("A"); return m; }
        var model = Initial(); var control = new IndustrialWorkspaceTabs { Model = model, Height = 560 }; root.Children.Add(control);
        TabView Primary() => Part<TabView>(control, "PART_PrimaryTabs")!;
        TabView Secondary() => Part<TabView>(control, "PART_SecondaryTabs")!;
        TabViewItem Item(string id) => new[] { Primary(), Secondary() }.Where(t => t is not null).SelectMany(t => t.TabItems.OfType<TabViewItem>()).Single(t => AutomationProperties.GetAutomationId(t) == "WorkspaceTab_" + id);
        Button Button(string part) => Part<Button>(control, part)!;
        void Invoke(string part) => ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Button(part)).GetPattern(PatternInterface.Invoke)).Invoke();
        int Listeners(IndustrialWorkspaceModel m) => (typeof(IndustrialWorkspaceModel).GetField("Changed", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(m) as Delegate)?.GetInvocationList().Length ?? 0;
        await WaitForCondition(() => control.IsLoaded && Primary()?.TabItems.Count == 2 && Secondary()?.TabItems.Count == 1 && a.IsLoaded && b.IsLoaded, token);
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(control);
        Require(peer.GetAutomationControlType() == AutomationControlType.Group && peer.GetChildren().Count > 0 && !control.IsTabStop && !typeof(IndustrialWorkspaceTabs).IsSealed, "Workspace hides the native subtree or cannot be templated");
        Require(FrameworkElementAutomationPeer.CreatePeerForElement(Primary()).GetAutomationControlType() == AutomationControlType.Tab && Listeners(model) == 1 && control.IsSplit && !control.IsStacked && control.State == IndustrialViewState.Content, "Native tab role, observer or split contract invalid");
        Require(Primary().ActualHeight > 200 && Secondary().ActualHeight > 200 && Primary().ActualWidth > 250 && Secondary().ActualWidth > 250, "Workspace did not receive finite stretched content bounds");
        Mark("two native TabViews retain automation subtrees and finite stretched document viewports with one model observer");
        await Task.Delay(250, token);
        Require(model.ActivePane == IndustrialWorkspacePane.Primary && model.PrimarySelectedId == "A" && model.SecondarySelectedId == "B", "Delayed native projection notifications overwrote the requested active pane");
        model.Select("B"); model.Select("A"); await Task.Delay(250, token);
        Require(model.ActivePane == IndustrialWorkspacePane.Primary, "A settled unchanged comparison selection reactivated its pane");
        Mark("delayed native selection echoes preserve the requested active pane while the two selected document IDs remain independent");

        var original = Item("A"); Invoke("PART_PrimaryPin"); await WaitForCondition(() => !Item("A").IsClosable, token);
        Require(!NativeTabNavigation.GetCloseCommand(Primary())!.CanExecute(Item("A")) && !Button("PART_PrimaryClose").IsEnabled && !model.Close("A"), "Pinned document has an alternate close route");
        Invoke("PART_PrimaryPin"); await WaitForCondition(() => Item("A").IsClosable && Button("PART_PrimaryClose").IsEnabled, token);
        model.Select("Overview"); Require(!Item("Overview").IsClosable && !NativeTabNavigation.GetCloseCommand(Primary())!.CanExecute(Item("Overview")), "Permanent protection disappeared");
        model.SetPinned("Overview", false); Require(!Item("Overview").IsClosable && !model.Close("Overview"), "Unpin elevated permanent close permission"); model.Select("A");
        Mark("pin and unpin preserve order and both toolbar and native close command honor the same permanent and pinned protection");

        Invoke("PART_PrimaryMove"); await WaitForCondition(() => Primary().TabItems.Count == 1 && Secondary().TabItems.Count == 2 && ReferenceEquals(Secondary().SelectedItem, Item("A")) && a.IsLoaded, token);
        Require(!ReferenceEquals(Item("A"), original) && original.Content is null && ReferenceEquals(Item("A").Content, a) && a.Text == "A retained notes" && model.PrimarySelectedId == "Overview" && model.SecondarySelectedId == "A", "Cross-pane transfer lost content identity or clobbered selections");
        Invoke("PART_SecondaryMove"); await WaitForCondition(() => ReferenceEquals(Primary().SelectedItem, Item("A")) && Secondary().TabItems.Count == 1 && a.IsLoaded, token);
        Require(model.PrimarySelectedId == "A" && model.SecondarySelectedId == "B" && a.Text == "A retained notes", "Return transfer lost source neighbour");
        model.Select("Overview"); Invoke("PART_SecondarySplit"); await WaitForCondition(() => !control.IsSplit && Primary().TabItems.Count == 3 && ReferenceEquals(Primary().SelectedItem, Item("B")), token);
        Require(Secondary().TabItems.Count == 0 && ReferenceEquals(Item("B").Content, b), "Merge duplicated a document parent");
        model.Move("B", IndustrialWorkspacePane.Secondary); await WaitForCondition(() => control.IsSplit && Secondary().TabItems.Count == 1, token);
        Mark("cross-pane moves and merging detach old content before transfer while preserving view instances text identity order and both selections");

        model.Select("A"); int closeChanges = 0; EventHandler closeObserver = (_, _) => closeChanges++; model.Changed += closeObserver;
        var command = NativeTabNavigation.GetCloseCommand(Primary())!; command.Execute(Item("A")); model.Changed -= closeObserver;
        Require(closeChanges == 1 && model.Documents.Count == 2 && model.PrimarySelectedId == "Overview", "Close command did not use one model transaction");
        model.Open(documents[1]); await WaitForCondition(() => a.IsLoaded && Primary().TabItems.Count == 2, token); Require(a.Text == "A retained notes", "Reopening reused content lost state");
        Mark("native close command commits exactly once and re-opening a runtime document retains session content");

        root.Width = 540; await WaitForCondition(() => control.IsStacked && Primary().ActualWidth > 450 && Secondary().ActualWidth > 450, token);
        Require(Primary().ActualHeight > 120 && Secondary().ActualHeight > 120, "Compact layout collapsed a comparison pane"); root.Width = 1000;
        await WaitForCondition(() => !control.IsStacked && Primary().ActualWidth < 600, token);
        foreach (var theme in new[] { ElementTheme.Dark, ElementTheme.Light })
        { root.RequestedTheme = theme; await WaitForCondition(() => Primary().ActualTheme == theme && Secondary().ActualTheme == theme && a.IsLoaded, token); Require(a.Text == "A retained notes" && b.Text == "B comparison", "Theme switch reset document content"); }
        root.RequestedTheme = ElementTheme.Dark;
        foreach (double invalid in new[] { 0d, 159, 4097, double.NaN, double.PositiveInfinity })
        { bool rejected = false; try { control.MinimumPaneHeight = invalid; } catch (ArgumentOutOfRangeException) { rejected = true; } Require(rejected, "Invalid pane minimum height accepted"); }
        Mark("compact split stacks both finite panes and live light dark theme changes preserve document contents and native templates");

        var oldPrimary = Primary(); var oldSecondary = Secondary(); var oldItems = oldPrimary.TabItems.Concat(oldSecondary.TabItems).OfType<TabViewItem>().ToArray();
        root.Children.Remove(control); await WaitForCondition(() => !control.IsLoaded && Listeners(model) == 0, token);
        Require(oldItems.All(i => i.Content is null && i.DataContext is null) && oldPrimary.TabItems.Count == 0 && oldSecondary.TabItems.Count == 0 && !NativeTabNavigation.GetIsEnabled(oldPrimary) && NativeTabNavigation.GetCloseCommand(oldPrimary) is null, "Unloaded workspace retained native handlers content or shortcuts");
        model.SetPinned("A", true); root.Children.Add(control); await WaitForCondition(() => control.IsLoaded && Listeners(model) == 1 && Item("A").IsClosable == false, token);
        Require(a.Text == "A retained notes", "Reload disposed application content"); model.SetPinned("A", false);
        Mark("unload removes observer owned content native events and close commands while reload observes exactly once and preserves runtime views");

        var beforeTemplatePrimary = Primary(); var beforeTemplateSecondary = Secondary();
        var firstOld = Item("Overview"); bool nestedTemplate = false;
        long nestedCallback = firstOld.RegisterPropertyChangedCallback(ContentControl.ContentProperty, (_, _) =>
        {
            if (firstOld.Content is not null || nestedTemplate) return; nestedTemplate = true;
            typeof(IndustrialWorkspaceTabs).GetMethod("OnApplyTemplate", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(control, null);
        });
        typeof(IndustrialWorkspaceTabs).GetMethod("OnApplyTemplate", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(control, null);
        await WaitForCondition(() => nestedTemplate && Primary().TabItems.Count == 2 && Secondary().TabItems.Count == 1 && a.IsLoaded && b.IsLoaded, token);
        firstOld.UnregisterPropertyChangedCallback(ContentControl.ContentProperty, nestedCallback);
        Require(Primary().TabItems.Concat(Secondary().TabItems).Distinct().Count() == 3 && ReferenceEquals(Item("A").Content, a) && ReferenceEquals(Item("B").Content, b) && Listeners(model) == 1, "Nested apply rendered before all old content was detached");
        Mark("nested template application from the first old content callback waits until every old document is detached before rebuilding either pane");

        bool applied = false; var dropped = Item("A"); long callback = dropped.RegisterPropertyChangedCallback(ContentControl.ContentProperty, (_, _) =>
        {
            if (dropped.Content is not null || applied) return; applied = true;
            control.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialWorkspaceTabs"><Grid><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition/></Grid.ColumnDefinitions><TabView x:Name="PART_PrimaryTabs" IsAddTabButtonVisible="False"/><TabView x:Name="PART_SecondaryTabs" Grid.Column="1" IsAddTabButtonVisible="False"/></Grid></ControlTemplate>
            """); control.ApplyTemplate();
        });
        model.Move("A", IndustrialWorkspacePane.Secondary); await WaitForCondition(() => applied && Secondary()?.TabItems.Count == 2 && a.IsLoaded, token);
        dropped.UnregisterPropertyChangedCallback(ContentControl.ContentProperty, callback);
        Require(model.SecondarySelectedId == "A" && ReferenceEquals(Item("A").Content, a) && Listeners(model) == 1 && oldPrimary.TabItems.Count == 0, "Template reentry wrote stale pane state");
        var oldModel = model; var replacement = new IndustrialWorkspaceModel(); replacement.Open(new("Only", "Replacement", new TextBox { Text = "new content" })); control.Model = replacement;
        await WaitForCondition(() => Primary().TabItems.Count == 1 && Secondary().TabItems.Count == 0 && Listeners(oldModel) == 0, token);
        Require(Listeners(replacement) == 1 && a.Parent is null && b.Parent is null, "Model replacement retained old view ownership");
        root.Children.Remove(control); await WaitForCondition(() => !control.IsLoaded, token);
        Mark("template replacement during content removal and subsequent model replacement converge without stale pane writes or retained observers");

        var shared = new TextBox(); var bad = new IndustrialWorkspaceModel(); bad.Open(new("BadA", "A", shared)); bad.Open(new("BadB", "B", shared), IndustrialWorkspacePane.Secondary);
        var validated = new IndustrialWorkspaceTabs { Model = bad, Height = 300 }; root.Children.Add(validated); validated.ApplyTemplate();
        await WaitForCondition(() => validated.IsLoaded && validated.State == IndustrialViewState.Error, token);
        Require((Part<TabView>(validated, "PART_PrimaryTabs")?.TabItems.Count ?? 0) == 0 && shared.Parent is null, "Duplicate view instances were parented twice");
        bad.Close("BadB");
        await WaitForCondition(() => validated.State == IndustrialViewState.Content && Part<TabView>(validated, "PART_PrimaryTabs")?.TabItems.Count == 1 && shared.IsLoaded, token);
        root.Children.Remove(validated); await WaitForCondition(() => shared.Parent is null, token);
        var config = _lifecycle.GetRequiredService<IDfuiConfigStore>();
        await using (var store = new IndustrialWorkspaceLayoutStore(config, "PackageWorkspace")) { await store.LoadAsync(token); store.QueueSave(model.CaptureLayout()); await store.FlushAsync(token); }
        await using (var reopened = new IndustrialWorkspaceLayoutStore(config, "PackageWorkspace"))
        { var layout = await reopened.LoadAsync(token); var restored = new IndustrialWorkspaceModel(); Require(layout is not null && restored.TryRestoreLayout(layout, documents) && JsonSerializer.Serialize(restored.CaptureLayout()) == JsonSerializer.Serialize(model.CaptureLayout()), "Packaged workspace layout did not round trip through real config"); }
        Mark("duplicate view instances fail safely and layout restores stable IDs selections pins and pane order through the real packaged config store");

        // Keep a deterministic native fixture for the separate real keyboard/UIA controller.
        root.Children.Clear(); var reset = new Button { Content = "Reset workspace" }; AutomationProperties.SetAutomationId(reset, "WorkspaceNativeReset"); root.Children.Add(reset);
        control = new IndustrialWorkspaceTabs { Height = 560 }; AutomationProperties.SetAutomationId(control, "WorkspaceNativeControl"); root.Children.Add(control);
        reset.Click += (_, _) => control.Model = Initial(); control.Model = Initial();
        var overflow = new Button { Content = "Open overflow workspace" }; AutomationProperties.SetAutomationId(overflow, "WorkspaceNativeOverflow"); root.Children.Insert(1, overflow);
        overflow.Click += (_, _) =>
        {
            var many = new IndustrialWorkspaceModel();
            for (int index = 0; index < 28; index++)
            { var editor = new TextBox { Text = "Document " + index }; AutomationProperties.SetAutomationId(editor, "WorkspaceOverflowEditor" + index); many.Open(new("Overflow" + index, "Overflow document " + index, editor)); }
            control.Model = many;
        };
        await WaitForCondition(() => Primary()?.TabItems.Count == 2 && Secondary()?.TabItems.Count == 1 && a.IsLoaded && b.IsLoaded, token);
        await CaptureIndustrialPresentation(control, "split workspace");
        return checks.ToArray();
    }
}
#endif
