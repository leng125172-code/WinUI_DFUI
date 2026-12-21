// ============================================================================
// 文件名称 / File Name   : App.TreeChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 TreeChecks.cs / Renamed from TreeChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查树节点的呈现。
//                          Checks tree node realization in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对层级数据与节点选择。
//                          Checks hierarchies and node selection using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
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
/// 在 TreeChecks 中隔离 App 的层级数据与节点选择。
/// <para>Isolates hierarchies and node selection for App within TreeChecks.</para>
/// </summary>
public partial class App
{
    private void LaunchTree(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Width = 700, Spacing = 12 }; var title = new TextBlock { Text = "Hierarchy checks running" }; root.Children.Add(title);
        var window = new Window { Title = "DFUI Tree Package Smoke", Content = new ScrollViewer { Content = root, Padding = new Thickness(20) } };
        PrepareSystemAcceptance(window);
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try
            {
                var checks = await VerifyTree(root, token); title.Text = "TREE PASSED";
                WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast });
            }
            catch (Exception error) { title.Text = "TREE FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<string[]> VerifyTree(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>();
        void Mark(string text) { checks.Add(text); WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "tree-progress.json"), checks.ToArray()); }
        var model = new TreeModel(); var control = new IndustrialTreeDetails { Height = 420 };
        control.SetBinding(IndustrialTreeDetails.ItemsSourceProperty, new Binding { Source = model, Path = new(nameof(TreeModel.Roots)) });
        control.SetBinding(IndustrialTreeDetails.SelectedItemProperty, new Binding { Source = model, Path = new(nameof(TreeModel.Selected)), Mode = BindingMode.TwoWay });
        control.SetBinding(IndustrialTreeDetails.StateProperty, new Binding { Source = model, Path = new(nameof(TreeModel.State)) });
        control.Header = new TextBlock { Text = "Hierarchy header" }; control.Detail = new TextBlock { Text = "Consumer detail" };
        control.ItemTemplate = (DataTemplate)XamlReader.Load("""
            <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><TreeViewItem Content="{Binding Name}" ItemsSource="{Binding Children}" HasUnrealizedChildren="{Binding Unrealized, Mode=OneWay}" IsExpanded="{Binding Expanded, Mode=TwoWay}"/></DataTemplate>
            """);
        root.Children.Add(control);
        TreeView? Tree() => Part<TreeView>(control, "PART_Tree");
        await WaitForCondition(() => Tree() is { IsLoaded: true } tree && tree.RootNodes.Count == 1, token);
        var tree = Tree()!;
        Require(tree.Template is not null && tree.SelectionMode == TreeViewSelectionMode.Single && !tree.CanDragItems && !tree.CanReorderItems && !tree.AllowDrop, "Native tree defaults changed");
        Require(Descendants(tree).OfType<FrameworkElement>().Select(FrameworkElementAutomationPeer.CreatePeerForElement).Any(peer => peer?.GetAutomationControlType() == AutomationControlType.Tree) && FrameworkElementAutomationPeer.CreatePeerForElement(control).GetAutomationControlType() == AutomationControlType.Group, "Tree accessibility lost");
        Mark("native tree and group peers retain single selection with drag and drop disabled");
        Require(Descendants(control).OfType<TextBlock>().Any(t => t.Text == "Hierarchy header") && Descendants(control).OfType<TextBlock>().Any(t => t.Text == "Consumer detail"), "Consumer slots missing");
        Mark("header and detail slots display application-owned content");
        int expanded = 0, collapsed = 0; object? expandedItem = null;
        control.NodeExpanding += (_, args) => { expanded++; expandedItem = args.Item; };
        control.NodeCollapsed += (_, args) => { collapsed++; Require(ReferenceEquals(args.Item, model.Roots[0]), "Collapse item changed"); };
        tree.Expand(tree.RootNodes[0]); await WaitForCondition(() => expanded == 1, token);
        Require(ReferenceEquals(expandedItem, model.Roots[0]), "Expansion event lost its source item");
        Mark("native expansion forwards the original data item once");
        var child = new TreeItemModel { Name = "Child", Unrealized = false }; model.Roots[0].Children.Add(child); model.Roots[0].Unrealized = false;
        await WaitForCondition(() => tree.RootNodes[0].Children.Count == 1 && !tree.RootNodes[0].HasUnrealizedChildren, token);
        Mark("consumer child loading updates the native hierarchy and unrealized state");
        tree.Collapse(tree.RootNodes[0]); await WaitForCondition(() => collapsed == 1, token);
        Mark("native collapse forwards one data-aware callback");
        tree.SelectedItem = model.Roots[0]; await WaitForCondition(() => ReferenceEquals(model.Selected, model.Roots[0]), token);
        Require(control.GetBindingExpression(IndustrialTreeDetails.SelectedItemProperty) is not null, "Tree selection removed outer binding");
        Mark("native selection updates the consumer without replacing its two-way binding");
        tree.Expand(tree.RootNodes[0]); await WaitForCondition(() => expanded == 2, token);
        model.Selected = child; await WaitForCondition(() => ReferenceEquals(tree.SelectedItem, child), token);
        Mark("consumer selection resolves a child in the native tree");
        model.State = IndustrialViewState.Busy;
        await WaitForCondition(() => Part<ProgressRing>(control, "PART_BusyRing") is { IsActive: true }, token);
        Require(ReferenceEquals(model.Selected, child) && tree.RootNodes.Count == 1, "Busy state changed source or selection");
        Mark("busy presentation preserves hierarchy and selected source");
        int retries = 0; control.RetryCommand = new RelayCommand(() => retries++); model.State = IndustrialViewState.Error;
        await WaitForCondition(() => Part<Button>(control, "PART_Retry") is { IsEnabled: true }, token);
        ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Part<Button>(control, "PART_Retry")!).GetPattern(PatternInterface.Invoke)).Invoke();
        await WaitForCondition(() => retries == 1, token); Require(model.State == IndustrialViewState.Error, "Tree presenter committed its own state");
        Mark("retry invokes the application command without inventing a completion state");
        model.State = IndustrialViewState.Content; control.UpdateLayout();
        await WaitForCondition(() => !control.IsCompact && Part<ScrollViewer>(control, "PART_Detail")!.TransformToVisual(control).TransformPoint(new()).X > Tree()!.TransformToVisual(control).TransformPoint(new()).X, token);
        Mark("wide layout places native tree beside consumer details");
        control.Width = 320;
        await WaitForCondition(() => control.IsCompact && Part<ScrollViewer>(control, "PART_Detail") is { } detail && Tree() is { } compactTree && detail.TransformToVisual(control).TransformPoint(new()).Y > compactTree.TransformToVisual(control).TransformPoint(new()).Y, token);
        Require(Part<ScrollViewer>(control, "PART_Detail") is { } compactDetail && Grid.GetRow(compactDetail) == 2 && Tree()!.ActualHeight <= 180, "Compact detail row or bounded tree viewport changed");
        Mark("compact layout stacks details below a finite tree viewport");
        var original = control.Template; var previous = Tree()!;
        control.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialTreeDetails"><TreeView x:Name="PART_Tree" ItemsSource="{TemplateBinding ItemsSource}" ItemTemplate="{TemplateBinding ItemTemplate}" SelectedItem="{Binding SelectedItem, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}"/></ControlTemplate>
            """); control.ApplyTemplate();
        await WaitForCondition(() => Tree() is { IsLoaded: true } replacement && !ReferenceEquals(previous, replacement) && replacement.RootNodes.Count == 1 && Descendants(replacement).OfType<TreeViewItem>().Any(item => item.IsLoaded), token);
        Require(previous.ItemsSource is null && previous.GetBindingExpression(TreeView.SelectedItemProperty) is null && control.GetBindingExpression(IndustrialTreeDetails.SelectedItemProperty) is not null, "Old tree retained bindings or outer selection binding lost");
        Mark("replacement templates detach old source and selection bindings");
        tree = Tree()!; tree.Collapse(tree.RootNodes[0]); await Task.Delay(80, token);
        int before = expanded; typeof(IndustrialTreeDetails).GetMethod("OnApplyTemplate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(control, null);
        tree.Expand(tree.RootNodes[0]); await WaitForCondition(() => expanded == before + 1, token);
        Mark("same-template reapplication observes expansion exactly once");
        control.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialTreeDetails"><TextBlock Text="No optional parts"/></ControlTemplate>
            """); control.ApplyTemplate(); Require(control.GetBindingExpression(IndustrialTreeDetails.ItemsSourceProperty) is not null, "Missing-part template lost source binding");
        Mark("missing optional template parts remain safe");
        control.Template = original; control.ApplyTemplate(); await WaitForCondition(() => Tree() is { IsLoaded: true } restored && restored.RootNodes.Count == 1 && Descendants(restored).OfType<TreeViewItem>().Any(item => item.IsLoaded), token);
        Mark("restoring the default template preserves the hierarchy source");
        foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        {
            _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(mode);
            await WaitForCondition(() => control.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token);
            Require(BrushColor(control.Background, "tree") == BrushColor(DfuiThemeResources.GetBrush(control, "DfSurface"), "surface"), "Tree palette changed");
            await CaptureSystemPalette(control, mode+" tree");
            Mark(mode + " tree/details palette uses theme resources");
        }
        tree = Tree()!; tree.Collapse(tree.RootNodes[0]); await Task.Delay(80, token); before = expanded;
        control.IsEnabled = false; tree.Expand(tree.RootNodes[0]); await Task.Delay(80, token); Require(expanded == before, "Disabled composite forwarded expansion"); control.IsEnabled = true;
        Mark("disabled composite stops forwarding consumer expansion requests");
        root.Children.Remove(control); await WaitForCondition(() => !control.IsLoaded, token); await Task.Delay(100, token); root.Children.Add(control);
        await WaitForCondition(() => control.IsLoaded && Tree() is { IsLoaded: true } reloaded && Descendants(reloaded).OfType<TreeViewItem>().Any(item => item.IsLoaded), token);
        tree = Tree()!; tree.Collapse(tree.RootNodes[0]); await Task.Delay(80, token); before = expanded; tree.Expand(tree.RootNodes[0]); await WaitForCondition(() => expanded == before + 1, token);
        Mark("unload and reload restore a single expansion subscription");
        return checks.ToArray();
    }
    /// <summary>
    /// 在 TreeChecks 中隔离 TreeItemModel 的层级数据与节点选择。
    /// <para>Isolates hierarchies and node selection for TreeItemModel within TreeChecks.</para>
    /// </summary>
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class TreeItemModel : ObservableObject
    {
        private bool _unrealized = true, _expanded;
        /// <summary>
        /// 记录 TreeItemModel 场景中的 Name，用于核对预期和实际行为。
        /// <para>Captures name for comparing expected and observed behavior in TreeItemModel.</para>
        /// </summary>
        public string Name { get; set; } = "Root";
        /// <summary>
        /// 记录 TreeItemModel 场景中的 Children，用于核对预期和实际行为。
        /// <para>Captures children for comparing expected and observed behavior in TreeItemModel.</para>
        /// </summary>
        public ObservableCollection<TreeItemModel> Children { get; } = [];
        /// <summary>
        /// 供 TreeItemModel 在处理 Unrealized 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for unrealized in TreeItemModel. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Unrealized { get => _unrealized; set => SetProperty(ref _unrealized, value); }
        /// <summary>
        /// 供 TreeItemModel 在处理 Expanded 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for expanded in TreeItemModel. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Expanded { get => _expanded; set => SetProperty(ref _expanded, value); }
    }
    /// <summary>
    /// 在 TreeChecks 中隔离 TreeModel 的层级数据与节点选择。
    /// <para>Isolates hierarchies and node selection for TreeModel within TreeChecks.</para>
    /// </summary>
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class TreeModel : ObservableObject
    {
        private object? _selected; private IndustrialViewState _state = IndustrialViewState.Content;
        /// <summary>
        /// 记录 TreeModel 场景中的 Roots，用于核对预期和实际行为。
        /// <para>Captures roots for comparing expected and observed behavior in TreeModel.</para>
        /// </summary>
        public ObservableCollection<TreeItemModel> Roots { get; } = [new()];
        /// <summary>
        /// 由当前实例的 <c>_selected; set =&gt; SetProperty(ref _selected, value); }</c> 计算，读取时以 TreeModel 的状态为准。
        /// <para>Derived from <c>_selected; set =&gt; SetProperty(ref _selected, value); }</c> in the current TreeModel context.</para>
        /// </summary>
        public object? Selected { get => _selected; set => SetProperty(ref _selected, value); }
        /// <summary>
        /// 当前生命周期或显示阶段，使用前核对是否发生转换。
        /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
        /// </summary>
        public IndustrialViewState State { get => _state; set => SetProperty(ref _state, value); }
    }
}
#endif
