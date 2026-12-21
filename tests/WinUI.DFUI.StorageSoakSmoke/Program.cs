// ============================================================================
// 文件名称 / File Name   : Program.cs
// 项目/模块 / Module      : WinUI.DFUI.StorageSoakSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 WinUI.DFUI.StorageSoakSmoke 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for WinUI.DFUI.StorageSoakSmoke.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对存储初始化与保留策略。
//                          Checks storage initialization and retention using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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
