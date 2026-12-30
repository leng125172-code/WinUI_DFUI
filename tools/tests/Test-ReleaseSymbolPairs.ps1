# ============================================================================
# 文件名称 / File Name   : Test-ReleaseSymbolPairs.ps1
# 项目/模块 / Module      : WinUI.DFUI 发行包 / Release packages
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-30
# 修改记录 / History     : 2026-12-30 Codex 复用两个存储包交叉核验 / Cross-check both storage packages
# 功能说明 / Description : 防止同名、同版本 DLL 配上另一种存储实现的调试符号。
#                          Reject debugging symbols from a different storage implementation with the same assembly name.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2026-12-30
# 核心职责 / Core Duty   : 直接读本批包，先验正例，再交换符号做反例。
#                          Check each real pair before exchanging the two symbol files as negative controls.
# 关键约束 / Constraints : 只读已核对包，路径错误或归档损坏必须使测试失败。
#                          Read verified packages only. Path and archive errors must fail the test.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
<#
.SYNOPSIS
验证同名程序集的符号配对。 / Check symbol pairing for two assemblies with the same file name.
.PARAMETER FeedDirectory
同批次框架包和符号包所在目录。 / Directory holding the libraries and symbols for this build.
.PARAMETER PackageVersion
两个存储包共同的包版本。 / Package version shared by both storage variants.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$FeedDirectory,
    [Parameter(Mandatory)][string]$PackageVersion
)
$ErrorActionPreference = 'Stop'
Add-Type -LiteralPath (Join-Path $PSScriptRoot '../ReleaseSymbolIdentity.cs')
$names = 'WinUI.DFUI.Storage.Sqlite', 'WinUI.DFUI.Storage.Sqlite.SqlCipher'
$feed = (Resolve-Path -LiteralPath $FeedDirectory).Path
foreach ($index in 0, 1) {
    $symbols = Join-Path $feed "$($names[$index]).$PackageVersion.snupkg"
    $archive = [IO.Compression.ZipFile]::OpenRead($symbols)
    try {
        $entries = @($archive.Entries | Where-Object { $_.Name -ceq 'WinUI.DFUI.Storage.Sqlite.pdb' })
        if ($entries.Count -ne 1) { throw "Expected a single storage PDB in $symbols" }
        $matching = Join-Path $feed "$($names[$index]).$PackageVersion.nupkg"
        $alternate = Join-Path $feed "$($names[1 - $index]).$PackageVersion.nupkg"
        [WinUI.DFUI.Tools.ReleaseSymbolIdentity]::Verify($matching, $entries[0])
        # [AI-Note] 只接受确切的身份不匹配，读取失败不能当成拒绝反例。
        # [AI-Note] Only an identity mismatch counts. A read failure cannot prove the check ran.
        try {
            [WinUI.DFUI.Tools.ReleaseSymbolIdentity]::Verify($alternate, $entries[0])
            throw 'Unexpected acceptance of the other storage variant.'
        }
        catch {
            $failure = $_.Exception.GetBaseException()
            if ($failure -isnot [IO.InvalidDataException] -or $failure.Message -cne 'Portable CodeView identity mismatch.') {
                throw
            }
        }
        Write-Output "Matched $($names[$index]) and rejected $($names[1 - $index])."
    }
    finally { $archive.Dispose() }
}
