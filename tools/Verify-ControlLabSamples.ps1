[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $SnippetsFile,
    [Parameter(Mandatory)][string] $ConsumerProject,
    [Parameter(Mandatory)][string] $OutputDirectory,
    [Parameter(Mandatory)][string] $FeedDirectory,
    [string] $DotnetPath = 'dotnet',
    [ValidateSet('x64','ARM64')][string] $Platform = 'x64',
    [string] $DependencySource,
    [string] $FallbackDirectory,
    [AllowEmptyString()][string] $WindowsSdkPackageVersionOverride = '10.0.26100.57'
)
$ErrorActionPreference = 'Stop'
$SnippetsFile = (Resolve-Path -LiteralPath $SnippetsFile).Path
$ConsumerProject = (Resolve-Path -LiteralPath $ConsumerProject).Path
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $OutputDirectory) { throw 'Use a new output directory for each verification.' }
$snippets = Get-Content -LiteralPath $SnippetsFile -Raw -Encoding UTF8 | ConvertFrom-Json
if ($snippets.Count -ne 73) { throw "Expected 73 exported control states, found $($snippets.Count)." }
$identities = @($snippets | ForEach-Object { $_.Id + '/' + $_.State })
if (@($identities | Select-Object -Unique).Count -ne $snippets.Count) { throw 'Duplicate exported identity.' }
$generated = Join-Path $OutputDirectory 'generated'
New-Item -ItemType Directory -Path $generated -Force | Out-Null
$utf8 = [Text.UTF8Encoding]::new($false)
$files = @()
foreach ($snippet in $snippets) {
    if ($snippet.Id -notmatch '^[a-z-]+$' -or $snippet.State -notmatch '^[A-Za-z]+$') { throw 'Unexpected sample identity.' }
    if ([string]::IsNullOrWhiteSpace($snippet.CSharp) -or -not $snippet.CSharp.Contains($snippet.Xaml)) { throw 'Exported source omits displayed markup.' }
    $lines = $snippet.CSharp -split '\r\n|\r|\n'
    $imports = @('using System;', 'using System.Threading.Tasks;', 'using Microsoft.UI.Xaml;')
    $start = 0
    while ($start -lt $lines.Length -and ($lines[$start].StartsWith('using ') -or [string]::IsNullOrWhiteSpace($lines[$start]))) {
        if ($lines[$start].StartsWith('using ')) { $imports += $lines[$start] }
        $start++
    }
    $name = ($snippet.Id + '_' + $snippet.State).Replace('-', '_')
    $body = ($lines[$start..($lines.Length - 1)] -join "`n")
    # The wrapper supplies only the documented application context. Sample code stays unchanged.
    $source = "#nullable enable`n" + (($imports | Select-Object -Unique) -join "`n") + "`n" +
        "namespace WinUI.DFUI.PackageSmoke.CompiledSamples;`ninternal static class Sample_$name`n{`n" +
        "public static async Task<FrameworkElement> Build(IServiceProvider services, FrameworkElement windowRoot)`n{`n" +
        "await Task.CompletedTask.ConfigureAwait(true);`n" + $body + "`nreturn sample;`n}`n}`n"
    $path = Join-Path $generated ($name + '.cs')
    [IO.File]::WriteAllText($path, $source, $utf8)
    $files += @{ Id = $snippet.Id; State = $snippet.State; Path = $path; Sha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
}
$arguments = @('build', $ConsumerProject, '-c', 'Release', "-p:Platform=$Platform", '-p:SmokeControls=true', '-p:SmokeDiagnostics=true', '-p:SmokeSqlite=true',
    "-p:DfuiLabSnippetsDirectory=$generated", "-p:RestoreAdditionalProjectSources=$FeedDirectory", "-p:WindowsSdkPackageVersion=$WindowsSdkPackageVersionOverride", '-p:NuGetAudit=false', '-nr:false', '-v:m', '-warnaserror')
if ($DependencySource) { $arguments += "-p:RestoreSources=$DependencySource" }
if ($FallbackDirectory) { $arguments += "-p:RestoreFallbackFolders=$FallbackDirectory" }
& $DotnetPath @arguments *> (Join-Path $OutputDirectory 'build.log')
$buildExit = $LASTEXITCODE
@{ Result = $(if ($buildExit -eq 0) { 'PASS' } else { 'FAIL' }); Samples = $files.Count; Platform = $Platform;
    InputSha256 = (Get-FileHash -LiteralPath $SnippetsFile -Algorithm SHA256).Hash.ToLowerInvariant(); BuildExitCode = $buildExit; Files = $files } |
    ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $OutputDirectory 'result.json') -Encoding UTF8
Get-Content -LiteralPath (Join-Path $OutputDirectory 'build.log') -Tail 20
if ($buildExit -ne 0) { throw "Copied C# sample compilation failed ($buildExit)." }
Write-Output "PASS: $($files.Count) exported C# samples compiled against real NuGet packages ($Platform)."
