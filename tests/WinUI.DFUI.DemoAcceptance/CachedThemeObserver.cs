using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Demo.Pages;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Demo;

// Opt-in observation of actual business routes. Never changes the user's theme.
internal static class CachedThemeObserver
{
    internal static void Attach(MainWindow window)
    {
        string? folder = Environment.GetEnvironmentVariable("DFUI_DEMO_ACCEPTANCE_RESULTS");
        if (string.IsNullOrWhiteSpace(folder)) return;
        Directory.CreateDirectory(folder);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        string last = ""; bool busy = false;
        StationsPage? retained = null; object? model = null; long heartbeat = 0;
        timer.Tick += async (_, _) =>
        {
            string request = Path.Combine(folder, "request.txt");
            if (busy || !File.Exists(request)) return;
            string command = File.ReadAllText(request).Trim();
            if (command == last) return;
            busy = true; last = command;
            try
            {
                var frame = Descendants(window.Content).OfType<Frame>().Single(f => AutomationProperties.GetAutomationId(f) == "WorkspaceFrame");
                var navigation = App.GetService<IDfuiNavigationServiceFactory>().Create(frame);
                object result;
                if (command.StartsWith("settings-", StringComparison.Ordinal))
                    result = await SettingsRegressionObserver.ObserveAsync(command, window, navigation.CurrentView);
                else if (command.StartsWith("communication-heartbeat-", StringComparison.Ordinal))
                {
#if DFUI_DEMO_COMMUNICATION
                    result = await CommunicationHeartbeatObserver.ObserveAsync(command, window, navigation.CurrentView);
#else
                    throw new InvalidOperationException("Communication acceptance requires DfuiDemoCommunication=true.");
#endif
                }
                else if (command is "communication-lifetime-baseline" or "communication-lifetime-detached")
                {
#if DFUI_DEMO_COMMUNICATION
                    result = await CommunicationPageLifetimeObserver.ObserveAsync(command, navigation);
#else
                    throw new InvalidOperationException("Communication acceptance requires DfuiDemoCommunication=true.");
#endif
                }
                else if (command.StartsWith("communication-ui-load-", StringComparison.Ordinal))
                {
#if DFUI_DEMO_COMMUNICATION
                    result = await CommunicationUiLoadObserver.ObserveAsync(command, window, navigation.CurrentView);
#else
                    throw new InvalidOperationException("Communication acceptance requires DfuiDemoCommunication=true.");
#endif
                }
                else
                {
                    var checks = new Dictionary<string, bool>();
                    var telemetry = App.GetService<LineTelemetryService>();
                    if (command == "stations-baseline")
                    {
                        retained = navigation.CurrentView as StationsPage ?? throw new InvalidOperationException("Stations must be displayed.");
                        model = retained.DataContext; heartbeat = telemetry.HeartbeatCount;
                        checks["actual station view model"] = model is StationsViewModel;
                        checks["station list has live data"] = model is StationsViewModel vm && vm.Stations.Count > 0;
                    }
                    else if (command.StartsWith("stations-detached-", StringComparison.Ordinal))
                    {
                        checks["actual Settings route"] = navigation.CurrentView is SettingsPage;
                        checks["cached Stations page is detached"] = retained is not null && !retained.IsLoaded && retained.Parent is null;
                        checks["cached model is retained"] = retained is not null && ReferenceEquals(retained.DataContext, model);
                    }
                    else if (command.StartsWith("stations-return-", StringComparison.Ordinal))
                    {
                        checks["same cached Stations page"] = retained is not null && ReferenceEquals(navigation.CurrentView, retained) && retained.IsLoaded;
                        checks["same cached model"] = retained is not null && ReferenceEquals(retained.DataContext, model);
                        checks["host telemetry continues"] = telemetry.HeartbeatCount > heartbeat;
                        var readout = retained is null ? null : Descendants(retained).OfType<TextBlock>().Single(x => AutomationProperties.GetAutomationId(x) == "TelemetryReadout");
                        checks["live telemetry binding matches model"] = model is StationsViewModel vm && readout?.Text == vm.TelemetrySummary;
                    }
                    else throw new InvalidOperationException("Unknown business acceptance command: " + command);
                    if (command.EndsWith("-dark", StringComparison.Ordinal) || command.EndsWith("-light", StringComparison.Ordinal))
                    {
                        var expected = command.EndsWith("-dark", StringComparison.Ordinal) ? DfuiThemeMode.Dark : DfuiThemeMode.Light;
                        checks["theme service matches choice"] = App.GetService<IDfuiThemeService>().CurrentMode == expected;
                        if (navigation.CurrentView is FrameworkElement current)
                            checks["actual page theme matches choice"] = current.ActualTheme == (expected == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light);
                    }
                    result = new { Result = checks.Values.All(x => x) ? "PASS" : "FAIL", Command = command, Checks = checks, Route = navigation.Current?.Key, Heartbeat = telemetry.HeartbeatCount };
                }
                File.WriteAllText(Path.Combine(folder, command + ".json"), JsonSerializer.Serialize(result));
            }
            catch (Exception error)
            { File.WriteAllText(Path.Combine(folder, command + ".json"), JsonSerializer.Serialize(new { Result = "FAIL", Command = command, Error = error.ToString() })); }
            finally { busy = false; }
        };
        window.Closed += (_, _) => timer.Stop();
        timer.Start();
    }
    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        yield return root;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var child in Descendants(VisualTreeHelper.GetChild(root, i))) yield return child;
    }
}
