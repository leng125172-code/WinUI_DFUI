// ============================================================================
// 文件名称 / File Name   : App.DiagnosticsChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 DiagnosticsChecks.cs / Renamed from DiagnosticsChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查诊断信息的收集和导出。
//                          Checks diagnostic collection and export in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对诊断材料与导出。
//                          Checks diagnostic records and export using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_DIAGNOSTICS
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.UI.ViewManagement;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 验证 Diagnostics 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Diagnostics.</para>
/// </summary>
public partial class App
{
    private void LaunchDiagnostics(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Padding = new Thickness(24), Spacing = 12 };
        var title = new TextBlock { Text = "Diagnostics package checks running", FontSize = 24, TextWrapping = TextWrapping.Wrap };
        root.Children.Add(title);
        var scroll = new ScrollViewer { Content = root, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetAutomationId(scroll, "DiagnosticsSmokeScroll");
        var window = new Window { Title = "DFUI Diagnostics Package Smoke", Content = scroll };
#if SMOKE_CONTROLS
        PrepareSystemAcceptance(window);
#endif
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try
            {
#if SMOKE_CONTROLS
                await WaitForCondition(() => root.IsLoaded && WinUI.DFUI.Controls.DfuiDialogs.FindWindowContext(root) is not null, token);
#endif
                var checks = await VerifyDiagnostics(root, token);
                title.Text = "DIAGNOSTICS PASSED";
#if SMOKE_CONTROLS
                await PrepareDiagnosticsSystemSurface(root, token);
                AddDiagnosticsPickerActions(root, token);
#endif
                WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale,
                    SystemHighContrast = new AccessibilitySettings().HighContrast });
            }
            catch (Exception error) { title.Text = "DIAGNOSTICS FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }

#if SMOKE_CONTROLS
    private void AddDiagnosticsPickerActions(StackPanel root, CancellationToken lifetime)
    {
        var outcome = new TextBlock { Text = "Ready", TextWrapping = TextWrapping.Wrap };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetAutomationId(outcome, "DiagnosticsPickerOutcome");
        var hold = new Button { Content = "Choose path and hold export" };
        var normal = new Button { Content = "Choose path and export" };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetAutomationId(hold, "DiagnosticsPickHold");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetAutomationId(normal, "DiagnosticsPickNormal");
        root.Children.Add(hold); root.Children.Add(normal); root.Children.Add(outcome);
        async Task Run(bool pause)
        {
            hold.IsEnabled = normal.IsEnabled = false;
            try
            {
                var window = WinUI.DFUI.Controls.DfuiDialogs.FindWindowContext(root) ?? throw new InvalidOperationException("No native dialog context.");
                var selected = await window.PickAsync(new() { Kind = WinUI.DFUI.Dialogs.DfuiFilePickerKind.SaveFilePath,
                    Extensions = [".zip"], SuggestedFileName = "consumer-support.zip" }, lifetime);
                if (selected.Status != WinUI.DFUI.Dialogs.DfuiDialogStatus.Accepted) { outcome.Text = "PickerCancelled"; return; }
                string path = selected.Paths[0];
                var before = await Task.Run(() => File.Exists(path) ? SHA256.HashData(File.ReadAllBytes(path)) : null, lifetime);
                var probe = _lifecycle.GetRequiredService<IEnumerable<IDfuiDiagnosticsSource>>().OfType<NativeDiagnosticsProbe>().Single();
                probe.Arm();
                if (!SystemAcceptance && !pause) probe.Release();
                var context = new DfuiDiagnosticsContext { RasterizationScale = root.XamlRoot.RasterizationScale, IsHighContrast = new AccessibilitySettings().HighContrast };
                DfuiDiagnosticsBundleResult? committed = null; bool cancelled = false;
                try
                {
                    var work = window.RunBusyAsync(new() { Title = "Support export", Message = "Waiting for diagnostic source" },
                        async token => { committed = await _lifecycle.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(path,
                            context, overwrite: true, cancellationToken: token).ConfigureAwait(false); }, lifetime);
                    if (SystemAcceptance)
                    {
                        await CaptureDiagnosticsBusy(root, probe, lifetime);
                        if (!pause) probe.Release();
                    }
                    var status = await work;
                    cancelled = status == WinUI.DFUI.Dialogs.DfuiDialogStatus.Dismissed;
                }
                catch (OperationCanceledException) { cancelled = true; }
                var after = await Task.Run(() => File.Exists(path) ? SHA256.HashData(File.ReadAllBytes(path)) : null, lifetime);
                bool preserved = before is null || after is not null && before.SequenceEqual(after);
                outcome.Text = (committed is not null ? "Committed" : cancelled ? "Cancelled" : "NotStarted")
                    + ";PickedExisted=" + (before is not null) + ";OutputExists=" + (after is not null) + ";OriginalPreserved=" + preserved;
                await RecordDiagnosticsSystemExport(outcome.Text, path, before, after, committed, lifetime);
            }
            catch (Exception error) { outcome.Text = "Failed:" + error; }
            finally { hold.IsEnabled = normal.IsEnabled = true; }
        }
        hold.Click += async (_, _) => await Run(true);
        normal.Click += async (_, _) => await Run(false);
    }
#endif

    private async Task<string[]> VerifyDiagnostics(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>();
        void Mark(string value) { checks.Add(value); root.Children.Add(new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap }); WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "diagnostics-progress.json"), checks.ToArray()); }
        static string Read(ZipArchive zip, string name) { using var reader = new StreamReader(zip.GetEntry(name)!.Open()); return reader.ReadToEnd(); }
        var service = _lifecycle.GetRequiredService<IDfuiDiagnosticsBundleService>();
        Require(ReferenceEquals(service, _lifecycle.GetRequiredService<IDfuiDiagnosticsBundleService>()), "Repeated diagnostics registration replaced the host service.");
        Mark("repeated registration resolves one host-local diagnostics exporter");
        var config = _lifecycle.GetRequiredService<IDfuiConfigStore>();
        await config.UpdateAsync(settings => { settings.LastSignedInAccount = "private-native-account";
            settings.CustomSections["fixture"] = JsonSerializer.SerializeToElement(new { token = "private-native-config" }); }, token);
        _lifecycle.GetRequiredService<ILoggerFactory>().CreateLogger("private-native-category").LogError(new InvalidOperationException("private-native-exception"), "private-native-message");
#if SMOKE_SQLITE
        var store = _lifecycle.GetRequiredService<IDfuiSqliteStore>();
        Require(store.IsInitialized, "Host startup did not initialize configured SQLite.");
        Require(_lifecycle.GetRequiredService<IDfuiAuditStore>().EnqueueAudit("private-native-auditor", "Engineer", "DiagnosticFixture", "fixture"), "Fixture audit was rejected.");
        await store.FlushAsync(token);
#endif
        var probe = _lifecycle.GetRequiredService<IEnumerable<IDfuiDiagnosticsSource>>().OfType<NativeDiagnosticsProbe>().Single();
        string directory = Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!;
        string path = Path.Combine(directory, "native-support.zip");
        var context = new DfuiDiagnosticsContext { RasterizationScale = root.XamlRoot.RasterizationScale, IsHighContrast = new AccessibilitySettings().HighContrast };
        int uiThread = Environment.CurrentManagedThreadId;
        var pending = service.ExportAsync(path, context, cancellationToken: token);
        await probe.Entered.WaitAsync(TimeSpan.FromSeconds(8), token);
        Require(probe.CaptureThread != uiThread, "Diagnostics source ran on the actual UI thread.");
        bool heartbeat = await _lifecycle.GetRequiredService<IDfuiDispatcher>().EnqueueAsync(() => !pending.IsCompleted);
        Require(heartbeat, "Caller dispatcher stopped responding during diagnostics capture.");
        probe.Release(); var result = await pending;
        Mark("capture and compression yield the actual WinUI dispatcher");
        using (var zip = ZipFile.OpenRead(path))
        {
            Require(zip.GetEntry("environment.json") is not null && zip.GetEntry("configuration.json") is not null && zip.GetEntry("manifest.json") is not null, "Required bundle sections missing.");
            Require(result.EntryCount == zip.Entries.Count && result.SizeBytes == new FileInfo(path).Length, "Export receipt differs from the actual ZIP.");
            Mark("real package consumer creates the ZIP and returns matching entry and byte counts");
            string all = string.Join("\n", zip.Entries.Select(entry => Read(zip, entry.FullName)));
            foreach (string secret in new[] { "private-native-account", "private-native-config", "private-native-category", "private-native-exception", "private-native-message", "private-native-auditor", config.FilePath })
                Require(!all.Contains(secret, StringComparison.Ordinal), "Bundle disclosed a private fixture field.");
            Require(zip.Entries.Any(entry => entry.FullName.StartsWith("logs/", StringComparison.Ordinal)), "Recent structured log files were not included.");
            Require(zip.Entries.All(entry => !entry.FullName.Contains("..", StringComparison.Ordinal) && !entry.FullName.EndsWith(".db", StringComparison.Ordinal)), "Bundle included unsafe names or a production database.");
            Mark("default configuration and structured logs omit account, payload, path and free-text sentinels");
            using var manifest = JsonDocument.Parse(Read(zip, "manifest.json"));
            foreach (var entry in manifest.RootElement.GetProperty("files").EnumerateArray())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(Read(zip, entry.GetProperty("name").GetString()!));
                Require(Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant() == entry.GetProperty("sha256").GetString(), "Archive content failed its manifest hash.");
            }
            Mark("every declared ZIP entry matches its content digest");
            using var environment = JsonDocument.Parse(Read(zip, "environment.json"));
            Require(environment.RootElement.GetProperty("rasterizationScale").GetDouble() == root.XamlRoot.RasterizationScale, "Recorded DPI differs from the actual owner root.");
            Require(environment.RootElement.GetProperty("highContrast").GetBoolean() == context.IsHighContrast!.Value, "Recorded contrast differs from the actual system state.");
            Mark("environment records the actual window scale and system contrast state");
#if SMOKE_SQLITE
            using var sqlite = JsonDocument.Parse(Read(zip, "sources/sqlite.json"));
            Require(sqlite.RootElement.GetProperty("auditIntegrity").GetProperty("isValid").GetBoolean(), "Actual configured audit chain was not verified.");
            Require(sqlite.RootElement.GetProperty("auditRowCount").GetInt64() >= 1 && !all.Contains(store.DatabasePath, StringComparison.Ordinal), "SQLite summary leaked its path or omitted audit statistics.");
            Mark("optional SQLite contributes statistics and a valid audit-chain summary without raw database data");
#endif
        }
        probe.Arm();
        string preserved = Path.Combine(directory, "preserved.zip"); File.WriteAllText(preserved, "previous-file");
        using (var cancellation = CancellationTokenSource.CreateLinkedTokenSource(token))
        {
            var cancelled = service.ExportAsync(preserved, context, overwrite: true, cancellationToken: cancellation.Token);
            await probe.Entered.WaitAsync(TimeSpan.FromSeconds(8), token); cancellation.Cancel();
            try { await cancelled; throw new InvalidOperationException("Cancellation reported success."); } catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
            Require(File.ReadAllText(preserved) == "previous-file" && Directory.GetFiles(directory, ".dfui-diagnostics-*.tmp").Length == 0, "Cancelled export replaced the old file or left a partial ZIP.");
        }
        Mark("cancellation preserves the existing destination and removes temporary output");
        probe.Fail = true;
        var partial = await service.ExportAsync(Path.Combine(directory, "partial.zip"), context, cancellationToken: token);
        Require(partial.Warnings.Contains("source_unavailable:probe"), "Source failure was hidden.");
        using (var zip = ZipFile.OpenRead(partial.FilePath)) Require(!Read(zip, "manifest.json").Contains("private-probe-error", StringComparison.Ordinal), "Source exception text leaked into manifest.");
        Mark("source failures produce an explicit partial manifest without exception contents");
        probe.Fail = false; probe.Arm(); probe.Release();
        await service.ExportAsync(Path.Combine(directory, "recovered.zip"), context, cancellationToken: token);
        Mark("a subsequent export succeeds after a cancellation and a failed source");
        return checks.ToArray();
    }

    private sealed class NativeDiagnosticsProbe : IDfuiDiagnosticsSource
    {
        private TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 建立 NativeDiagnosticsProbe 的初始状态，供诊断材料与导出使用。
        /// <para>Prepares the initial NativeDiagnosticsProbe state for diagnostic records and export.</para>
        /// </summary>
        public NativeDiagnosticsProbe() { }
        /// <summary>
        /// 记录 NativeDiagnosticsProbe 场景中的 Name，用于核对预期和实际行为。
        /// <para>Captures name for comparing expected and observed behavior in NativeDiagnosticsProbe.</para>
        /// </summary>
        public string Name => "probe";
        /// <summary>
        /// 供 NativeDiagnosticsProbe 在处理 Fail 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for fail in NativeDiagnosticsProbe. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Fail { get; set; }
        /// <summary>
        /// 记录 NativeDiagnosticsProbe 场景中的 CaptureThread，用于核对预期和实际行为。
        /// <para>Captures capture thread for comparing expected and observed behavior in NativeDiagnosticsProbe.</para>
        /// </summary>
        public int CaptureThread { get; private set; }
        /// <summary>
        /// 标记测试调用已到达指定位置，供并发用例同步。
        /// <para>Signals arrival at the test checkpoint for concurrency coordination.</para>
        /// </summary>
        public Task Entered => _entered.Task;
        /// <summary>
        /// 为 NativeDiagnosticsProbe 约定 Arm 的调用边界，依据诊断材料与导出的当前状态处理。
        /// <para>Defines the arm operation for diagnostic records and export within NativeDiagnosticsProbe.</para>
        /// </summary>
        public void Arm() { _entered = new(TaskCreationOptions.RunContinuationsAsynchronously); _release = new(TaskCreationOptions.RunContinuationsAsynchronously); }
        /// <summary>
        /// NativeDiagnosticsProbe 处理 Release 时使用 TrySetResult，结果受本次调用上下文约束。
        /// <para>Uses TrySetResult in the NativeDiagnosticsProbe path for release.</para>
        /// </summary>
        public void Release() => _release.TrySetResult();
        /// <summary>
        /// 在 NativeDiagnosticsProbe 中执行 Capture，等待 WaitAsync 返回后再继续后续处理。
        /// <para>Coordinates capture in NativeDiagnosticsProbe, awaiting WaitAsync before continuing.</para>
        /// </summary>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 CaptureAsync 的处理结果。 / Await for the result of capture.</returns>
        /// <exception cref="System.IO.IOException">不满足调用要求，触发条件包括 <c>Fail</c>。 / Rejected when a guard holds, including <c>Fail</c>.</exception>
        public async Task<JsonElement> CaptureAsync(CancellationToken cancellationToken = default)
        {
            if (Fail) throw new IOException("private-probe-error");
            CaptureThread = Environment.CurrentManagedThreadId; var release = _release.Task; _entered.TrySetResult();
            await release.WaitAsync(cancellationToken).ConfigureAwait(false);
            return JsonSerializer.SerializeToElement(new { fixtureCount = 7 });
        }
    }
}
#endif
