// ============================================================================
// 文件名称 / File Name   : App.StepChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 StepChecks.cs / Renamed from StepChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查工序步骤的显示。
//                          Checks step indicators in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对工序步骤与进度。
//                          Checks process steps using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Shapes;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.PackageSmoke;
/// <summary>
/// 验证 Step 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Step.</para>
/// </summary>
public partial class App
{
    private void LaunchSteps(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Spacing = 12, Padding = new Thickness(20), Width = 900 };
        var title = new TextBlock { Text = "Step checks running" }; root.Children.Add(title);
        var window = new Window { Title = "DFUI Process Steps Package Smoke", Content = root }; PrepareSystemAcceptance(window);
        window.AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(20, 10, 1100, 900));
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try { var checks = await VerifySteps(root, token); title.Text = "STEPS PASSED"; WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast }); }
            catch (Exception error) { title.Text = "STEPS FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<string[]> VerifySteps(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>(); void Mark(string text) { checks.Add(text); WriteReport(System.IO.Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "steps-progress.json"), checks.ToArray()); }
        IndustrialProcessStep[] Initial() => new[] { new IndustrialProcessStep("Load", "Load material", IndustrialStepState.Completed, "Confirm material."), new IndustrialProcessStep("Locate", "Locate workpiece", IndustrialStepState.Running, "Read fixture signals."), new IndustrialProcessStep("Process", "Process part", description: "Use the current recipe."), new IndustrialProcessStep("Inspect", "Inspect result", IndustrialStepState.Fault, "Review the quality signal.") };
        var source = new TrackedStepSource(Initial()); var control = new IndustrialStepIndicator { Height = 350, ItemsSource = source }; root.Children.Add(control);
        Grid Track() => Part<Grid>(control, "PART_Track")!;
        IndustrialStepItem[] Cells() => Track()?.Children.OfType<IndustrialStepItem>().ToArray() ?? [];
        ScrollViewer Scroll() => Part<ScrollViewer>(control, "PART_Scroll")!;
        await WaitForCondition(() => control.IsLoaded && Cells().Length == 4 && Cells().All(c => c.IsLoaded) && source.ListenerCount == 1, token);
        var stateNames = Cells().ToDictionary(cell => cell.Step!.State, cell => cell.StateText); string originalSummary = control.SummaryText;
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(control);
        Require(peer.GetAutomationControlType() == AutomationControlType.Group && control.State == IndustrialViewState.Content && control.StepCount == 4 && control.IsSourceValid, "Step group or content contract invalid");
        var symbols = new HashSet<string>();
        for (int i = 0; i < 4; i++)
        {
            var cell = Cells()[i]; var itemPeer = FrameworkElementAutomationPeer.CreatePeerForElement(cell);
            Require(ReferenceEquals(cell.Step, source[i]) && cell.Position == i + 1 && cell.StepCount == 4 && AutomationProperties.GetPositionInSet(cell) == i + 1 && AutomationProperties.GetSizeOfSet(cell) == 4, "Ordinal source metadata stale");
            Require(itemPeer.GetAutomationControlType() == AutomationControlType.Text && itemPeer.GetChildren().Count == 0 && !cell.IsTabStop && itemPeer.GetName().Contains(source[i].Id) && itemPeer.GetName().Contains(source[i].Description) && itemPeer.GetItemStatus() == cell.StateText, "Accessible step content missing");
            foreach (var pattern in new[] { PatternInterface.Invoke, PatternInterface.SelectionItem, PatternInterface.RangeValue }) Require(itemPeer.GetPattern(pattern) is null, "Read-only step advertises a process action");
            Require(cell.ConnectorVisibility == (i == 3 ? Visibility.Collapsed : Visibility.Visible), "Last connector was not omitted"); symbols.Add(cell.SymbolText);
        }
        Require(symbols.Count == 4 && !control.IsTabStop && Cells().SelectMany(c => Descendants(c).OfType<Control>()).All(c => !c.IsTabStop), "States rely only on color or introduce inner tab stops");
        Mark("four explicit process states expose distinct symbols full read-only text and one-based ordinal metadata without selection or invocation");
        var original = source[1]; var retainedCell = Cells()[1]; source[1] = original.WithState(IndustrialStepState.Fault);
        await WaitForCondition(() => Cells()[1].StateText == stateNames[IndustrialStepState.Fault], token);
        Require(ReferenceEquals(retainedCell, Cells()[1]) && original.State == IndustrialStepState.Running && source[2].State == IndustrialStepState.Waiting && source[3].State == IndustrialStepState.Fault, "Snapshot change replaced identity or inferred other states");
        source[1] = source[1].WithState(IndustrialStepState.Running); await WaitForCondition(() => Cells()[1].StateText == stateNames[IndustrialStepState.Running], token);
        Require(control.SummaryText == originalSummary, "Summary missing explicit state counts");
        Mark("snapshot replacement reuses stable ID cells and supports explicit fault retry without mutating original or other stages");
        var first = Cells()[0]; source.Move(0, 2); await WaitForCondition(() => Cells()[2].Step?.Id == "Load" && Cells()[2].Position == 3, token);
        Require(ReferenceEquals(first, Cells()[2]) && Cells().Select(c => c.Step!.Id).SequenceEqual(source.Select(s => s.Id)), "Move lost identity or source order");
        source.Insert(1, new("Branch", "Parallel branch", IndustrialStepState.Running)); Require(control.StepCount == 5 && Cells()[1].Position == 2, "Insert did not update ordinals"); source.RemoveAt(1);
        source.Clear(); await WaitForCondition(() => control.State == IndustrialViewState.Empty && Cells().Length == 0, token);
        source.Add(new("Single", "Only step")); await WaitForCondition(() => Cells().Length == 1, token); Require(Cells()[0].ConnectorVisibility == Visibility.Collapsed && Cells()[0].Position == 1 && Cells()[0].StepCount == 1, "Single step retained a connector");
        Mark("move insert remove reset empty and single-step sequences retain current ordering and connector metadata");
        var oldSource = source; var replacement = new TrackedStepSource(Initial()); control.ItemsSource = replacement; source = replacement;
        await WaitForCondition(() => oldSource.ListenerCount == 0 && source.ListenerCount == 1 && Cells().Length == 4, token);
        oldSource.Add(new("Detached", "Old source")); Require(control.StepCount == 4, "Detached collection still controls the view");
        foreach (object invalid in new object[] { new[] { source[0], source[0] }, new IndustrialProcessStep[] { null! }, new[] { "Wrong type" }, Enumerable.Range(0, 129).Select(i => new IndustrialProcessStep(i.ToString(), "Stage")).ToArray() })
        { control.ItemsSource = invalid; await WaitForCondition(() => !control.IsSourceValid && control.State == IndustrialViewState.Error && Cells().Length == 0, token); }
        Require(source.ListenerCount == 0 && control.StepCount == 0 && control.StateDescription.Contains("128"), "Invalid data retained subscriptions or old steps");
        control.ItemsSource = source; await WaitForCondition(() => control.IsSourceValid && control.StepCount == 4 && source.ListenerCount == 1, token);
        Mark("source replacement releases old listeners while duplicate null wrong-type and oversized inputs fail closed and recover");
        var longLabel = string.Concat(Enumerable.Repeat("Long process label ", 24)); var longDescription = string.Concat(Enumerable.Repeat("Detailed note ", 50));
        source[2] = new("Process", longLabel, IndustrialStepState.Waiting, longDescription);
        await WaitForCondition(() => Cells()[2].LabelText == longLabel, token); control.UpdateLayout();
        var card = Part<Border>(Cells()[2], "StepCard")!; var label = Descendants(card).OfType<TextBlock>().Single(t => t.Text == longLabel);
        var origin = label.TransformToVisual(card).TransformPoint(new Windows.Foundation.Point());
        Require(label.TextWrapping == TextWrapping.Wrap && label.TextTrimming == TextTrimming.None && origin.X >= 11.5 && label.ActualWidth <= card.ActualWidth - 23 && origin.Y + label.ActualHeight <= card.ActualHeight - 11.5, "Long label escaped its finite card");
        var longPeer = FrameworkElementAutomationPeer.CreatePeerForElement(Cells()[2]); Require(longPeer.GetName().Contains(longLabel) && longPeer.GetName().Contains(longDescription), "Long accessible text was truncated");
        source[2] = Initial()[2];
        Mark("long labels wrap inside finite-width cards and preserve complete descriptions in accessibility");
        control.Width = 320; await WaitForCondition(() => control.EffectiveOrientation == Orientation.Vertical && Cells().All(c => c.Orientation == Orientation.Vertical), token); control.UpdateLayout();
        Require(Scroll().HorizontalScrollMode == ScrollMode.Disabled && Scroll().ScrollableHeight > 0 && Cells().All(c => c.ActualWidth <= 320 && Grid.GetColumn(c) == 0), "Compact layout clips or keeps horizontal scrolling");
        Require(Part<Grid>(Cells()[0], "ConnectorSlot")!.GetValue(Grid.RowProperty).Equals(1), "Compact connector did not turn downward");
        control.CompactBreakpoint = 0; await WaitForCondition(() => control.EffectiveOrientation == Orientation.Horizontal && Scroll().ScrollableWidth > 0, token);
        control.Orientation = Orientation.Vertical; await WaitForCondition(() => control.EffectiveOrientation == Orientation.Vertical, token); control.Width = double.NaN; control.Orientation = Orientation.Horizontal; control.CompactBreakpoint = 640;
        await WaitForCondition(() => control.EffectiveOrientation == Orientation.Horizontal, token);
        control.StepWidth = 160; await Task.Delay(80, token); control.UpdateLayout();
        Require(Cells().All(c => Part<Border>(c, "StepCard")!.ActualWidth >= 127.5) && Cells()[^1].CardColumnSpan == 2, "Minimum step width or final card loses its content area"); control.StepWidth = 220;
        control.FlowDirection = FlowDirection.RightToLeft; await WaitForCondition(() => Cells().All(c => c.ConnectorText == "←"), token);
        Require(Cells().Select(c => c.Step!.Id).SequenceEqual(source.Select(step => step.Id)), "RTL changed logical process order"); control.FlowDirection = FlowDirection.LeftToRight;
        Mark("compact vertical explicit vertical forced horizontal minimum width and RTL retain directional connectors and source order");
        foreach (var theme in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        {
            _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(theme); var expectedTheme = theme == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light;
            await WaitForCondition(() => control.ActualTheme == expectedTheme && Cells().All(cell => cell.ActualTheme == expectedTheme)
                && BrushColor(control.Background, "indicator") == BrushColor(DfuiThemeResources.GetBrush(control, "DfSurface"), "surface")
                && BrushColor(Part<Border>(Cells()[3], "StepCard")!.BorderBrush, "fault") == BrushColor(DfuiThemeResources.GetBrush(control, "DfFault"), "semantic"), token,
                () => $"Theme {theme}: root={control.ActualTheme}, cell={Cells()[3].ActualTheme}, background={BrushColor(control.Background, "indicator")}, expectedBackground={BrushColor(DfuiThemeResources.GetBrush(control, "DfSurface"), "surface")}, fault={BrushColor(Part<Border>(Cells()[3], "StepCard")!.BorderBrush, "fault")}, expectedFault={BrushColor(DfuiThemeResources.GetBrush(control, "DfFault"), "semantic")}");
        }
        var named = Cells()[1]; var namedPeer = FrameworkElementAutomationPeer.CreatePeerForElement(named); AutomationProperties.SetName(named, "Custom stage");
        Require(namedPeer.GetName() == "Custom stage" && namedPeer.GetItemStatus() == stateNames[IndustrialStepState.Running], "Explicit step name lost its status"); AutomationProperties.SetName(named, "");
        named.IsEnabled = false; await WaitForCondition(() => Math.Abs(Part<Border>(named, "StepCard")!.Opacity - .6) < .001, token); Require(named.StateText == stateNames[IndustrialStepState.Running], "Disabled step lost its process state"); named.IsEnabled = true;
        Mark("mounted light and dark semantic brushes explicit names and disabled readouts preserve business state");
        var template = control.Template; var previousTrack = Track(); var priorCells = Cells(); var decoration = new Rectangle { Width = 1, Height = 1 }; previousTrack.Children.Add(decoration);
        control.Template = (ControlTemplate)XamlReader.Load("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialStepIndicator"><TextBlock Text="No optional parts"/></ControlTemplate>
        """); control.ApplyTemplate();
        Require(priorCells.All(c => c.Step is null) && previousTrack.Children.Count == 1 && previousTrack.Children.Contains(decoration), "Template release retained data or removed app decoration");
        source[1] = source[1].WithState(IndustrialStepState.Completed); control.Template = template; control.ApplyTemplate();
        await WaitForCondition(() => Cells().Length == 4 && Cells()[1].StateText == stateNames[IndustrialStepState.Completed], token);
        typeof(IndustrialStepIndicator).GetMethod("OnApplyTemplate", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(control, null);
        Require(source.ListenerCount == 1 && Cells().Length == 4, "Same-template reapply duplicated subscriptions or cells");
        var unloaded = Cells(); root.Children.Remove(control); await WaitForCondition(() => !control.IsLoaded && source.ListenerCount == 0 && unloaded.All(c => c.Step is null), token);
        source[0] = source[0].WithState(IndustrialStepState.Waiting); root.Children.Add(control);
        await WaitForCondition(() => source.ListenerCount == 1 && Cells().Length == 4 && Cells()[0].StateText == stateNames[IndustrialStepState.Waiting], token);
        Mark("missing replaced and reapplied templates preserve decorations while unload reload releases data and restores one collection listener");
        var probe = new IndustrialStepIndicator { Height = 120 }; root.Children.Add(probe); await WaitForCondition(() => probe.IsLoaded, token); int callbacks = 0;
        IndustrialProcessStep[] ProbeSteps(int count) => Enumerable.Range(0, count).Select(i => new IndustrialProcessStep("P" + i, "Probe")).ToArray();
        long callback = probe.RegisterPropertyChangedCallback(IndustrialStepIndicator.SummaryTextProperty, (_, _) => { if (callbacks++ < 2) probe.ItemsSource = ProbeSteps(callbacks + 1); }); probe.ItemsSource = ProbeSteps(1);
        await WaitForCondition(() => probe.StepCount == 3 && Part<Grid>(probe, "PART_Track")!.Children.OfType<IndustrialStepItem>().Count() == 3, token);
        probe.UnregisterPropertyChangedCallback(IndustrialStepIndicator.SummaryTextProperty, callback); root.Children.Remove(probe);
        var retemplate = new IndustrialStepIndicator { Height = 120, ItemsSource = new[] { new IndustrialProcessStep("Old", "Old"), new IndustrialProcessStep("Keep", "Keep") } }; root.Children.Add(retemplate);
        await WaitForCondition(() => retemplate.IsLoaded && Part<Grid>(retemplate, "PART_Track")?.Children.OfType<IndustrialStepItem>().Count() == 2, token);
        var dropped = Part<Grid>(retemplate, "PART_Track")!.Children.OfType<IndustrialStepItem>().First(); bool applied = false;
        long dropCallback = dropped.RegisterPropertyChangedCallback(IndustrialStepItem.StepProperty, (_, _) =>
        {
            if (dropped.Step is not null || applied) return; applied = true;
            retemplate.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialStepIndicator"><Grid x:Name="PART_Track"/></ControlTemplate>
            """); retemplate.ApplyTemplate();
        });
        retemplate.ItemsSource = new[] { new IndustrialProcessStep("Keep", "Keep") };
        await WaitForCondition(() => applied && Part<Grid>(retemplate, "PART_Track")!.Children.OfType<IndustrialStepItem>().Count() == 1 && Part<Grid>(retemplate, "PART_Track")!.Children.OfType<IndustrialStepItem>().Single().Step?.Id == "Keep", token);
        dropped.UnregisterPropertyChangedCallback(IndustrialStepItem.StepProperty, dropCallback); root.Children.Remove(retemplate);
        Mark("reentrant snapshots and template replacement from a removed-cell callback converge without modifying stale tracks");
        var prepared = await Task.Run(Initial, token); await _lifecycle.GetRequiredService<IDfuiDispatcher>().EnqueueAsync(() => control.ItemsSource = prepared);
        await WaitForCondition(() => Cells().Length == 4 && Cells()[1].StateText == stateNames[IndustrialStepState.Running] && source.ListenerCount == 0, token);
        Mark("background preparation publishes immutable snapshots through the existing attached UI dispatcher");
        // Deterministic fixture for external UIA and actual keyboard checks.
        root.Children.Clear(); var before = new Button { Content = "Before steps" }; AutomationProperties.SetAutomationId(before, "StepsNativeBefore"); root.Children.Add(before);
        source = new TrackedStepSource(Initial()); control = new IndustrialStepIndicator { Height = 350, ItemsSource = source }; AutomationProperties.SetAutomationId(control, "StepsNativeIndicator"); root.Children.Add(control);
        foreach (var (id, labelText, state) in new[] { ("Fault", "Fault stage", IndustrialStepState.Fault), ("Retry", "Retry stage", IndustrialStepState.Running), ("Complete", "Complete stage", IndustrialStepState.Completed) })
        { var button = new Button { Content = labelText }; AutomationProperties.SetAutomationId(button, "StepsNative" + id); button.Click += (_, _) => source[1] = source[1].WithState(state); root.Children.Add(button); }
        var move = new Button { Content = "Move first stage" }; AutomationProperties.SetAutomationId(move, "StepsNativeMove"); move.Click += (_, _) => source.Move(0, 2); root.Children.Add(move);
        await WaitForCondition(() => control.IsLoaded && Part<Grid>(control, "PART_Track")?.Children.Count == 4, token);
        await CaptureIndustrialPresentation(control, "process steps");
        return checks.ToArray();
    }
    private sealed class TrackedStepSource(IEnumerable<IndustrialProcessStep> source) : ObservableCollection<IndustrialProcessStep>(source), INotifyCollectionChanged
    {
        private NotifyCollectionChangedEventHandler? _handlers;
        /// <summary>
        /// 供 TrackedStepSource 核对 Listener Count 的当前观测值，并发更新后应重新读取。
        /// <para>Observed listener count in TrackedStepSource. Read again after concurrent updates.</para>
        /// </summary>
        public int ListenerCount { get; private set; }
        event NotifyCollectionChangedEventHandler? INotifyCollectionChanged.CollectionChanged { add { _handlers += value; ListenerCount++; } remove { _handlers -= value; ListenerCount--; } }
        /// <inheritdoc />
        /// <remarks>
        /// 响应 Collection Changed 回调，在 TrackedStepSource 当前生命周期内处理状态变化。
        /// <para>Handles Collection Changed for the current TrackedStepSource lifetime.</para>
        /// </remarks>
        protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e) { base.OnCollectionChanged(e); _handlers?.Invoke(this, e); }
    }
}
#endif
