# ============================================================================
# 文件名称 / File Name   : Verify-ReleasePackages.ps1
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-04
# 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
#                          2026-12-30 Codex 按包核对 Portable PDB 与 DLL 身份 / Match portable PDB and DLL identities per package
# 功能说明 / Description : 执行 Verify-ReleasePackages.ps1 对应的工程核验。
#                          Runs the project checks defined by Verify-ReleasePackages.ps1.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
# 生成时间 / Generated   : 2026-12-04
# 核心职责 / Core Duty   : 按指定输入核对执行结果，并向调用方报告差异。
#                          Evaluate results against the supplied inputs and report discrepancies.
# 关键约束 / Constraints : 仅对当前输入与运行环境作结论，错误不得被当作成功。
#                          Scope results to the supplied inputs and environment. Propagate failures.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================

<#
.SYNOPSIS
执行 Verify-ReleasePackages.ps1 对应的工程核验。 / Runs the project checks defined by Verify-ReleasePackages.ps1.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER FeedDirectory
本次核验使用的 FeedDirectory，按声明类型传入。 / Supply FeedDirectory using its declared parameter type.
.PARAMETER PackageVersion
本次核验使用的 PackageVersion，按声明类型传入。 / Supply PackageVersion using its declared parameter type.
.PARAMETER ExpectedRepositoryCommit
本次核验使用的 ExpectedRepositoryCommit，按声明类型传入。 / Supply ExpectedRepositoryCommit using its declared parameter type.
.PARAMETER RequireShippedApi
本次核验使用的 RequireShippedApi，按声明类型传入。 / Supply RequireShippedApi using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>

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

# [AI-Note] 复用 PowerShell 当前运行时中的元数据读取器，不安装工具或还原包。
# [AI-Note] Use the PowerShell runtime's metadata reader without installing tools or restoring packages.
Add-Type -LiteralPath (Join-Path $PSScriptRoot 'ReleaseSymbolIdentity.cs')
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
            # [AI-Note] 按包文件名选择 DLL 所在包。SQLite 和 SQLCipher 的程序集名称相同。
            # [AI-Note] Select the companion by package filename. SQLite and SQLCipher share an assembly name.
            try { [WinUI.DFUI.Tools.ReleaseSymbolIdentity]::Verify([IO.Path]::ChangeExtension($path, '.nupkg'), $pdb[0]) }
            catch { throw "符号核对失败 / Symbol verification failed for $name. $($_.Exception.GetBaseException().Message)" }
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
