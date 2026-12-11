[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$FeedDirectory,
    [Parameter(Mandatory)][string]$PackageVersion,
    [string]$ExpectedRepositoryCommit,
    [switch]$RequireShippedApi
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$feed = (Resolve-Path -LiteralPath $FeedDirectory).Path
foreach ($reportName in 'SHA256SUMS.txt', 'package-verification.json') {
    $reportPath = Join-Path $feed $reportName
    if (Test-Path -LiteralPath $reportPath) { Remove-Item -LiteralPath $reportPath }
}
$source = Split-Path -Parent $PSScriptRoot
$libraries = @('WinUI.DFUI.Core', 'WinUI.DFUI.Controls', 'WinUI.DFUI.Storage.Sqlite', 'WinUI.DFUI.Storage.Sqlite.SqlCipher', 'WinUI.DFUI.Diagnostics')
$ids = $libraries + @('WinUI.DFUI.Fonts.NotoSansSC', 'WinUI.DFUI.Templates')
[string[]]$expected = @($ids | ForEach-Object { "$_.${PackageVersion}.nupkg" }) + @($libraries | ForEach-Object { "$_.${PackageVersion}.snupkg" })
[Array]::Sort($expected, [StringComparer]::Ordinal)
[string[]]$actual = @(Get-ChildItem -LiteralPath $feed -File | Where-Object { $_.Extension -in '.nupkg', '.snupkg' } | ForEach-Object { $_.Name })
[Array]::Sort($actual, [StringComparer]::Ordinal)
if ($actual.Length -ne $expected.Length -or [string]::Join("`n", $actual) -cne [string]::Join("`n", $expected)) {
    throw 'Expected exactly seven NuGet packages and five matching symbol packages.'
}

if ($RequireShippedApi) { foreach ($project in 'Core', 'Controls', 'Storage.Sqlite', 'Diagnostics') {
    $unshipped = @(Get-Content "$source/src/WinUI.DFUI.$project/PublicAPI.Unshipped.txt" | Where-Object { $_.Trim() })
    $shipped = @(Get-Content "$source/src/WinUI.DFUI.$project/PublicAPI.Shipped.txt" | Where-Object { $_.Trim() })
    if ($unshipped.Count -ne 1 -or $unshipped[0] -cne '#nullable enable' -or $shipped.Count -le 1 -or $shipped[0] -cne '#nullable enable') {
        throw "The $project API baseline has not been promoted."
    }
} }

$files = @()
$checksums = @()
foreach ($name in $expected) {
    $path = Join-Path $feed $name
    $archive = [IO.Compression.ZipFile]::OpenRead($path)
    try {
        $specifications = @($archive.Entries | Where-Object { $_.FullName.EndsWith('.nuspec', [StringComparison]::Ordinal) })
        if ($specifications.Count -ne 1) { throw "Expected one NuGet manifest: $name" }
        $reader = [IO.StreamReader]::new($specifications[0].Open())
        try { [xml]$specification = $reader.ReadToEnd() }
        finally { $reader.Dispose() }
        $metadata = $specification.SelectSingleNode("/*[local-name()='package']/*[local-name()='metadata']")
        $id = $metadata.SelectSingleNode("*[local-name()='id']").InnerText
        $version = $metadata.SelectSingleNode("*[local-name()='version']").InnerText
        if ($id -cnotin $ids -or $version -cne $PackageVersion -or $name -cne "$id.$version$([IO.Path]::GetExtension($name))") {
            throw "Package identity or version differs from its release file name: $name"
        }
        $license = $metadata.SelectSingleNode("*[local-name()='license']")
        if ($name.EndsWith('.nupkg', [StringComparison]::Ordinal)) {
        if ($id -eq 'WinUI.DFUI.Fonts.NotoSansSC') {
            if ($license.type -cne 'file' -or $license.InnerText -cne 'assets/NotoSansSC-OFL.txt' -or !$archive.GetEntry($license.InnerText)) {
                throw 'The font package must retain its packaged OFL license.'
            }
        }
        elseif ($license.type -cne 'expression' -or $license.InnerText -cne 'MIT') {
            throw "Unexpected license in $name"
        }
        else {
            $notice = $archive.GetEntry('LICENSE')
            if (!$notice) { throw "MIT license notice missing from $name" }
            $stream = $notice.Open()
            $buffer = [IO.MemoryStream]::new()
            try { $stream.CopyTo($buffer) }
            finally { $stream.Dispose() }
            $actualLicenseHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($buffer.ToArray()))
            $buffer.Dispose()
            $expectedLicenseHash = (Get-FileHash -LiteralPath (Join-Path $source 'LICENSE') -Algorithm SHA256).Hash
            if ($actualLicenseHash -cne $expectedLicenseHash) { throw "MIT license notice differs in $name" }
        }
        }
        if ($ExpectedRepositoryCommit) {
            $repository = $metadata.SelectSingleNode("*[local-name()='repository']")
            if (!$repository -or $repository.commit -cne $ExpectedRepositoryCommit) { throw "Repository commit differs in $name" }
        }
        $dfuiDependencies = @($metadata.SelectNodes("*[local-name()='dependencies']//*[local-name()='dependency']") | Where-Object { $_.id -clike 'WinUI.DFUI.*' })
        $needsCore = $id -in @('WinUI.DFUI.Controls', 'WinUI.DFUI.Storage.Sqlite', 'WinUI.DFUI.Storage.Sqlite.SqlCipher', 'WinUI.DFUI.Diagnostics')
        if (($needsCore -and ($dfuiDependencies.Count -ne 1 -or $dfuiDependencies[0].id -cne 'WinUI.DFUI.Core')) -or
            (!$needsCore -and $dfuiDependencies.Count -ne 0)) { throw "Unexpected DFUI dependency set in $name" }
        foreach ($dependency in $dfuiDependencies) {
            $constraint = $dependency.version -replace '\s', ''
            if ($constraint -cnotin @($PackageVersion, "[$PackageVersion,)", "[$PackageVersion]")) {
                throw "A DFUI dependency has a different or excluding version range in $name"
            }
        }
        if ($name.EndsWith('.snupkg', [StringComparison]::Ordinal)) {
            $pdb = @($archive.Entries | Where-Object { $_.FullName.EndsWith('.pdb', [StringComparison]::Ordinal) })
            $assembly = if ($id -ceq 'WinUI.DFUI.Storage.Sqlite.SqlCipher') { 'WinUI.DFUI.Storage.Sqlite' } else { $id }
            if ($pdb.Count -ne 1 -or !$pdb[0].FullName.EndsWith("/$assembly.pdb", [StringComparison]::Ordinal)) {
                throw "Expected the matching portable PDB in $name"
            }
            $reader = [IO.BinaryReader]::new($pdb[0].Open())
            try { if ([Text.Encoding]::ASCII.GetString($reader.ReadBytes(4)) -cne 'BSJB') { throw "Invalid portable PDB in $name" } }
            finally { $reader.Dispose() }
        }
    }
    finally { $archive.Dispose() }
    $digest = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
    $files += [ordered]@{ name = $name; sha256 = $digest; bytes = (Get-Item -LiteralPath $path).Length }
    $checksums += "$digest  $name"
}
[IO.File]::WriteAllText((Join-Path $feed 'SHA256SUMS.txt'), ([string]::Join("`n", $checksums) + "`n"), [Text.UTF8Encoding]::new($false))
$report = [ordered]@{ Result = 'PASS'; Version = $PackageVersion; NuGetPackages = 7; SymbolPackages = 5; RepositoryCommit = $ExpectedRepositoryCommit; RepositoryCommitVerified = [bool]$ExpectedRepositoryCommit; ApiPromotionVerified = [bool]$RequireShippedApi; Files = $files }
$report | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $feed 'package-verification.json') -Encoding utf8
Write-Output "PASS release packages: version=$PackageVersion; nuget=7; symbols=5; hashes=12"
