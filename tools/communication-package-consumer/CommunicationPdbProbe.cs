// ============================================================================
// 文件名称 / File Name   : CommunicationPdbProbe.cs
// 项目/模块 / Module      : communication-package-consumer
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 执行 CommunicationPdbProbe 对应的工程核验。
//                          Runs the project checks defined by CommunicationPdbProbe.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 按指定输入核对执行结果，并向调用方报告差异。
//                          Evaluate results against the supplied inputs and report discrepancies.
// 关键约束 / Constraints : 仅对当前输入与运行环境作结论，错误不得被当作成功。
//                          Scope results to the supplied inputs and environment. Propagate failures.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Reflection.Metadata;
using System.Runtime.InteropServices;
using System.Text.Json;

internal static class CommunicationPdbProbe
{
    private sealed record PackageInput(string Id, string PdbPath, Dictionary<string, string> SourceChecksums);
    private sealed record Input(string SourceCommit, PackageInput[] Packages);
    private sealed record PackageResult(string Id, int TrackedDocuments, int GeneratedDocuments, string? Failure);

    /// <summary>
    /// 在 CommunicationPdbProbe 中执行 Run，等待 ReadAllTextAsync 返回后再继续后续处理。
    /// <para>Coordinates run in CommunicationPdbProbe, awaiting ReadAllTextAsync before continuing.</para>
    /// </summary>
    /// <param name="architecture">传给 InvalidOperationException 的 string 输入。 / string input to InvalidOperationException.</param>
    /// <param name="manifestPath">传给 ReadAllTextAsync 的 string 输入。 / string input to ReadAllTextAsync.</param>
    /// <param name="reportPath">传给 WriteAllTextAsync 的 string 输入。 / string input to WriteAllTextAsync.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>!RuntimeInformation.ProcessArchitecture.ToString().Equals(architecture, StringComparison.OrdinalIgnoreCase)</c>。 / Rejected when a guard holds, including <c>!RuntimeInformation.ProcessArchitecture.ToString().Equals(architecture, StringComparison.OrdinalIgnoreCase)</c>.</exception>
    public static async Task RunAsync(string architecture, string manifestPath, string reportPath)
    {
        if (!RuntimeInformation.ProcessArchitecture.ToString().Equals(architecture, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Wrong native PDB inspector process architecture.");
        var input = JsonSerializer.Deserialize<Input>(await File.ReadAllTextAsync(manifestPath)) ?? throw new InvalidOperationException("Missing PDB inputs.");
        var results = new List<PackageResult>();
        foreach (var package in input.Packages)
        {
            var tracked = 0; var generated = 0; string? failure = null;
            try
            {
                using var file = File.OpenRead(package.PdbPath);
                using var provider = MetadataReaderProvider.FromPortablePdbStream(file);
                var reader = provider.GetMetadataReader();
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var handle in reader.Documents)
                {
                    var document = reader.GetDocument(handle); var name = reader.GetString(document.Name);
                    if (!seen.Add(name)) { failure = "DuplicateDocument"; break; }
                    if (package.SourceChecksums.TryGetValue(name, out var expected))
                    {
                        var algorithm = reader.GetGuid(document.HashAlgorithm);
                        var actual = Convert.ToHexString(reader.GetBlobBytes(document.Hash)).ToLowerInvariant();
                        if (algorithm != new Guid("8829d00f-11b8-4213-878b-770e8597ac16") || actual != expected)
                        { failure = "CommittedSourceChecksumMismatch"; break; }
                        tracked++;
                    }
                    else
                    {
                        // SDK-produced, untracked compiler inputs have no corresponding Git blob.
                        var fileName = name.Split('/').Last();
                        var allowed = new[] { package.Id + ".GlobalUsings.g.cs", package.Id + ".AssemblyInfo.cs", ".NETCoreApp,Version=v10.0.AssemblyAttributes.cs" };
                        if (!name.StartsWith("/_", StringComparison.Ordinal) || !name.Contains("/obj/" + package.Id + "/", StringComparison.Ordinal) || !allowed.Contains(fileName, StringComparer.Ordinal))
                        { failure = "UnexpectedDocument"; break; }
                        generated++;
                    }
                }
                if (tracked == 0 || tracked != package.SourceChecksums.Count) failure ??= "IncompleteTrackedDocuments";
            }
            catch (Exception error) { failure = error.GetType().Name; }
            results.Add(new(package.Id, tracked, generated, failure));
        }
        var pass = results.Count == 4 && results.Select(p => p.Id).Distinct().Count() == 4 && results.All(p => p.Failure is null);
        await File.WriteAllTextAsync(reportPath, JsonSerializer.Serialize(new
        {
            Result = pass ? "PASS" : "FAIL", SourceCommit = input.SourceCommit,
            ProcessArchitecture = RuntimeInformation.ProcessArchitecture.ToString(), Packages = results
        }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine((pass ? "PASS" : "FAIL") + "_COMMUNICATION_PDB_SOURCE_CHECKSUMS");
        if (!pass) Environment.ExitCode = 1;
    }
}
