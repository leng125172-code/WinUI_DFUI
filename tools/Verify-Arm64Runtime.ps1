# ============================================================================
# 文件名称 / File Name   : Verify-Arm64Runtime.ps1
# 项目/模块 / Module      : tools
# 创建人员 / Author      : leng125172-code
# 创建时间 / Created     : 2026-12-01
# 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 执行 Verify-Arm64Runtime.ps1 对应的工程核验。
#                          Runs the project checks defined by Verify-Arm64Runtime.ps1.
# ----------------------------------------------------------------------------
# AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
# 核心职责 / Core Duty   : 按指定输入核对执行结果，并向调用方报告差异。
#                          Evaluate results against the supplied inputs and report discrepancies.
# 关键约束 / Constraints : 仅对当前输入与运行环境作结论，错误不得被当作成功。
#                          Scope results to the supplied inputs and environment. Propagate failures.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================

<#
.SYNOPSIS
执行 Verify-Arm64Runtime.ps1 对应的工程核验。 / Runs the project checks defined by Verify-Arm64Runtime.ps1.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER ProbeDirectory
本次核验使用的 ProbeDirectory，按声明类型传入。 / Supply ProbeDirectory using its declared parameter type.
.PARAMETER OutputDirectory
本次核验使用的 OutputDirectory，按声明类型传入。 / Supply OutputDirectory using its declared parameter type.
.PARAMETER MinimumExpectedTests
本次核验使用的 MinimumExpectedTests，按声明类型传入。 / Supply MinimumExpectedTests using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ProbeDirectory,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [Parameter(Mandatory)][ValidateRange(1, [int]::MaxValue)][int]$MinimumExpectedTests
)

$ErrorActionPreference = 'Stop'

<#
.SYNOPSIS
Assert-Arm64Image  核对前置条件，失败时终止当前检查。 / Checks a precondition and stops verification on failure.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Path
本次核验使用的 Path，按声明类型传入。 / Supply Path using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Assert-Arm64Image([string]$Path) {
    $reader = [IO.BinaryReader]::new([IO.File]::OpenRead($Path))
    try {
        if ($reader.ReadUInt16() -ne 0x5A4D) {
            throw "Expected a Windows PE image: $Path"
        }
        $reader.BaseStream.Position = 0x3C
        $header = $reader.ReadInt32()
        if ($header -lt 0x40 -or $header -gt $reader.BaseStream.Length - 6) {
            throw "Invalid Windows PE header: $Path"
        }
        $reader.BaseStream.Position = $header
        if ($reader.ReadUInt32() -ne 0x4550 -or $reader.ReadUInt16() -ne 0xAA64) {
            throw "Expected an ARM64 Windows PE image: $Path"
        }
    }
    finally {
        $reader.Dispose()
    }
}

$root = (Resolve-Path -LiteralPath $ProbeDirectory).Path
$hosting = Join-Path $root 'arm64-hosting/WinUI.DFUI.HostingTests.exe'
$plainDriver = Join-Path $root 'arm64-hosting/e_sqlite3.dll'
$sqlCipher = Join-Path $root 'arm64-sqlcipher/WinUI.DFUI.SqlCipherSmoke.exe'
$encryptedDriver = Join-Path $root 'arm64-sqlcipher/e_sqlcipher.dll'
$runtimeTasks = Join-Path $root 'arm64-runtime-tasks/WinUI.DFUI.RuntimeTaskSmoke.exe'
$storageSoak = Join-Path $root 'arm64-storage-soak/WinUI.DFUI.StorageSoakSmoke.exe'
foreach ($image in $hosting, $plainDriver, $sqlCipher, $encryptedDriver, $runtimeTasks, $storageSoak) {
    Assert-Arm64Image $image
}
$templateRoot = Join-Path $root 'arm64-template'
$templateReport = Get-Content "$templateRoot/verification.json" -Raw | ConvertFrom-Json
if ($templateReport.Result -ne 'PASS' -or $templateReport.Platform -ne 'ARM64' -or
    $templateReport.IndependentProjectCount -ne 10 -or $templateReport.CommunicationProjectCount -ne 2 -or
    $templateReport.CommunicationVersionOverride -ne $true -or $templateReport.LocalMappedFeeds -ne $true -or
    $templateReport.FreshPackageCaches -ne $true -or ($templateReport.Templates -join ',') -ne 'dfui-app,dfui-workbench' -or
    @($templateReport.Variants | Where-Object Communication).Count -ne 2) {
    throw 'The generated ARM64 template applications, including the opt-in communication consumers, were not built successfully.'
}
$templateImages = @()
foreach ($variant in $templateReport.Variants) {
    $exe = "$templateRoot/images/$($variant.Variant).exe"
    $dll = "$templateRoot/images/$($variant.Variant).dll"
    Assert-Arm64Image $exe
    Assert-Arm64Image $dll
    $digest = (Get-FileHash $dll -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($digest -ne $variant.AssemblySHA256) { throw 'Generated ARM64 application changed after build.' }
    $templateImages += [ordered]@{ variant=$variant.Variant; appHostSha256=(Get-FileHash $exe -Algorithm SHA256).Hash.ToLowerInvariant(); assemblySha256=$digest }
}
if (![System.Runtime.InteropServices.RuntimeInformation]::IsOSPlatform([System.Runtime.InteropServices.OSPlatform]::Windows) -or
    [System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture -ne [System.Runtime.InteropServices.Architecture]::Arm64) {
    throw 'The native runtime checks require Windows ARM64.'
}

$output = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $output -Force | Out-Null
$taskLog = Join-Path $output 'runtime-tasks.log'
$taskError = Join-Path $output 'runtime-tasks.stderr.log'
$taskProcess = Start-Process -FilePath $runtimeTasks -ArgumentList '--require-native-arm64' -Wait -PassThru -NoNewWindow `
    -RedirectStandardOutput $taskLog -RedirectStandardError $taskError
if ($taskProcess.ExitCode -ne 0 -or
    [IO.File]::ReadAllLines($taskLog) -cnotcontains 'DFUI runtime OS=Arm64 Process=Arm64 RID=win-arm64' -or
    !([IO.File]::ReadAllLines($taskLog) -clike 'PASS runtime task package:*') -or
    !([IO.File]::ReadAllLines($taskLog) -clike 'PASS notification soak package: accepted=10240;*retainedPayloads=0')) {
    throw "The native runtime task package consumer failed. $(Get-Content $taskError -Raw)"
}
Get-Content -LiteralPath $taskLog
$storageLog = Join-Path $output 'storage-soak.log'
$storageError = Join-Path $output 'storage-soak.stderr.log'
$storageResults = Join-Path $output 'storage-soak-results'
$storageProcess = Start-Process -FilePath $storageSoak -ArgumentList "--require-native-arm64 --results `"$storageResults`"" -Wait -PassThru -NoNewWindow `
    -RedirectStandardOutput $storageLog -RedirectStandardError $storageError
if ($storageProcess.ExitCode -ne 0 -or
    [IO.File]::ReadAllLines($storageLog) -cnotcontains 'DFUI runtime OS=Arm64 Process=Arm64 RID=win-arm64' -or
    !([IO.File]::ReadAllLines($storageLog) -clike 'PASS storage soak package: rounds=12; telemetry=49440; audit=192; retainedTelemetry=1; dropped=0')) {
    throw "The native sustained storage consumer failed. $(Get-Content $storageError -Raw)"
}
Copy-Item "$storageResults/result.json" (Join-Path $output 'storage-soak.json')
Get-Content -LiteralPath $storageLog
$sqlLog = Join-Path $output 'sqlcipher.log'
$sqlError = Join-Path $output 'sqlcipher.stderr.log'
$sqlProcess = Start-Process -FilePath $sqlCipher -ArgumentList '--require-native-arm64' -Wait -PassThru -NoNewWindow `
    -RedirectStandardOutput $sqlLog -RedirectStandardError $sqlError
if ($sqlProcess.ExitCode -ne 0) {
    throw "The native SQLCipher executable exited with $($sqlProcess.ExitCode). $(Get-Content $sqlError -Raw)"
}
$outputLines = [IO.File]::ReadAllLines($sqlLog)
if ($outputLines -cnotcontains 'DFUI runtime OS=Arm64 Process=Arm64 RID=win-arm64' -or
    !($outputLines -clike 'PASS SQLCipher *')) {
    throw 'The SQLCipher output did not establish a successful native ARM64 run.'
}
$outputLines | Where-Object { $_ -clike 'DFUI runtime *' -or $_ -clike 'PASS SQLCipher *' }

$trxName = 'hosting-arm64.trx'
$trxPath = Join-Path $output $trxName
$hostingArguments = "--report-trx --report-trx-filename $trxName --results-directory `"$output`" --minimum-expected-tests $MinimumExpectedTests"
$testProcess = Start-Process -FilePath $hosting -ArgumentList $hostingArguments -Wait -PassThru -NoNewWindow `
    -RedirectStandardOutput (Join-Path $output 'hosting.log') -RedirectStandardError (Join-Path $output 'hosting.stderr.log')
if ($testProcess.ExitCode -ne 0) {
    throw "The native hosting tests exited with $($testProcess.ExitCode). See hosting.log and hosting.stderr.log."
}
[xml]$trx = Get-Content -LiteralPath $trxPath -Raw
$counters = $trx.SelectSingleNode("//*[local-name()='ResultSummary']/*[local-name()='Counters']")
if (!$counters -or [int]$counters.passed -lt $MinimumExpectedTests -or [int]$counters.failed -ne 0) {
    throw 'The ARM64 test report did not record the required passing hosting tests.'
}

[ordered]@{
    platform = 'Windows ARM64'
    hostingTestsPassed = [int]$counters.passed
    hostingAppHostSha256 = (Get-FileHash $hosting -Algorithm SHA256).Hash.ToLowerInvariant()
    plaintextProviderSha256 = (Get-FileHash $plainDriver -Algorithm SHA256).Hash.ToLowerInvariant()
    sqlCipherAppHostSha256 = (Get-FileHash $sqlCipher -Algorithm SHA256).Hash.ToLowerInvariant()
    encryptedProviderSha256 = (Get-FileHash $encryptedDriver -Algorithm SHA256).Hash.ToLowerInvariant()
    runtimeTaskAppHostSha256 = (Get-FileHash $runtimeTasks -Algorithm SHA256).Hash.ToLowerInvariant()
    storageSoakAppHostSha256 = (Get-FileHash $storageSoak -Algorithm SHA256).Hash.ToLowerInvariant()
    templateApplications = $templateImages
} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $output 'verification.json') -Encoding utf8
