# ============================================================================
# 文件名称 / File Name   : Verify-Demo.ps1
# 项目/模块 / Module      : tools
# 创建人员 / Author      : leng125172-code
# 创建时间 / Created     : 2026-12-01
# 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 执行 Verify-Demo.ps1 对应的工程核验。
#                          Runs the project checks defined by Verify-Demo.ps1.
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
执行 Verify-Demo.ps1 对应的工程核验。 / Runs the project checks defined by Verify-Demo.ps1.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER DemoPath
本次核验使用的 DemoPath，按声明类型传入。 / Supply DemoPath using its declared parameter type.
.PARAMETER OutputDirectory
本次核验使用的 OutputDirectory，按声明类型传入。 / Supply OutputDirectory using its declared parameter type.
.PARAMETER RequireAnimatedSweep
本次核验使用的 RequireAnimatedSweep，按声明类型传入。 / Supply RequireAnimatedSweep using its declared parameter type.
.PARAMETER VerifyPersistedStartup
本次核验使用的 VerifyPersistedStartup，按声明类型传入。 / Supply VerifyPersistedStartup using its declared parameter type.
.PARAMETER VerifySingleInstance
本次核验使用的 VerifySingleInstance，按声明类型传入。 / Supply VerifySingleInstance using its declared parameter type.
.PARAMETER VerifySecondaryWindow
本次核验使用的 VerifySecondaryWindow，按声明类型传入。 / Supply VerifySecondaryWindow using its declared parameter type.
.PARAMETER VerifySettingsAccessibility
本次核验使用的 VerifySettingsAccessibility，按声明类型传入。 / Supply VerifySettingsAccessibility using its declared parameter type.
.PARAMETER VerifyFrameNavigation
本次核验使用的 VerifyFrameNavigation，按声明类型传入。 / Supply VerifyFrameNavigation using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$DemoPath,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [switch]$RequireAnimatedSweep,
    [switch]$VerifyPersistedStartup,
    [switch]$VerifySingleInstance,
    [switch]$VerifySecondaryWindow,
    [switch]$VerifySettingsAccessibility,
    [switch]$VerifyFrameNavigation
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class DemoDesktop
{
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll", SetLastError=true)] public static extern bool SystemParametersInfo(uint action, uint parameter, out int value, uint flags);
    public static bool ClientAnimationsEnabled()
    {
        int value;
        if (!SystemParametersInfo(0x1042, 0, out value, 0)) throw new System.ComponentModel.Win32Exception();
        return value != 0;
    }
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out Rect rect, int size);
    [DllImport("dwmapi.dll")] public static extern int DwmFlush();
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint x, uint y, uint data, UIntPtr extra);
}
'@
[void][DemoDesktop]::SetProcessDpiAwarenessContext([IntPtr](-4))
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$results = [ordered]@{
    windowDpi = $null
    animationsEnabled = $null
    demoProcessId = $null
    demoExitCode = $null
    checks = [System.Collections.Generic.List[object]]::new()
    error = $null
}
$automation = [Windows.Automation.AutomationElement]
$descendants = [Windows.Automation.TreeScope]::Descendants
$deadlineSeconds = 22

<#
.SYNOPSIS
Record-Check  处理当前脚本的中间结果。 / Processes intermediate results within this script.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Name
本次核验使用的 Name，按声明类型传入。 / Supply Name using its declared parameter type.
.PARAMETER Value
本次核验使用的 Value，按声明类型传入。 / Supply Value using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Record-Check([string]$Name, [object]$Value = $true) {
    $results.checks.Add([ordered]@{ name = $Name; value = $Value })
}

<#
.SYNOPSIS
Wait-Until  在等待期限内观察目标状态。 / Observes the target state within the wait interval.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Probe
本次核验使用的 Probe，按声明类型传入。 / Supply Probe using its declared parameter type.
.PARAMETER Description
本次核验使用的 Description，按声明类型传入。 / Supply Description using its declared parameter type.
.PARAMETER Seconds
本次核验使用的 Seconds，按声明类型传入。 / Supply Seconds using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Wait-Until([scriptblock]$Probe, [string]$Description, [int]$Seconds = $deadlineSeconds) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    do {
        try { $found = & $Probe }
        catch [Windows.Automation.ElementNotAvailableException] { $found = $null }
        if ($found) { return $found }
        Start-Sleep -Milliseconds 45
    } while ($watch.Elapsed.TotalSeconds -lt $Seconds)
    throw "Timed out waiting for $Description"
}

<#
.SYNOPSIS
ById  处理当前脚本的中间结果。 / Processes intermediate results within this script.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Id
本次核验使用的 Id，按声明类型传入。 / Supply Id using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function ById([string]$Id) {
    $root.FindFirst($descendants, [Windows.Automation.PropertyCondition]::new($automation::AutomationIdProperty, $Id))
}

<#
.SYNOPSIS
In-AppName  处理当前脚本的中间结果。 / Processes intermediate results within this script.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Parent
本次核验使用的 Parent，按声明类型传入。 / Supply Parent using its declared parameter type.
.PARAMETER Name
本次核验使用的 Name，按声明类型传入。 / Supply Name using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function In-AppName($Parent, [string]$Name) {
    $Parent.FindFirst($descendants, [Windows.Automation.PropertyCondition]::new($automation::NameProperty, $Name))
}

<#
.SYNOPSIS
On-Screen  处理当前脚本的中间结果。 / Processes intermediate results within this script.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Element
本次核验使用的 Element，按声明类型传入。 / Supply Element using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function On-Screen($Element) {
    $Element -and -not $Element.Current.IsOffscreen -and -not $Element.Current.BoundingRectangle.IsEmpty
}

<#
.SYNOPSIS
Button  处理当前脚本的中间结果。 / Processes intermediate results within this script.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Id
本次核验使用的 Id，按声明类型传入。 / Supply Id using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Button([string]$Id) {
    $item = Wait-Until { $candidate = ById $Id; if ($candidate -and $candidate.Current.IsEnabled) { $candidate } } $Id
    ($item.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()
}

<#
.SYNOPSIS
Wait-ForText  在等待期限内观察目标状态。 / Observes the target state within the wait interval.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Id
本次核验使用的 Id，按声明类型传入。 / Supply Id using its declared parameter type.
.PARAMETER Name
本次核验使用的 Name，按声明类型传入。 / Supply Name using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Wait-ForText([string]$Id, [string]$Name) {
    Wait-Until { $candidate = ById $Id; if ((On-Screen $candidate) -and $candidate.Current.Name -eq $Name) { $candidate } } "$Id = $Name" | Out-Null
}

<#
.SYNOPSIS
Wait-ForHostOnline  在等待期限内观察目标状态。 / Observes the target state within the wait interval.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Wait-ForHostOnline {
    Wait-Until {
        $candidate = ById 'HostStatusBadge'
        if ((On-Screen $candidate) -and $candidate.Current.Name -match '^IHost (运行中|#[0-9]+)$') { $candidate }
    } 'IHost ready or reporting a live heartbeat' | Out-Null
}

<#
.SYNOPSIS
Assert-VisibleThroughRailDebounce  核对前置条件，失败时终止当前检查。 / Checks a precondition and stops verification on failure.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Id
本次核验使用的 Id，按声明类型传入。 / Supply Id using its declared parameter type.
.PARAMETER Description
本次核验使用的 Description，按声明类型传入。 / Supply Description using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Assert-VisibleThroughRailDebounce([string]$Id, [string]$Description) {
    # The rail schedules a collapse 150 ms after pointer exit.
    $watch = [Diagnostics.Stopwatch]::StartNew()
    Wait-Until {
        if (!(On-Screen (ById $Id))) { throw "$Description closed the rail." }
        $watch.ElapsedMilliseconds -ge 250
    } $Description 2 | Out-Null
}

<#
.SYNOPSIS
Click-At  处理当前脚本的中间结果。 / Processes intermediate results within this script.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Item
本次核验使用的 Item，按声明类型传入。 / Supply Item using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Click-At($Item) {
    $rect = $Item.Current.BoundingRectangle
    if ($rect.IsEmpty -or $rect.Width -lt 1) { throw 'The requested UI element has no clickable bounds.' }
    [void][DemoDesktop]::SetForegroundWindow($window)
    Click-Desktop ([int]($rect.Left + $rect.Width / 2)) ([int]($rect.Top + $rect.Height / 2))
}

<#
.SYNOPSIS
Move-Cursor  处理当前脚本的中间结果。 / Processes intermediate results within this script.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER X
本次核验使用的 X，按声明类型传入。 / Supply X using its declared parameter type.
.PARAMETER Y
本次核验使用的 Y，按声明类型传入。 / Supply Y using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Move-Cursor([int]$X, [int]$Y) {
    $screen = [Windows.Forms.Screen]::PrimaryScreen.Bounds
    $absX = [uint32][math]::Min(65535, [math]::Max(0, [math]::Round($X * 65535.0 / [math]::Max(1, $screen.Width - 1))))
    $absY = [uint32][math]::Min(65535, [math]::Max(0, [math]::Round($Y * 65535.0 / [math]::Max(1, $screen.Height - 1))))
    [DemoDesktop]::mouse_event(0x8001, $absX, $absY, 0, [UIntPtr]::Zero)
    [void][DemoDesktop]::SetCursorPos($X, $Y)
}

<#
.SYNOPSIS
Click-Desktop  处理当前脚本的中间结果。 / Processes intermediate results within this script.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER X
本次核验使用的 X，按声明类型传入。 / Supply X using its declared parameter type.
.PARAMETER Y
本次核验使用的 Y，按声明类型传入。 / Supply Y using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Click-Desktop([int]$X, [int]$Y) {
    Move-Cursor $X $Y
    [DemoDesktop]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero)
    [DemoDesktop]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
}

<#
.SYNOPSIS
Get-WindowRect  读取当前环境的核验输入。 / Reads verification inputs from the current environment.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Get-WindowRect {
    $rect = [DemoDesktop+Rect]::new()
    [void][DemoDesktop]::GetWindowRect($window, [ref]$rect)
    return $rect
}

<#
.SYNOPSIS
Test-TitleBar  判断当前输入是否满足验证条件。 / Tests whether the current input meets the validation criteria.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Test-TitleBar {
    $title = ById 'WorkbenchTitleBar'
    if (!(On-Screen $title)) { throw 'Native WinUI TitleBar is missing from the automation tree.' }
    [void][DemoDesktop]::SetForegroundWindow($window)
    $rect = Get-WindowRect
    $titleBounds = $title.Current.BoundingRectangle
    $x = [int]($titleBounds.Left + $titleBounds.Width / 2)
    $y = [int]($titleBounds.Top + $titleBounds.Height / 2)
    [void][DemoDesktop]::SetCursorPos($x, $y)
    [DemoDesktop]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero)
    # Hold the native mouse gesture while the non-client drag begins and moves.
    Start-Sleep -Milliseconds 90
    [void][DemoDesktop]::SetCursorPos(($x + 45), ($y + 16))
    Start-Sleep -Milliseconds 150
    [DemoDesktop]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
    Wait-Until { if ([math]::Abs((Get-WindowRect).Left - $rect.Left) -gt 12) { $true } } 'TitleBar drag' 4 | Out-Null
    [void][DemoDesktop]::SetWindowPos($window,[IntPtr]::Zero,$rect.Left,$rect.Top,0,0,0x15)
    Record-Check 'WinUI TitleBar actual mouse drag'

    $dpi = $results.windowDpi / 96
    $right = ($title.Current.BoundingRectangle).Right
    Click-Desktop ([int]($right - 70 * $dpi)) $y
    Wait-Until { [DemoDesktop]::IsZoomed($window) } 'native maximize button' 5 | Out-Null
    $maxTitle = Wait-Until {
        $bounds = $title.Current.BoundingRectangle
        if ([math]::Abs($bounds.Right - (Get-WindowRect).Right) -le 12 * $dpi) { $bounds }
    } 'maximized title bar layout' 5
    [void][DemoDesktop]::DwmFlush()
    $maxY = $maxTitle.Top + $maxTitle.Height / 2
    Click-Desktop ([int]($maxTitle.Right - 70 * $dpi)) ([int]$maxY)
    Wait-Until { -not [DemoDesktop]::IsZoomed($window) } 'native restore button' 5 | Out-Null
    $restoredTitle = Wait-Until {
        $bounds = $title.Current.BoundingRectangle
        if ([math]::Abs($bounds.Right - (Get-WindowRect).Right) -le 12 * $dpi) { $bounds }
    } 'restored title bar layout' 5
    [void][DemoDesktop]::DwmFlush()
    Click-Desktop ([int]($restoredTitle.Right - 115 * $dpi)) ([int]($restoredTitle.Top + $restoredTitle.Height / 2))
    Wait-Until { [DemoDesktop]::IsIconic($window) } 'native minimize button' 5 | Out-Null
    [void][DemoDesktop]::ShowWindow($window, 9)
    [void][DemoDesktop]::SetForegroundWindow($window)
    Record-Check 'native maximize, restore and minimize buttons'
}

<#
.SYNOPSIS
Test-SingleInstance  判断当前输入是否满足验证条件。 / Tests whether the current input meets the validation criteria.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Test-SingleInstance {
    $primaryData = $env:DfuiStorage__DataDirectory
    if (!$primaryData) { throw 'The single-instance check requires an isolated primary data directory.' }
    [void][DemoDesktop]::SetForegroundWindow($window)
    [void][DemoDesktop]::ShowWindow($window, 6)
    Wait-Until { [DemoDesktop]::IsIconic($window) } 'primary window minimized' | Out-Null
    $secondaryData = Join-Path $OutputDirectory 'secondary-instance-data'
    $secondary = $null
    $argument = '--dfui-redirect-activation-fixture'
    try {
        $env:DfuiStorage__DataDirectory = $secondaryData
        $secondary = Start-Process -FilePath $DemoPath -ArgumentList $argument -WorkingDirectory (Split-Path -Parent $DemoPath) -PassThru
    }
    finally {
        $env:DfuiStorage__DataDirectory = $primaryData
    }
    try {
        if (!$secondary.WaitForExit(11000)) { throw 'The secondary process did not exit after redirection.' }
        if ($secondary.ExitCode -ne 0) { throw "The secondary activation failed with code $($secondary.ExitCode)." }
        Wait-Until { -not [DemoDesktop]::IsIconic($window) } 'redirected activation restores the primary window' | Out-Null
        Wait-Until {
            $logs = Get-ChildItem (Join-Path $primaryData 'logs') -Filter '*.jsonl' -File
            $received = $logs | Select-String -Pattern 'redirected activation of kind Launch with (\d+) argument characters'
            foreach ($entry in $received) {
                $length = [int]$entry.Matches[0].Groups[1].Value
                $fullLength = $DemoPath.Length + $argument.Length
                if ($length -eq $argument.Length -or ($length -ge $fullLength -and $length -le ($fullLength + 8))) {
                    return $true
                }
            }
        } 'primary log records the redirected launch arguments' | Out-Null
        if ($demo.HasExited -or (Test-Path $secondaryData)) {
            throw 'The primary process exited or a secondary process created application data.'
        }
        Record-Check 'secondary launch redirects arguments and restores only the primary window'
    }
    finally {
        if (!$secondary.HasExited) { $secondary.Kill() }
        $secondary.Dispose()
    }
}

<#
.SYNOPSIS
Find-TelemetryWindow  处理当前脚本的中间结果。 / Processes intermediate results within this script.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Find-TelemetryWindow {
    $byProcess = [Windows.Automation.PropertyCondition]::new($automation::ProcessIdProperty, [int]$demo.Id)
    $windows = $automation::RootElement.FindAll([Windows.Automation.TreeScope]::Children, $byProcess)
    foreach ($candidate in $windows) {
        if ($candidate.Current.Name -eq '装配线 A · 设备看板' -and (On-Screen $candidate)) { return $candidate }
    }
}

<#
.SYNOPSIS
Open-TelemetryWindow  处理当前脚本的中间结果。 / Processes intermediate results within this script.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Key
本次核验使用的 Key，按声明类型传入。 / Supply Key using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Open-TelemetryWindow([string]$Key) {
    Button 'SettingsNav'
    Wait-ForText 'SettingsTitle' '应用设置'
    if (!$Key) { Button 'OpenTelemetryWindow'; return }

    $card = Wait-Until { ById 'OpenTelemetryWindow' } 'Toolkit SettingsCard'
    if ($card.Current.ClassName -ne 'SettingsCard' -or $card.Current.ControlType -ne [Windows.Automation.ControlType]::Button) {
        throw 'The telemetry action should expose the Toolkit card as a button.'
    }
    $null = $card.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)
    [void][DemoDesktop]::SetForegroundWindow($window)
    $card.SetFocus()
    Wait-Until { (ById 'OpenTelemetryWindow').Current.HasKeyboardFocus } 'keyboard focus on the clickable settings card' | Out-Null
    [Windows.Forms.SendKeys]::SendWait($Key)
}

<#
.SYNOPSIS
Test-SecondaryWindow  判断当前输入是否满足验证条件。 / Tests whether the current input meets the validation criteria.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Test-SecondaryWindow {
    $openingKey = if ($VerifySettingsAccessibility) { '{ENTER}' }
    Open-TelemetryWindow $openingKey
    $secondary = Wait-Until { Find-TelemetryWindow } 'telemetry secondary window'
    $heartbeat = [Windows.Automation.PropertyCondition]::new($automation::AutomationIdProperty, 'SecondaryTelemetryHeartbeat')
    $first = Wait-Until {
        $reading = $secondary.FindFirst($descendants, $heartbeat)
        if ($reading -and $reading.Current.Name -match '心跳 #\d+') { $reading.Current.Name }
    } 'secondary window reads the primary host heartbeat'
    Wait-Until {
        $reading = $secondary.FindFirst($descendants, $heartbeat)
        if ($reading -and $reading.Current.Name -match '心跳 #\d+' -and $reading.Current.Name -ne $first) { $true }
    } 'secondary telemetry receives live updates' 5 | Out-Null
    $secondaryHandle = [IntPtr]$secondary.Current.NativeWindowHandle
    if (![DemoDesktop]::PostMessage($secondaryHandle, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)) {
        throw 'Could not close the secondary window.'
    }
    Wait-Until { -not [DemoDesktop]::IsWindow($secondaryHandle) } 'secondary closes independently' | Out-Null
    Button 'OverviewNav'
    Reset-OverviewScroll
    Wait-ForHostOnline
    if ($demo.HasExited -or ![DemoDesktop]::IsWindow($window)) { throw 'Closing a secondary window stopped the host.' }

    $reopenKey = if ($VerifySettingsAccessibility) { ' ' }
    Open-TelemetryWindow $reopenKey
    Wait-Until { Find-TelemetryWindow } 'telemetry secondary can reopen' | Out-Null
    Record-Check 'secondary window receives telemetry, closes independently and reopens'
    if ($VerifySettingsAccessibility) {
        Record-Check 'Toolkit SettingsCard exposes Invoke and responds to Enter and Space'
    }
}

<#
.SYNOPSIS
Test-SettingsExpander  判断当前输入是否满足验证条件。 / Tests whether the current input meets the validation criteria.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Test-SettingsExpander {
    $settings = Wait-Until { ById 'AuditLogExpander' } 'Toolkit SettingsExpander group'
    if ($settings.Current.ClassName -ne 'SettingsExpander') { throw 'The audit group is not a Toolkit SettingsExpander.' }
    $property = [Windows.Automation.AutomationElementIdentifiers]::IsExpandCollapsePatternAvailableProperty
    $available = [Windows.Automation.PropertyCondition]::new($property, $true)
    $native = Wait-Until { $settings.FindFirst($descendants, $available) } 'native ExpandCollapse provider for the audit group'
    $expand = $native.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)
    if ($expand.Current.ExpandCollapseState -ne [Windows.Automation.ExpandCollapseState]::Collapsed) {
        throw 'The audit group should start collapsed.'
    }

    $expand.Expand()
    Wait-Until { $expand.Current.ExpandCollapseState -eq [Windows.Automation.ExpandCollapseState]::Expanded } 'UI Automation expands audit group' | Out-Null
    $expand.Collapse()
    Wait-Until { $expand.Current.ExpandCollapseState -eq [Windows.Automation.ExpandCollapseState]::Collapsed } 'UI Automation collapses audit group' | Out-Null

    [void][DemoDesktop]::SetForegroundWindow($window)
    if ($native.Current.IsKeyboardFocusable) {
        $native.SetFocus()
    }
    else {
        (ById 'SqliteBenchmarkButton').SetFocus()
        $focusedHeader = $false
        $walker = [Windows.Automation.TreeWalker]::RawViewWalker
        for ($attempt = 0; $attempt -lt 6 -and !$focusedHeader; $attempt++) {
            [Windows.Forms.SendKeys]::SendWait('{TAB}')
            $focus = $automation::FocusedElement
            if (!$focus -or $focus.Current.AutomationId -eq 'RefreshStorageButton') { continue }
            for ($ancestor = $focus; $ancestor; $ancestor = $walker.GetParent($ancestor)) {
                if ([Windows.Automation.Automation]::Compare($ancestor, $settings)) {
                    $focusedHeader = $true
                    break
                }
            }
        }
        if (!$focusedHeader) { throw "The audit expander provider $($native.Current.ClassName) did not receive keyboard focus." }
    }
    [Windows.Forms.SendKeys]::SendWait(' ')
    Wait-Until { $expand.Current.ExpandCollapseState -eq [Windows.Automation.ExpandCollapseState]::Expanded } 'Space expands audit group' | Out-Null
    $details = Wait-Until { ById 'AuditPreviewText' } 'real audit details'
    $scrollItem = $null
    if ($details.TryGetCurrentPattern([Windows.Automation.ScrollItemPattern]::Pattern, [ref]$scrollItem)) {
        $scrollItem.ScrollIntoView()
    }
    else {
        $scroll = (ById 'SettingsScroll').GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern)
        for ($attempt = 0; $attempt -lt 10 -and !(On-Screen (ById 'AuditPreviewText')); $attempt++) {
            $oldPosition = $scroll.Current.VerticalScrollPercent
            if ($oldPosition -ge 100) { break }
            $scroll.Scroll([Windows.Automation.ScrollAmount]::NoAmount, [Windows.Automation.ScrollAmount]::SmallIncrement)
            Wait-Until { (On-Screen (ById 'AuditPreviewText')) -or $scroll.Current.VerticalScrollPercent -gt $oldPosition } 'audit scroll position' | Out-Null
        }
    }
    Wait-Until { On-Screen (ById 'AuditPreviewText') } 'expanded audit details visible' | Out-Null
    Save-AppFrame '12d-dark-settings-audit'
    $expand.Collapse()
    Record-Check 'Toolkit SettingsExpander exposes ExpandCollapse and opens on Space'
}

<#
.SYNOPSIS
Test-ArchiveScrollRestored  判断当前输入是否满足验证条件。 / Tests whether the current input meets the validation criteria.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Test-ArchiveScrollRestored {
    $original = Get-WindowRect
    [void][DemoDesktop]::SetWindowPos($window,[IntPtr]::Zero,$original.Left,$original.Top,($original.Right-$original.Left),360,0x14)
    try {
        $category = ById 'NoticeCategory'
        $category.SetFocus()
        ($category.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)).Expand()
        [Windows.Forms.SendKeys]::SendWait('{HOME}{ENTER}')
        Wait-ForText 'NoticeCount' '5 条'
        $scroll = Wait-Until {
            $item = ById 'NoticesScroll'
            if ($item) {
                $candidate = $item.GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern)
                if ($candidate.Current.VerticallyScrollable) { $candidate }
            }
        } 'scrollable archive at reduced height'
        $scroll.SetScrollPercent(-1, 100)
        $item = Wait-Until {
            $last = In-AppName $root '发布交接班记录模板'
            if ((On-Screen $last) -and $scroll.Current.VerticalScrollPercent -gt 85) { $last }
        } 'last archive item after scrolling'
        Click-At $item
        Wait-ForText 'NoticeDetailTitle' '发布交接班记录模板'
        Button 'NoticeBack'
        Wait-Until {
            $viewer = ById 'NoticesScroll'
            if ($viewer) {
                $current = $viewer.GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern)
                if ($current.Current.VerticalScrollPercent -gt 85) { $true }
            }
        } 'native Back restores scroll position' | Out-Null
        Record-Check 'archive scroll position survives Frame back navigation'
    }
    finally {
        [void][DemoDesktop]::SetWindowPos($window,[IntPtr]::Zero,$original.Left,$original.Top,($original.Right-$original.Left),($original.Bottom-$original.Top),0x14)
    }
    $category = ById 'NoticeCategory'
    $category.SetFocus()
    ($category.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)).Expand()
    [Windows.Forms.SendKeys]::SendWait('{HOME}{DOWN}{ENTER}')
    Wait-ForText 'NoticeCount' '2 条'
}

<#
.SYNOPSIS
Test-NavigationRail  判断当前输入是否满足验证条件。 / Tests whether the current input meets the validation criteria.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Test-NavigationRail {
    $nav = ById 'OverviewNav'
    $bounds = $nav.Current.BoundingRectangle
    $title = ById 'WorkbenchTitleBar'
    $titleBounds = $title.Current.BoundingRectangle
    $dpi = $results.windowDpi / 96
    $bodyX = [int]($titleBounds.Left + $titleBounds.Width * 0.53)
    $bodyY = [int]($titleBounds.Bottom + 70 * $dpi)
    Move-Cursor $bodyX $bodyY
    Wait-Until { -not (On-Screen (ById 'OverviewNavLabel')) } 'compact icon rail' | Out-Null
    if ($nav.Current.ItemStatus -ne '已选中') { throw 'Overview rail selection is not exposed.' }
    $compactNav = (ById 'OverviewNav').Current.BoundingRectangle
    $compactAction = (ById 'RailActionTile').Current.BoundingRectangle
    $compactTool = (ById 'RailReplay').Current.BoundingRectangle
    $compactBodyLeft = (ById 'OverviewTitle').Current.BoundingRectangle.Left
    Save-AppFrame '08-rail-compact'

    $bounds = (ById 'OverviewNav').Current.BoundingRectangle
    $hoverX = [int]($bounds.Left + [math]::Min($bounds.Width, 56 * $dpi) / 2)
    $hoverY = [int]($bounds.Top + $bounds.Height / 2)
    Move-Cursor $hoverX $hoverY
    Wait-ForText 'OverviewNavLabel' '生产总览'
    Wait-ForText 'RailBrandText' '装配线 A'
    $expandedNav = (ById 'OverviewNav').Current.BoundingRectangle
    $expandedAction = (ById 'RailActionTile').Current.BoundingRectangle
    $expandedTool = (ById 'RailReplay').Current.BoundingRectangle
    $expandedBodyLeft = (ById 'OverviewTitle').Current.BoundingRectangle.Left
    if ([math]::Abs($compactNav.Width / $dpi - 80) -gt 2 -or [math]::Abs($expandedNav.Width / $dpi - 226) -gt 2) {
        throw "Unexpected navigation rail widths: compact=$($compactNav.Width) expanded=$($expandedNav.Width)"
    }
    if ([math]::Abs($expandedNav.Left - $compactNav.Left) -gt 2 -or
        [math]::Abs($expandedNav.Top - $compactNav.Top) -gt 2 -or
        [math]::Abs($expandedBodyLeft - $compactBodyLeft) -gt 2) {
        throw 'Hover must preserve the navigation row anchor and the workspace position.'
    }
    if ($compactAction.Height -le $compactAction.Width -or $expandedAction.Width -lt 3 * $expandedAction.Height -or
        $expandedTool.Width -lt 3 * $compactTool.Width -or
        [math]::Abs($expandedAction.Bottom - $compactAction.Bottom) -gt 2) {
        throw 'The rail footer must reflow from a narrow vertical tile to a bottom-aligned horizontal action.'
    }
    $navLabelLeft = (ById 'OverviewNavLabel').Current.BoundingRectangle.Left
    $labelOffsets = [ordered]@{}
    foreach ($id in @('RailBrandText', 'StationNavLabel', 'NoticeNavLabel', 'SettingsNavLabel',
                      'RailReplayLabel', 'RailLockLabel', 'RailActionLabel')) {
        $label = ById $id
        if (!(On-Screen $label)) { throw "The expanded rail label $id is missing." }
        $offset = ($label.Current.BoundingRectangle.Left - $navLabelLeft) / $dpi
        if ([math]::Abs($offset) -gt 1) { throw "Expanded rail label $id is displaced by $offset DIP." }
        $labelOffsets[$id] = [math]::Round($offset, 1)
    }
    Record-Check 'expanded rail brand, menu and footer use the same label column' $labelOffsets
    Record-Check 'rail footer reflow and stationary hover layout' ([ordered]@{
        compactNavDip = [math]::Round($compactNav.Width / $dpi)
        expandedNavDip = [math]::Round($expandedNav.Width / $dpi)
        compactActionDip = "$([math]::Round($compactAction.Width / $dpi)) x $([math]::Round($compactAction.Height / $dpi))"
        expandedActionDip = "$([math]::Round($expandedAction.Width / $dpi)) x $([math]::Round($expandedAction.Height / $dpi))"
    })
    $tooltipType = [Windows.Automation.PropertyCondition]::new(
        $automation::ControlTypeProperty, [Windows.Automation.ControlType]::ToolTip)
    $hoverWatch = [Diagnostics.Stopwatch]::StartNew()
    Wait-Until {
        if ($root.FindFirst($descendants, $tooltipType)) { throw 'A tooltip obscured the expanded navigation rail.' }
        if (!(On-Screen (ById 'OverviewNavLabel'))) { throw 'The navigation rail closed while the pointer rested on the selected row.' }
        $hoverWatch.ElapsedMilliseconds -ge 1200
    } 'expanded rail remains readable on sustained hover' 4 | Out-Null
    Record-Check 'expanded rail remains readable on sustained hover'
    Save-AppFrame '09-rail-expanded'
    Move-Cursor ([int]($expandedNav.Right - 16 * $dpi)) $hoverY
    Assert-VisibleThroughRailDebounce 'OverviewNavLabel' 'Moving inside the expanded rail'
    Move-Cursor $bodyX $bodyY
    Wait-Until { -not (On-Screen (ById 'OverviewNavLabel')) } 'rail collapsed after pointer exit' | Out-Null
    Record-Check 'rail compact, hover expansion and collapse'

    $toggle = ById 'PaneToggleButton'
    if (On-Screen $toggle) { Click-At $toggle }
    else { Click-Desktop ([int]($titleBounds.Left + 24 * $dpi)) ([int]($titleBounds.Top + $titleBounds.Height / 2)) }
    Wait-ForText 'OverviewNavLabel' '生产总览'
    Move-Cursor $bodyX $bodyY
    Assert-VisibleThroughRailDebounce 'OverviewNavLabel' 'Moving outside the pinned rail'
    if ((On-Screen (ById 'RailPinButton')) -or (On-Screen (ById 'RailPinLabel'))) {
        throw 'The rail contains a second pin control.'
    }
    if (!(On-Screen (ById 'RailReplay')) -or !(On-Screen (ById 'RailLock'))) { throw 'Rail utility controls missing.' }
    Click-At (ById 'AllNotices')
    Wait-ForText 'NoticesTitle' '公告归档'
    Wait-ForText 'OverviewNavLabel' '生产总览'
    $rootRect = $root.Current.BoundingRectangle
    $pinnedNoticesLeft = (ById 'NoticesTitle').Current.BoundingRectangle.Left - $rootRect.Left
    $pinnedListRight = (ById 'NoticeList').Current.BoundingRectangle.Right
    if ($pinnedNoticesLeft -lt (210 * $dpi) -or $pinnedNoticesLeft -gt (320 * $dpi) -or $pinnedListRight -gt ($rootRect.Right + 2)) {
        throw "Pinned notices layout offset/clipping detected: left=$pinnedNoticesLeft right=$pinnedListRight winRight=$($rootRect.Right)"
    }
    Save-AppFrame '10-pinned-notices'
    $toggle = ById 'PaneToggleButton'
    if (On-Screen $toggle) { Click-At $toggle }
    else { Click-Desktop ([int]($titleBounds.Left + 24 * $dpi)) ([int]($titleBounds.Top + $titleBounds.Height / 2)) }
    Wait-Until { -not (On-Screen (ById 'OverviewNavLabel')) } 'rail closed from the TitleBar toggle' | Out-Null
    Wait-Until { (ById 'NoticesTitle').Current.BoundingRectangle.Left - $rootRect.Left -le 180 * $dpi } 'unpinned workspace geometry' | Out-Null
    $unpinnedNoticesLeft = (ById 'NoticesTitle').Current.BoundingRectangle.Left - $rootRect.Left
    $unpinnedListRight = (ById 'NoticeList').Current.BoundingRectangle.Right
    if ($unpinnedNoticesLeft -lt (70 * $dpi) -or $unpinnedNoticesLeft -gt (180 * $dpi) -or $unpinnedListRight -gt ($rootRect.Right + 2)) {
        throw "Unpinned notices layout drift/clipping detected: left=$unpinnedNoticesLeft right=$unpinnedListRight winRight=$($rootRect.Right)"
    }
    Button 'RailActionTile'
    Wait-ForText 'StationsTitle' '设备状态'
    Button 'OverviewNav'
    Reset-OverviewScroll
    Wait-ForText 'OverviewTitle' '生产总览'
    Record-Check 'TitleBar rail toggle, pinned navigation and unpin layout stability'
    Record-Check 'workspace rail uses the TitleBar toggle without a second footer pin'

    $original = Get-WindowRect
    $shortHeight = [int](590 * $dpi)
    if (($original.Bottom - $original.Top) -gt $shortHeight) {
        try {
            [void][DemoDesktop]::SetWindowPos($window, [IntPtr]::Zero, $original.Left, $original.Top,
                ($original.Right - $original.Left), $shortHeight, 0x14)
            Wait-Until {
                $action = (ById 'RailActionTile').Current.BoundingRectangle
                [math]::Abs($action.Height / $dpi - 76) -le 2
            } 'condensed rail on a short window' | Out-Null
            $shortNav = (ById 'OverviewNav').Current.BoundingRectangle
            $shortAction = (ById 'RailActionTile').Current.BoundingRectangle
            if ([math]::Abs($shortNav.Height / $dpi - 44) -gt 2) { throw 'Short-window navigation rows did not shrink to 44 DIP.' }
            if (($compactNav.Top - $shortNav.Top) -lt 40 * $dpi -or !(On-Screen (ById 'SettingsNav')) -or !(On-Screen (ById 'RailLock'))) {
                throw 'The short rail did not make space for its navigation and utility groups.'
            }
            Move-Cursor ([int]($shortNav.Left + $shortNav.Width / 2)) ([int]($shortNav.Top + $shortNav.Height / 2))
            Wait-ForText 'SettingsNavLabel' '应用设置'
            $shortExpandedNav = (ById 'OverviewNav').Current.BoundingRectangle
            $shortExpandedAction = (ById 'RailActionTile').Current.BoundingRectangle
            if ([math]::Abs($shortNav.Height - $shortExpandedNav.Height) -gt 2) { throw 'Short-window navigation rows changed height when expanded.' }
            if ([math]::Abs($shortAction.Bottom - $shortExpandedAction.Bottom) -gt 2) {
                throw 'The footer moved vertically when the short rail expanded.'
            }
            Save-AppFrame '10a-short-rail-expanded'
            Move-Cursor $bodyX $bodyY
            Wait-Until { -not (On-Screen (ById 'OverviewNavLabel')) } 'short rail collapse' | Out-Null
            Record-Check 'short-window rail spacing and footer anchoring' ([math]::Round($shortHeight / $dpi))
        }
        finally {
            [void][DemoDesktop]::SetWindowPos($window, [IntPtr]::Zero, $original.Left, $original.Top,
                ($original.Right - $original.Left), ($original.Bottom - $original.Top), 0x14)
            Wait-Until { [math]::Abs((Get-WindowRect).Bottom - $original.Bottom) -le 2 } 'restored rail window height' | Out-Null
        }
    }
}

<#
.SYNOPSIS
Get-AppFrameBounds  读取当前环境的核验输入。 / Reads verification inputs from the current environment.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Get-AppFrameBounds {
    $rect = [DemoDesktop+Rect]::new()
    if ([DemoDesktop]::DwmGetWindowAttribute($window, 9, [ref]$rect, 16) -ne 0) {
        [void][DemoDesktop]::GetWindowRect($window, [ref]$rect)
    }
    $bounds = [Drawing.Rectangle]::FromLTRB($rect.Left,$rect.Top,$rect.Right,$rect.Bottom)
    [Drawing.Rectangle]::Intersect($bounds, [Windows.Forms.SystemInformation]::VirtualScreen)
}

<#
.SYNOPSIS
Get-AppBitmap  读取当前环境的核验输入。 / Reads verification inputs from the current environment.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Get-AppBitmap {
    $bounds = Get-AppFrameBounds
    if ($bounds.Width -lt 300 -or $bounds.Height -lt 250) { throw 'Demo window is outside the interactive display.' }
    $bitmap = [Drawing.Bitmap]::new($bounds.Width,$bounds.Height)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    try { $graphics.CopyFromScreen($bounds.Location, [Drawing.Point]::Empty, $bounds.Size) }
    finally { $graphics.Dispose() }
    return $bitmap
}

<#
.SYNOPSIS
Save-AppFrame  处理当前脚本的中间结果。 / Processes intermediate results within this script.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Name
本次核验使用的 Name，按声明类型传入。 / Supply Name using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Save-AppFrame([string]$Name) {
    [void][DemoDesktop]::DwmFlush()
    $bitmap = Get-AppBitmap
    try { $bitmap.Save((Join-Path $OutputDirectory "$Name.png"), [Drawing.Imaging.ImageFormat]::Png) }
    finally { $bitmap.Dispose() }
}

<#
.SYNOPSIS
Show-OverviewElement  处理当前脚本的中间结果。 / Processes intermediate results within this script.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Id
本次核验使用的 Id，按声明类型传入。 / Supply Id using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Show-OverviewElement([string]$Id) {
    $viewer = Wait-Until { ById 'OverviewScroll' } 'overview scroll viewer'
    $scroll = $viewer.GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern)
    $frame = Get-AppFrameBounds
    $inViewport = {
        $item = ById $Id
        (On-Screen $item) -and $item.Current.BoundingRectangle.Bottom -le $frame.Bottom - 4
    }
    if (!(& $inViewport) -and $scroll.Current.VerticallyScrollable) {
        # The carousel is the final section of the overview.
        $scroll.SetScrollPercent(-1, 100)
    }
    Wait-Until $inViewport "$Id visible in the overview" | Out-Null
}

<#
.SYNOPSIS
Reset-OverviewScroll  处理当前脚本的中间结果。 / Processes intermediate results within this script.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Reset-OverviewScroll {
    $viewer = Wait-Until { ById 'OverviewScroll' } 'overview scroll viewer'
    $scroll = $viewer.GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern)
    if ($scroll.Current.VerticalScrollPercent -gt 0) {
        $scroll.SetScrollPercent(-1, 0)
        Wait-Until { $scroll.Current.VerticalScrollPercent -eq 0 } 'overview returned to the top' | Out-Null
    }
}

<#
.SYNOPSIS
Test-CarouselMediaControls  判断当前输入是否满足验证条件。 / Tests whether the current input meets the validation criteria.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Layout
本次核验使用的 Layout，按声明类型传入。 / Supply Layout using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Test-CarouselMediaControls([string]$Layout) {
    Show-OverviewElement 'FeatureDetails'
    $frame = Get-AppFrameBounds
    $art = (ById 'FeatureArtwork').Current.BoundingRectangle
    $previous = (ById 'PreviousFeature').Current.BoundingRectangle
    $next = (ById 'NextFeature').Current.BoundingRectangle
    $page = (ById 'FeaturePosition').Current.BoundingRectangle
    $heading = (ById 'FeatureTitle').Current.BoundingRectangle
    $summary = (ById 'FeatureSummary').Current.BoundingRectangle
    $dpi = $results.windowDpi / 96
    if (!$art -or $art.Width -lt $frame.Width * 0.7 -or
        [math]::Abs($previous.Width / $dpi - 40) -gt 1 -or [math]::Abs($next.Width / $dpi - 40) -gt 1 -or
        [math]::Abs($previous.Height - $previous.Width) -gt 1 -or [math]::Abs($next.Height - $next.Width) -gt 1 -or
        [math]::Abs(($previous.Left - $art.Left) / $dpi - 18) -gt 1 -or
        [math]::Abs(($next.Left - $previous.Right) / $dpi - 10) -gt 1 -or
        [math]::Abs(($previous.Bottom - $art.Bottom) / $dpi - 14) -gt 1 -or
        [math]::Abs($previous.Bottom - $next.Bottom) -gt 1 -or $page.Top -le $previous.Bottom -or
        $heading.Top -le $previous.Bottom -or $summary.Top -le $heading.Top -or $page.Right -ge $heading.Left) {
        throw "Carousel layout differs in $Layout. Art=$art Previous=$previous Next=$next Page=$page Heading=$heading Summary=$summary Frame=$frame."
    }

    $caption = (ById 'WorkbenchTitleBar').Current.BoundingRectangle
    Move-Cursor ([int]($caption.Left + $caption.Width * 0.5)) ([int]($caption.Top + $caption.Height * 0.5))
    Save-AppFrame "16-carousel-$Layout"
    Record-Check "carousel media controls in $Layout layout" ([ordered]@{
        ArtworkX = $art.Left - $frame.Left
        ArtworkY = $art.Top - $frame.Top
        ArtworkWidth = $art.Width
        ArtworkHeight = $art.Height
        PreviousX = $previous.Left - $frame.Left
        NextX = $next.Left - $frame.Left
        ButtonY = $previous.Top - $frame.Top
        PageY = $page.Top - $frame.Top
        SummaryY = $summary.Top - $frame.Top
        Diameter = $previous.Width
    })
}

<#
.SYNOPSIS
Wait-ForTitleBarSurface  在等待期限内观察目标状态。 / Observes the target state within the wait interval.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Red
本次核验使用的 Red，按声明类型传入。 / Supply Red using its declared parameter type.
.PARAMETER Green
本次核验使用的 Green，按声明类型传入。 / Supply Green using its declared parameter type.
.PARAMETER Blue
本次核验使用的 Blue，按声明类型传入。 / Supply Blue using its declared parameter type.
.PARAMETER Description
本次核验使用的 Description，按声明类型传入。 / Supply Description using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Wait-ForTitleBarSurface([int]$Red, [int]$Green, [int]$Blue, [string]$Description) {
    Wait-Until {
        $bitmap = Get-AppBitmap
        try {
            $pixel = $bitmap.GetPixel([int]($bitmap.Width * 0.60), [int](24 * $results.windowDpi / 96))
            $pixel.R -eq $Red -and $pixel.G -eq $Green -and $pixel.B -eq $Blue
        }
        finally { $bitmap.Dispose() }
    } $Description | Out-Null
}

<#
.SYNOPSIS
Wait-ForSelectedRailAccent  在等待期限内观察目标状态。 / Observes the target state within the wait interval.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Red
本次核验使用的 Red，按声明类型传入。 / Supply Red using its declared parameter type.
.PARAMETER Green
本次核验使用的 Green，按声明类型传入。 / Supply Green using its declared parameter type.
.PARAMETER Blue
本次核验使用的 Blue，按声明类型传入。 / Supply Blue using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Wait-ForSelectedRailAccent([int]$Red, [int]$Green, [int]$Blue) {
    Wait-Until {
        $nav = ById 'OverviewNav'
        if (!(On-Screen $nav)) { return }
        $row = $nav.Current.BoundingRectangle
        $frame = Get-AppFrameBounds
        $bitmap = Get-AppBitmap
        try {
            $dpi = $results.windowDpi / 96
            # The marker begins four DIP into the row and is four DIP wide in both states.
            $x = [int]($row.Left - $frame.Left + 6 * $dpi)
            if ($x -lt 0 -or $x -ge $bitmap.Width) { return }
            foreach ($fraction in @(0.25, 0.50, 0.75)) {
                $y = [int]($row.Top - $frame.Top + $row.Height * $fraction)
                if ($y -lt 0 -or $y -ge $bitmap.Height) { return }
                $pixel = $bitmap.GetPixel($x, $y)
                if ($pixel.R -ne $Red -or $pixel.G -ne $Green -or $pixel.B -ne $Blue) { return }
            }
            $true
        }
        finally { $bitmap.Dispose() }
    } 'rendered rail accent' | Out-Null
}

<#
.SYNOPSIS
Is-Accent  处理当前脚本的中间结果。 / Processes intermediate results within this script.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Color
本次核验使用的 Color，按声明类型传入。 / Supply Color using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Is-Accent($Color) {
    [math]::Abs($Color.R - 255) -lt 9 -and [math]::Abs($Color.G - 240) -lt 9 -and [math]::Abs($Color.B - 68) -lt 9
}

<#
.SYNOPSIS
Wait-ForSweep  在等待期限内观察目标状态。 / Observes the target state within the wait interval.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Wait-ForSweep {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    do {
        $bitmap = Get-AppBitmap
        try {
            $y = [int]($bitmap.Height * 0.84)
            $left = Is-Accent ($bitmap.GetPixel([int]($bitmap.Width * 0.14),$y))
            $middle = Is-Accent ($bitmap.GetPixel([int]($bitmap.Width * 0.36),$y))
            $right = Is-Accent ($bitmap.GetPixel([int]($bitmap.Width * 0.83),$y))
            if ($left -and $middle -and -not $right) {
                $bitmap.Save((Join-Path $OutputDirectory '02-sweep.png'), [Drawing.Imaging.ImageFormat]::Png)
                return
            }
        }
        finally { $bitmap.Dispose() }
        Start-Sleep -Milliseconds 35
    } while ($watch.Elapsed.TotalSeconds -lt 8)
    throw 'No rendered frame contained a partly complete left-to-right sweep.'
}

$demo = $null
try {
    $env:Demo__SimulateFirstLoadFailure = 'true'
    $env:Demo__StagePreviewMilliseconds = '700'
    if ($VerifyPersistedStartup) {
        $env:DfuiStorage__DataDirectory = Join-Path $OutputDirectory 'startup-preferences-data'
        New-Item $env:DfuiStorage__DataDirectory -ItemType Directory -Force | Out-Null
        $preferencePath = Join-Path $env:DfuiStorage__DataDirectory 'dfui-config.json'
        $initialPreferences = @'
{"schemaVersion":1,"themeMode":"Dark","accentColorHex":"#FFFFF044","isNavigationRailPinned":true,"customSections":{}}
'@
        [IO.File]::WriteAllText($preferencePath, $initialPreferences, [Text.UTF8Encoding]::new($false))
        $initialPreferencesHash = (Get-FileHash $preferencePath).Hash
        $initialPreferencesWriteTime = (Get-Item $preferencePath).LastWriteTimeUtc
    }
    $demo = Start-Process -FilePath $DemoPath -WorkingDirectory (Split-Path -Parent $DemoPath) -PassThru
    $results.demoProcessId = $demo.Id
    $window = Wait-Until {
        $demo.Refresh()
        if ($demo.HasExited) { throw "Demo exited during startup with code $($demo.ExitCode)." }
        if ($demo.MainWindowHandle -ne [IntPtr]::Zero) { $demo.MainWindowHandle }
    } 'Demo main window' 60
    $root = $automation::FromHandle($window)
    [void][DemoDesktop]::SetForegroundWindow($window)
    $results.windowDpi = [DemoDesktop]::GetDpiForWindow($window)
    if ($VerifyPersistedStartup) {
        $titleColor = Wait-Until {
            if (!(On-Screen (ById 'WorkbenchTitleBar'))) { return }
            $bitmap = Get-AppBitmap
            try {
                $color = $bitmap.GetPixel([int]($bitmap.Width * 0.60), [int](24 * $results.windowDpi / 96))
                if ($color.R -eq 255 -and $color.G -eq 255 -and $color.B -eq 255) { '#FFFFFF' }
                elseif ($color.R -eq 28 -and $color.G -eq 30 -and $color.B -eq 33) { '#1C1E21' }
            }
            finally { $bitmap.Dispose() }
        } 'first readable WinUI TitleBar surface'
        if ($titleColor -ne '#1C1E21') { throw "First readable TitleBar frame used $titleColor instead of the saved dark theme." }
        Record-Check 'first readable TitleBar frame uses persisted dark theme' $titleColor
    }

    $partial = Wait-Until {
        $progress = ById 'ProgressValue'
        if (!(On-Screen $progress) -or $progress.Current.Name -notmatch '^(\d{1,2})%$') { return }
        $percent = [int]$Matches[1]
        if ($percent -lt 15 -or $percent -gt 95) { return }
        $bitmap = Get-AppBitmap
        try {
            $dpiScale = $results.windowDpi / 96
            $bar = ById 'WorkbenchTitleBar'
            if (!$bar) { return }
            $top = [int]$bar.Current.BoundingRectangle.Height + 2
            $x = [int](5 * $dpiScale)
            $expected = $top + [int](($bitmap.Height - $top) * $percent / 100)
            $tolerance = [int](24 * $dpiScale)
            if ((Is-Accent ($bitmap.GetPixel($x, [math]::Max(0, $expected - $tolerance)))) -and
                !(Is-Accent ($bitmap.GetPixel($x, [math]::Min($bitmap.Height - 1, $expected + $tolerance))))) {
                $bitmap.Save((Join-Path $OutputDirectory '01-loading.png'), [Drawing.Imaging.ImageFormat]::Png)
                $progress.Current.Name
            }
        }
        finally { $bitmap.Dispose() }
    } 'intermediate vertical progress with matching colored pixels'
    Record-Check 'vertical progress text' $partial
    Wait-ForText 'StartupError' '工作区数据未能加载。请重试。'
    Record-Check 'fail once and offer retry'
    Button 'RetryStartup'
    $systemMotionEnabled = [DemoDesktop]::ClientAnimationsEnabled()
    $results.animationsEnabled = $systemMotionEnabled
    if ($RequireAnimatedSweep -or $systemMotionEnabled) { Wait-ForSweep; Record-Check 'rendered left-to-right sweep' }
    else {
        Wait-Until {
            $bitmap = Get-AppBitmap
            try {
                $y = [int]($bitmap.Height * 0.84)
                if ((Is-Accent ($bitmap.GetPixel([int]($bitmap.Width * 0.14), $y))) -and
                    (Is-Accent ($bitmap.GetPixel([int]($bitmap.Width * 0.36), $y)))) {
                    throw 'Startup drew a sweep while Windows animations were disabled.'
                }
            }
            finally { $bitmap.Dispose() }
            if ((On-Screen (ById 'LoginSubmitButton')) -and -not (On-Screen (ById 'StartupStatus'))) { $true }
        } 'reduced-motion login reveal' | Out-Null
        Record-Check 'Windows animations disabled' 'no yellow sweep in sampled frames before the login form'
    }

    # High-fidelity Hypergryph-inspired Login Gate verification (Password / Code / QR / Validation / Sign-In)
    Wait-Until {
        $login = ById 'LoginSubmitButton'
        if ((On-Screen $login) -and -not (On-Screen (ById 'StartupStatus'))) { $login }
    } 'login screen revealed after startup sweep' | Out-Null
    if (On-Screen (ById 'PaneToggleButton')) { throw 'The rail toggle is visible while signing in.' }
    Record-Check 'TitleBar rail toggle hidden before workspace sign-in'
    if ($VerifyPersistedStartup) {
        if ((Get-FileHash $preferencePath).Hash -ne $initialPreferencesHash -or
            (Get-Item $preferencePath).LastWriteTimeUtc -ne $initialPreferencesWriteTime) {
            throw 'Startup rewrote an unchanged preferences file.'
        }
        Record-Check 'startup leaves unchanged preferences untouched'
    }
    Save-AppFrame '02b-login-password'

    # Test unchecked agreement validation
    Button 'LoginSubmitButton'
    Wait-ForText 'LoginErrorText' '请先勾选同意工业终端操作规程与设备安全联锁协议。'

    # Test Verification Code tab + countdown
    Button 'LoginTabCode'
    Wait-Until { On-Screen (ById 'LoginSendCodeButton') } 'verification code tab' | Out-Null
    Save-AppFrame '02c-login-code'

    # Test 45-degree cut-corner QR Scan mode toggle
    Button 'LoginQrToggle'
    Wait-Until {
        $heading = ById 'LoginQrHeading'
        (On-Screen $heading) -and $heading.Current.Name -in '扫码 / 工卡登录', 'Scan a QR code or badge'
    } 'localized scan login heading' | Out-Null
    Save-AppFrame '02d-login-qr'

    # Return to Password mode, quick-fill Operator (OP-01) and sign in
    Button 'LoginQrToggle'
    Wait-Until { On-Screen (ById 'QuickFillOperator') } 'password mode restored' | Out-Null
    Button 'QuickFillOperator'
    Button 'LoginSubmitButton'

    Wait-Until {
        $nav = ById 'OverviewNav'
        if ($nav -and $nav.Current.IsEnabled -and -not (On-Screen (ById 'LoginSubmitButton'))) { $nav }
    } 'login completed and workspace enabled' | Out-Null
    Wait-ForText 'OperatorBadge' '李明 · 操作员'
    Record-Check 'Hypergryph-inspired login modes, validation and operator sign-in' 'OP-01'
    foreach ($obsolete in 'InputsNav', 'FeedbackNav', 'ControlLabNav') {
        if (ById $obsolete) { throw "The business Demo still exposes a Gallery route: $obsolete" }
    }
    Record-Check 'business navigation excludes control Gallery routes'
    if ($VerifyPersistedStartup) {
        $bar = (ById 'WorkbenchTitleBar').Current.BoundingRectangle
        Move-Cursor ([int]($bar.Left + $bar.Width / 2)) ([int]($bar.Bottom + 80 * $results.windowDpi / 96))
        Wait-ForText 'OverviewNavLabel' '生产总览'
        $rootLeft = $root.Current.BoundingRectangle.Left
        $contentLeft = (ById 'OverviewTitle').Current.BoundingRectangle.Left
        if ($contentLeft - $rootLeft -lt 220 * $results.windowDpi / 96) { throw 'Saved pin state did not reserve workspace space.' }
        Record-Check 'first workspace uses the saved pinned rail'
        $toggle = ById 'PaneToggleButton'
        if (On-Screen $toggle) { Click-At $toggle }
        else { Click-Desktop ([int]($bar.Left + 24 * $results.windowDpi / 96)) ([int]($bar.Top + $bar.Height / 2)) }
        Wait-Until { -not (On-Screen (ById 'OverviewNavLabel')) } 'unpin restored rail for normal acceptance' | Out-Null
    }

    Wait-ForText 'OverviewTitle' '生产总览'
    Wait-ForText 'TotalStationMetric' '6'
    Wait-ForText 'RunningStationMetric' '2'
    Wait-ForText 'AlertStationMetric' '2'
    Wait-ForHostOnline
    Record-Check 'reveal overview, catalog counts and IHost status' '6 / 2 / 2 / IHost'
    Save-AppFrame '03-overview'
    Test-NavigationRail
    Test-TitleBar
    if ($VerifySingleInstance) { Test-SingleInstance }

    Test-CarouselMediaControls 'wide'
    Wait-ForText 'FeatureTitle' '机器人装配工位例行保养'
    Wait-ForText 'FeaturePosition' '1 / 3'
    Button 'NextFeature'
    Wait-ForText 'FeatureTitle' '视觉检测复核清单已更新'
    Wait-ForText 'FeaturePosition' '2 / 3'
    Wait-ForText 'FeatureMeta' '质量  /  2026.11.28'
    Show-OverviewElement 'FeatureDetails'
    Button 'FeatureDetails'
    Wait-ForText 'NoticeDetailTitle' '视觉检测复核清单已更新'
    if ($VerifyFrameNavigation -and ((ById 'OverviewNav').Current.ItemStatus -ne '已选中' -or (On-Screen (ById 'OverviewTitle')))) {
        throw 'The overview detail route did not preserve its rail association or replace the visible page.'
    }
    Button 'NoticeBack'
    Show-OverviewElement 'FeatureTitle'
    Wait-ForText 'FeatureTitle' '视觉检测复核清单已更新'
    (ById 'NextFeature').SetFocus()
    [Windows.Forms.SendKeys]::SendWait('{LEFT}')
    Wait-ForText 'FeatureTitle' '机器人装配工位例行保养'
    Record-Check 'carousel, linked details and return'

    Button 'StationNav'
    Wait-ForText 'StationsTitle' '设备状态'
    if ((ById 'StationNav').Current.ItemStatus -ne '已选中') { throw 'Rail selection did not follow navigation.' }
    $telemetryBeat = Wait-Until {
        $el = ById 'TelemetryReadout'
        if ((On-Screen $el) -and $el.Current.Name -match 'IHost 遥测心跳 #\d+') { $el.Current.Name }
    } 'IHost BackgroundService live telemetry heartbeat'
    Record-Check 'IHost BackgroundService live telemetry heartbeat' $telemetryBeat
    foreach ($state in '运行中','待关注','故障','空闲','离线') {
        Wait-Until { $item = In-AppName $root $state; if (On-Screen $item) { $item } } "station state $state" | Out-Null
    }
    Record-Check 'device status labels and fault distinction'
    Save-AppFrame '04-stations'

    Button 'NoticeNav'
    Wait-ForText 'NoticesTitle' '公告归档'
    Wait-ForText 'NoticeCount' '5 条'
    $filter = ById 'NoticeCategory'
    $filter.SetFocus()
    ($filter.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)).Expand()
    [Windows.Forms.SendKeys]::SendWait('{HOME}{DOWN}{ENTER}')
    Wait-ForText 'NoticeCount' '2 条'
    $maintenance = Wait-Until { $item = In-AppName $root '备用输送单元保养记录归档'; if (On-Screen $item) { $item } } 'filtered maintenance notice'
    Click-At $maintenance
    Wait-ForText 'NoticeDetailTitle' '备用输送单元保养记录归档'
    if ($VerifyFrameNavigation -and ((ById 'NoticeNav').Current.ItemStatus -ne '已选中' -or (On-Screen (ById 'NoticesTitle')))) {
        throw 'The archive detail route did not preserve its rail association or replace the visible page.'
    }
    Save-AppFrame '05-detail'
    Button 'NoticeBack'
    Wait-ForText 'NoticeCount' '2 条'
    Record-Check 'archive filter, details and retained category'
    Save-AppFrame '06-archive'
    if ($VerifyFrameNavigation) {
        Button 'StationNav'
        Wait-ForText 'StationsTitle' '设备状态'
        Button 'NoticeNav'
        Wait-ForText 'NoticeCount' '2 条'
        Record-Check 'detail routes preserve rail selection and the archive ViewModel survives reentry'
        Test-ArchiveScrollRestored
    }

    # Wide-window regression check (width > MaxWidth 1260): ensure zero ScrollViewer+MaxWidth horizontal drift/clipping
    $origRect = Get-WindowRect
    $originalWidth = $root.Current.BoundingRectangle.Width
    $workArea = [Windows.Forms.Screen]::FromHandle($window).WorkingArea
    $wideW = [math]::Min($workArea.Width, 1460)
    $wideH = [math]::Min($workArea.Height, 820)
    [void][DemoDesktop]::SetWindowPos($window, [IntPtr]::Zero, $workArea.Left, $workArea.Top, $wideW, $wideH, 0x14)
    $wideRoot = Wait-Until {
        $bounds = $root.Current.BoundingRectangle
        if ([math]::Abs($bounds.Width - $wideW) -lt 24 * $results.windowDpi / 96) { $bounds }
    } 'wide window geometry'
    $wideLeft = (ById 'NoticesTitle').Current.BoundingRectangle.Left - $wideRoot.Left
    $wideRight = (ById 'NoticeList').Current.BoundingRectangle.Right
    if ($wideLeft -lt (70 * $results.windowDpi / 96) -or $wideLeft -gt (160 * $results.windowDpi / 96) -or $wideRight -gt ($wideRoot.Right + 2)) {
        throw "Wide-window notices drift/clipping detected: left=$wideLeft right=$wideRight winRight=$($wideRoot.Right)"
    }
    Save-AppFrame '11-wide-notices'
    [void][DemoDesktop]::SetWindowPos($window, [IntPtr]::Zero, $origRect.Left, $origRect.Top, ($origRect.Right - $origRect.Left), ($origRect.Bottom - $origRect.Top), 0x14)
    Wait-Until { [math]::Abs($root.Current.BoundingRectangle.Width - $originalWidth) -le 2 } 'restored window geometry' | Out-Null
    Record-Check 'wide-window layout without horizontal drift or clipping' ([int]$wideRoot.Width)

    # Settings page, role-based access gating (Operator disabled -> Lock -> Engineer enabled), Dark theme & global accent
    Button 'SettingsNav'
    Wait-ForText 'SettingsTitle' '应用设置'
    $engBtn = Wait-Until { ById 'EngineerParamButton' } 'EngineerParamButton in Settings'
    if ($engBtn.Current.IsEnabled) { throw 'EngineerParamButton should be disabled for Operator role.' }

    # Switch to Dark theme first, then test Dark Lock Screen + Engineer re-authentication!
    $themeBox = ById 'ThemeSelector'
    $themeBox.SetFocus()
    ($themeBox.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)).Expand()
    [Windows.Forms.SendKeys]::SendWait('{HOME}{DOWN}{ENTER}')
    Wait-ForTitleBarSurface 28 30 33 'dark TitleBar surface'
    Save-AppFrame '12-dark-settings'
    $darkBmp = Get-AppBitmap
    try {
        $sample = $darkBmp.GetPixel([int]($darkBmp.Width * 0.85), [int]($darkBmp.Height * 0.20))
        if ($sample.R -gt 60 -or $sample.G -gt 60 -or $sample.B -gt 60) {
            throw "Expected dark theme canvas pixel, got RGB($($sample.R),$($sample.G),$($sample.B))"
        }
    }
    finally { $darkBmp.Dispose() }

    # Lock workbench in Dark mode, verify Dark Login Screen, then sign in as Engineer (ENG-02)
    Button 'SettingsLockButton'
    Wait-Until { On-Screen (ById 'QuickFillEngineer') } 'dark lock screen login view' | Out-Null
    Save-AppFrame '12b-dark-login-lock'
    Button 'QuickFillEngineer'
    Button 'LoginSubmitButton'
    Wait-Until {
        $nav = ById 'OverviewNav'
        if ($nav -and $nav.Current.IsEnabled -and -not (On-Screen (ById 'LoginSubmitButton'))) { $nav }
    } 'engineer unlock succeeded' | Out-Null
    Wait-ForText 'OperatorBadge' '陈工 · 工程师'
    Button 'SettingsNav'
    Wait-ForText 'SettingsTitle' '应用设置'
    Wait-Until { $b = ById 'EngineerParamButton'; if ($b -and $b.Current.IsEnabled) { $b } } 'EngineerParamButton enabled for Engineer role' | Out-Null
    Button 'EngineerParamButton'
    Wait-Until { $b = ById 'EngineerParamButton'; if ($b -and $b.Current.Name -eq '已触发参数校准') { $b } } 'authorized calibration action' | Out-Null
    try { ((ById 'EngineerParamButton').GetCurrentPattern([Windows.Automation.ScrollItemPattern]::Pattern)).ScrollIntoView() } catch { }
    Save-AppFrame '12c-authorized-action'
    Record-Check 'role and Recipe.Edit gate the demo action across dark lock screen re-auth' 'OP-01(blocked) -> ENG-02(calibration invoked)'

    # Verify SQLite WAL stats & 5,000-row high-performance write benchmark + atomic JSON config save
    Button 'SaveConfigButton'
    Wait-Until {
        $cs = ById 'ConfigStatusText'
        if ($cs -and $cs.Current.Name -match '已原子保存') { $cs.Current.Name }
    } 'atomic JSON config saved' | Out-Null
    Button 'SqliteBenchmarkButton'
    $benchText = Wait-Until {
        $st = ById 'SqliteStatsText'
        if ($st -and $st.Current.Name -match 'WAL.*rows/s') { $st.Current.Name }
    } 'SQLite WAL 5k write benchmark result'
    Record-Check 'atomic JSON config store and WAL SQLite 5k write benchmark' $benchText
    $benchmarkAction = ById 'SqliteBenchmarkButton'
    $scrollItem = $null
    if ($benchmarkAction.TryGetCurrentPattern([Windows.Automation.ScrollItemPattern]::Pattern, [ref]$scrollItem)) {
        $scrollItem.ScrollIntoView()
        Wait-Until { On-Screen (ById 'SqliteBenchmarkButton') } 'Storage benchmark action visible' | Out-Null
    }
    Save-AppFrame '12c-dark-storage-bench'
    if ($VerifySettingsAccessibility) { Test-SettingsExpander }

    Button 'OverviewNav'
    Reset-OverviewScroll
    Wait-ForText 'OverviewTitle' '生产总览'
    Save-AppFrame '13-dark-overview'
    Button 'StationNav'
    Wait-ForText 'StationsTitle' '设备状态'
    Save-AppFrame '14-dark-stations'
    # Verify global accent color live switch (Cyan) and restore back to Yellow + Light
    Button 'SettingsNav'
    Wait-ForText 'SettingsTitle' '应用设置'
    Button 'AccentCyan'
    Button 'OverviewNav'
    Reset-OverviewScroll
    Wait-ForText 'OverviewTitle' '生产总览'
    Wait-ForSelectedRailAccent 0 217 245
    Save-AppFrame '15-dark-cyan-accent'
    Button 'SettingsNav'
    Wait-ForText 'SettingsTitle' '应用设置'
    if ($VerifyFrameNavigation) {
        $summary = Wait-Until { $item = ById 'SettingsSessionSummary'; if ($item.Current.Name -match '陈工.*ENG-02') { $item.Current.Name } } 'settings operator after reentry'
        $firstBeat = Wait-Until { $item = ById 'SettingsTelemetrySummary'; if ($item.Current.Name -match '心跳 #\d+') { $item.Current.Name } } 'settings ViewModel heartbeat'
        Wait-Until {
            $item = ById 'SettingsTelemetrySummary'
            if ($item.Current.Name -match '心跳 #\d+' -and $item.Current.Name -ne $firstBeat) { $true }
        } 'settings ViewModel receives a fresh heartbeat after reentry' 7 | Out-Null
        Record-Check 'settings ViewModel restores operator and heartbeat after reentry' $summary
    }
    Button 'AccentYellow'
    $themeBox = ById 'ThemeSelector'
    $themeBox.SetFocus()
    ($themeBox.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)).Expand()
    [Windows.Forms.SendKeys]::SendWait('{HOME}{ENTER}')
    Wait-ForTitleBarSurface 255 255 255 'light TitleBar surface'
    Record-Check 'DI settings page, dark theme and global accent color switch'

    Button 'OverviewNav'
    Reset-OverviewScroll
    Wait-ForText 'OverviewTitle' '生产总览'
    $workArea = [Windows.Forms.Screen]::FromHandle($window).WorkingArea
    [void][DemoDesktop]::SetWindowPos($window,[IntPtr]::Zero,$workArea.Left,$workArea.Top,650,[math]::Min(730,$workArea.Height),0x14)
    Wait-ForText 'OverviewTitle' '生产总览'
    Save-AppFrame '07-narrow'
    Test-CarouselMediaControls 'narrow'
    Wait-ForText 'FeatureTitle' '机器人装配工位例行保养'
    $rootBounds = $root.Current.BoundingRectangle
    foreach ($id in 'OverviewTitle','FeatureTitle','NextFeature') {
        $bounds = (ById $id).Current.BoundingRectangle
        if ($bounds.Left -lt $rootBounds.Left -or $bounds.Right -gt ($rootBounds.Right + 2)) {
            throw "Element extends beyond the narrow window: $id"
        }
    }
    Record-Check 'narrow window layout' ([int]$rootBounds.Width)

    Click-At (ById 'ReplayStartup')
    Wait-Until { $item = ById 'StartupStatus'; if (On-Screen $item) { $item } } 'manual startup replay' | Out-Null
    Wait-Until { $item = ById 'OverviewNav'; if ($item -and $item.Current.IsEnabled) { $item } } 'workspace after replay' | Out-Null
    Record-Check 'replay startup without repeating simulated failure'
    if ($VerifySecondaryWindow) {
        Test-SecondaryWindow
        if (![DemoDesktop]::PostMessage($window, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)) {
            throw 'Could not request primary window shutdown.'
        }
    } else {
        $titleBounds = (ById 'WorkbenchTitleBar').Current.BoundingRectangle
        Click-Desktop ([int]($titleBounds.Right - 23 * $results.windowDpi / 96)) ([int]($titleBounds.Top + $titleBounds.Height / 2))
    }
    if (!$demo.WaitForExit(7000)) { throw "Demo process $($demo.Id) did not exit within 7 seconds after the close request." }
    if ($demo.ExitCode -ne 0) {
        throw ('Demo process {0} exited with 0x{1:X8} ({1}).' -f $demo.Id, $demo.ExitCode)
    }
    if ($VerifySecondaryWindow) { Record-Check 'closing the primary drains the shared host and closes secondary windows' }
    Record-Check 'clean application shutdown'
}
catch {
    $results.error = $_.ToString()
    if ($window) { try { Save-AppFrame 'failure' } catch { } }
    throw
}
finally {
    if ($demo -and $demo.HasExited) { $results.demoExitCode = $demo.ExitCode }
    if ($demo -and !$demo.HasExited) { [void]$demo.CloseMainWindow() }
    $results | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 (Join-Path $OutputDirectory 'verification.json')
}
