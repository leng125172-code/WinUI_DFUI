// ============================================================================
// 文件名称 / File Name   : GalleryDiagnosticsSampleTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 GalleryDiagnosticsSample 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for GalleryDiagnosticsSample.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 通过独立用例核对诊断材料与导出。
//                          Checks diagnostic records and export using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.IO.Compression;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Gallery.Samples;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 GalleryDiagnosticsSample 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for GalleryDiagnosticsSample.</para>
/// </summary>
[TestClass]
public sealed class GalleryDiagnosticsSampleTests
{
    private string _directory = null!;
    /// <summary>
    /// 在 GalleryDiagnosticsSampleTests 中核对 Initialize 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the initialize scenario in GalleryDiagnosticsSampleTests within the supplied test conditions.</para>
    /// </summary>
    [TestInitialize] public void Initialize() => _directory = Path.Combine(Path.GetTempPath(), "dfui-gallery-export-" + Guid.NewGuid().ToString("N"));
    /// <summary>
    /// 在 GalleryDiagnosticsSampleTests 中核对 Cleanup 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the cleanup scenario in GalleryDiagnosticsSampleTests within the supplied test conditions.</para>
    /// </summary>
    [TestCleanup] public void Cleanup() { if (Directory.Exists(_directory)) Directory.Delete(_directory, true); }
    private string Destination => Path.Combine(_directory, "support.zip");
    private IHost Host(bool warning = false)
    {
        var builder = DfuiHost.CreateApplicationBuilder(configure: o => o.AppId = "GalleryExport.Test");
        builder.Services.ConfigureDfuiStorage(o => o.DataDirectory = Path.Combine(_directory, "data"));
        builder.Services.AddDfuiDiagnosticsBundles();
        if (warning) builder.Services.AddSingleton<IDfuiDiagnosticsSource, WarningSource>();
        return builder.Build();
    }
    private Window Accepted() => new(new(DfuiDialogStatus.Accepted, [Destination]));
    private static DfuiDiagnosticsContext Context() => new() { RasterizationScale = 1.25, IsHighContrast = false };

    /// <summary>
    /// 在 GalleryDiagnosticsSample 场景下核对 <c>window.Request!.Kind</c>，期望结果为 <c>DfuiFilePickerKind.SaveFilePath</c>。
    /// <para>Checks that Picker Dismissal And Rejection Never Start Export Or Sample Ui Values by comparing <c>window.Request!.Kind</c> with <c>DfuiFilePickerKind.SaveFilePath</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task PickerDismissalAndRejectionNeverStartExportOrSampleUiValues()
    {
        foreach (var status in new[] { DfuiDialogStatus.Dismissed, DfuiDialogStatus.QueueFull, DfuiDialogStatus.WindowClosed })
        {
            using var window = new Window(new(status));
            var result = await GalleryDiagnosticsSample.ExportAsync(window, new Exporter((_, _, _, _) => throw new AssertFailedException("Export started")),
                () => throw new AssertFailedException("UI sampled"), "Title", "Message", default);
            Assert.AreEqual(status, result.Status); Assert.IsNull(result.Bundle); Assert.AreEqual(0, window.BusyCalls);
            Assert.AreEqual(DfuiFilePickerKind.SaveFilePath, window.Request!.Kind);
        }
    }

    /// <summary>
    /// 在 GalleryDiagnosticsSample 场景下核对 <c>window.BusyCalls</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Invalid Picker Paths Are Rejected Before Busy Or Ui Sampling by comparing <c>window.BusyCalls</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task InvalidPickerPathsAreRejectedBeforeBusyOrUiSampling()
    {
        foreach (var paths in new[] { new[] { "relative.zip" }, new[] { Path.Combine(_directory, "support.txt") }, new[] { Destination, Path.Combine(_directory, "other.zip") } })
        {
            using var window = new Window(new(DfuiDialogStatus.Accepted, paths));
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => GalleryDiagnosticsSample.ExportAsync(window,
                new Exporter((_, _, _, _) => throw new AssertFailedException("Export started")),
                () => throw new AssertFailedException("UI sampled"), "Title", "Message", default));
            Assert.AreEqual(0, window.BusyCalls);
        }
    }

    /// <summary>
    /// 检查 GalleryDiagnosticsSample 场景结束时 <c>File.Exists(Destination)</c> 为假。
    /// <para>Checks that Busy Rejection Returns Its Actual Status Without Inventing AReceipt. The final condition <c>File.Exists(Destination)</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task BusyRejectionReturnsItsActualStatusWithoutInventingAReceipt()
    {
        foreach (var status in new[] { DfuiDialogStatus.Dismissed, DfuiDialogStatus.QueueFull, DfuiDialogStatus.WindowClosed })
        {
            using var window = Accepted(); window.Busy = (_, _) => Task.FromResult(status);
            var result = await GalleryDiagnosticsSample.ExportAsync(window,
                new Exporter((_, _, _, _) => throw new AssertFailedException("Export started")), Context, "Title", "Message", default);
            Assert.AreEqual(status, result.Status); Assert.IsNull(result.Bundle); Assert.IsFalse(File.Exists(Destination));
        }
    }

    /// <summary>
    /// 验证 GalleryDiagnosticsSampleTests 的场景 RealExportKeepsWarningsAndSamplesContextBeforeTheWorkerStarts，核对触发条件和可观察结果。
    /// <para>Checks that real Export Keeps Warnings And Samples Context Before The Worker Starts.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RealExportKeepsWarningsAndSamplesContextBeforeTheWorkerStarts()
    {
        using var host = Host(warning: true); using var window = Accepted(); bool sampled = false;
        window.Busy = async (work, token) => { Assert.IsTrue(sampled); await Task.Run(() => work(token), token); return DfuiDialogStatus.Accepted; };
        var result = await GalleryDiagnosticsSample.ExportAsync(window, host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>(),
            () => { sampled = true; return Context(); }, "Title", "Message", default);
        Assert.AreEqual(DfuiDialogStatus.Accepted, result.Status); Assert.IsNotNull(result.Bundle);
        Assert.AreEqual(1, result.Bundle.Warnings.Count); Assert.AreEqual(Destination, result.Bundle.FilePath);
        Assert.AreEqual(new FileInfo(Destination).Length, result.Bundle.SizeBytes);
        using var zip = ZipFile.OpenRead(Destination);
        using var environment = JsonDocument.Parse(zip.GetEntry("environment.json")!.Open());
        Assert.AreEqual(1.25, environment.RootElement.GetProperty("rasterizationScale").GetDouble());
    }

    /// <summary>
    /// 验证 GalleryDiagnosticsSampleTests 的场景 CancellationAfterCommitPreservesTheReceiptAndTheWrittenZip，核对触发条件和可观察结果。
    /// <para>Checks that cancellation After Commit Preserves The Receipt And The Written Zip.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="OperationCanceledException">操作在完成前被取消。 / The operation was cancelled before completion.</exception>
    [TestMethod]
    public async Task CancellationAfterCommitPreservesTheReceiptAndTheWrittenZip()
    {
        using var host = Host(); using var window = Accepted(); using var cancellation = new CancellationTokenSource();
        window.Busy = async (work, token) => { await work(token); cancellation.Cancel(); throw new OperationCanceledException(token); };
        var result = await GalleryDiagnosticsSample.ExportAsync(window, host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>(),
            Context, "Title", "Message", cancellation.Token);
        Assert.AreEqual(DfuiDialogStatus.Dismissed, result.Status); Assert.IsNotNull(result.Bundle); Assert.IsTrue(File.Exists(Destination));
        using var zip = ZipFile.OpenRead(Destination); Assert.IsNotNull(zip.GetEntry("manifest.json"));
    }

    /// <summary>
    /// 验证 GalleryDiagnosticsSampleTests 的场景 CancellationBeforeCommitPropagatesAndDoesNotOverwriteTheDestination，核对触发条件和可观察结果。
    /// <para>Checks that cancellation Before Commit Propagates And Does Not Overwrite The Destination.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CancellationBeforeCommitPropagatesAndDoesNotOverwriteTheDestination()
    {
        Directory.CreateDirectory(_directory); await File.WriteAllTextAsync(Destination, "existing destination");
        using var window = Accepted(); using var cancellation = new CancellationTokenSource();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var service = new Exporter(async (_, _, _, token) => { started.SetResult(); await Task.Delay(Timeout.Infinite, token); throw new AssertFailedException("Wait completed"); });
        window.Busy = async (work, token) => { var pending = work(token); await started.Task; cancellation.Cancel(); await pending; return DfuiDialogStatus.Accepted; };
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => GalleryDiagnosticsSample.ExportAsync(window, service, Context, "Title", "Message", cancellation.Token));
        Assert.AreEqual("existing destination", await File.ReadAllTextAsync(Destination));
    }

    /// <summary>
    /// 验证 GalleryDiagnosticsSampleTests 的场景 AcceptedWithoutAServiceReceiptIsAnError，核对触发条件和可观察结果。
    /// <para>Checks that accepted Without AService Receipt Is An Error.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task AcceptedWithoutAServiceReceiptIsAnError()
    {
        using var window = Accepted();
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => GalleryDiagnosticsSample.ExportAsync(window,
            new Exporter((_, _, _, _) => Task.FromResult<DfuiDiagnosticsBundleResult>(null!)), Context, "Title", "Message", default));
    }

    private sealed class Window(DfuiFilePickerResult picked) : IDfuiDialogWindow
    {
        /// <summary>
        /// 限定窗口级服务或事件的归属，防止跨窗口投递。
        /// <para>Scopes services or events to a window to prevent cross-window delivery.</para>
        /// </summary>
        public string WindowId => "gallery-export-fixture";
        /// <summary>
        /// 记录 Window 场景中的 BusyCalls，用于核对预期和实际行为。
        /// <para>Captures busy calls for comparing expected and observed behavior in Window.</para>
        /// </summary>
        public int BusyCalls { get; private set; }
        /// <summary>
        /// 记录 Window 场景中的 Request，用于核对预期和实际行为。
        /// <para>Captures request for comparing expected and observed behavior in Window.</para>
        /// </summary>
        public DfuiFilePickerRequest? Request { get; private set; }
        /// <summary>
        /// 由当前实例的 <c>{ await work(token); return DfuiDialogStatus.Accepted; }</c> 计算，读取时以 Window 的状态为准。
        /// <para>Derived from <c>{ await work(token); return DfuiDialogStatus.Accepted; }</c> in the current Window context.</para>
        /// </summary>
        public Func<Func<CancellationToken, Task>, CancellationToken, Task<DfuiDialogStatus>> Busy { get; set; }
            = async (work, token) => { await work(token); return DfuiDialogStatus.Accepted; };
        /// <summary>
        /// 在 Window 中核对 Pick 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the pick scenario in Window within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 PickAsync 的处理结果。 / Await for the result of pick.</returns>
        public Task<DfuiFilePickerResult> PickAsync(DfuiFilePickerRequest request, CancellationToken cancellationToken = default)
        { Request = request; return Task.FromResult(picked); }
        /// <summary>
        /// 在 Window 中核对 Run Busy 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the run busy scenario in Window within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="operation">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 RunBusyAsync 的处理结果。 / Await for the result of run busy.</returns>
        public Task<DfuiDialogStatus> RunBusyAsync(DfuiBusyRequest request, Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default)
        { BusyCalls++; return Busy(operation, cancellationToken); }
        /// <summary>
        /// 在 Window 中核对 Show 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the show scenario in Window within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 ShowAsync 的处理结果。 / Await for the result of show.</returns>
        /// <exception cref="NotSupportedException">当前状态无法完成 ShowAsync 所要求的操作。 / The current state prevents completion of show async.</exception>
        public Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose() { }
    }
    private sealed class Exporter(Func<string, DfuiDiagnosticsContext?, bool, CancellationToken, Task<DfuiDiagnosticsBundleResult>> export) : IDfuiDiagnosticsBundleService
    {
        /// <summary>
        /// 在 Exporter 中核对 Export 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the export scenario in Exporter within the supplied test conditions.</para>
        /// </summary>
        /// <param name="destinationPath">传给 ExportAsync 的 string 输入。 / string input to ExportAsync.</param>
        /// <param name="context">限定本次处理范围的上下文。省略时为 <c>null</c>。 / Context delimiting this invocation. Defaults to <c>null</c>.</param>
        /// <param name="overwrite">传给 ExportAsync 的 bool 输入。省略时为 <c>false</c>。 / bool input to ExportAsync. Defaults to <c>false</c>.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 ExportAsync 的处理结果。 / Await for the result of export.</returns>
        public Task<DfuiDiagnosticsBundleResult> ExportAsync(string destinationPath, DfuiDiagnosticsContext? context = null, bool overwrite = false, CancellationToken cancellationToken = default)
            => export(destinationPath, context, overwrite, cancellationToken);
    }
    private sealed class WarningSource : IDfuiDiagnosticsSource
    {
        /// <summary>
        /// 供 WarningSource 呈现 Name，不作为持久化标识。
        /// <para>Presentation text for WarningSource name. Do not use it as a persisted key.</para>
        /// </summary>
        public string Name => "warning-fixture";
        /// <summary>
        /// 在 WarningSource 中核对 Capture 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the capture scenario in WarningSource within the supplied test conditions.</para>
        /// </summary>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 CaptureAsync 的处理结果。 / Await for the result of capture.</returns>
        /// <exception cref="InvalidOperationException">当前状态无法完成 CaptureAsync 所要求的操作。 / The current state prevents completion of capture async.</exception>
        public Task<JsonElement> CaptureAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException("Fixture unavailable");
    }
}
