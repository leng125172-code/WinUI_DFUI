#if SMOKE_CONTROLS
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Logging;
using Windows.UI.ViewManagement;
namespace WinUI.DFUI.PackageSmoke;
public partial class App
{
    private void LaunchLogs(string report)
    {
        _lifecycle.InitializeResources(this); var root = new StackPanel { Width = 640, Spacing = 8 }; var title = new TextBlock { Text = "Log checks running" }; root.Children.Add(title);
        var window = new Window { Title = "DFUI Logs Package Smoke", Content = new ScrollViewer { Content = root, Padding = new Thickness(20) } };
        PrepareSystemAcceptance(window);
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try { var result = await VerifyLogs(root, token); title.Text = "LOGS PASSED"; WriteReport(report, new { Result = "PASS", Checks = result.Checks, SourceItems = 10000, InitialRealizedContainers = result.Realized, RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast }); }
            catch (Exception error) { title.Text = "LOGS FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<(string[] Checks, int Realized)> VerifyLogs(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>(); void Mark(string text) { checks.Add(text); WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "logs-progress.json"), checks.ToArray()); }
        using var provider = new ServiceCollection().AddDfuiLogBuffer(options => options.Capacity = 10000).BuildServiceProvider();
        var buffer = provider.GetRequiredService<IDfuiLogBuffer>();
        for(int i=0;i<10000;i++) buffer.Write(LogLevel.Warning, "Device.Logs", $"LOG-{i:00000} device update", "exception line one\nline two", i);
        var model = new LogSmokeModel { Rows = buffer.Read().Entries }; var command = new LogSmokeCommand();
        var logs = new IndustrialLogView { Height = 580, CopyCommand = command, Header = new TextBlock { Text = "Log header slot" }, Footer = new TextBlock { Text = "Log footer slot" } };
        logs.SetBinding(IndustrialLogView.ItemsSourceProperty, new Binding { Source = model, Path = new(nameof(LogSmokeModel.Rows)) });
        logs.SetBinding(IndustrialLogView.SelectedItemProperty, new Binding { Source = model, Path = new(nameof(LogSmokeModel.Selected)), Mode = BindingMode.TwoWay });
        logs.SetBinding(IndustrialLogView.StateProperty, new Binding { Source = model, Path = new(nameof(LogSmokeModel.State)) });
        root.Children.Add(logs);
        // Previous template visuals may survive a transition. Resolve the active namescope, not the first matching descendant.
        var getPart = typeof(Control).GetMethod("GetTemplateChild", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        T? ActivePart<T>(string name) where T : class => getPart.Invoke(logs, [name]) as T;
        ListView View() => ActivePart<ListView>("PART_List")!; Button Copy() => ActivePart<Button>("PART_Copy")!; TextBox Detail() => ActivePart<TextBox>("PART_Detail")!;
        await WaitForCondition(() => View() is { IsLoaded: true } view && view.ContainerFromIndex(0) is ListViewItem, token);
        int realized = Descendants(View()).OfType<ListViewItem>().Count();
        Require(FrameworkElementAutomationPeer.CreatePeerForElement(logs).GetAutomationControlType() == AutomationControlType.Group && View().SelectionMode == ListViewSelectionMode.Single && FrameworkElementAutomationPeer.CreatePeerForElement(View()).GetAutomationControlType() == AutomationControlType.List, "Log view replaced native list semantics"); Require(FrameworkElementAutomationPeer.CreatePeerForElement((ListViewItem)View().ContainerFromIndex(0)).GetName().Contains("LOG-00000"), "Log row announces an implementation type instead of its message"); Mark("logs retain native group list and single-selection semantics");
        Require(View().Items.Count == 10000 && realized is > 0 and < 250 && View().ContainerFromIndex(9999) is null && Descendants(View()).OfType<ItemsStackPanel>().Any(), "Log rows lost finite virtualization"); Mark("ten thousand log entries realize bounded native rows");
        model.Selected = model.Rows[0]; await WaitForCondition(() => ReferenceEquals(View().SelectedItem, model.Selected) && LogNewlines(Detail().Text) == LogNewlines(((DfuiLogEntry)model.Selected!).Detail) && logs.DetailText == ((DfuiLogEntry)model.Selected!).Detail, token);
        Require(Detail().IsReadOnly && LogNewlines(Detail().Text).Contains("line one\nline two"), "Native detail changed original newlines or editability"); Mark("selection exposes the original typed entry in read-only selectable details");
        View().SelectedItem = model.Rows[1]; await WaitForCondition(() => ReferenceEquals(model.Selected, model.Rows[1]), token);
        Require(logs.GetBindingExpression(IndustrialLogView.SelectedItemProperty) is not null, "Selection replaced its consumer binding"); Mark("native selection updates the preserved consumer binding");
        void InvokeCopy() => ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Copy()).GetPattern(PatternInterface.Invoke)).Invoke();
        InvokeCopy(); await WaitForCondition(() => command.Count == 1, token); Require(ReferenceEquals(command.Last, model.Selected), "Copy changed selected identity"); Mark("explicit copy delegates the complete original entry once to the application");
        command.Allowed = false; command.Raise(); await WaitForCondition(() => !Copy().IsEnabled, token); Require(command.Count == 1, "Disabled copy executed"); command.Allowed = true; command.Raise(); Mark("copy honors application command availability");
        model.Selected = null; await WaitForCondition(() => !Copy().IsEnabled && Detail().Text == "", token); Mark("empty selection clears detail and disables copying");
        logs.SelectedItem = "foreign row"; await Task.Delay(80, token); Require(logs.DetailText == "" && !Copy().IsEnabled, "Untyped row was copied as a log entry"); model.Selected = model.Rows[0];
        logs.SetBinding(IndustrialLogView.SelectedItemProperty, new Binding { Source = model, Path = new(nameof(LogSmokeModel.Selected)), Mode = BindingMode.TwoWay }); Mark("non-log selections have no diagnostic detail or copy action");
        Require(Descendants(logs).OfType<TextBlock>().Any(t => t.Text == "Log header slot") && Descendants(logs).OfType<TextBlock>().Any(t => t.Text == "Log footer slot"), "Log slots missing"); Mark("application filtering and retention status fit header and footer slots");
        View().ScrollIntoView(model.Rows[^1]); await WaitForCondition(() => View().ContainerFromIndex(9999) is ListViewItem, token); Require(Descendants(View()).OfType<ListViewItem>().Count() < 250, "Scrolling materialized entire log buffer"); View().ScrollIntoView(model.Rows[0]); await WaitForCondition(() => View().ContainerFromIndex(0) is ListViewItem, token); Mark("far-end logs remain accessible without realizing the entire source");
        var selected = model.Selected; model.State = IndustrialViewState.Busy; await WaitForCondition(() => !Copy().IsEnabled, token); Require(ReferenceEquals(model.Selected, selected) && View().Items.Count == 10000, "Busy log state discarded rows or selection"); Mark("busy presentation preserves data while blocking copy interactions");
        int retries = 0; logs.RetryCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(() => retries++); model.State = IndustrialViewState.Error; await WaitForCondition(() => Part<Button>(logs, "PART_Retry") is { IsEnabled: true }, token); ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Part<Button>(logs, "PART_Retry")!).GetPattern(PatternInterface.Invoke)).Invoke(); await WaitForCondition(() => retries == 1, token); model.State = IndustrialViewState.Content; Mark("failed log sources expose application-owned retry behavior");
        var original = logs.Template; var oldList = View(); var oldCopy = Copy(); var oldDetail = Detail();
        logs.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialLogView"><Grid><Grid.RowDefinitions><RowDefinition Height="*"/><RowDefinition Height="Auto"/><RowDefinition Height="Auto"/></Grid.RowDefinitions><ListView x:Name="PART_List" ItemsSource="{TemplateBinding ItemsSource}" ItemTemplate="{TemplateBinding ItemTemplate}" SelectedItem="{Binding SelectedItem, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}"/><TextBox Grid.Row="1" x:Name="PART_Detail" Text="{TemplateBinding DetailText}" IsReadOnly="True"/><Button Grid.Row="2" x:Name="PART_Copy" Content="Copy"/></Grid></ControlTemplate>
            """); logs.ApplyTemplate(); await WaitForCondition(() => !ReferenceEquals(View(), oldList) && Copy().IsLoaded, token);
        Require(oldList.ItemsSource is null && oldList.GetBindingExpression(ListView.SelectedItemProperty) is null && oldCopy.Command is null && !oldCopy.IsEnabled && oldDetail.Text == "", "Old template retained log bindings or interactions"); Mark("replacement templates release old log sources details and copy commands");
        typeof(IndustrialLogView).GetMethod("OnApplyTemplate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(logs, null); model.Selected = null; model.Selected = model.Rows[0]; await WaitForCondition(() => Copy().IsEnabled, token, () => $"Copy unavailable after template reapplication: loaded={logs.IsLoaded}, selected={logs.SelectedItem is DfuiLogEntry}, modelSelected={model.Selected is DfuiLogEntry}, state={logs.State}, observers={command.Subscribers}"); int before = command.Count; InvokeCopy(); await WaitForCondition(() => command.Count == before + 1, token); Require(command.Subscribers == 1, "Template reapplication duplicated command observation"); Mark("same-template reapplication executes one copy action");
        logs.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialLogView"><TextBlock Text="Optional parts absent"/></ControlTemplate>
            """); logs.ApplyTemplate(); logs.Template = original; logs.ApplyTemplate(); model.Selected = null; model.Selected = model.Rows[0]; await WaitForCondition(() => View().IsLoaded && Copy().IsLoaded && LogNewlines(Detail().Text) == LogNewlines(((DfuiLogEntry)model.Selected!).Detail) && logs.DetailText == ((DfuiLogEntry)model.Selected!).Detail, token); Mark("missing template parts are safe and the default log template restores bindings");
        var detachedCopy = Copy(); root.Children.Remove(logs); await WaitForCondition(() => !logs.IsLoaded && command.Subscribers == 0, token); Require(command.Subscribers == 0 && !detachedCopy.Command.CanExecute(null), "Unloaded log view retained command listeners"); root.Children.Add(logs); await WaitForCondition(() => logs.IsLoaded && Copy().IsEnabled, token); Require(command.Subscribers == 1, "Reload lost or duplicated copy observation"); Mark("unloading detaches commands and reloading reconciles one observer");
        foreach(var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light }) { _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(mode); await WaitForCondition(() => logs.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token); Require(BrushColor(logs.Background, "logs") == BrushColor(DfuiThemeResources.GetBrush(logs,"DfSurface"),"surface"), "Log palette ignored theme"); await CaptureSystemPalette(logs,mode+" logs"); Mark(mode + " log palette uses theme resources"); }
        root.Width = 320; await WaitForCondition(() => logs.ActualWidth <= 320, token); Require(Detail().TransformToVisual(logs).TransformPoint(new()).X + Detail().ActualWidth <= logs.ActualWidth + 1, "Narrow detail overflowed log viewport"); root.Width = 640; Mark("narrow logical layout keeps details inside the log viewport");
        logs.IsEnabled = false; Require(!Copy().IsEnabled && !View().IsEnabled && !Detail().IsEnabled, "Disabled logs retained enabled actions"); logs.IsEnabled = true; Mark("disabled logs expose disabled native list detail and command semantics");
        return (checks.ToArray(), realized);
    }
    private static string LogNewlines(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');
    [Bindable]
    public sealed class LogSmokeModel : ObservableObject
    {
        private object? _selected; private IndustrialViewState _state = IndustrialViewState.Content;
        public IReadOnlyList<DfuiLogEntry> Rows { get; set; } = Array.Empty<DfuiLogEntry>();
        public object? Selected { get => _selected; set => SetProperty(ref _selected, value); }
        public IndustrialViewState State { get => _state; set => SetProperty(ref _state, value); }
    }
    private sealed class LogSmokeCommand : ICommand
    {
        private EventHandler? _changed;
        public int Subscribers { get; private set; }
        public event EventHandler? CanExecuteChanged { add { _changed += value; Subscribers++; } remove { _changed -= value; Subscribers--; } }
        public bool Allowed { get; set; } = true;
        public int Count { get; private set; }
        public object? Last { get; private set; }
        public bool CanExecute(object? value) => Allowed && value is DfuiLogEntry;
        public void Execute(object? value) { Count++; Last = value; }
        public void Raise() => _changed?.Invoke(this, EventArgs.Empty);
    }
}
#endif
