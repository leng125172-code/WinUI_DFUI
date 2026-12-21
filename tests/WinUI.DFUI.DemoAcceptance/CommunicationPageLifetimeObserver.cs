// ============================================================================
// 文件名称 / File Name   : CommunicationPageLifetimeObserver.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationPageLifetimeObserver 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationPageLifetimeObserver.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-11
// 核心职责 / Core Duty   : 将 Demo 的实际输出与场景预期比对。
//                          Compare the observed Demo output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.CompilerServices;
using System.Collections;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Demo.Communication;
using WinUI.DFUI.Demo.Pages;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Demo;

// Only compiled into the opt-in acceptance build. Navigation is driven through the real UI.
internal static class CommunicationPageLifetimeObserver
{
    private static WeakReference<CommunicationPage>? _page;
    private static long _beforeSamples;
    private static int _beforeGeneration;
    private static bool _wasUnloaded;
    private static bool _timerStoppedAtUnload;

    internal static async Task<object> ObserveAsync(string command, IDfuiNavigationService navigation)
    {
        var connection = App.GetService<DemoCommunicationConnectionService>();
        var current = navigation.CurrentView;
        if (command == "communication-lifetime-baseline")
        {
            if (current is not CommunicationPage page || !page.IsLoaded)
                throw new InvalidOperationException("Display the actual communication page before recording the baseline.");
            var snapshot = connection.Snapshot;
            if (!snapshot.Connected || snapshot.Transitioning || snapshot.SupervisorState != "Running")
                throw new InvalidOperationException("Connect the managed-memory profile through the real UI first.");
            Capture(page, snapshot.SamplesObserved, snapshot.Generation);
            return new { Result = "BASELINE", Command = command, ProcessId = Environment.ProcessId,
                Samples = _beforeSamples, Generation = _beforeGeneration, TimerRunning = page.RefreshTimerIsRunning };
        }

        if (command != "communication-lifetime-detached" || _page is null)
            throw new InvalidOperationException("Record a communication lifetime baseline first.");
        if (current is CommunicationPage)
            throw new InvalidOperationException("Use the real navigation rail to leave the communication page first.");

        // Let the real Frame finish its unload notification before forcing collection.
        await Task.Delay(TimeSpan.FromMilliseconds(500));
        for (int attempt = 0; attempt < 3; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            await Task.Delay(TimeSpan.FromMilliseconds(250));
        }

        var after = connection.Snapshot;
        bool collected = !_page.TryGetTarget(out _);
        var navigationDiagnostics = InspectNavigation(navigation, _page);
        bool continued = after.Connected && !after.Transitioning && after.SupervisorState == "Running" &&
            after.Generation == _beforeGeneration && after.SamplesObserved > _beforeSamples;
        bool passed = _wasUnloaded && _timerStoppedAtUnload && collected && continued;
        _page = null;
        return new
        {
            Result = passed ? "PASS" : "FAIL",
            Command = command,
            ProcessId = Environment.ProcessId,
            PreviousPageUnloaded = _wasUnloaded,
            PreviousRefreshTimerStopped = _timerStoppedAtUnload,
            PreviousPageCollected = collected,
            BackgroundCollectionContinued = continued,
            BeforeSamples = _beforeSamples,
            AfterSamples = after.SamplesObserved,
            BeforeGeneration = _beforeGeneration,
            AfterGeneration = after.Generation,
            Navigation = navigationDiagnostics
        };
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Capture(CommunicationPage page, long samples, int generation)
    {
        _wasUnloaded = false;
        _timerStoppedAtUnload = false;
        _page = new WeakReference<CommunicationPage>(page);
        _beforeSamples = samples;
        _beforeGeneration = generation;
        page.Unloaded += OnPageUnloaded;
    }

    private static void OnPageUnloaded(object sender, RoutedEventArgs args)
    {
        if (sender is CommunicationPage page && _page?.TryGetTarget(out var target) == true && ReferenceEquals(page, target))
        {
            _wasUnloaded = true;
            _timerStoppedAtUnload = !page.RefreshTimerIsRunning;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static object InspectNavigation(IDfuiNavigationService navigation, WeakReference<CommunicationPage> reference)
    {
        var fields = navigation.GetType();
        var entries = fields.GetField("_entries", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(navigation) as IDictionary;
        var frame = fields.GetField("_frame", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(navigation) as Frame;
        reference.TryGetTarget(out var oldPage);
        bool retainedByEntries = false;
        if (entries is not null && oldPage is not null)
        {
            foreach (DictionaryEntry item in entries)
            {
                var view = item.Value?.GetType().GetProperty("View")?.GetValue(item.Value);
                retainedByEntries |= ReferenceEquals(view, oldPage);
            }
        }
        return new
        {
            EntryCount = entries?.Count,
            OldPageInEntries = retainedByEntries,
            BackStackCount = frame?.BackStack.Count,
            ForwardStackCount = frame?.ForwardStack.Count,
            OldPageParent = oldPage?.Parent?.GetType().FullName,
            OldPageLoaded = oldPage?.IsLoaded,
            OldPageTimerRunning = oldPage?.RefreshTimerIsRunning,
            OldPageNavigationCache = oldPage?.NavigationCacheMode.ToString()
        };
    }
}
