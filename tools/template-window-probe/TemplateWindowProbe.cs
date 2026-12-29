// ============================================================================
// 文件名称 / File Name   : TemplateWindowProbe.cs
// 项目/模块 / Module      : tools/template-window-probe
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 记录模板首窗加载、通讯状态及关窗后的宿主释放结果。
//                          Record the first window, communication state and host cleanup at close.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 观察新建项目的实际窗口和已注册宿主，不另建宿主或修改配置。
//                          Observe the generated window and host without creating or reconfiguring either.
// 关键约束 / Constraints : 仅验收构建链接。启动前拒绝任何设备或启用的通讯路径。
//                          Link only in acceptance builds. Reject devices and enabled communication before startup.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;

internal static class TemplateWindowProbe
{
    private static readonly TaskCompletionSource<FrameworkElement> Loaded =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static readonly string DirectoryPath = Environment.GetEnvironmentVariable("DFUI_WINDOW_EVIDENCE")
        ?? throw new InvalidOperationException("Missing observation directory.");
    private static readonly Guid Run = Guid.ParseExact(Environment.GetEnvironmentVariable("DFUI_WINDOW_RUN")!, "N");

    // 在首个设备服务启动前检查选项，不能在检查过程中替模板关闭任何开关。
    // Inspect options before any device service starts. Never change the generated settings.
    internal static CommunicationOptions CheckDisabled(DfuiHostLifecycle lifecycle)
    {
        var options = lifecycle.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue;
        if (options.EnableConnections || options.EnablePolling || options.EnableWrites || options.EnablePublishing ||
            options.EnableMessages || options.EnableQueries || options.Devices.Count != 0)
            throw new InvalidOperationException("Communication must remain disabled.");
        return options;
    }

    // 在激活前订阅真实根元素，防止把仅构造窗口误报为 Loaded。
    // Subscribe before activation. Window construction alone cannot satisfy Loaded.
    internal static void Attach(Window window)
    {
        var root = (FrameworkElement)window.Content;
        root.Loaded += OnLoaded;
        void OnLoaded(object sender, RoutedEventArgs args)
        {
            root.Loaded -= OnLoaded;
            if (ReferenceEquals(sender, root)) Loaded.SetResult(root);
        }
    }

    // 仍执行模板自己的启动回调。进程外核对 HWND 后再要求原生命周期关窗。
    // Keep the original startup callback. Close through DFUI only after the external HWND check.
    internal static async Task ObserveAsync(DfuiHostLifecycle lifecycle, Window window, CancellationToken token,
        Func<CancellationToken, Task> start)
    {
        await start(token);
        var root = await Loaded.Task.WaitAsync(TimeSpan.FromSeconds(15), token);
        var supervisor = lifecycle.GetRequiredService<CommunicationSupervisor>();
        await supervisor.Ready.WaitAsync(TimeSpan.FromSeconds(15), token);
        var options = CheckDisabled(lifecycle);
        var snapshot = supervisor.GetSnapshot();
        var lifetime = lifecycle.GetRequiredService<IHostApplicationLifetime>();
        var stopped = lifetime.ApplicationStopped;
        var services = lifecycle.Host.Services;
        if (!ReferenceEquals(window, lifecycle.MainWindow) || !ReferenceEquals(root, window.Content) ||
            !root.IsLoaded || root.XamlRoot is null || root.ActualWidth <= 0 || root.ActualHeight <= 0 ||
            !window.AppWindow.IsVisible || !window.DispatcherQueue.HasThreadAccess || !Environment.UserInteractive ||
            !lifecycle.IsHostStarted || !lifetime.ApplicationStarted.IsCancellationRequested ||
            lifetime.ApplicationStopping.IsCancellationRequested || stopped.IsCancellationRequested ||
            snapshot.State != CommunicationSupervisorState.Disabled || snapshot.Devices.Count != 0)
            throw new InvalidOperationException("First window or host is not ready.");

        var loaded = new[] { window.GetType(), typeof(DfuiHostLifecycle), typeof(IndustrialLoginView),
            typeof(CommunicationSessionId), typeof(CommunicationSupervisor), typeof(IDfuiCommunicationObservabilityBridge) }
            .Select(type => type.Assembly).ToDictionary(assembly => assembly.GetName().Name! + ".dll",
                assembly => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))));
        long hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window).ToInt64();
        Write("ready", new
        {
            run = Run.ToString("N"), pid = Environment.ProcessId, hwnd, window = window.GetType().FullName,
            os = RuntimeInformation.OSArchitecture.ToString(), process = RuntimeInformation.ProcessArchitecture.ToString(),
            build = Environment.OSVersion.Version.Build, width = root.ActualWidth, height = root.ActualHeight,
            rootLoaded = root.IsLoaded, hostStarted = lifecycle.IsHostStarted, state = snapshot.State.ToString(),
            devices = snapshot.Devices.Count, options.EnableConnections, options.EnablePolling, options.EnableWrites,
            options.EnablePublishing, options.EnableMessages, options.EnableQueries, loaded
        });

        using var confirmation = CancellationTokenSource.CreateLinkedTokenSource(token);
        confirmation.CancelAfter(TimeSpan.FromSeconds(15));
        while (!File.Exists(Path.Combine(DirectoryPath, Run.ToString("N") + ".close")))
            await Task.Delay(50, confirmation.Token);

        // [AI-Note] Closed 在宿主完成释放后同步触发。窗口消失后不能依赖 UI 队列继续执行。
        // [AI-Note] Closed runs synchronously after host disposal. Do not rely on UI dispatch after the last window closes.
        window.Closed += (_, _) =>
        {
            bool disposed = false;
            try { _ = services.GetService(typeof(CommunicationSupervisor)); }
            catch (ObjectDisposedException) { disposed = true; }
            Write("closed", new
            {
                run = Run.ToString("N"), pid = Environment.ProcessId, hwnd,
                hostStopped = stopped.IsCancellationRequested, disposed,
                completed = supervisor.Completion.IsCompletedSuccessfully,
                released = supervisor.ResourcesReleased.IsCompletedSuccessfully
            });
        };
        // [AI-Note] CloseAsync 会等待启动回调退出，不能在回调里等待自己的关闭任务。
        // [AI-Note] CloseAsync drains this startup routine. Enqueue it to avoid waiting on ourselves.
        if (!window.DispatcherQueue.TryEnqueue(() => { _ = lifecycle.CloseAsync(); }))
            throw new InvalidOperationException("Window dispatcher rejected shutdown.");
    }

    private static void Write(string phase, object data)
    {
        string target = Path.Combine(DirectoryPath, phase + ".json");
        using (var output = new FileStream(target + ".tmp", FileMode.CreateNew, FileAccess.Write))
            JsonSerializer.Serialize(output, data);
        File.Move(target + ".tmp", target);
    }
}
