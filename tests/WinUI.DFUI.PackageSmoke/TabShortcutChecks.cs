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
    [Bindable] public sealed class BoundaryDocument(string id, FrameworkElement body) : ObservableObject
    {
        private string _note = "note-" + id;
        public string Id { get; } = id;
        public FrameworkElement Body { get; } = body;
        public bool Enabled { get; init; } = true;
        public bool Closable { get; init; } = true;
        public bool Allowed { get; init; } = true;
        public Visibility Visibility { get; init; } = Visibility.Visible;
        public string Note { get => _note; set => SetProperty(ref _note, value); }
    }
    [Bindable] public sealed class BoundaryIndex : ObservableObject
    {
        private int _index;
        public int Index { get => _index; set => SetProperty(ref _index, value); }
    }
    private sealed class BoundaryEnumerable(BoundaryDocument[] items) : IEnumerable
    {
        public int Enumerations { get; private set; }
        public IEnumerator GetEnumerator() { Enumerations++; return items.GetEnumerator(); }
    }
}
#endif
