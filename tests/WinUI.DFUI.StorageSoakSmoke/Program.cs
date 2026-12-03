using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using WinUI.DFUI.Soak;

Console.WriteLine($"DFUI runtime OS={RuntimeInformation.OSArchitecture} Process={RuntimeInformation.ProcessArchitecture} RID={RuntimeInformation.RuntimeIdentifier}");
if (args.Contains("--require-native-arm64", StringComparer.Ordinal) &&
    (!OperatingSystem.IsWindows() || RuntimeInformation.OSArchitecture != Architecture.Arm64 || RuntimeInformation.ProcessArchitecture != Architecture.Arm64)) return 2;
int option = Array.IndexOf(args, "--results");
string output = option >= 0 && option + 1 < args.Length ? Path.GetFullPath(args[option + 1]) : Path.Combine(AppContext.BaseDirectory, "results");
Directory.CreateDirectory(output);
string directory = Path.Combine(output, "data-" + Guid.NewGuid().ToString("N"));
try
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
    var result = await SqliteRetentionSoak.RunAsync(directory, timeout.Token).ConfigureAwait(false);
    await File.WriteAllTextAsync(Path.Combine(output, "result.json"), JsonSerializer.Serialize(result)).ConfigureAwait(false);
    Console.WriteLine($"PASS storage soak package: rounds={result.Rounds}; telemetry={result.TelemetryWritten}; audit={result.AuditRows}; retainedTelemetry={result.RetainedTelemetry}; dropped={result.DroppedTelemetry}");
    return 0;
}
finally { SqliteConnection.ClearAllPools(); if (Directory.Exists(directory)) Directory.Delete(directory, true); }
