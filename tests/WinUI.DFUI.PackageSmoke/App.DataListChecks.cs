// ============================================================================
// 文件名称 / File Name   : App.DataListChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 DataListChecks.cs / Renamed from DataListChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查数据列表的项目呈现。
//                          Checks data list item realization in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 通过独立用例核对列表数据与选择。
//                          Checks list data and selection using isolated cases.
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
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.PackageSmoke;
/// <summary>
/// 在 DataListChecks 中隔离 App 的列表数据与选择。
/// <para>Isolates list data and selection for App within DataListChecks.</para>
/// </summary>
public partial class App
{
    private void LaunchDataList(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Width = 640, Spacing = 12 }; var title = new TextBlock { Text = "Data list checks running" }; root.Children.Add(title);
        var window = new Window { Title = "DFUI Data List Package Smoke", Content = new ScrollViewer { Content = root, Padding = new Thickness(20) } };
        window.AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(20, 10, 1100, 850));
        PrepareSystemAcceptance(window);
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try
            {
                var pageChecks = await VerifyPageLayout(root, token);
                var result = await VerifyDataList(root, token); title.Text = "DATA LIST PASSED";
                WriteReport(report, new { Result = "PASS", Checks = result.Checks, PageLayoutChecks = pageChecks, InitialRealizedContainers = result.Realized, SourceItems = 10000,
                    RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast });
            }
            catch (Exception error) { title.Text = "DATA LIST FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<(string[] Checks, int Realized)> VerifyDataList(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>(); var model = new DataListModel();
        var control = new IndustrialDataList { Height = 340 };
        control.SetBinding(IndustrialDataList.ItemsSourceProperty, new Binding { Source = model, Path = new(nameof(DataListModel.Rows)) });
        control.SetBinding(IndustrialDataList.StateProperty, new Binding { Source = model, Path = new(nameof(DataListModel.State)) });
        control.SetBinding(IndustrialDataList.SelectedItemProperty, new Binding { Source = model, Path = new(nameof(DataListModel.Selected)), Mode = BindingMode.TwoWay });
        control.Header = new TextBlock { Text = "Header slot" }; control.Footer = new TextBlock { Text = "Footer slot" };
        control.ItemTemplate = (DataTemplate)XamlReader.Load("""
            <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><TextBlock Text="{Binding}" Margin="8" /></DataTemplate>
            """);
        root.Children.Add(control); model.State = IndustrialViewState.Content;
        await WaitForCondition(() => Part<ListView>(control, "PART_List") is { IsLoaded: true } list && list.ContainerFromIndex(0) is ListViewItem, token);
        ListView List() => Part<ListView>(control, "PART_List")!;
        var list = List();
        Require(list.Template is not null && list.SelectionMode == ListViewSelectionMode.Single && FrameworkElementAutomationPeer.CreatePeerForElement(list).GetAutomationControlType() == AutomationControlType.List, "Native list semantics lost");
        Require(FrameworkElementAutomationPeer.CreatePeerForElement(control).GetAutomationControlType() == AutomationControlType.Group, "List group missing");
        checks.Add("data list retains native list and group automation peers with single-selection behavior");
        Require(Descendants(control).OfType<TextBlock>().Any(t => t.Text == "Header slot") && Descendants(control).OfType<TextBlock>().Any(t => t.Text == "Footer slot"), "Slots missing");
        checks.Add("header and footer slots present consumer-owned content");
        int realized = Descendants(list).OfType<ListViewItem>().Count();
        Require(list.Items.Count == 10000 && realized is > 0 and < 250 && list.ContainerFromIndex(9999) is null, "List failed to virtualize its finite viewport");
        checks.Add("ten thousand source rows realize a bounded number of containers in a finite viewport");
        Require(Descendants(list).OfType<ItemsStackPanel>().Any(), "Virtualizing items panel replaced");
        checks.Add("default list keeps its native virtualizing ItemsStackPanel");
        list.ScrollIntoView(model.Rows[^1]);
        await WaitForCondition(() => list.ContainerFromIndex(9999) is ListViewItem, token);
        Require(Descendants(list).OfType<ListViewItem>().Count() < 250, "Far-end scrolling realized the entire source");
        list.ScrollIntoView(model.Rows[0]); await WaitForCondition(() => list.ContainerFromIndex(0) is ListViewItem, token);
        checks.Add("far-end rows become available while realized containers remain bounded");
        AutomationPeer RowPeer(ListView view) => new ListViewItemDataAutomationPeer(model.Rows[0], (ListViewBaseAutomationPeer)FrameworkElementAutomationPeer.CreatePeerForElement(view));
        ((ISelectionItemProvider)RowPeer(list).GetPattern(PatternInterface.SelectionItem)).Select();
        await WaitForCondition(() => Equals(model.Selected, model.Rows[0]), token);
        Require(Equals(control.SelectedItem, model.Selected) && control.GetBindingExpression(IndustrialDataList.SelectedItemProperty) is not null, "Native selection broke the outer binding");
        checks.Add("native row selection updates both control and consumer through the preserved two-way binding");
        model.Selected = model.Rows[2]; await WaitForCondition(() => Equals(list.SelectedItem, model.Rows[2]), token);
        checks.Add("consumer-selected rows update native selection");
        int calls = 0; object? invoked = null;
        control.ItemInvoked += (_, row) => { calls++; invoked = row; };
        void InvokeRow(ListView view)
        {
            var peer = RowPeer(view);
            var invoke = peer.GetPattern(PatternInterface.Invoke) ?? FrameworkElementAutomationPeer.CreatePeerForElement((ListViewItem)view.ContainerFromIndex(0)).GetPattern(PatternInterface.Invoke);
            Require(invoke is IInvokeProvider, $"Native row does not expose Invoke ({peer.GetType().Name})");
            ((IInvokeProvider)invoke!).Invoke();
        }
        InvokeRow(list); await WaitForCondition(() => calls == 1, token); Require(Equals(invoked, model.Rows[0]), "Row activation changed its item");
        checks.Add("native row activation forwards one consumer item");
        var selected = model.Selected; model.State = IndustrialViewState.Busy;
        await WaitForCondition(() => Part<ProgressRing>(control, "PART_BusyRing") is { IsActive: true }, token);
        await Task.Delay(80, token); control.UpdateLayout();
        AssertFeedbackGeometry("loading");
        Require(Equals(model.Selected, selected) && list.Items.Count == 10000, "Busy state modified rows or selection");
        checks.Add("busy state presents native progress without changing bound rows or selection");
        int retries = 0; control.RetryCommand = new RelayCommand(() => retries++); model.State = IndustrialViewState.Error;
        await WaitForCondition(() => Part<Button>(control, "PART_Retry") is { IsEnabled: true }, token);
        control.UpdateLayout(); AssertFeedbackGeometry("error");
        ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Part<Button>(control, "PART_Retry")!).GetPattern(PatternInterface.Invoke)).Invoke();
        await WaitForCondition(() => retries == 1, token); Require(model.State == IndustrialViewState.Error, "Presenter committed its own success state");
        checks.Add("error retry invokes the consumer command once and leaves completion state application-owned");
        model.State = IndustrialViewState.Empty; await Task.Delay(80, token);
        control.UpdateLayout(); AssertFeedbackGeometry("empty");
        Require(list.Items.Count == 10000 && control.GetBindingExpression(IndustrialDataList.ItemsSourceProperty) is not null, "Empty presentation removed source");
        checks.Add("empty presentation does not infer or replace the consumer source");
        checks.Add("loading, error and empty feedback retain a rendered inset inside the compound list");
        model.State = IndustrialViewState.Content; model.Selected = model.Rows[2];
        var original = control.Template; var oldList = List();
        control.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialDataList"><ListView x:Name="PART_List" ItemsSource="{TemplateBinding ItemsSource}" SelectedItem="{Binding SelectedItem, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}" IsItemClickEnabled="True"/></ControlTemplate>
            """); control.ApplyTemplate();
        await WaitForCondition(() => List() is { IsLoaded: true } && List()?.ContainerFromIndex(0) is ListViewItem && !ReferenceEquals(oldList, List()), token);
        Require(oldList.ItemsSource is null && oldList.GetBindingExpression(ListView.SelectedItemProperty) is null, "Old template retained source/selection bindings");
        Require(Equals(model.Selected, model.Rows[2]) && Equals(List().SelectedItem, model.Selected) && control.GetBindingExpression(IndustrialDataList.SelectedItemProperty) is not null, "Template replacement lost bound selection");
        checks.Add("replacement templates detach old sources and preserve the selected-item binding");
        typeof(IndustrialDataList).GetMethod("OnApplyTemplate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(control, null);
        InvokeRow(List()); await WaitForCondition(() => calls == 2, token);
        checks.Add("same-template reapplication forwards row activation exactly once");
        control.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialDataList"><TextBlock Text="No optional parts"/></ControlTemplate>
            """); control.ApplyTemplate(); Require(control.GetBindingExpression(IndustrialDataList.SelectedItemProperty) is not null, "Missing parts removed binding");
        checks.Add("templates without optional native parts remain safe");
        control.Template = original; control.ApplyTemplate();
        await WaitForCondition(() => List()?.ContainerFromIndex(0) is ListViewItem, token);
        Require(List().Items.Count == 10000, "Default source not restored");
        checks.Add("default template restores the full source after replacement");
        foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        {
            _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(mode);
            await WaitForCondition(() => control.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token);
            Require(BrushColor(control.Background, "list") == BrushColor(DfuiThemeResources.GetBrush(control, "DfSurface"), "surface"), "List palette changed");
            await CaptureSystemPalette(control, mode+" data-list");
            checks.Add(mode + " data-list palette uses theme resources");
        }
        control.Width = 320; await Task.Delay(100, token); control.UpdateLayout();
        Require(List().ActualWidth <= 320 && List().ActualHeight > 0, "List exceeds logical viewport");
        checks.Add("default list retains a finite 320-DIP logical viewport");
        control.Description = string.Join(" ", Enumerable.Repeat("设备数据正在加载，状态文字应保留边距并自动换行。", 3));
        model.State = IndustrialViewState.Error; await Task.Delay(80, token); control.UpdateLayout();
        AssertFeedbackGeometry("narrow long-description error");
        var stateViewport = Part<IndustrialStateView>(control, "PART_State")!;
        var description = Descendants(stateViewport).OfType<TextBlock>().Single(text => text.Text == control.Description);
        var descriptionOrigin = description.TransformToVisual(stateViewport).TransformPoint(new Windows.Foundation.Point());
        Require(descriptionOrigin.X >= 15.5 && descriptionOrigin.X + description.ActualWidth <= stateViewport.ActualWidth - 15.5,
            "Long localized feedback escaped the narrow state viewport.");
        checks.Add("long localized feedback wraps inside the 320-DIP viewport without touching its border");
        model.State = IndustrialViewState.Content;
        control.Padding = new Thickness(8); control.UpdateLayout();
        var stateOrigin = stateViewport.TransformToVisual(control).TransformPoint(new Windows.Foundation.Point());
        Require(Math.Abs(stateOrigin.X - 9) < 0.5, "The list ignored consumer Padding around its inner viewport.");
        control.Padding = new Thickness(0);
        checks.Add("consumer list padding is honored independently of feedback-only padding");
        var standalone = new IndustrialStateView { State = IndustrialViewState.Empty, Width = 320, Height = 160 };
        root.Children.Add(standalone);
        await WaitForCondition(() => standalone.IsLoaded && Part<TextBlock>(standalone, "PART_Title") is not null, token);
        standalone.UpdateLayout();
        var standaloneTitle = Part<TextBlock>(standalone, "PART_Title")!;
        var standaloneOrigin = standaloneTitle.TransformToVisual(standalone).TransformPoint(new Windows.Foundation.Point());
        Require(Math.Abs(standaloneOrigin.X - 21) < 0.5, "Standalone feedback gained doubled default padding.");
        root.Children.Remove(standalone);
        checks.Add("standalone feedback retains its original single inset");
        root.Children.Remove(control); await WaitForCondition(() => !control.IsLoaded, token); await Task.Delay(100, token);
        root.Children.Add(control); await WaitForCondition(() => control.IsLoaded && List()?.ContainerFromIndex(0) is ListViewItem, token);
        InvokeRow(List()); await WaitForCondition(() => calls == 3, token);
        checks.Add("unload and reload restore one row-event subscription");
        return (checks.ToArray(), realized);

        void AssertFeedbackGeometry(string phase)
        {
            var state = Part<IndustrialStateView>(control, "PART_State")!;
            var title = Part<TextBlock>(state, "PART_Title")!;
            var position = title.TransformToVisual(state).TransformPoint(new Windows.Foundation.Point());
            Require(position.X >= 15.5 && position.Y >= 15.5
                && position.X + title.ActualWidth <= state.ActualWidth - 15.5,
                $"{phase} feedback touches the state viewport: left={position.X}, top={position.Y}, right={state.ActualWidth - position.X - title.ActualWidth}");
        }
    }
    /// <summary>
    /// 在 DataListChecks 中隔离 DataListModel 的列表数据与选择。
    /// <para>Isolates list data and selection for DataListModel within DataListChecks.</para>
    /// </summary>
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class DataListModel : ObservableObject
    {
        private object? _selected; private IndustrialViewState _state = IndustrialViewState.Empty;
        /// <summary>
        /// 记录 DataListModel 场景中的 Rows，用于核对预期和实际行为。
        /// <para>Captures rows for comparing expected and observed behavior in DataListModel.</para>
        /// </summary>
        public string[] Rows { get; } = Enumerable.Range(1, 10000).Select(i => $"Device {i:00000}").ToArray();
        /// <summary>
        /// 由当前实例的 <c>_selected; set =&gt; SetProperty(ref _selected, value); }</c> 计算，读取时以 DataListModel 的状态为准。
        /// <para>Derived from <c>_selected; set =&gt; SetProperty(ref _selected, value); }</c> in the current DataListModel context.</para>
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
