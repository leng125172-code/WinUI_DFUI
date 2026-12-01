[CmdletBinding(DefaultParameterSetName = 'Hosting')]
param(
    [Parameter(Mandatory)][string]$ProbeDirectory,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [Parameter(Mandatory, ParameterSetName = 'Hosting')]
    [ValidateRange(1, [int]::MaxValue)][int]$MinimumExpectedTests,
    [Parameter(Mandatory, ParameterSetName = 'Desktop')][switch]$Desktop
)

$ErrorActionPreference = 'Stop'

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

if (![System.Runtime.InteropServices.RuntimeInformation]::IsOSPlatform([System.Runtime.InteropServices.OSPlatform]::Windows) -or
    [System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture -ne [System.Runtime.InteropServices.Architecture]::Arm64) {
    throw 'The native runtime checks require Windows ARM64.'
}

$root = (Resolve-Path -LiteralPath $ProbeDirectory).Path
$output = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $output -Force | Out-Null
if ($Desktop) {
    $demo = Join-Path $root 'arm64-demo/WinUI.DFUI.Demo.exe'
    $winui = Join-Path $root 'arm64-demo/Microsoft.ui.xaml.dll'
    $sqlite = Join-Path $root 'arm64-demo/e_sqlite3.dll'
    $hashes = [ordered]@{}
    foreach ($image in $demo, $winui, $sqlite) {
        Assert-Arm64Image $image
        $hashes[[IO.Path]::GetFileName($image)] = (Get-FileHash $image -Algorithm SHA256).Hash.ToLowerInvariant()
    }
    Add-Type -AssemblyName System.Windows.Forms
    $session = (Get-Process -Id $PID).SessionId
    $screen = [Windows.Forms.Screen]::PrimaryScreen
    [ordered]@{
        platform = 'Windows ARM64'
        sessionId = $session
        userInteractive = [Environment]::UserInteractive
        screenWidth = $screen.Bounds.Width
        screenHeight = $screen.Bounds.Height
        arm64ImageSha256 = $hashes
    } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $output 'environment.json') -Encoding utf8
    if ($session -eq 0 -or ![Environment]::UserInteractive -or $null -eq $screen) {
        throw 'Native WinUI verification requires an interactive Windows desktop.'
    }

    $env:DOTNET_ROOT_ARM64 = Split-Path -Parent (Get-Command dotnet.exe -CommandType Application).Source
    $env:DfuiStorage__DataDirectory = Join-Path $output 'dfui-data'
    & (Join-Path $PSScriptRoot 'Verify-Demo.ps1') `
        -DemoPath $demo -OutputDirectory $output -VerifyPersistedStartup -VerifySingleInstance `
        -VerifySecondaryWindow -VerifySettingsAccessibility -VerifyFrameNavigation
    $desktopReport = Get-Content -LiteralPath (Join-Path $output 'verification.json') -Raw | ConvertFrom-Json
    if ($desktopReport.error -or $desktopReport.demoExitCode -ne 0 -or
        $desktopReport.checks.name -notcontains 'clean application shutdown') {
        throw 'Expected a verified native ARM64 desktop launch, interaction, and shutdown.'
    }
    Write-Output "PASS native ARM64 WinUI desktop with $($desktopReport.checks.Count) checks"
    return
}

$hosting = Join-Path $root 'arm64-hosting/WinUI.DFUI.HostingTests.exe'
$plainDriver = Join-Path $root 'arm64-hosting/e_sqlite3.dll'
$sqlCipher = Join-Path $root 'arm64-sqlcipher/WinUI.DFUI.SqlCipherSmoke.exe'
$encryptedDriver = Join-Path $root 'arm64-sqlcipher/e_sqlcipher.dll'
foreach ($image in $hosting, $plainDriver, $sqlCipher, $encryptedDriver) {
    Assert-Arm64Image $image
}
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
} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $output 'verification.json') -Encoding utf8
