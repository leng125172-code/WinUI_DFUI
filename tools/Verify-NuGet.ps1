# ============================================================================
# 文件名称 / File Name   : Verify-NuGet.ps1
# 项目/模块 / Module      : tools
# 创建人员 / Author      : leng125172-code
# 创建时间 / Created     : 2026-12-01
# 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 执行 Verify-NuGet.ps1 对应的工程核验。
#                          Runs the project checks defined by Verify-NuGet.ps1.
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
执行 Verify-NuGet.ps1 对应的工程核验。 / Runs the project checks defined by Verify-NuGet.ps1.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Feed
本次核验使用的 Feed，按声明类型传入。 / Supply Feed using its declared parameter type.
.PARAMETER OutputDirectory
本次核验使用的 OutputDirectory，按声明类型传入。 / Supply OutputDirectory using its declared parameter type.
.PARAMETER DotNet
本次核验使用的 DotNet，按声明类型传入。 / Supply DotNet using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>

param(
    [Parameter(Mandatory = $true)][string]$Feed,
    [Parameter(Mandatory = $true)][string]$OutputDirectory,
    [string]$DotNet = 'dotnet'
)

$ErrorActionPreference = 'Stop'
$Feed = (Resolve-Path -LiteralPath $Feed).Path
$runId = [Guid]::NewGuid().ToString('N').Substring(0, 16)
$work = Join-Path ([IO.Path]::GetFullPath($OutputDirectory)) "package-smoke-$runId"
# Keep the build path short for the Windows XAML and publish tools.
$buildRoot = Join-Path ([IO.Path]::GetTempPath()) "dfui-$runId"
New-Item -Path $buildRoot -ItemType Directory | Out-Null
New-Item -Path $work -ItemType Directory -Force | Out-Null

$root = Split-Path -Parent $PSScriptRoot
$fixtureSource = Join-Path $root 'tests\WinUI.DFUI.PackageSmoke'
$oldResults = $env:DFUI_SMOKE_RESULTS
$oldLanguage = $env:DFUI_SMOKE_LANGUAGE
$oldShutdown = $env:DFUI_SMOKE_SHUTDOWN
$oldXamlFault = $env:DFUI_SMOKE_XAML_FAULT
$oldInstanceKey = $env:DFUI_SMOKE_INSTANCE_KEY
$oldInstanceRole = $env:DFUI_SMOKE_INSTANCE_ROLE
$results = [Collections.Generic.List[object]]::new()

<#
.SYNOPSIS
Wait-NativeProbeElement  在等待期限内观察目标状态。 / Observes the target state within the wait interval.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Process
本次核验使用的 Process，按声明类型传入。 / Supply Process using its declared parameter type.
.PARAMETER Id
本次核验使用的 Id，按声明类型传入。 / Supply Id using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Wait-NativeProbeElement($Process, [string]$Id) {
    $condition = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::AutomationIdProperty, $Id)
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while (!$Process.HasExited -and $watch.Elapsed.TotalSeconds -lt 15) {
        $Process.Refresh()
        if ($Process.MainWindowHandle -ne 0) {
            try {
                $window = [Windows.Automation.AutomationElement]::FromHandle($Process.MainWindowHandle)
                $element = $window.FindFirst([Windows.Automation.TreeScope]::Descendants, $condition)
                if ($element -and $element.Current.IsEnabled -and !$element.Current.IsOffscreen) { return $element }
            }
            catch [Windows.Automation.ElementNotAvailableException] { $element = $null }
        }
        Start-Sleep -Milliseconds 100
    }
    throw "Native UI probe did not display $Id."
}

<#
.SYNOPSIS
Invoke-NativeFaultClick  执行检查并保留进程结果。 / Runs a check and retains its outcome.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Process
本次核验使用的 Process，按声明类型传入。 / Supply Process using its declared parameter type.
.PARAMETER Signal
本次核验使用的 Signal，按声明类型传入。 / Supply Signal using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Invoke-NativeFaultClick($Process, [string]$Signal) {
    for ($attempt = 0; $attempt -lt 3; $attempt++) {
        if ((Test-Path -LiteralPath $Signal) -or $Process.HasExited) { break }
        $button = Wait-NativeProbeElement $Process 'ThrowWinUiFault'
        $bounds = $button.Current.BoundingRectangle
        $x = [int]($bounds.Left + $bounds.Width / 2)
        $y = [int]($bounds.Top + $bounds.Height / 2)
        # Give the disposable probe one visible topmost window without changing its position.
        if ($bounds.IsEmpty -or ![DfuiSmokePointer]::SetWindowPos($Process.MainWindowHandle, [IntPtr](-1), 0, 0, 0, 0, 0x43) -or
            [DfuiSmokePointer]::ProcessAt($x, $y) -ne $Process.Id -or ![DfuiSmokePointer]::SetCursorPos($x, $y)) {
            throw 'Could not target the fault probe on the interactive desktop.'
        }
        # InvokePattern can return the exception to the caller; a pointer gesture reaches the native boundary.
        [DfuiSmokePointer]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero)
        Start-Sleep -Milliseconds 65
        [DfuiSmokePointer]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
        $watch = [Diagnostics.Stopwatch]::StartNew()
        while (!(Test-Path -LiteralPath $Signal) -and !$Process.HasExited -and $watch.Elapsed.TotalSeconds -lt 2) {
            Start-Sleep -Milliseconds 50
        }
    }
    if (!(Test-Path -LiteralPath $Signal)) { throw 'The WinUI Button did not receive the native click.' }
}

<#
.SYNOPSIS
Test-NativeXamlFault  判断当前输入是否满足验证条件。 / Tests whether the current input meets the validation criteria.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Exe
本次核验使用的 Exe，按声明类型传入。 / Supply Exe using its declared parameter type.
.PARAMETER Published
本次核验使用的 Published，按声明类型传入。 / Supply Published using its declared parameter type.
.PARAMETER Directory
本次核验使用的 Directory，按声明类型传入。 / Supply Directory using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Test-NativeXamlFault([string]$Exe, [string]$Published, [string]$Directory) {
    Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
    if (!('DfuiSmokePointer' -as [type])) {
        Add-Type @'
using System;
using System.Runtime.InteropServices;

public static class DfuiSmokePointer
{
    [StructLayout(LayoutKind.Sequential)] private struct Point { public int X; public int Y; }
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);

    public static uint ProcessAt(int x, int y)
    {
        uint processId;
        GetWindowThreadProcessId(WindowFromPoint(new Point { X = x, Y = y }), out processId);
        return processId;
    }
}
'@
    }
    [void][DfuiSmokePointer]::SetProcessDpiAwarenessContext([IntPtr](-4))
    $env:DFUI_SMOKE_LANGUAGE = 'en-US'
    foreach ($mode in 'default', 'page', 'factory-fault') {
        $env:DFUI_SMOKE_XAML_FAULT = $mode
        $env:DFUI_SMOKE_RESULTS = Join-Path $Directory "xaml-$mode"
        New-Item -Path $env:DFUI_SMOKE_RESULTS -ItemType Directory | Out-Null
        $report = Join-Path $env:DFUI_SMOKE_RESULTS 'result.json'
        $process = Start-Process $Exe -WorkingDirectory $Published -PassThru
        try {
            Invoke-NativeFaultClick $process (Join-Path $env:DFUI_SMOKE_RESULTS 'native-click-received')
            $pageVisible = $false
            if ($mode -eq 'page') {
                $page = Wait-NativeProbeElement $process 'DfuiTerminalErrorPage'
                $pageVisible = $page.Current.Name -ceq 'DFUI terminal error page'
                if (!$pageVisible -or !$process.CloseMainWindow()) { throw 'Could not close the rendered terminal page.' }
            }
            if (!$process.WaitForExit(12000)) { throw "The $mode fault probe did not exit." }
            if (!(Test-Path -LiteralPath $report)) { throw "The $mode fault probe observed no native exception event." }
            $result = Get-Content -LiteralPath $report -Raw -Encoding UTF8 | ConvertFrom-Json
            $logDir = Join-Path $env:DFUI_SMOKE_RESULTS 'First\logs'
            $logs = @(Get-ChildItem $logDir -Filter '*.jsonl' | ForEach-Object {
                Get-Content $_.FullName -Encoding UTF8 | ForEach-Object { $_ | ConvertFrom-Json }
            })
            $fatal = @($logs | Where-Object { $_.level -ceq 'Critical' -and $_.message -like '*WinUI.UnhandledException*' -and
                    $_.exception -like '*DFUI native WinUI click fixture*' })
            $factory = @($logs | Where-Object { $_.level -ceq 'Error' -and $_.message -like '*WinUI.FatalErrorPage*' -and
                    $_.exception -like '*DFUI error-page factory fixture*' })
            $handled = $mode -eq 'page'
            $factoryCalls = if ($mode -eq 'default') { 0 } else { 1 }
            $expectedFactoryErrors = if ($mode -eq 'factory-fault') { 1 } else { 0 }
            if ($result.Result -ne 'EventObserved' -or $result.Mode -ne $mode -or $result.Handled -ne $handled -or
                $result.FactoryCalls -ne $factoryCalls -or $result.LoggedBeforeFactory -ne ($factoryCalls -eq 1) -or
                $fatal.Count -ne 1 -or $factory.Count -ne $expectedFactoryErrors -or (($process.ExitCode -eq 0) -ne $handled)) {
                throw "The $mode WinUI fault probe failed with exit $($process.ExitCode), $($fatal.Count) critical and $($factory.Count) factory records: $(Get-Content -LiteralPath $report -Raw -Encoding UTF8)"
            }
            [ordered]@{ Result='PASS'; Mode=$mode; Handled=$result.Handled; ExitCode=$process.ExitCode; FactoryCalls=$result.FactoryCalls
                LoggedBeforeFactory=$result.LoggedBeforeFactory; PageVisible=$pageVisible; CriticalRecords=$fatal.Count; FactoryErrors=$factory.Count }
        }
        finally {
            if (!$process.HasExited) { $process.Kill() }
            $process.Dispose()
        }
    }
}

<#
.SYNOPSIS
Wait-InstanceProbe  在等待期限内观察目标状态。 / Observes the target state within the wait interval.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Process
本次核验使用的 Process，按声明类型传入。 / Supply Process using its declared parameter type.
.PARAMETER Path
本次核验使用的 Path，按声明类型传入。 / Supply Path using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Wait-InstanceProbe($Process, [string]$Path) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while (!(Test-Path -LiteralPath $Path) -and !$Process.HasExited -and $watch.Elapsed.TotalSeconds -lt 12) {
        Start-Sleep -Milliseconds 50
    }
    if (!(Test-Path -LiteralPath $Path)) { throw "The single-instance probe did not produce $(Split-Path -Leaf $Path)." }
}

<#
.SYNOPSIS
Test-NativeSingleInstance  判断当前输入是否满足验证条件。 / Tests whether the current input meets the validation criteria.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Exe
本次核验使用的 Exe，按声明类型传入。 / Supply Exe using its declared parameter type.
.PARAMETER Published
本次核验使用的 Published，按声明类型传入。 / Supply Published using its declared parameter type.
.PARAMETER Directory
本次核验使用的 Directory，按声明类型传入。 / Supply Directory using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Test-NativeSingleInstance([string]$Exe, [string]$Published, [string]$Directory) {
    $env:DFUI_SMOKE_INSTANCE_KEY = 'DFUI.PackageSmoke.' + [Guid]::NewGuid().ToString('N')
    $env:DFUI_SMOKE_INSTANCE_ROLE = 'primary'
    $primaryData = Join-Path $Directory 'instance-primary'
    New-Item -Path $primaryData -ItemType Directory | Out-Null
    $env:DFUI_SMOKE_RESULTS = $primaryData
    $primary = Start-Process $Exe -WorkingDirectory $Published -PassThru
    $expected = [Collections.Generic.List[object]]::new()
    try {
        Wait-InstanceProbe $primary (Join-Path $primaryData 'claimed')
        $station = ([string][char]0x5DE5) + [char]0x4F4D + ' A'
        foreach ($sequence in 1, 2, 3) {
            if ($sequence -eq 3) {
                if ($primary.MainWindowHandle -ne 0 -or (Test-Path (Join-Path $primaryData 'attempted.json'))) {
                    throw 'A redirected activation was delivered before the primary window was attached.'
                }
                New-Item -Path (Join-Path $primaryData 'allow-window') -ItemType File | Out-Null
                Wait-InstanceProbe $primary (Join-Path $primaryData 'window-ready')
            }

            $tag = "activation-$sequence"
            $argument = '"' + $tag + '" "' + $station + '" ""'
            $secondaryData = Join-Path $Directory "instance-secondary-$sequence"
            New-Item -Path $secondaryData -ItemType Directory | Out-Null
            $env:DFUI_SMOKE_INSTANCE_ROLE = 'secondary'
            $env:DFUI_SMOKE_RESULTS = $secondaryData
            $secondary = Start-Process $Exe -WorkingDirectory $Published -ArgumentList $argument -PassThru
            try {
                if (!$secondary.WaitForExit(12000) -or $secondary.ExitCode -ne 0) {
                    throw "Secondary activation $sequence did not redirect and exit."
                }
                $result = Get-Content (Join-Path $secondaryData 'result.json') -Raw -Encoding UTF8 | ConvertFrom-Json
                if ($result.Result -ne 'Redirected' -or $result.Arguments -notlike "*$tag*" -or
                    $result.Tokens.Count -ne 3 -or $result.Tokens[0] -cne $tag -or
                    $result.Tokens[1] -cne $station -or $result.Tokens[2] -cne '' -or
                    (Test-Path (Join-Path $secondaryData 'First'))) {
                    throw "Secondary activation $sequence received unexpected arguments or initialized storage."
                }
                $expected.Add($result)
            }
            finally {
                if (!$secondary.HasExited) { $secondary.Kill() }
                $secondary.Dispose()
            }
        }

        $attemptedPath = Join-Path $primaryData 'attempted.json'
        $report = Join-Path $primaryData 'result.json'
        Wait-InstanceProbe $primary $attemptedPath
        $watch = [Diagnostics.Stopwatch]::StartNew()
        do {
            $attempted = (Get-Content $attemptedPath -Raw -Encoding UTF8 | ConvertFrom-Json).Count
            $delivered = if (Test-Path -LiteralPath $report) { Get-Content $report -Raw -Encoding UTF8 | ConvertFrom-Json }
            if ($attempted -eq 3 -and $delivered.Deliveries.Count -eq 3) { break }
            Start-Sleep -Milliseconds 50
        } while (!$primary.HasExited -and $watch.Elapsed.TotalSeconds -lt 5)
        $deliveredCount = if ($delivered) { $delivered.Deliveries.Count } else { 0 }
        if ($attempted -ne 3 -or $deliveredCount -ne 3) {
            throw "Instance activation observer fault: $attempted attempted and $deliveredCount delivered."
        }
        for ($index = 0; $index -lt 3; $index++) {
            $delivery = $delivered.Deliveries[$index]
            if ($delivery.Kind -ne 'Launch' -or !$delivery.OnUi -or !$delivery.HasWindow -or
                $delivery.Arguments -cne $expected[$index].Arguments) {
                throw "Activation $index was changed, reordered, or delivered outside the primary UI thread."
            }
        }
        if (!$primary.CloseMainWindow() -or !$primary.WaitForExit(12000) -or $primary.ExitCode -ne 0) {
            throw 'The primary probe did not exit cleanly.'
        }
        $logs = Get-ChildItem (Join-Path $primaryData 'First\logs') -Filter '*.jsonl' |
            Select-String -Pattern 'DFUI activation observer fixture'
        if (@($logs).Count -ne 3) { throw 'The primary did not log each failed activation subscriber.' }
        [ordered]@{Result='PASS'; EarlyActivations=2; LiveActivations=1; ObservedFaults=3;
            ArgsIdentical=$true; OnUi=$true; SecondaryDataCreated=$false; PrimaryExitCode=$primary.ExitCode}
    }
    finally {
        if (!$primary.HasExited) { $primary.Kill() }
        $primary.Dispose()
        $env:DFUI_SMOKE_INSTANCE_KEY = $null
        $env:DFUI_SMOKE_INSTANCE_ROLE = $null
    }
}

try {
    $env:DFUI_SMOKE_SHUTDOWN = $null
    $env:DFUI_SMOKE_XAML_FAULT = $null
    $env:DFUI_SMOKE_INSTANCE_KEY = $null
    $env:DFUI_SMOKE_INSTANCE_ROLE = $null
    foreach ($variant in 'core', 'controls', 'noto', 'storage') {
        $fixture = Join-Path $buildRoot $variant
        $variantResults = Join-Path $work $variant
        New-Item -Path $fixture, $variantResults -ItemType Directory | Out-Null
        Copy-Item (Join-Path $fixtureSource 'App.xaml'), (Join-Path $fixtureSource 'App.xaml.cs'),
            (Join-Path $fixtureSource 'WinUI.DFUI.PackageSmoke.csproj'), (Join-Path $root 'Directory.Build.props'),
            (Join-Path $root 'Directory.Packages.props') -Destination $fixture

        $properties = @()
        $expected = @('WinUI.DFUI.Core')
        $withControls = $variant -in 'controls', 'noto'
        $withStorage = $variant -eq 'storage'
        if ($withControls) {
            $properties += '-p:SmokeControls=true'
            $expected += 'WinUI.DFUI.Controls'
        }
        if ($variant -eq 'noto') {
            $properties += '-p:SmokeNoto=true'
            $expected += 'WinUI.DFUI.Fonts.NotoSansSC'
        }
        if ($withStorage) {
            $properties += '-p:SmokeSqlite=true'
            $expected += 'WinUI.DFUI.Storage.Sqlite'
        }

        $project = Join-Path $fixture 'WinUI.DFUI.PackageSmoke.csproj'
        $published = Join-Path $fixture 'publish'
        & $DotNet publish $project -c Release -r win-x64 -p:Platform=x64 --self-contained false "-p:RestoreAdditionalProjectSources=$Feed" -o $published @properties
        if ($LASTEXITCODE -ne 0) { throw "Cannot publish the $variant package consumer." }

        $assets = Get-Content -LiteralPath (Join-Path $fixture 'obj\project.assets.json') -Raw | ConvertFrom-Json
        $dfui = @($assets.libraries.PSObject.Properties | Where-Object Name -like 'WinUI.DFUI*/*')
        $references = @($dfui | ForEach-Object { $_.Name.Split('/')[0] })
        if ((Compare-Object $expected $references) -or ($dfui | Where-Object { $_.Value.type -ne 'package' })) {
            throw "Unexpected $variant dependency closure: $($references -join ', ')."
        }
        foreach ($reference in $dfui) {
            $package = Join-Path $Feed (($reference.Name -replace '/', '.') + '.nupkg')
            $sha512 = [Security.Cryptography.SHA512]::Create()
            $stream = [IO.File]::OpenRead($package)
            try {
                $digest = [Convert]::ToBase64String($sha512.ComputeHash($stream))
            }
            finally {
                $stream.Dispose()
                $sha512.Dispose()
            }
            if ($digest -cne $reference.Value.sha512) {
                throw "The restored bytes for $($reference.Name) differ from the specified feed."
            }
        }
        $hasSqlite = [bool]($assets.libraries.PSObject.Properties.Name -match '^Microsoft\.Data\.Sqlite/')
        if ($hasSqlite -ne $withStorage) {
            throw "Unexpected SQLite dependency for the $variant package consumer."
        }

        $packageNames = $assets.libraries.PSObject.Properties.Name
        $toolkit = [bool]($packageNames -like 'CommunityToolkit.WinUI.Controls.SettingsControls/*')
        if ($withControls -ne $toolkit) {
            throw "Unexpected Toolkit dependency for the $variant package consumer."
        }
        if ($packageNames -match '^(Microsoft\.WindowsAppSDK/|Uno\.WinUI/)') {
            throw "The $variant consumer picked up a second WinUI SDK."
        }

        $exe = Join-Path $published 'WinUI.DFUI.PackageSmoke.exe'
        $languages = switch ($variant) {
            'controls' { 'en-US'; 'zh-CN'; 'fr-FR' }
            'noto' { 'zh-CN' }
            'storage' { 'en-US'; 'zh-CN' }
            default { 'en-US' }
        }
        $localizedResults = [Collections.Generic.List[object]]::new()
        foreach ($language in $languages) {
            $env:DFUI_SMOKE_LANGUAGE = $language
            $env:DFUI_SMOKE_RESULTS = Join-Path $variantResults $language
            New-Item -Path $env:DFUI_SMOKE_RESULTS -ItemType Directory | Out-Null
            $report = Join-Path $env:DFUI_SMOKE_RESULTS 'result.json'
            $progressLog = Join-Path $env:DFUI_SMOKE_RESULTS 'startup-progress.log'
            $process = Start-Process $exe -WorkingDirectory $published -PassThru
            try {
                $timer = [Diagnostics.Stopwatch]::StartNew()
                while (!(Test-Path -LiteralPath $report) -and !$process.HasExited -and $timer.Elapsed.TotalSeconds -lt 30) {
                    Start-Sleep -Milliseconds 100
                }

                if (!(Test-Path -LiteralPath $report)) {
                    $lastPhase = if (Test-Path -LiteralPath $progressLog) { Get-Content -LiteralPath $progressLog -Tail 1 } else { 'No phase recorded.' }
                    $condition = if ($process.HasExited) { "exited with $($process.ExitCode)" } else { 'did not report readiness within 30 seconds' }
                    throw "The $variant ($language) consumer $condition. Last phase: $lastPhase"
                }
                $result = Get-Content -LiteralPath $report -Raw -Encoding UTF8 | ConvertFrom-Json
                if ($result.Result -ne 'PASS' -or $result.Language -ne $language) { throw "The $variant ($language) consumer failed: $($result.Error)" }
                $progress = [IO.File]::ReadAllLines($progressLog)
                if ($progress[-1] -notlike '* Write readiness report') { throw "The $variant ($language) consumer has incomplete phase evidence." }
                $result | Add-Member -NotePropertyName ReadinessPhases -NotePropertyValue $progress
                if (!$process.CloseMainWindow() -or !$process.WaitForExit(7500) -or $process.ExitCode -ne 0) {
                    throw "The $variant ($language) consumer did not shut down cleanly."
                }
                $localizedResults.Add($result)
            }
            finally {
                if (!$process.HasExited) { $process.Kill() }
                $process.Dispose()
            }
        }

        $shutdownModes = switch ($variant) {
            'core' { 'requested'; 'fault'; 'startup'; 'dispose'; 'closed-fault' }
            'storage' { 'requested'; 'callback' }
        }
        $shutdownResults = [Collections.Generic.List[object]]::new()
        foreach ($mode in $shutdownModes) {
            $env:DFUI_SMOKE_LANGUAGE = 'en-US'
            $env:DFUI_SMOKE_SHUTDOWN = $mode
            $env:DFUI_SMOKE_RESULTS = Join-Path $variantResults "shutdown-$mode"
            New-Item -Path $env:DFUI_SMOKE_RESULTS -ItemType Directory | Out-Null
            $report = Join-Path $env:DFUI_SMOKE_RESULTS 'result.json'
            $signal = Join-Path $env:DFUI_SMOKE_RESULTS 'stopping-signal'
            $process = Start-Process $exe -WorkingDirectory $published -PassThru
            try {
                if (!$process.WaitForExit(15000)) {
                    $details = if (Test-Path -LiteralPath $report) { Get-Content -LiteralPath $report -Raw -Encoding UTF8 }
                    throw "The $variant consumer did not close after the $mode shutdown signal. $details"
                }
                if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $report) -or !(Test-Path -LiteralPath $signal)) {
                    throw "The $variant $mode shutdown probe did not complete cleanly. Exit code $($process.ExitCode)."
                }
                $result = Get-Content -LiteralPath $report -Raw -Encoding UTF8 | ConvertFrom-Json
                if ($result.Result -ne 'PASS' -or $result.Mode -ne $mode -or (Get-Content -LiteralPath $signal -Raw) -ne $mode -or
                    !$result.ClosedOnUi -or $result.StopCalls -ne 1 -or !$result.StopCompleted -or !$result.ContributionDetachedBeforeDispose -or
                    !$result.ManagedWindowsDetached -or
                    ($withStorage -and !$result.SignOutPersisted) -or
                    ($mode -eq 'callback' -and ($result.CancellationCallbacks -ne 2 -or !$result.CancellationFaultLogged))) {
                    throw "The $variant $mode shutdown probe failed: $(Get-Content -LiteralPath $report -Raw -Encoding UTF8)"
                }
                if ($mode -eq 'closed-fault') {
                    $logDir = Join-Path $env:DFUI_SMOKE_RESULTS 'First\logs'
                    $faults = @(Get-ChildItem $logDir -Filter '*.jsonl' | ForEach-Object {
                        Get-Content $_.FullName -Encoding UTF8 | ForEach-Object { $_ | ConvertFrom-Json }
                    } | Where-Object {
                        $_.level -ceq 'Critical' -and $_.exception -like '*DFUI Window.Closed fault fixture*' -and
                        $_.message -match 'WinUI\.UnhandledException|DfuiHostLifecycle\.PrimaryWindowClose'
                    })
                    $handledByFixture = Test-Path (Join-Path $env:DFUI_SMOKE_RESULTS 'close-fault-observed')
                    if (!(Test-Path (Join-Path $env:DFUI_SMOKE_RESULTS 'close-fault-raised')) -or
                        (Test-Path (Join-Path $env:DFUI_SMOKE_RESULTS 'fatal-page-requested')) -or $faults.Count -ne 1 -or
                        ($faults[0].message -like '*WinUI.UnhandledException*' -and !$handledByFixture)) {
                        throw "The Window.Closed fault did not produce exactly one shutdown exception record. Records: $($faults.Count)."
                    }
                    $result | Add-Member -NotePropertyName ClosedFaultRecord -NotePropertyValue $faults[0].message
                    $result | Add-Member -NotePropertyName ClosedFaultObservedByFixture -NotePropertyValue $handledByFixture
                }
                $shutdownResults.Add($result)
            }
            finally {
                if (!$process.HasExited) { $process.Kill() }
                $process.Dispose()
            }
        }
        $env:DFUI_SMOKE_SHUTDOWN = $null
        $xamlFaultResults = @()
        $instanceResult = $null
        if ($variant -eq 'core') {
            $xamlFaultResults = @(Test-NativeXamlFault $exe $published $variantResults)
            $env:DFUI_SMOKE_XAML_FAULT = $null
            $instanceResult = Test-NativeSingleInstance $exe $published $variantResults
        }
        $results.Add([ordered]@{ Variant = $variant; CleanExit = $true; PackageReferences = $references
            Checks = $localizedResults[0]; LocalizationChecks = $localizedResults.ToArray(); ShutdownChecks = $shutdownResults.ToArray()
            XamlFaultChecks = $xamlFaultResults; SingleInstanceCheck = $instanceResult })
    }
}
finally {
    $env:DFUI_SMOKE_RESULTS = $oldResults
    $env:DFUI_SMOKE_LANGUAGE = $oldLanguage
    $env:DFUI_SMOKE_SHUTDOWN = $oldShutdown
    $env:DFUI_SMOKE_XAML_FAULT = $oldXamlFault
    $env:DFUI_SMOKE_INSTANCE_KEY = $oldInstanceKey
    $env:DFUI_SMOKE_INSTANCE_ROLE = $oldInstanceRole
    ConvertTo-Json -InputObject ($results.ToArray()) -Depth 8 | Set-Content (Join-Path $work 'verification.json') -Encoding UTF8
    Remove-Item -LiteralPath $buildRoot -Recurse -Force
}
$work
