// ============================================================================
// 文件名称 / File Name   : App.TabShortcutChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 TabShortcutChecks.cs / Renamed from TabShortcutChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查标签页快捷键及焦点边界。
//                          Checks tab shortcuts and focus boundaries in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对快捷键路由。
//                          Checks shortcut dispatch using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.Collections;
using System.Text.Json;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 在 TabShortcutChecks 中隔离 App 的快捷键路由。
/// <para>Isolates shortcut dispatch for App within TabShortcutChecks.</para>
/// </summary>
public partial class App
{
    private StackPanel _boundaryGroups = null!;
    private TextBlock _boundaryStatus = null!;
    private TabView? _boundaryOuter, _boundaryInner;
    private BoundaryIndex _boundaryOuterIndex = new(), _boundaryInnerIndex = new();
    private ObservableCollection<BoundaryDocument> _boundaryOuterRows = [], _boundaryInnerRows = [];
    private int _boundaryCommands, _boundaryCanExecute, _boundaryNativeRequests, _boundaryDeleted, _boundaryCycles;
    private bool _boundarySelectedIdentity;
    private BoundaryEnumerable? _boundaryEnumerable;
    private string _boundaryScenario = "", _boundaryReport = "";
    private CancellationToken _boundaryToken;

    private void LaunchTabShortcuts(string report)
    {
        _lifecycle.InitializeResources(this); _boundaryReport = report;
        var root = new StackPanel { Width = 760, Spacing = 8 };
        var title = new TextBlock { Text = "Native document shortcut boundaries" }; AutomationProperties.SetAutomationId(title, "BoundaryTitle"); root.Children.Add(title);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (string scenario in new[] { "nested", "disabled", "overflow", "policy", "no-command", "lifecycle", "lazy", "outside" })
        {
            var button = new Button { Content = scenario, Margin = new Thickness(2) }; AutomationProperties.SetAutomationId(button, "BoundaryCase-" + scenario);
            button.Click += (_, _) => BuildBoundary(scenario); buttons.Children.Add(button);
        }
        root.Children.Add(buttons);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var cycle = new Button { Content = "Cycle native unload/enable" }; AutomationProperties.SetAutomationId(cycle, "BoundaryCycle");
        cycle.Click += async (_, _) =>
        {
            cycle.IsEnabled = false;
            try
            {
                var tabs = _boundaryOuter!;
                for (int i = 0; i < 3; i++)
                {
                    _boundaryGroups.Children.Remove(tabs); await WaitForCondition(() => !tabs.IsLoaded, _boundaryToken);
                    NativeTabNavigation.SetIsEnabled(tabs, false); NativeTabNavigation.SetIsEnabled(tabs, true);
                    _boundaryGroups.Children.Add(tabs); await WaitForCondition(() => tabs.IsLoaded, _boundaryToken);
                    _boundaryCycles++; UpdateBoundary();
                }
            }
            catch (Exception error) { WriteReport(_boundaryReport, new { Result = "FAIL", Error = error.ToString() }); }
            finally { cycle.IsEnabled = true; }
        };
        actions.Children.Add(cycle);
        var refresh = new Button { Content = "Refresh observable state" }; AutomationProperties.SetAutomationId(refresh, "BoundaryRefresh"); refresh.Click += (_, _) => UpdateBoundary(); actions.Children.Add(refresh); root.Children.Add(actions);
        var outside = new TextBox { Header = "Outside document groups", Text = "outside" }; AutomationProperties.SetAutomationId(outside, "BoundaryOutsideEditor"); root.Children.Add(outside);
        _boundaryStatus = new TextBlock { TextWrapping = TextWrapping.Wrap }; AutomationProperties.SetAutomationId(_boundaryStatus, "BoundaryStatus"); root.Children.Add(_boundaryStatus);
        _boundaryGroups = new StackPanel { Spacing = 8 }; root.Children.Add(_boundaryGroups);
        var window = new Window { Title = "DFUI Tab Boundary Package Consumer", Content = new ScrollViewer { Content = root, Padding = new Thickness(16) } };
        _lifecycle.LaunchWindow(window, onWindowStarted: (_, token) =>
        {
            _boundaryToken = token; BuildBoundary("nested");
            WriteReport(report, new { Result = "READY", Purpose = "Real keyboard actions and final assertions belong to the external desktop probe" });
            return Task.CompletedTask;
        });
    }
    private void BuildBoundary(string scenario)
    {
        _boundaryGroups.Children.Clear(); _boundaryScenario = scenario;
        _boundaryCommands = _boundaryCanExecute = _boundaryNativeRequests = _boundaryDeleted = _boundaryCycles = 0; _boundarySelectedIdentity = false; _boundaryEnumerable = null;
        _boundaryOuterIndex = new(); _boundaryInnerIndex = new(); _boundaryOuterRows = []; _boundaryInnerRows = []; _boundaryInner = null;
        if (scenario == "nested")
        {
            _boundaryInnerRows = [Document("I0"), Document("I1")];
            _boundaryInner = BoundaryTabs("BoundaryInner", _boundaryInnerRows, _boundaryInnerIndex);
            _boundaryOuterRows = [new("O0", _boundaryInner), Document("O1")];
        }
        else if (scenario == "disabled")
            _boundaryOuterRows = [Document("D0"), Document("D1", enabled: false), Document("D2", visibility: Visibility.Collapsed), Document("D3"), Document("D4", enabled: false)];
        else if (scenario == "overflow")
            for (int i = 0; i < 28; i++) _boundaryOuterRows.Add(Document("L" + i.ToString("00")));
        else if (scenario == "policy")
            _boundaryOuterRows = [Document("P0", closable: false), Document("P1", allowed: false), Document("P2")];
        else _boundaryOuterRows = [Document("A0"), Document("A1"), Document("A2")];
        _boundaryOuter = BoundaryTabs("BoundaryOuter", _boundaryOuterRows, _boundaryOuterIndex, scenario != "no-command");
        if (scenario == "lazy")
        {
            _boundaryEnumerable = new BoundaryEnumerable([Document("E0"), Document("E1"), Document("E2")]);
            _boundaryOuter.TabItemsSource = _boundaryEnumerable;
            NativeTabNavigation.SetCloseCommand(_boundaryOuter, new RelayCommand<object?>(item =>
            {
                _boundaryCommands++; _boundarySelectedIdentity = ReferenceEquals(item, _boundaryOuter.SelectedItem); UpdateBoundary();
            }));
        }
        _boundaryGroups.Children.Add(_boundaryOuter); UpdateBoundary();
    }
    private BoundaryDocument Document(string id, bool enabled = true, bool closable = true, bool allowed = true, Visibility visibility = Visibility.Visible)
    {
        var editor = new TextBox { Header = id, Width = 660, Style = (Style)Resources["DfTextBox"] }; AutomationProperties.SetAutomationId(editor, id + "Editor");
        var row = new BoundaryDocument(id, editor) { Enabled = enabled, Closable = closable, Allowed = allowed, Visibility = visibility };
        editor.SetBinding(TextBox.TextProperty, new Binding { Source = row, Path = new PropertyPath(nameof(BoundaryDocument.Note)), Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        return row;
    }
    private TabView BoundaryTabs(string id, ObservableCollection<BoundaryDocument> rows, BoundaryIndex index, bool closePolicy = true)
    {
        var tabs = new TabView { Width = 720, TabItemsSource = rows, IsAddTabButtonVisible = false, Style = (Style)Resources["DfTabView"] };
        AutomationProperties.SetAutomationId(tabs, id);
        tabs.TabItemTemplate = (DataTemplate)XamlReader.Load("""
            <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><TabViewItem Header="{Binding Id}" Content="{Binding Body}" IsEnabled="{Binding Enabled}" IsClosable="{Binding Closable}" Visibility="{Binding Visibility}" Style="{StaticResource DfTabViewItem}" AutomationProperties.Name="{Binding Id}" AutomationProperties.AutomationId="{Binding Id}"/></DataTemplate>
            """);
        tabs.SetBinding(TabView.SelectedIndexProperty, new Binding { Source = index, Path = new PropertyPath(nameof(BoundaryIndex.Index)), Mode = BindingMode.TwoWay });
        index.PropertyChanged += (_, _) => UpdateBoundary();
        tabs.SelectionChanged += (_, _) => UpdateBoundary();
        NativeTabNavigation.SetIsEnabled(tabs, true);
        if (closePolicy) NativeTabNavigation.SetCloseCommand(tabs, new RelayCommand<object?>(item =>
        {
            _boundaryCommands++; _boundarySelectedIdentity = ReferenceEquals(item, tabs.SelectedItem);
            if (item is BoundaryDocument row && rows.Remove(row)) _boundaryDeleted++; UpdateBoundary();
        }, item => { _boundaryCanExecute++; UpdateBoundary(); return item is BoundaryDocument { Allowed: true }; }));
        tabs.TabCloseRequested += (_, args) => { _boundaryNativeRequests++; if (args.Item is BoundaryDocument { Allowed: true, Closable: true } row && rows.Remove(row)) _boundaryDeleted++; UpdateBoundary(); };
        tabs.Loaded += (_, _) => UpdateBoundary();
        return tabs;
    }
    private void UpdateBoundary()
    {
        if (_boundaryStatus is null) return;
        _boundaryStatus.Text = JsonSerializer.Serialize(new
        {
            scenario = _boundaryScenario, outer = (_boundaryOuter?.SelectedItem as BoundaryDocument)?.Id,
            inner = (_boundaryInner?.SelectedItem as BoundaryDocument)?.Id, outerIndex = _boundaryOuterIndex.Index, innerIndex = _boundaryInnerIndex.Index,
            outerCount = _boundaryOuterRows.Count, innerCount = _boundaryInnerRows.Count,
            commands = _boundaryCommands, canExecute = _boundaryCanExecute, nativeRequests = _boundaryNativeRequests, deleted = _boundaryDeleted, cycles = _boundaryCycles,
            authoritative = _boundarySelectedIdentity, enumerations = _boundaryEnumerable?.Enumerations ?? 0,
            realized = _boundaryOuter is null ? 0 : Enumerable.Range(0, _boundaryOuterRows.Count).Count(i => _boundaryOuter.ContainerFromIndex(i) is TabViewItem),
            headerWidth = _boundaryOuter is null ? 0 : Enumerable.Range(0, _boundaryOuterRows.Count).Sum(i => (_boundaryOuter.ContainerFromIndex(i) as TabViewItem)?.ActualWidth ?? 0),
            viewport = _boundaryOuter?.ActualWidth ?? 0
        });
    }
    /// <summary>
    /// 在 TabShortcutChecks 中隔离 BoundaryDocument 的快捷键路由。
    /// <para>Isolates shortcut dispatch for BoundaryDocument within TabShortcutChecks.</para>
    /// </summary>
    /// <param name="id">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
    /// <param name="body">本次调用的 body 输入，按 FrameworkElement 约定处理。 / FrameworkElement input for body in this operation.</param>
    [Bindable] public sealed class BoundaryDocument(string id, FrameworkElement body) : ObservableObject
    {
        private string _note = "note-" + id;
        /// <summary>
        /// 在所属集合内关联记录的标识，避免用界面文本匹配。
        /// <para>Identity for correlating records within the owning collection.</para>
        /// </summary>
        public string Id { get; } = id;
        /// <summary>
        /// 记录 BoundaryDocument 场景中的 Body，用于核对预期和实际行为。
        /// <para>Captures body for comparing expected and observed behavior in BoundaryDocument.</para>
        /// </summary>
        public FrameworkElement Body { get; } = body;
        /// <summary>
        /// 供 BoundaryDocument 在处理 Enabled 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for enabled in BoundaryDocument. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Enabled { get; init; } = true;
        /// <summary>
        /// 供 BoundaryDocument 在处理 Closable 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for closable in BoundaryDocument. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Closable { get; init; } = true;
        /// <summary>
        /// 供 BoundaryDocument 在处理 Allowed 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for allowed in BoundaryDocument. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Allowed { get; init; } = true;
        /// <summary>
        /// 记录 BoundaryDocument 场景中的 Visibility，用于核对预期和实际行为。
        /// <para>Captures visibility for comparing expected and observed behavior in BoundaryDocument.</para>
        /// </summary>
        public Visibility Visibility { get; init; } = Visibility.Visible;
        /// <summary>
        /// 由当前实例的 <c>_note; set =&gt; SetProperty(ref _note, value); }</c> 计算，读取时以 BoundaryDocument 的状态为准。
        /// <para>Derived from <c>_note; set =&gt; SetProperty(ref _note, value); }</c> in the current BoundaryDocument context.</para>
        /// </summary>
        public string Note { get => _note; set => SetProperty(ref _note, value); }
    }
    /// <summary>
    /// 在 TabShortcutChecks 中隔离 BoundaryIndex 的快捷键路由。
    /// <para>Isolates shortcut dispatch for BoundaryIndex within TabShortcutChecks.</para>
    /// </summary>
    [Bindable] public sealed class BoundaryIndex : ObservableObject
    {
        private int _index;
        /// <summary>
        /// 由当前实例的 <c>_index; set =&gt; SetProperty(ref _index, value); }</c> 计算，读取时以 BoundaryIndex 的状态为准。
        /// <para>Derived from <c>_index; set =&gt; SetProperty(ref _index, value); }</c> in the current BoundaryIndex context.</para>
        /// </summary>
        public int Index { get => _index; set => SetProperty(ref _index, value); }
    }
    private sealed class BoundaryEnumerable(BoundaryDocument[] items) : IEnumerable
    {
        /// <summary>
        /// 记录 BoundaryEnumerable 场景中的 Enumerations，用于核对预期和实际行为。
        /// <para>Captures enumerations for comparing expected and observed behavior in BoundaryEnumerable.</para>
        /// </summary>
        public int Enumerations { get; private set; }
        /// <summary>
        /// 为 BoundaryEnumerable 约定 Get Enumerator 的调用边界，依据快捷键路由的当前状态处理。
        /// <para>Defines the get enumerator operation for shortcut dispatch within BoundaryEnumerable.</para>
        /// </summary>
        /// <returns>供调用方继续处理的 IEnumerator 结果。 / IEnumerator result for the caller of get enumerator.</returns>
        public IEnumerator GetEnumerator() { Enumerations++; return items.GetEnumerator(); }
    }
}
#endif
