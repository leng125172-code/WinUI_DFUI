// ============================================================================
// 文件名称 / File Name   : App.TableChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 TableChecks.cs / Renamed from TableChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查表格数据行的呈现。
//                          Checks table row realization in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对表格列与行数据。
//                          Checks table columns and rows using isolated cases.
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
/// 在 TableChecks 中隔离 App 的表格列与行数据。
/// <para>Isolates table columns and rows for App within TableChecks.</para>
/// </summary>
public partial class App
{
    private void LaunchTable(string report)
    {
        _lifecycle.InitializeResources(this); var root = new StackPanel { Width = 640, Spacing = 12 }; var title = new TextBlock { Text = "Table checks running" }; root.Children.Add(title);
        var window = new Window { Title = "DFUI Table Package Smoke", Content = new ScrollViewer { Content = root, Padding = new Thickness(20) } };
        PrepareSystemAcceptance(window);
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try { var result = await VerifyTable(root, token); title.Text = "TABLE PASSED"; WriteReport(report, new { Result = "PASS", Checks = result.Checks, SourceItems = 10000, InitialRealizedContainers = result.Realized, RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast }); }
            catch (Exception error) { title.Text = "TABLE FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<(string[] Checks, int Realized)> VerifyTable(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>(); void Mark(string text) { checks.Add(text); WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "table-progress.json"), checks.ToArray()); }
        var model = new TableModel(); var table = new IndustrialDataTable { Height = 410, Header = new TextBlock { Text = "Table header slot" }, Footer = new TextBlock { Text = "Table footer slot" } };
        table.SetBinding(IndustrialDataTable.ItemsSourceProperty, new Binding { Source = model, Path = new(nameof(TableModel.Rows)) });
        table.SetBinding(IndustrialDataTable.SelectedItemProperty, new Binding { Source = model, Path = new(nameof(TableModel.Selected)), Mode = BindingMode.TwoWay });
        table.SetBinding(IndustrialDataTable.StateProperty, new Binding { Source = model, Path = new(nameof(TableModel.State)) });
        table.SetBinding(IndustrialDataTable.SortKeyProperty, new Binding { Source = model, Path = new(nameof(TableModel.SortKey)) });
        table.SetBinding(IndustrialDataTable.IsSortDescendingProperty, new Binding { Source = model, Path = new(nameof(TableModel.Descending)) });
        var id = new IndustrialTableColumn { Key = "Id", Header = "Device ID", Width = 160, CellTemplate = Cell("Id") };
        var name = new IndustrialTableColumn { Key = "Name", Header = "Device name", Width = 360, CellTemplate = Cell("Name") };
        table.Columns!.Add(id); table.Columns.Add(name); root.Children.Add(table);
        ListView? View() => Part<ListView>(table, "PART_List");
        IndustrialTableRow? Row() => View() is { } view && view.ContainerFromIndex(0) is ListViewItem item ? Descendants(item).OfType<IndustrialTableRow>().FirstOrDefault() : null;
        ContentPresenter? CellFor(string key) => Row() is { } row ? Descendants(row).OfType<ContentPresenter>().FirstOrDefault(cell => Equals(cell.Tag, key)) : null;
        Grid HeaderFor(string key) => (Grid)Part<Panel>(table, "PART_Headers")!.Children[table.Columns!.ToList().FindIndex(column => column.Key == key)];
        IndustrialColumnResizeGrip Grip() => Descendants(HeaderFor("Id")).OfType<IndustrialColumnResizeGrip>().Single();
        Button Sort(string key) => Descendants(HeaderFor(key)).OfType<Button>().Single();
        await WaitForCondition(() => CellFor("Id") is { IsLoaded: true } && CellFor("Name") is { IsLoaded: true }, token);
        var list = View()!; int realized = Descendants(list).OfType<ListViewItem>().Count();
        Require(FrameworkElementAutomationPeer.CreatePeerForElement(table).GetAutomationControlType() == AutomationControlType.Group && FrameworkElementAutomationPeer.CreatePeerForElement(list).GetAutomationControlType() == AutomationControlType.List && list.SelectionMode == ListViewSelectionMode.Single, "Table replaced native list semantics");
        Mark("table retains group and native single-selection list accessibility");
        Require(list.Items.Count == 10000 && realized is > 0 and < 250 && list.ContainerFromIndex(9999) is null && Descendants(list).OfType<ItemsStackPanel>().Any(), "Finite table lost UI virtualization");
        Mark("ten thousand rows realize bounded native containers in a finite viewport");
        Require(Math.Abs(CellFor("Id")!.ActualWidth - id.Width) < 1 && Math.Abs(HeaderFor("Id").ActualWidth - id.Width) < 1, "Header and cell width differ");
        Require(Math.Abs(CellFor("Id")!.TransformToVisual(table).TransformPoint(new()).X - HeaderFor("Id").TransformToVisual(table).TransformPoint(new()).X) < 4, "Header and row origins do not align");
        Mark("headers and realized row cells share width and horizontal origins");
        var surface = Part<Grid>(table, "PART_TableSurface")!;
        var viewport = Part<ScrollViewer>(table, "PART_HorizontalScroll")!;
        await WaitForCondition(() => surface.ActualWidth >= viewport.ActualWidth - 1, token);
        Require(id.Width == 160 && name.Width == 360, "Filling the table surface changed application column widths");
        Mark("wide table surface fills its viewport without mutating application column widths");
        var rowBefore = list.ContainerFromIndex(0); id.Width = 260; await WaitForCondition(() => CellFor("Id")!.ActualWidth == 260 && HeaderFor("Id").ActualWidth == 260, token);
        Require(ReferenceEquals(rowBefore, list.ContainerFromIndex(0)) && table.GetBindingExpression(IndustrialDataTable.ItemsSourceProperty) is not null, "Resizing replaced rows or source binding");
        Mark("observable width updates header and cells without rebuilding native rows");
        var range = (IRangeValueProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Grip()).GetPattern(PatternInterface.RangeValue);
        range.SetValue(500); await WaitForCondition(() => id.Width == 500 && CellFor("Id")!.ActualWidth == 500, token);
        Mark("resize grip RangeValue updates the shared application column model");
        id.Width = 1; Require(id.Width == id.MinimumWidth, "Minimum width not clamped"); id.Width = 4000; Require(id.Width == id.MaximumWidth, "Maximum width not clamped");
        bool rejected = false; try { id.Width = double.NaN; } catch (ArgumentOutOfRangeException) { rejected = true; } Require(rejected && id.Width == id.MaximumWidth, "Nonfinite width changed state"); id.Width = 500;
        Mark("column bounds clamp requested widths and reject nonfinite values before mutation");
        id.MinimumWidth = 24; id.Width = 24;
        await WaitForCondition(() => CellFor("Id") is { ActualWidth: 24, Padding.Left: 4 }, token);
        Require(CellFor("Id")!.ActualWidth - CellFor("Id")!.Padding.Left - CellFor("Id")!.Padding.Right > 0, "Compact column padding consumed the entire cell");
        id.MinimumWidth = 64; id.Width = 500;
        Mark("the supported minimum column width keeps space available for cell content");
        id.CanResize = false; Require(range.IsReadOnly, "Nonresizable column allowed RangeValue writes"); rejected = false; try { range.SetValue(300); } catch (InvalidOperationException) { rejected = true; } Require(rejected && id.Width == 500, "Read-only resize changed width"); id.CanResize = true;
        Mark("read-only resize semantics prevent changes to fixed columns");
        int sorts = 0; IndustrialTableSortRequest? request = null; table.SortRequested += (_, value) => { sorts++; request = value; };
        void InvokeSort() => ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Sort("Id")).GetPattern(PatternInterface.Invoke)).Invoke();
        InvokeSort(); await WaitForCondition(() => sorts == 1, token); Require(request is { Key: "Id", Descending: true } && !model.Descending && table.GetBindingExpression(IndustrialDataTable.SortKeyProperty) is not null, "Sort request mutated consumer state or lost identity");
        Mark("native sort button requests key and direction without replacing bound sort state");
        model.Descending = true; await Task.Delay(80, token); InvokeSort(); await WaitForCondition(() => sorts == 2, token); Require(request is { Descending: false }, "Committed sort state not used for next direction");
        Mark("consumer sort commitment drives the next request direction");
        id.CanSort = false;
        Require(!Sort("Id").IsEnabled && !Descendants(Sort("Id")).OfType<TextBlock>().Any(t => t.Text is "▲" or "▼"), "Fixed column retained an active sort indicator");
        id.CanSort = true;
        Mark("fixed columns retain their heading and suppress an inapplicable sort marker");
        var selected = model.Rows[2]; list.SelectedItem = selected; await WaitForCondition(() => ReferenceEquals(model.Selected, selected), token); Require(table.GetBindingExpression(IndustrialDataTable.SelectedItemProperty) is not null, "Selection binding replaced");
        Mark("native row selection updates the consumer through its preserved two-way binding");
        model.Selected = model.Rows[3]; await WaitForCondition(() => ReferenceEquals(list.SelectedItem, model.Selected), token);
        Mark("consumer selection resolves the same row in the native list");
        int invocations = 0; object? invoked = null; table.ItemInvoked += (_, item) => { invocations++; invoked = item; };
        void InvokeRow()
        {
            var view = View()!; var peer = new ListViewItemDataAutomationPeer(model.Rows[0], (ListViewBaseAutomationPeer)FrameworkElementAutomationPeer.CreatePeerForElement(view));
            var invoke = peer.GetPattern(PatternInterface.Invoke) ?? FrameworkElementAutomationPeer.CreatePeerForElement((ListViewItem)view.ContainerFromIndex(0)).GetPattern(PatternInterface.Invoke); ((IInvokeProvider)invoke!).Invoke();
        }
        InvokeRow(); await WaitForCondition(() => invocations == 1, token); Require(ReferenceEquals(invoked, model.Rows[0]), "Table activation changed row identity");
        Mark("native row activation forwards one original application item");
        var horizontal = Part<ScrollViewer>(table, "PART_HorizontalScroll")!;
        await WaitForCondition(() => horizontal.ScrollableWidth > 100, token); horizontal.ChangeView(150, null, null, true); await WaitForCondition(() => horizontal.HorizontalOffset > 100, token);
        Require(Math.Abs(CellFor("Name")!.TransformToVisual(table).TransformPoint(new()).X - HeaderFor("Name").TransformToVisual(table).TransformPoint(new()).X) < 4, "Horizontal scroll desynchronized header and rows");
        var pinnedBar = Part<Microsoft.UI.Xaml.Controls.Primitives.ScrollBar>(table, "PART_VerticalScroll")!;
        await WaitForCondition(() => pinnedBar is { IsEnabled: true, ActualHeight: > 0 }, token);
        Require(!FrameworkElementAutomationPeer.CreatePeerForElement(pinnedBar).IsOffscreen(), "Pinned scrollbar is arranged but its native indicator is hidden");
        double barX = pinnedBar.TransformToVisual(table).TransformPoint(new()).X;
        Require(barX >= 0 && barX + pinnedBar.ActualWidth <= table.ActualWidth + 1, "Horizontal overflow hid the vertical scrollbar");
        var verticalRange = (IRangeValueProvider)FrameworkElementAutomationPeer.CreatePeerForElement(pinnedBar).GetPattern(PatternInterface.RangeValue);
        Require(verticalRange.SmallChange >= 40 && verticalRange.LargeChange >= 100, "Pinned scrollbar retained unusable native default increments");
        verticalRange.SetValue(verticalRange.Maximum);
        await WaitForCondition(() => list.ContainerFromIndex(9999) is ListViewItem, token);
        Require(Descendants(list).OfType<ListViewItem>().Count() < 250, "Pinned scrollbar disabled row virtualization");
        model.Rows = model.Rows.Take(2).ToArray();
        await WaitForCondition(() => list.Items.Count == 2 && !pinnedBar.IsEnabled && pinnedBar.Value == 0, token);
        model.Rows = Enumerable.Range(0, 10000).Select(i => new TableSmokeRow(i)).ToArray();
        await WaitForCondition(() => list.Items.Count == 10000 && pinnedBar.IsEnabled && pinnedBar.Maximum > 0, token);
        list.ScrollIntoView(model.Rows[0]); await WaitForCondition(() => CellFor("Id") is { IsLoaded: true }, token);
        Mark("pinned native scrollbar stays visible, has usable increments and reconciles a shrinking source");
        horizontal.ChangeView(0, null, null, true);
        Mark("one horizontal viewport keeps headers and row cells aligned while scrolling");
        list.ScrollIntoView(model.Rows[^1]); await WaitForCondition(() => list.ContainerFromIndex(9999) is ListViewItem, token); Require(Descendants(list).OfType<ListViewItem>().Count() < 250, "Far-end scrolling realized every row"); list.ScrollIntoView(model.Rows[0]); await WaitForCondition(() => CellFor("Id") is { IsLoaded: true }, token);
        Mark("far-end table rows become available without realizing the entire catalog");
        var retained = model.Selected; model.State = IndustrialViewState.Busy; await WaitForCondition(() => Part<ProgressRing>(table, "PART_BusyRing") is { IsActive: true }, token); Require(ReferenceEquals(model.Selected, retained) && list.Items.Count == 10000 && id.Width == 500, "Busy state changed data selection or sizing");
        Mark("busy presentation preserves rows selection and application column widths");
        int retries = 0; table.RetryCommand = new RelayCommand(() => retries++); model.State = IndustrialViewState.Error; await WaitForCondition(() => Part<Button>(table, "PART_Retry") is { IsEnabled: true }, token);
        ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Part<Button>(table, "PART_Retry")!).GetPattern(PatternInterface.Invoke)).Invoke(); await WaitForCondition(() => retries == 1, token); Require(model.State == IndustrialViewState.Error, "Table invented a successful retry state");
        Mark("error retry delegates to the application without committing a completion state");
        model.State = IndustrialViewState.Content;
        await WaitForCondition(() => horizontal.IsLoaded && horizontal.ScrollableWidth > 100, token);
        horizontal.ChangeView(horizontal.ScrollableWidth, null, null, true);
        await WaitForCondition(() => horizontal.HorizontalOffset > 100, token);
        model.State = IndustrialViewState.Error;
        await WaitForCondition(() => Part<Button>(table, "PART_Retry") is { IsEnabled: true, ActualWidth: > 0 }
            && Part<ContentPresenter>(table, "PART_Content") is { Visibility: Visibility.Collapsed }
            && Part<StackPanel>(table, "PART_State") is { Visibility: Visibility.Visible }, token);
        var retry = Part<Button>(table, "PART_Retry")!;
        double retryX = retry.TransformToVisual(table).TransformPoint(new()).X;
        Require(retryX >= 12 && retryX + retry.ActualWidth <= table.ActualWidth - 12, "Horizontal overflow moved retry outside the visible table");
        Mark("error feedback and retry remain inside the viewport after horizontal overflow");
        model.State = IndustrialViewState.Content; await WaitForCondition(() => CellFor("Id") is { IsLoaded: true }, token);
        horizontal.ChangeView(0, null, null, true);
        Require(Descendants(table).OfType<TextBlock>().Any(t => t.Text == "Table header slot") && Descendants(table).OfType<TextBlock>().Any(t => t.Text == "Table footer slot"), "Consumer slots missing");
        Mark("table header and footer display application-owned filtering and paging slots");
        var area = new IndustrialTableColumn { Key = "Area", Header = "Area", Width = 120, CellTemplate = Cell("Area") }; table.Columns!.Add(area); await WaitForCondition(() => CellFor("Area") is { IsLoaded: true }, token); Require(table.TotalColumnWidth == 996, "Column collection width not recomputed"); table.Columns.Remove(area); await WaitForCondition(() => CellFor("Area") is null, token);
        Mark("observable column collections update headers rows and total content width");
        name.CellTemplate = Cell("Id"); await WaitForCondition(() => Descendants(CellFor("Name")!).OfType<TextBlock>().Any(t => t.Text == "ST-00000"), token); Require(ReferenceEquals(rowBefore, list.ContainerFromIndex(0)) || list.ContainerFromIndex(0) is ListViewItem, "Cell template lost the native row"); name.CellTemplate = Cell("Name");
        Mark("per-column templates present the original row object and update independently");
        var duplicate = new IndustrialTableColumn { Key = "Id", Header = "Duplicate" }; table.Columns!.Add(duplicate);
        await WaitForCondition(() => !Sort("Id").IsEnabled, token);
        var headerGrips = Descendants(Part<Panel>(table, "PART_Headers")!).OfType<IndustrialColumnResizeGrip>().ToArray();
        Require(headerGrips.Select(grip => Microsoft.UI.Xaml.Automation.AutomationProperties.GetAutomationId(grip)).Distinct().Count() == headerGrips.Length, "Duplicate keys created ambiguous resize identities");
        table.Columns.Remove(duplicate); await WaitForCondition(() => Sort("Id").IsEnabled, token);
        Mark("duplicate column keys disable ambiguous sorting and retain distinct resize identities");
        var original = table.Template; var oldList = View()!; var oldGrip = Grip(); var oldSort = Sort("Id"); var oldBar = pinnedBar;
        table.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialDataTable"><Grid><Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="*"/></Grid.RowDefinitions><StackPanel x:Name="PART_Headers" Orientation="Horizontal"/><ListView x:Name="PART_List" Grid.Row="1" ItemsSource="{TemplateBinding ItemsSource}" SelectedItem="{Binding SelectedItem, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}" IsItemClickEnabled="True"><ListView.ItemTemplate><DataTemplate><c:IndustrialTableRow Item="{Binding}"/></DataTemplate></ListView.ItemTemplate></ListView></Grid></ControlTemplate>
            """); table.ApplyTemplate(); await WaitForCondition(() => View() is { IsLoaded: true } replacement && !ReferenceEquals(oldList, replacement) && replacement.ContainerFromIndex(0) is ListViewItem && CellFor("Id") is { IsLoaded: true }, token);
        Require(oldList.ItemsSource is null && oldList.GetBindingExpression(ListView.SelectedItemProperty) is null && oldGrip.Column is null && !oldSort.IsEnabled && !oldBar.IsEnabled, "Replaced parts retained source or resize interactions");
        Mark("replacement templates detach old row bindings resize models and sort handlers");
        int before = sorts; typeof(IndustrialDataTable).GetMethod("OnApplyTemplate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(table, null); InvokeSort(); await WaitForCondition(() => sorts == before + 1, token);
        Mark("same-template reapplication observes one sort request");
        table.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialDataTable"><TextBlock Text="Optional parts omitted"/></ControlTemplate>
            """); table.ApplyTemplate(); table.Template = original; table.ApplyTemplate(); await WaitForCondition(() => CellFor("Id") is { IsLoaded: true }, token); Require(table.GetBindingExpression(IndustrialDataTable.SelectedItemProperty) is not null, "Optional template lost selection binding");
        Mark("missing parts remain safe and default templates restore data bindings");
        var explicitRow = Row()!; model.ExplicitColumns = table.Columns; explicitRow.SetBinding(IndustrialTableRow.ColumnsProperty, new Binding { Source = model, Path = new(nameof(TableModel.ExplicitColumns)) });
        var unloadedGrip = Grip(); root.Children.Remove(table); await WaitForCondition(() => !table.IsLoaded, token); await Task.Delay(100, token); Require(((IRangeValueProvider)FrameworkElementAutomationPeer.CreatePeerForElement(unloadedGrip).GetPattern(PatternInterface.RangeValue)).IsReadOnly, "Unloaded grip still accepts writes"); Require(explicitRow.GetBindingExpression(IndustrialTableRow.ColumnsProperty) is not null && ReferenceEquals(explicitRow.Columns, model.ExplicitColumns), "Unloading cleared a consumer replacement column binding"); id.Width = 310; root.Children.Add(table);
        // Fractional monitor scales round the arranged size to physical pixels.
        // Keep the model and binding exact; allow at most half a pixel in layout.
        await WaitForCondition(() => CellFor("Id") is { IsLoaded: true } cell
            && id.Width == 310 && cell.Width == id.Width && cell.GetBindingExpression(FrameworkElement.WidthProperty) is not null
            && Math.Abs((cell.ActualWidth - id.Width) * root.XamlRoot.RasterizationScale) <= 0.51, token,
            () => $"Reloaded table cell loaded={CellFor("Id")?.IsLoaded}, width={CellFor("Id")?.Width}, actual={CellFor("Id")?.ActualWidth}, model={id.Width}, scale={root.XamlRoot.RasterizationScale}");
        File.WriteAllText(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "table-reload-width.json"),
            System.Text.Json.JsonSerializer.Serialize(new { RequestedWidth = id.Width, CellWidth = CellFor("Id")!.Width,
                ActualWidth = CellFor("Id")!.ActualWidth, Scale = root.XamlRoot.RasterizationScale,
                PhysicalPixelError = Math.Abs((CellFor("Id")!.ActualWidth - id.Width) * root.XamlRoot.RasterizationScale),
                HasWidthBinding = CellFor("Id")!.GetBindingExpression(FrameworkElement.WidthProperty) is not null }));
        before = sorts; InvokeSort(); await WaitForCondition(() => sorts == before + 1, token);
        Mark("unload releases interactions and reload reconciles one header subscription and latest widths");
        foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        {
            _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(mode); await WaitForCondition(() => table.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token);
            Require(BrushColor(table.Background, "table") == BrushColor(DfuiThemeResources.GetBrush(table, "DfSurface"), "surface"), "Table lost theme palette");
            await CaptureSystemPalette(table, mode+" table");
            Mark(mode + " table palette uses theme resources");
        }
        table.IsEnabled = false; Require(!View()!.IsEnabled && ((IRangeValueProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Grip()).GetPattern(PatternInterface.RangeValue)).IsReadOnly, "Disabled table retained enabled interactions"); table.IsEnabled = true;
        Mark("disabled tables expose disabled native row and resize semantics");
        return (checks.ToArray(), realized);
    }
    private static DataTemplate Cell(string property) => (DataTemplate)XamlReader.Load("<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"><TextBlock Text=\"{Binding "+property+"}\" TextTrimming=\"CharacterEllipsis\"/></DataTemplate>");
    /// <summary>
    /// 在 TableChecks 中隔离 TableSmokeRow 的表格列与行数据。
    /// <para>Isolates table columns and rows for TableSmokeRow within TableChecks.</para>
    /// </summary>
    /// <param name="index">当前集合内的位置，使用前需核对范围。 / Position within the current collection bounds.</param>
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class TableSmokeRow(int index)
    {
    /// <summary>
    /// 在所属集合内关联记录的标识，避免用界面文本匹配。
    /// <para>Identity for correlating records within the owning collection.</para>
    /// </summary>
    public string Id { get; } = $"ST-{index:00000}";
    /// <summary>
    /// 记录 TableSmokeRow 场景中的 Name，用于核对预期和实际行为。
    /// <para>Captures name for comparing expected and observed behavior in TableSmokeRow.</para>
    /// </summary>
    public string Name { get; } = "Device " + index;
    /// <summary>
    /// 记录 TableSmokeRow 场景中的 Area，用于核对预期和实际行为。
    /// <para>Captures area for comparing expected and observed behavior in TableSmokeRow.</para>
    /// </summary>
    public string Area { get; } = "Line " + index % 4;
    /// <inheritdoc />
    /// <remarks>
    /// 生成 TableSmokeRow 的文本表示，不用作稳定的序列化协议。
    /// <para>Formats TableSmokeRow for display without defining a persistence format.</para>
    /// </remarks>
    public override string ToString() => Id + " " + Name + " " + Area; }
    /// <summary>
    /// 在 TableChecks 中隔离 TableModel 的表格列与行数据。
    /// <para>Isolates table columns and rows for TableModel within TableChecks.</para>
    /// </summary>
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class TableModel : ObservableObject
    {
        private object? _selected; private IndustrialViewState _state = IndustrialViewState.Content; private string _sortKey = "Id"; private bool _descending;
        /// <summary>
        /// 记录 TableModel 场景中的 ExplicitColumns，用于核对预期和实际行为。
        /// <para>Captures explicit columns for comparing expected and observed behavior in TableModel.</para>
        /// </summary>
        public ObservableCollection<IndustrialTableColumn>? ExplicitColumns { get; set; }
        private IReadOnlyList<TableSmokeRow> _rows = Enumerable.Range(0, 10000).Select(i => new TableSmokeRow(i)).ToArray();
        /// <summary>
        /// 由当前实例的 <c>_rows; set =&gt; SetProperty(ref _rows, value); }</c> 计算，读取时以 TableModel 的状态为准。
        /// <para>Derived from <c>_rows; set =&gt; SetProperty(ref _rows, value); }</c> in the current TableModel context.</para>
        /// </summary>
        public IReadOnlyList<TableSmokeRow> Rows { get => _rows; set => SetProperty(ref _rows, value); }
        /// <summary>
        /// 由当前实例的 <c>_selected; set =&gt; SetProperty(ref _selected, value); }</c> 计算，读取时以 TableModel 的状态为准。
        /// <para>Derived from <c>_selected; set =&gt; SetProperty(ref _selected, value); }</c> in the current TableModel context.</para>
        /// </summary>
        public object? Selected { get => _selected; set => SetProperty(ref _selected, value); }
        /// <summary>
        /// 当前生命周期或显示阶段，使用前核对是否发生转换。
        /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
        /// </summary>
        public IndustrialViewState State { get => _state; set => SetProperty(ref _state, value); }
        /// <summary>
        /// 用于在 TableModel 范围内关联 Sort Key 对应的记录，不能以显示文本替代。
        /// <para>Correlates sort key records within TableModel independently of display text.</para>
        /// </summary>
        public string SortKey { get => _sortKey; set => SetProperty(ref _sortKey, value); }
        /// <summary>
        /// 供 TableModel 在处理 Descending 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for descending in TableModel. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Descending { get => _descending; set => SetProperty(ref _descending, value); }
    }
}
#endif
