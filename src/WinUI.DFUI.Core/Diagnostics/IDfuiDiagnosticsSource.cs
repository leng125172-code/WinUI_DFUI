using System.Text.Json;

namespace WinUI.DFUI.Diagnostics;

/// <summary>Optional support summary. Runs off the UI thread; return only vetted, non-sensitive
/// diagnostic fields, never credentials, raw records, connection strings or absolute paths.
/// Implementations must be thread-safe, cooperate with cancellation and limit JSON to 1 MiB.
/// An optional status field can report collected, disabled, not_started, partial or unavailable.</summary>
public interface IDfuiDiagnosticsSource
{
    /// <summary>Unique archive section identifier containing ASCII letters, digits, hyphens or underscores.</summary>
    string Name { get; }
    Task<JsonElement> CaptureAsync(CancellationToken cancellationToken = default);
}
