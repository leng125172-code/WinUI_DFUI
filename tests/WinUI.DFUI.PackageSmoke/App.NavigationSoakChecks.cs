// ============================================================================
// 文件名称 / File Name   : App.NavigationSoakChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 NavigationSoakChecks.cs / Renamed from NavigationSoakChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查反复导航后的页面回收。
//                          Checks page collection after repeated navigation in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对页面导航与选中状态。
//                          Checks page navigation and selection using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.CompilerServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 验证 NavigationSoak 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for NavigationSoak.</para>
/// </summary>
public partial class App
{
    private static string? ModeResultsDirectory(string option)
    {
        string[] arguments = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(arguments, option);
        if (index < 0) return null;
        if (index != 1 || arguments.Length != 3 || !Path.IsPathFullyQualified(arguments[2]))
            throw new ArgumentException($"Use {option} with one absolute results directory.");
        return Path.GetFullPath(arguments[2]);
    }

    private void LaunchNavigationSoak(string report)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(report)!);
        var status = new TextBlock { Text = "Ready for 500 navigation round trips", FontSize = 22 };
        AutomationProperties.SetAutomationId(status, "NavigationSoakStatus");
        var details = new TextBlock { Text = "Transient Detail pages and models; singleton List state is retained.", TextWrapping = TextWrapping.Wrap };
        AutomationProperties.SetAutomationId(details, "NavigationSoakDetails");
        var run = new Button { Content = "Run navigation soak" };
        AutomationProperties.SetAutomationId(run, "NavigationSoakRun");
        var frame = new Frame { Height = 220 };
        AutomationProperties.SetAutomationId(frame, "NavigationSoakFrame");
        var root = new StackPanel { Padding = new Thickness(24), Spacing = 16 };
        root.Children.Add(status); root.Children.Add(details); root.Children.Add(run); root.Children.Add(frame);
        var window = new Window { Title = "DFUI Navigation Soak", Content = root };
        _lifecycle.LaunchWindow(window, onWindowStarted: (_, windowToken) =>
        {
            run.Click += async (_, _) =>
            {
                if (!run.IsEnabled) return;
                run.IsEnabled = false;
                // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
                // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(windowToken);
                deadline.CancelAfter(TimeSpan.FromMinutes(5));
                try
                {
                    var result = await VerifyNavigationSoak(frame, status, report, deadline.Token);
                    WriteReport(report, result);
                    details.Text = $"Round trips: {result.RoundTrips}; collected pages/models: {result.Pages}/{result.Models}; survivors: 0; final disposal: passed.";
                    status.Text = "NAVIGATION SOAK PASSED";
                }
                catch (Exception error)
                {
                    WriteReport(report, new { Result = "FAIL", Error = error.ToString() });
                    if (root.IsLoaded) { status.Text = "NAVIGATION SOAK FAILED"; details.Text = error.Message; }
                }
            };
            WriteReport(report, new { Result = "READY", RoundTrips = 0 });
            return Task.CompletedTask;
        });
    }

    private async Task<NavigationSoakResult> VerifyNavigationSoak(Frame frame, TextBlock status, string report, CancellationToken token)
    {
        var factory = _lifecycle.GetRequiredService<IDfuiNavigationServiceFactory>();
        var pages = _lifecycle.GetRequiredService<IDfuiPageFactory>();
        var log = _lifecycle.GetRequiredService<NavigationProbeLog>();
        log.Leaving = null; log.Events.Clear();
        using var navigation = factory.Create(frame);
        var singleton = pages.CreatePage<NavigationProbePage>();
        Require(await navigation.NavigateAsync("List", "soak-list", new(ResetHistory: true)), "Initial route failed.");
        await WaitForCondition(() => navigation.CurrentView?.IsLoaded == true, token);
        singleton.Input.Text = "retained singleton input";
        var probes = new List<NavigationSoakReference>();
        for (int index = 0; index < 500; index++)
        {
            token.ThrowIfCancellationRequested();
            probes.Add(EnterNavigationSoakDetail(navigation, index));
            await WaitForCondition(() => navigation.CurrentView is NavigationProbeDetailPage { IsLoaded: true }, token);
            Require(frame.BackStackDepth == 1 && frame.ForwardStack.Count == 0, "Detail journal exceeded one entry.");
            Require(navigation.GoBack(), "Back navigation failed.");
            await WaitForCondition(() => navigation.CurrentView is NavigationProbePage { IsLoaded: true }, token);
            Require(ReferenceEquals(navigation.CurrentView, singleton) && singleton.Input.Text == "retained singleton input"
                && frame.BackStackDepth == 0 && frame.ForwardStack.Count == 0, "Round trip changed singleton state or retained forward history.");
            if ((index + 1) % 50 == 0)
            {
                status.Text = $"Navigation round trips: {index + 1} / 500";
                WriteReport(Path.Combine(Path.GetDirectoryName(report)!, "progress.json"), new { Result = "RUNNING", RoundTrips = index + 1 });
                log.Events.Clear();
            }
            await NavigationSoakIdle(frame, token);
        }
        status.Text = "500 round trips complete; checking weak references";
        await CollectNavigationSoak(frame, probes, token);
        int pagesAlive = probes.Count(x => x.Page.IsAlive), modelsAlive = probes.Count(x => x.Model.IsAlive);
        Require(pagesAlive == 0 && modelsAlive == 0, $"Round trips retained {pagesAlive} pages / {modelsAlive} models.");
        GC.KeepAlive(navigation); GC.KeepAlive(frame);

        var terminal = EnterNavigationSoakDetail(navigation, 500);
        await WaitForCondition(() => navigation.CurrentView is NavigationProbeDetailPage { IsLoaded: true }, token);
        navigation.Dispose();
        Require(navigation.CurrentView is null && frame.Content is DfuiFramePage { Content: null }, "Final disposal retained its view.");
        await CollectNavigationSoak(frame, [terminal], token);
        Require(!terminal.Page.IsAlive && !terminal.Model.IsAlive, "Final disposal retained its transient page/model.");
        Require(ReferenceEquals(singleton, pages.CreatePage<NavigationProbePage>()) && singleton.Input.Text == "retained singleton input",
            "The intentional singleton was discarded by transient cleanup.");
        GC.KeepAlive(navigation); GC.KeepAlive(frame); GC.KeepAlive(_lifecycle.Host);
        return new("PASS", 500, probes.Count + 1, probes.Count + 1, 0, 0,
            frame.XamlRoot.RasterizationScale, new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static NavigationSoakReference EnterNavigationSoakDetail(IDfuiNavigationService navigation, int index)
    {
        // This helper is synchronous on the Frame's UI thread. No strong view/model
        // reference escapes into the caller's async state machine or predicates.
        var pending = navigation.NavigateAsync("Detail", index, new(SelectionKey: "List"));
        Require(pending.IsCompletedSuccessfully && pending.Result, "UI-thread detail navigation did not complete synchronously.");
        if (navigation.CurrentView is not NavigationProbeDetailPage page ||
            page.DataContext is not NavigationProbeDetailViewModel model || !Equals(model.Parameter, index))
            throw new InvalidOperationException("Transient DI page/model binding failed.");
        page.Content = new TextBlock { Text = $"Transient detail {index}", FontSize = 24 };
        return new(new WeakReference(page), new WeakReference(page.DataContext));
    }

    private static async Task CollectNavigationSoak(Frame frame, IReadOnlyList<NavigationSoakReference> probes, CancellationToken token)
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            await NavigationSoakIdle(frame, token);
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            await Task.Delay(50, token);
            if (probes.All(x => !x.Page.IsAlive && !x.Model.IsAlive)) return;
        }
    }

    private static Task NavigationSoakIdle(FrameworkElement element, CancellationToken token)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!element.DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => completion.TrySetResult()))
            throw new InvalidOperationException("Navigation dispatcher stopped before the collection checkpoint.");
        return completion.Task.WaitAsync(token);
    }

    private sealed record NavigationSoakReference(WeakReference Page, WeakReference Model);
    private sealed record NavigationSoakResult(string Result, int RoundTrips, int Pages, int Models,
        int SurvivingPages, int SurvivingModels, double RasterizationScale, bool SystemHighContrast);
}
