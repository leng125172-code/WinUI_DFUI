using System.Reflection.Metadata;
using System.Runtime.InteropServices;
using System.Text.Json;

internal static class CommunicationPdbProbe
{
    private sealed record PackageInput(string Id, string PdbPath, Dictionary<string, string> SourceChecksums);
    private sealed record Input(string SourceCommit, PackageInput[] Packages);
    private sealed record PackageResult(string Id, int TrackedDocuments, int GeneratedDocuments, string? Failure);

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
