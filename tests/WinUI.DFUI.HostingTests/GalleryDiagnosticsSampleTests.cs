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

[TestClass]
public sealed class GalleryDiagnosticsSampleTests
{
    private string _directory = null!;
    [TestInitialize] public void Initialize() => _directory = Path.Combine(Path.GetTempPath(), "dfui-gallery-export-" + Guid.NewGuid().ToString("N"));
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

    [TestMethod]
    public async Task AcceptedWithoutAServiceReceiptIsAnError()
    {
        using var window = Accepted();
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => GalleryDiagnosticsSample.ExportAsync(window,
            new Exporter((_, _, _, _) => Task.FromResult<DfuiDiagnosticsBundleResult>(null!)), Context, "Title", "Message", default));
    }

    private sealed class Window(DfuiFilePickerResult picked) : IDfuiDialogWindow
    {
        public string WindowId => "gallery-export-fixture";
        public int BusyCalls { get; private set; }
        public DfuiFilePickerRequest? Request { get; private set; }
        public Func<Func<CancellationToken, Task>, CancellationToken, Task<DfuiDialogStatus>> Busy { get; set; }
            = async (work, token) => { await work(token); return DfuiDialogStatus.Accepted; };
        public Task<DfuiFilePickerResult> PickAsync(DfuiFilePickerRequest request, CancellationToken cancellationToken = default)
        { Request = request; return Task.FromResult(picked); }
        public Task<DfuiDialogStatus> RunBusyAsync(DfuiBusyRequest request, Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default)
        { BusyCalls++; return Busy(operation, cancellationToken); }
        public Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Dispose() { }
    }
    private sealed class Exporter(Func<string, DfuiDiagnosticsContext?, bool, CancellationToken, Task<DfuiDiagnosticsBundleResult>> export) : IDfuiDiagnosticsBundleService
    {
        public Task<DfuiDiagnosticsBundleResult> ExportAsync(string destinationPath, DfuiDiagnosticsContext? context = null, bool overwrite = false, CancellationToken cancellationToken = default)
            => export(destinationPath, context, overwrite, cancellationToken);
    }
    private sealed class WarningSource : IDfuiDiagnosticsSource
    {
        public string Name => "warning-fixture";
        public Task<JsonElement> CaptureAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException("Fixture unavailable");
    }
}
