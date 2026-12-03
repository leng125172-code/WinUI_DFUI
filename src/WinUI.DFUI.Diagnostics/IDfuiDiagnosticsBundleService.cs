using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Diagnostics;

public sealed class DfuiDiagnosticsBundleOptions
{
    public int MaximumLogFiles { get; set; } = 7;
    public int MaximumLogFileBytes { get; set; } = 2 * 1024 * 1024;
    public int MaximumTotalLogBytes { get; set; } = 8 * 1024 * 1024;
    public int MaximumLogRecords { get; set; } = 10_000;
    /// <summary>Optional host scrubber for message/exception text. Without one only structured
    /// metadata is exported. Must be thread-safe, must not capture UI objects or return secrets.</summary>
    public Func<string, string>? LogTextRedactor { get; set; }
}

/// <summary>Capture these optional window values on the owning UI thread before export.</summary>
public sealed class DfuiDiagnosticsContext
{
    public double? RasterizationScale { get; init; }
    public bool? IsHighContrast { get; init; }
}

public sealed class DfuiDiagnosticsBundleResult
{
    internal DfuiDiagnosticsBundleResult(string filePath, int entryCount, long sizeBytes, string[] warnings)
    { FilePath = filePath; EntryCount = entryCount; SizeBytes = sizeBytes; Warnings = Array.AsReadOnly(warnings); }
    public string FilePath { get; }
    public int EntryCount { get; }
    public long SizeBytes { get; }
    public IReadOnlyList<string> Warnings { get; }
}

/// <summary>Exports a bounded local support ZIP on a worker thread. Cancellation/failure removes
/// its temporary file and leaves an existing destination unchanged. No database files are copied.</summary>
public interface IDfuiDiagnosticsBundleService
{
    Task<DfuiDiagnosticsBundleResult> ExportAsync(string destinationPath, DfuiDiagnosticsContext? context = null,
        bool overwrite = false, CancellationToken cancellationToken = default);
}

public static class DfuiDiagnosticsRegistration
{
    public static IServiceCollection AddDfuiDiagnosticsBundles(this IServiceCollection services,
        Action<DfuiDiagnosticsBundleOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddWinUiDfui();
        services.AddOptions<DfuiDiagnosticsBundleOptions>();
        if (configure is not null) services.Configure(configure);
        services.TryAddSingleton<IDfuiDiagnosticsBundleService, DfuiDiagnosticsBundleService>();
        return services;
    }
}
