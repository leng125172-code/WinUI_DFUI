// ============================================================================
// 文件名称 / File Name   : App.LedMatrixChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 LedMatrixChecks.cs / Renamed from LedMatrixChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查点阵显示内容。
//                          Checks LED matrix content in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对指示灯与点阵。
//                          Checks indicator cells using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.ComponentModel;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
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
/// 在 LedMatrixChecks 中隔离 App 的指示灯与点阵。
/// <para>Isolates indicator cells for App within LedMatrixChecks.</para>
/// </summary>
public partial class App
{
    private void LaunchLedMatrix(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Spacing = 12, Padding = new Thickness(20), Width = 690 };
        var title = new TextBlock { Text = "LED matrix checks running" }; root.Children.Add(title);
        var window = new Window { Title = "DFUI LED Matrix Package Smoke", Content = root }; PrepareSystemAcceptance(window);
        window.AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(20, 10, 1050, 850));
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try { var checks = await VerifyLedMatrix(root, token); title.Text = "LED MATRIX PASSED"; WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast }); }
            catch (Exception error) { title.Text = "LED MATRIX FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<string[]> VerifyLedMatrix(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>(); void Mark(string name) { checks.Add(name); WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "led-progress.json"), checks.ToArray()); }
        var dispatcher = _lifecycle.GetRequiredService<IDfuiDispatcher>();
        var points = Enumerable.Range(0, 10000).Select(i => new IndustrialIoPoint($"DI-{i:00000}", "Door", (IndustrialIoState)(i % 5), dispatcher)).ToArray();
        var model = new LedSmokeSelection(); var matrix = new IndustrialLedMatrix { Height = 360, ItemsSource = points, State = IndustrialViewState.Content };
        matrix.SetBinding(IndustrialDataList.SelectedItemProperty, new Binding { Source = model, Path = new(nameof(LedSmokeSelection.Selected)), Mode = BindingMode.TwoWay }); root.Children.Add(matrix);
        GridView View() => Part<GridView>(matrix, "PART_List")!;
        IndustrialLedCell Cell(int index) => Descendants((DependencyObject)View().ContainerFromIndex(index)).OfType<IndustrialLedCell>().Single();
        await WaitForCondition(() => View()?.ContainerFromIndex(0) is GridViewItem && Descendants(View()).OfType<IndustrialLedCell>().Any(c => c.IsLoaded), token);
        var grid = View(); Require(Descendants(grid).OfType<ItemsWrapGrid>().Any(), "Native wrap virtualization missing");
        Require(grid.Items.Count == 10000 && Descendants(grid).OfType<GridViewItem>().Count() is > 0 and < 250 && grid.ContainerFromIndex(9999) is null, "Initial grid is not bounded");
        var firstBounds = ((GridViewItem)grid.ContainerFromIndex(0)).TransformToVisual(grid).TransformPoint(new Windows.Foundation.Point());
        var secondBounds = ((GridViewItem)grid.ContainerFromIndex(1)).TransformToVisual(grid).TransformPoint(new Windows.Foundation.Point());
        Require(secondBounds.X > firstBounds.X && Math.Abs(secondBounds.Y-firstBounds.Y) < 1, "Finite grid does not wrap across columns");
        Mark("ten thousand points use a native multi-column ItemsWrapGrid with fewer than 250 realized containers");
        var cell = Cell(0); var point = points[0]; var peer = FrameworkElementAutomationPeer.CreatePeerForElement(cell);
        Require(peer.GetAutomationControlType() == AutomationControlType.Text && peer.GetChildren().Count == 0 && !cell.IsTabStop, "Cell creates extra focus stops or editable semantics");
        var symbols = new HashSet<string>();
        foreach (var state in Enum.GetValues<IndustrialIoState>())
        {
            point.State = state; await WaitForCondition(() => cell.StateText == point.StateText && cell.SymbolText == point.SymbolText, token);
            symbols.Add(cell.SymbolText);
            Require(peer.GetName() == point.AccessibleText && peer.GetItemStatus() == point.StateText && cell.IdText == point.Id, "Native accessible name or state stale");
            Require(Part<Border>(cell, "PulseOutline")!.Visibility == (state == IndustrialIoState.Pulse ? Visibility.Visible : Visibility.Collapsed), "Pulse outline leaked across states");
            string semantic = state switch { IndustrialIoState.Normal or IndustrialIoState.Pulse => "DfReady", IndustrialIoState.Warning => "DfAttention", IndustrialIoState.Fault => "DfFault", _ => "DfNeutral" };
            Require(BrushColor(Part<Border>(cell, "Indicator")!.BorderBrush, "indicator") == BrushColor(DfuiThemeResources.GetBrush(cell, semantic), "semantic"), "State indicator color stale");
        }
        Require(symbols.Count == 5, "State distinction relies only on color");
        cell.IsEnabled = false; await WaitForCondition(() => Math.Abs(Part<Border>(cell, "LedRoot")!.Opacity - .6) < .001 && cell.StateText == point.StateText, token); cell.IsEnabled = true;
        var emptyProbe = new IndustrialLedCell { Point = point, Width = 148, Height = 112 }; root.Children.Add(emptyProbe);
        await WaitForCondition(() => emptyProbe.IsLoaded, token); emptyProbe.Point = null;
        Require(emptyProbe.IdText.Length > 0 && Part<Border>(emptyProbe, "PulseOutline")!.Visibility == Visibility.Collapsed, "Empty cell retained pulse"); root.Children.Remove(emptyProbe);
        AutomationProperties.SetName(cell, "Custom input"); Require(peer.GetName() == "Custom input", "Explicit accessible name overridden"); AutomationProperties.SetName(cell, "");
        Mark("all five states expose distinct symbols localized text semantic colors and resettable pulse disabled and empty visuals");
        grid.SelectedItem = point; await WaitForCondition(() => ReferenceEquals(model.Selected, point), token);
        int callbackThread = 0; PropertyChangedEventHandler observe = (_, _) => callbackThread = Environment.CurrentManagedThreadId; point.PropertyChanged += observe;
        int uiThread = Environment.CurrentManagedThreadId;
        await Task.Run(async () => await point.UpdateAsync(IndustrialIoState.Fault, "Updated input").ConfigureAwait(false), token);
        point.PropertyChanged -= observe;
        Require(callbackThread == uiThread && ReferenceEquals(model.Selected, point) && ReferenceEquals(grid.SelectedItem, point) && cell.LabelText == "Updated input", "Worker update lost selection or notified off UI");
        var itemPeer = FrameworkElementAutomationPeer.CreatePeerForElement((GridViewItem)grid.ContainerFromIndex(0));
        Require(itemPeer.GetName() == point.AccessibleText, "Native selectable item name did not follow dispatcher update");
        model.Selected = points[2]; await WaitForCondition(() => ReferenceEquals(grid.SelectedItem, points[2]), token);
        Mark("worker acquisition publishes through the attached dispatcher preserving identity selection and native item accessible names");
        points[^1].State = IndustrialIoState.Warning; points[^1].Label = "Far input";
        grid.ScrollIntoView(points[^1]); await WaitForCondition(() => grid.ContainerFromIndex(9999) is GridViewItem && Cell(9999).Point == points[^1], token);
        Require(Cell(9999).StateText == points[^1].StateText && Cell(9999).LabelText == "Far input" && Descendants(grid).OfType<GridViewItem>().Count() < 250, "Far point retained a recycled state or expanded source");
        Require(!cell.IsLoaded || !ReferenceEquals(cell.Point, point) || CountCellHandlers(point, cell) == 1, "Loaded cell subscription duplicated");
        await WaitForCondition(() => Descendants(grid).OfType<GridViewItem>().Where(container => grid.IndexFromContainer(container) >= 0)
            .All(container => Descendants(container).OfType<IndustrialLedCell>().All(visible => visible.Point is { } p && ReferenceEquals(p, grid.Items[grid.IndexFromContainer(container)]) && visible.IdText == p.Id && visible.StateText == p.StateText && visible.SymbolText == p.SymbolText)), token,
            () => "Assigned recycled cells differ: " + string.Join(";", Descendants(grid).OfType<GridViewItem>().Where(c => grid.IndexFromContainer(c) >= 0).SelectMany(c => Descendants(c).OfType<IndustrialLedCell>().Select(v => $"index={grid.IndexFromContainer(c)},point={v.Point?.Id},id={v.IdText},state={v.StateText},expected={v.Point?.StateText},loaded={v.IsLoaded}"))));
        grid.ScrollIntoView(points[0]); await WaitForCondition(() => grid.ContainerFromIndex(0) is GridViewItem && Cell(0).IsLoaded && ReferenceEquals(Cell(0).Point, points[0]) && Cell(0).IdText == points[0].Id, token);
        Mark("far-end updates and scroll return preserve current cell identities and bounded realization without stale state");
        var bindingCell = Cell(0); var oldPoint = bindingCell.Point!;
        var standalone = new IndustrialLedCell { Point = oldPoint, Width = 148, Height = 112 }; root.Children.Add(standalone);
        await WaitForCondition(() => standalone.IsLoaded, token); cell = standalone;
        var temporary = new IndustrialIoPoint("TEST", "Replacement", IndustrialIoState.Pulse, dispatcher);
        cell.Point = temporary; Require(CountCellHandlers(oldPoint, cell) == 0 && CountCellHandlers(temporary, cell) == 1, "Point replacement leaked a subscriber");
        oldPoint.State = IndustrialIoState.Offline; Require(cell.IdText == "TEST" && cell.StateText == temporary.StateText, "Detached point changed reused cell"); cell.Point = oldPoint;
        Require(CountCellHandlers(temporary, cell) == 0 && CountCellHandlers(oldPoint, cell) == 1, "Point return duplicated a subscriber");
        root.Children.Remove(standalone); await WaitForCondition(() => !standalone.IsLoaded && CountCellHandlers(oldPoint, standalone) == 0, token, () => "Standalone Unloaded did not detach its point"); cell = bindingCell;
        matrix.IsEnabled = false; await Task.Delay(40, token); Require(!grid.IsEnabled, "Disabled matrix leaves native grid enabled"); matrix.IsEnabled = true;
        matrix.State = IndustrialViewState.Busy; await WaitForCondition(() => Part<ProgressRing>(matrix, "PART_BusyRing") is { IsActive: true }, token);
        Require(ReferenceEquals(matrix.SelectedItem, points[2]) && grid.Items.Count == 10000, "Loading presentation modified source selection"); matrix.State = IndustrialViewState.Content;
        Mark("point replacement detaches old listeners and inherited busy and disabled states preserve the consumer source");
        foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        {
            _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(mode);
            await WaitForCondition(() => matrix.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token);
            Require(BrushColor(matrix.Background, "matrix") == BrushColor(DfuiThemeResources.GetBrush(matrix, "DfSurface"), "surface") && BrushColor(cell.Background, "cell") == BrushColor(DfuiThemeResources.GetBrush(cell, "DfSubtleSurface"), "cell surface"), "Mounted theme stale");
        }
        Mark("mounted light and dark themes update native matrix and cell surfaces");
        int activations = 0; object? activatedPoint = null;
        matrix.ItemInvoked += (_, item) => { activations++; activatedPoint = item; };
        void ActivateFirst()
        {
            var item = (GridViewItem)View().ContainerFromIndex(0);
            var itemPeer = FrameworkElementAutomationPeer.CreatePeerForElement(item);
            Require(itemPeer.GetPattern(PatternInterface.Invoke) is IInvokeProvider, "Native grid item lacks activation provider");
            ((IInvokeProvider)itemPeer.GetPattern(PatternInterface.Invoke)).Invoke();
        }
        ActivateFirst(); await WaitForCondition(() => activations == 1, token); Require(ReferenceEquals(activatedPoint, point), "Grid activation changed identity");
        typeof(IndustrialDataList).GetMethod("OnApplyTemplate", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(matrix, null);
        ActivateFirst(); await WaitForCondition(() => activations == 2, token);
        Mark("native GridView activation forwards the original point exactly once after same-template reapplication");
        model.Selected = points[2]; await WaitForCondition(() => ReferenceEquals(grid.SelectedItem, points[2]), token);
        var original = matrix.Template; var previousGrid = grid;
        matrix.Template = (ControlTemplate)XamlReader.Load("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialLedMatrix"><GridView x:Name="PART_List" ItemsSource="{TemplateBinding ItemsSource}" SelectedItem="{Binding SelectedItem,Mode=TwoWay,RelativeSource={RelativeSource TemplatedParent}}" IsItemClickEnabled="True"/></ControlTemplate>
        """); matrix.ApplyTemplate(); await WaitForCondition(() => View() is { IsLoaded: true } && !ReferenceEquals(View(), previousGrid), token);
        Require(previousGrid.ItemsSource is null && previousGrid.GetBindingExpression(ListViewBase.SelectedItemProperty) is null && ReferenceEquals(model.Selected, points[2]), $"Detached grid: source={previousGrid.ItemsSource is not null}, link={previousGrid.GetBindingExpression(ListViewBase.SelectedItemProperty) is not null}, selected={(model.Selected as IndustrialIoPoint)?.Id}");
        matrix.Template = (ControlTemplate)XamlReader.Load("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialLedMatrix"><TextBlock Text="No parts"/></ControlTemplate>
        """); matrix.ApplyTemplate(); matrix.Template = original; matrix.ApplyTemplate();
        await WaitForCondition(() => View()?.ContainerFromIndex(0) is GridViewItem && Cell(0).IsLoaded, token);
        Require(matrix.GetBindingExpression(IndustrialDataList.SelectedItemProperty) is not null && View().Items.Count == 10000, "Restored template lost binding");
        cell = Cell(0); oldPoint = cell.Point!; root.Children.Remove(matrix); await WaitForCondition(() => !cell.IsLoaded && CountCellHandlers(oldPoint, cell) == 0, token, () => "Unloaded cell retained point subscription");
        root.Children.Add(matrix); await WaitForCondition(() => matrix.IsLoaded && View()?.ContainerFromIndex(0) is GridViewItem && Cell(0).IsLoaded, token);
        Require(CountCellHandlers(Cell(0).Point!, Cell(0)) == 1, "Reload did not restore one subscription");
        ActivateFirst(); await WaitForCondition(() => activations == 3, token);
        Mark("replacement missing-part and restored templates preserve bindings and unload reload releases and restores exactly one listener");
        matrix.Width = 320; await Task.Delay(80, token); matrix.UpdateLayout(); Require(View().ActualWidth <= 320 && View().ActualHeight > 0 && Descendants(View()).OfType<GridViewItem>().Count() < 250, "Narrow finite viewport overflowed or defeated virtualization"); matrix.Width = double.NaN;
        Mark("the 320 DIP logical viewport retains bounded native scrolling");
        // Leave an ordinary finite native grid for external keyboard, selection and pointer checks.
        points[0].State = IndustrialIoState.Offline; points[1].State = IndustrialIoState.Warning;
        matrix.ItemsSource = points.Take(512).ToArray(); matrix.SelectedItem = null; AutomationProperties.SetAutomationId(matrix, "LedNativeMatrix");
        var status = new TextBlock(); AutomationProperties.SetAutomationId(status, "LedNativeSelection"); matrix.RegisterPropertyChangedCallback(IndustrialDataList.SelectedItemProperty, (_, _) => status.Text = (matrix.SelectedItem as IndustrialIoPoint)?.Id ?? "None");
        root.Children.Add(status); var button = new Button { Content = "Cycle selected state" }; AutomationProperties.SetAutomationId(button, "LedNativeCycle");
        button.Click += (_, _) => { if (matrix.SelectedItem is IndustrialIoPoint selected) selected.State = (IndustrialIoState)(((int)selected.State + 1) % 5); }; root.Children.Add(button);
        await CaptureIndustrialPresentation(matrix, "IO point matrix");
        return checks.ToArray();
    }
    private static int CountCellHandlers(IndustrialIoPoint point, IndustrialLedCell cell) => ((MulticastDelegate?)typeof(IndustrialIoPoint).GetField("PropertyChanged", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(point))?.GetInvocationList().Count(d => ReferenceEquals(d.Target, cell)) ?? 0;
    /// <summary>
    /// 在 LedMatrixChecks 中隔离 LedSmokeSelection 的指示灯与点阵。
    /// <para>Isolates indicator cells for LedSmokeSelection within LedMatrixChecks.</para>
    /// </summary>
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class LedSmokeSelection : ObservableObject
    { private object? _selected;
    /// <summary>
    /// 由当前实例的 <c>_selected; set =&gt; SetProperty(ref _selected, value); }</c> 计算，读取时以 LedSmokeSelection 的状态为准。
    /// <para>Derived from <c>_selected; set =&gt; SetProperty(ref _selected, value); }</c> in the current LedSmokeSelection context.</para>
    /// </summary>
    public object? Selected { get => _selected; set => SetProperty(ref _selected, value); } }
}
#endif
