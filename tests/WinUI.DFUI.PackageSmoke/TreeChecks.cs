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
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class TreeItemModel : ObservableObject
    {
        private bool _unrealized = true, _expanded;
        public string Name { get; set; } = "Root";
        public ObservableCollection<TreeItemModel> Children { get; } = [];
        public bool Unrealized { get => _unrealized; set => SetProperty(ref _unrealized, value); }
        public bool Expanded { get => _expanded; set => SetProperty(ref _expanded, value); }
    }
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class TreeModel : ObservableObject
    {
        private object? _selected; private IndustrialViewState _state = IndustrialViewState.Content;
        public ObservableCollection<TreeItemModel> Roots { get; } = [new()];
        public object? Selected { get => _selected; set => SetProperty(ref _selected, value); }
        public IndustrialViewState State { get => _state; set => SetProperty(ref _state, value); }
    }
}
#endif
