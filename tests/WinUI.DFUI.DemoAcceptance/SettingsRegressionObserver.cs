// ============================================================================
// 文件名称 / File Name   : SettingsRegressionObserver.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-30 Codex 检查登录后和调整宽度时的标题数量 / Count title sources after sign-in and resizing
// 功能说明 / Description : 验证 SettingsRegressionObserver 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for SettingsRegressionObserver.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将 Demo 的实际输出与场景预期比对。
//                          Compare the observed Demo output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Demo.Pages;
using WinUI.DFUI.Diagnostics;

namespace WinUI.DFUI.Demo;

// Compiled only into the explicitly opted-in acceptance build.
internal static class SettingsRegressionObserver
{
    internal static async Task<object> ObserveAsync(string command, MainWindow window, object? current)
    {
        if (current is not SettingsPage page) throw new InvalidOperationException("Settings must be the actual displayed route.");
        var checks = new Dictionary<string, bool>();
        var samples = new Dictionary<string, object>();
        var all = Descendants(window.Content).OfType<FrameworkElement>().ToArray();
        checks["About footer and label are absent"] = !all.Any(x => AutomationProperties.GetAutomationId(x) is "RailAbout" or "RailAboutLabel");
        T Find<T>(string id) where T : FrameworkElement => all.OfType<T>().Single(x => AutomationProperties.GetAutomationId(x) == id);
        if (command is "settings-title-narrow" or "settings-title-wide" or "settings-title-return")
        {
            // [AI-Note] 根据实际宽度核对标题来源，不能只比较两处字符串是否相同。
            // [AI-Note] Check which header is visible at the measured width. Both labels can contain identical text.
            var root = (FrameworkElement)window.Content;
            var title = Find<TitleBar>("WorkbenchTitleBar");
            var brand = (FrameworkElement)title.LeftHeader;
            var label = Descendants(brand).OfType<TextBlock>().Single(item => item.Name == "NarrowTitle");
            bool compact = root.ActualWidth < 640;
            bool nativeTitle = !string.IsNullOrWhiteSpace(title.Title);
            bool narrowTitle = brand.Visibility == Visibility.Visible && label.IsLoaded &&
                label.ActualWidth > 0 && !string.IsNullOrWhiteSpace(label.Text);
            checks["requested window class"] = compact == (command != "settings-title-wide");
            checks["exactly one workbench title"] = nativeTitle != narrowTitle && narrowTitle == compact;
            checks["only the standard header supplies the title icon"] = (title.IconSource is not null) == !compact;
            samples["workbench"] = new { root.ActualWidth, nativeTitle, narrowTitle };
        }
        else if (command.StartsWith("settings-metrics", StringComparison.Ordinal))
        {
            var notification = Find<Button>("NotificationCenterButton");
            var replay = Find<Button>("ReplayStartup");
            checks["title bar actions have matching compact heights"] = Math.Abs(notification.ActualHeight - replay.ActualHeight) < 0.1
                && Math.Abs(notification.ActualHeight - 32) < 0.1;
            samples["notification"] = new { notification.ActualHeight, notification.ActualWidth, notification.MinHeight };
            samples["replay"] = new { replay.ActualHeight, replay.ActualWidth, replay.MinHeight };
            foreach (string id in new[] { "AccentYellow", "AccentOrange", "AccentCyan", "AccentGreen", "AccentBlue" })
            {
                var swatch = Find<Button>(id);
                checks[id + " renders within its requested square"] = Math.Abs(swatch.ActualWidth - 30) < 0.1 && Math.Abs(swatch.ActualHeight - 30) < 0.1;
                samples[id] = new { swatch.ActualWidth, swatch.ActualHeight, swatch.MinWidth, swatch.MinHeight };
            }
        }
        else if (command.StartsWith("settings-colors", StringComparison.Ordinal))
        {
            string[] ids = ["AccentYellow", "AccentOrange", "AccentCyan", "AccentGreen", "AccentBlue"];
            foreach (string id in ids)
            {
                var button = Find<Button>(id);
                button.ApplyTemplate();
                var border = Descendants(button).OfType<Border>().Single(b => b.Name == "SwatchSurface");
                var expected = ((SolidColorBrush)button.Background).Color;
                foreach (string state in new[] { "Normal", "PointerOver", "Pressed" })
                {
                    bool transitioned = VisualStateManager.GoToState(button, state, false);
                    await Task.Delay(30);
                    checks[id + " " + state + " preserves rendered preset"] = transitioned && border.Background is SolidColorBrush brush && brush.Color == expected;
                }
                button.IsEnabled = false;
                await Task.Delay(30);
                checks[id + " disabled remains recognizable"] = border.Opacity < 1 && border.Background is SolidColorBrush disabled && disabled.Color == expected;
                button.IsEnabled = true;
                VisualStateManager.GoToState(button, "Normal", false);
                checks[id + " keyboard focus"] = button.Focus(FocusState.Keyboard);
                samples[id] = expected.ToString();
            }
        }
        else if (command.StartsWith("settings-benchmark", StringComparison.Ordinal))
        {
            var button = Find<Button>("SqliteBenchmarkButton");
            var status = Find<TextBlock>("SqliteStatsText");
            var intervals = new List<double>();
            var watch = Stopwatch.StartNew();
            double last = 0;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            timer.Tick += (_, _) => { double now = watch.Elapsed.TotalMilliseconds; intervals.Add(now - last); last = now; };
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var completed = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            long subscription = button.RegisterPropertyChangedCallback(Control.IsEnabledProperty, (_, _) =>
            {
                if (!button.IsEnabled) entered.TrySetResult();
                else if (entered.Task.IsCompleted) completed.TrySetResult(status.Text);
            });
            timer.Start();
            try
            {
                var peer = new ButtonAutomationPeer(button);
                ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)).Invoke();
                await entered.Task.WaitAsync(TimeSpan.FromSeconds(30));
                checks["Actual benchmark button enters running state"] = true;
                string result = await completed.Task.WaitAsync(TimeSpan.FromSeconds(30));
                checks["Actual benchmark completes with full operation timing"] = button.IsEnabled && result.Contains("ms", StringComparison.Ordinal)
                    && (result.Contains("total", StringComparison.Ordinal) || result.Contains("全程", StringComparison.Ordinal));
                samples["buttonResult"] = result;
                samples["buttonWallMs"] = watch.Elapsed.TotalMilliseconds;
                // Extend real SQL work (without delays inside it) so the UI heartbeat has observable work to overlap.
                int pulseStart = intervals.Count;
                for (int run = 0; run < 3; run++) await DfuiSqliteBenchmark.RunAsync(200_000);
                checks["UI heartbeat runs during extended actual SQL writes"] = intervals.Count > pulseStart;
            }
            finally
            {
                timer.Stop();
                button.UnregisterPropertyChangedCallback(Control.IsEnabledProperty, subscription);
            }
            samples["heartbeatCount"] = intervals.Count;
            samples["maxHeartbeatGapMs"] = intervals.Count > 0 ? intervals.Max() : 0;
            checks["No dispatcher stall above 250 ms during SQL"] = intervals.Count > 0 && intervals.Max() < 250;
        }
        else throw new ArgumentException("Unknown settings observation command.", nameof(command));
        return new { Result = checks.Values.All(x => x) ? "PASS" : "FAIL", ProcessId = Environment.ProcessId, Command = command, Checks = checks, Samples = samples, Theme = page.ActualTheme.ToString() };
    }
    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        yield return root;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var child in Descendants(VisualTreeHelper.GetChild(root, i))) yield return child;
    }
}
