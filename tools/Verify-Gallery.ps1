[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$GalleryPath,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$DotnetRoot,
    [int]$ExpectedDpi = 0,
    [Nullable[bool]]$ExpectedHighContrast,
    [switch]$SkipAppearanceSweep
)

# Run on an interactive Windows desktop, in STA. System contrast/scaling are
# observations, not simulated settings. A matrix controller sets/restores OS state.
$ErrorActionPreference = 'Stop'
if (![Environment]::UserInteractive -or [Diagnostics.Process]::GetCurrentProcess().SessionId -eq 0) { throw 'An interactive Windows desktop is required.' }
if ([Threading.Thread]::CurrentThread.ApartmentState -ne 'STA') { throw 'Run PowerShell in STA.' }
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
if (!('GalleryDesktop' -as [type])) {
    Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class GalleryDesktop {
 [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr window);
 [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr context);
 [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
}
'@
}
[void][GalleryDesktop]::SetProcessDpiAwarenessContext([IntPtr](-4))
$GalleryPath = [IO.Path]::GetFullPath($GalleryPath)
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
if (!(Test-Path $GalleryPath -PathType Leaf)) { throw 'Gallery executable not found.' }
if (@(Get-Process -Name WinUI.DFUI.Gallery -ErrorAction SilentlyContinue).Count) { throw 'Close the existing Gallery normally first; single-instance redirection must not validate a different build.' }
$depsPath = [IO.Path]::ChangeExtension($GalleryPath, '.deps.json')
$deps = Get-Content -Raw $depsPath | ConvertFrom-Json
$packages = @($deps.libraries.PSObject.Properties | Where-Object { $_.Name -like 'WinUI.DFUI.*/*' -and $_.Value.type -eq 'package' } | Select-Object -ExpandProperty Name)
foreach ($required in 'WinUI.DFUI.Core/', 'WinUI.DFUI.Controls/', 'WinUI.DFUI.Storage.Sqlite/', 'WinUI.DFUI.Diagnostics/') {
    if (!@($packages | Where-Object { $_.StartsWith($required) }).Count) { throw "Expected real NuGet dependency: $required" }
}
if ((Test-Path $OutputDirectory) -and @(Get-ChildItem -Force $OutputDirectory).Count) { throw 'Use an empty output directory to avoid mixing receipts.' }
New-Item -ItemType Directory -Force $OutputDirectory | Out-Null
$result = [ordered]@{ scope = 'Gallery basic desktop and appearance sweep'; status = 'Running'; processId = $null; executableSha256 = (Get-FileHash $GalleryPath -Algorithm SHA256).Hash; assemblySha256 = (Get-FileHash ([IO.Path]::ChangeExtension($GalleryPath, '.dll')) -Algorithm SHA256).Hash; packages = $packages; actualDpi = $null; highContrast = $null; checks = [Collections.Generic.List[object]]::new(); appearanceSweep = $(if ($SkipAppearanceSweep) { 'NotRun' } else { 'Requested' }); extendedExperiences = 'NotRun - use the stage acceptance matrix for login, reauth, numpad and diagnostics'; osSettingsChanged = $false; error = $null; closedNormally = $false }
$automation = [Windows.Automation.AutomationElement]
$descendants = [Windows.Automation.TreeScope]::Descendants
$owned = $null; $root = $null; $window = [IntPtr]::Zero
$oldRoot = $env:DOTNET_ROOT; $oldRoot64 = $env:DOTNET_ROOT_X64
$originalTheme = $null; $originalChinese = $false; $languageCaptured = $false; $originalAccentIndex = $null; $script:appearanceOpened = $false

function Save-Result { $result | ConvertTo-Json -Depth 12 | Set-Content -Encoding utf8 (Join-Path $OutputDirectory 'gallery-desktop.json') }
function Record([string]$Name, $Value = $true) { $result.checks.Add([ordered]@{ name = $Name; value = $Value }); Save-Result }
function Wait-Until([scriptblock]$Probe, [string]$Description, [int]$Seconds = 20) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    do {
        try { $value = & $Probe } catch [Windows.Automation.ElementNotAvailableException] { $value = $null }
        if ($value) { return $value }
        if ($owned -and $owned.HasExited) { throw "Gallery exited while waiting for $Description" }
        Start-Sleep -Milliseconds 70
    } while ($watch.Elapsed.TotalSeconds -lt $Seconds)
    throw "Timed out: $Description"
}
function ById([string]$Id) {
    $condition = [Windows.Automation.PropertyCondition]::new($automation::AutomationIdProperty, $Id)
    $found = $root.FindFirst($descendants, $condition)
    if ($found) { return $found }
    foreach ($top in $automation::RootElement.FindAll([Windows.Automation.TreeScope]::Children, [Windows.Automation.PropertyCondition]::new($automation::ProcessIdProperty, $owned.Id))) {
        $found = $top.FindFirst($descendants, $condition); if ($found) { return $found }
    }
}
function Visible($Element) { $Element -and !$Element.Current.IsOffscreen -and !$Element.Current.BoundingRectangle.IsEmpty }
function Invoke-Element($Element) {
    if (!$Element.Current.IsEnabled) { throw "Disabled element: $($Element.Current.AutomationId)" }
    $pattern = $null
    if ($Element.TryGetCurrentPattern([Windows.Automation.InvokePattern]::Pattern, [ref]$pattern)) { $pattern.Invoke() }
    elseif ($Element.TryGetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern, [ref]$pattern)) { $pattern.Select() }
    else { throw 'Element has no invoke or selection pattern.' }
}
function Ensure-Appearance([string]$Id) {
    if (Visible (ById $Id)) { return }
    $button = ById 'GalleryAppearance'
    if (Visible $button) { Invoke-Element $button; $script:appearanceOpened = $true }
    Wait-Until { $e = ById $Id; if (Visible $e) { $e } } "visible appearance tool $Id" | Out-Null
}
function Close-Appearance {
    if (!$script:appearanceOpened) { return }
    [void][GalleryDesktop]::SetForegroundWindow($window)
    if ([GalleryDesktop]::GetForegroundWindow() -ne $window) { throw 'Appearance keyboard target is not foreground.' }
    [Windows.Forms.SendKeys]::SendWait('{ESC}')
    if (Visible (ById 'GalleryAppearance')) { Wait-Until { !(Visible (ById 'GalleryTheme')) } 'appearance flyout closed' | Out-Null }
    $script:appearanceOpened = $false
}
function Button([string]$Id) {
    if ($Id -eq 'GalleryLanguage' -or $Id -like 'GalleryAccent*') { Ensure-Appearance $Id }
    Invoke-Element (Wait-Until { $e = ById $Id; if ($e -and $e.Current.IsEnabled) { $e } } $Id)
    if ($Id -eq 'GalleryLanguage') { Close-Appearance }
}
function Selection($Combo) {
    $items = @($Combo.GetCurrentPattern([Windows.Automation.SelectionPattern]::Pattern).Current.GetSelection())
    if ($items.Count) { return $items[0].Current.Name }
}
function Select-Combo([string]$Id, [string]$Name) {
    if ($Id -eq 'GalleryTheme') { Ensure-Appearance $Id }
    $combo = Wait-Until { ById $Id } $Id
    if ((Selection $combo) -eq $Name) { return }
    ($combo.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)).Expand()
    $item = Wait-Until {
        foreach ($top in $automation::RootElement.FindAll([Windows.Automation.TreeScope]::Children, [Windows.Automation.PropertyCondition]::new($automation::ProcessIdProperty, $owned.Id))) {
            foreach ($e in $top.FindAll($descendants, [Windows.Automation.PropertyCondition]::new($automation::NameProperty, $Name))) {
                if ((Visible $e) -and $e.Current.ControlType -eq [Windows.Automation.ControlType]::ListItem) { return $e }
            }
        }
    } "$Id option $Name"
    Invoke-Element $item
    Wait-Until { if ((Selection (ById $Id)) -eq $Name) { $true } } "$Id selected $Name" | Out-Null
}
function Navigate([string]$Category, [string]$Entry, [string]$Title) {
    Close-Appearance
    if (!(Visible (ById ('GalleryNavCategory_' + $Category)))) {
        $toggle = ById 'PART_PaneToggleButton'; if ($toggle -and $toggle.Current.IsEnabled) { Invoke-Element $toggle }
    }
    $group = Wait-Until { ById ('GalleryNavCategory_' + $Category) } $Category
    $expand = $null
    if ($group.TryGetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern, [ref]$expand)) { $expand.Expand() }
    Invoke-Element (Wait-Until { ById ('GalleryNav_' + $Entry) } $Entry)
    Wait-Until { $h = ById 'GallerySampleTitle'; if ($h -and $h.Current.Name -eq $Title) { $h } } "sample $Entry" | Out-Null
}
function Copy-Code([string]$Name, [string]$Language) {
    Button $(if ($Language -eq 'XAML') { 'GalleryXamlTab' } else { 'GalleryCSharpTab' })
    Button 'GalleryCopy'
    Wait-Until { $e = ById 'Copied'; if ($e -and $e.Current.Name -eq 'Copied') { $true } } 'copy feedback' | Out-Null
    $text = [Windows.Forms.Clipboard]::GetText()
    if ([string]::IsNullOrWhiteSpace($text)) { throw 'Clipboard is empty after copy.' }
    $code = ById 'GalleryCodeText'
    if (!$code -or !$code.Current.Name.Contains($text)) { throw 'Clipboard differs from rendered source.' }
    [IO.File]::WriteAllText((Join-Path $OutputDirectory ($Name + $(if ($Language -eq 'XAML') { '.xaml.txt' } else { '.cs.txt' }))), $text)
    Record "copy.$Name.$Language" $text.Length
    return $text
}
function Screenshot([string]$Name) {
    Close-Appearance
    [void][GalleryDesktop]::SetForegroundWindow($window)
    if ([GalleryDesktop]::GetForegroundWindow() -ne $window) { throw 'Cannot confirm Gallery foreground for screenshot.' }
    $bounds = $root.Current.BoundingRectangle
    $image = [Drawing.Bitmap]::new([int]$bounds.Width, [int]$bounds.Height)
    try {
        $graphics = [Drawing.Graphics]::FromImage($image)
        try { $graphics.CopyFromScreen([int]$bounds.Left, [int]$bounds.Top, 0, 0, $image.Size) } finally { $graphics.Dispose() }
        $image.Save((Join-Path $OutputDirectory ($Name + '.png')), [Drawing.Imaging.ImageFormat]::Png)
    } finally { $image.Dispose() }
}

try {
    if (!$DotnetRoot) {
        $userDotnet = Join-Path $env:LOCALAPPDATA 'Microsoft/dotnet'
        if (Test-Path (Join-Path $userDotnet 'dotnet.exe')) { $DotnetRoot = $userDotnet }
    }
    if ($DotnetRoot) { $env:DOTNET_ROOT = $env:DOTNET_ROOT_X64 = $DotnetRoot }
    $owned = Start-Process -FilePath $GalleryPath -WorkingDirectory (Split-Path $GalleryPath) -PassThru
    $result.processId = $owned.Id
    $window = Wait-Until { $owned.Refresh(); if ($owned.MainWindowHandle -ne [IntPtr]::Zero) { $owned.MainWindowHandle } } 'owned Gallery window' 45
    $root = $automation::FromHandle($window)
    if ($root.Current.ProcessId -ne $owned.Id -or $owned.MainModule.FileName -ne $GalleryPath) { throw 'Running Gallery identity mismatch.' }
    Wait-Until { ById 'GalleryHomeTitle' } 'home without login' | Out-Null
    Record 'startup.home.no-login'
    $result.actualDpi = [GalleryDesktop]::GetDpiForWindow($window)
    $accessibility = [Windows.UI.ViewManagement.AccessibilitySettings, Windows.UI.ViewManagement, ContentType=WindowsRuntime]::new()
    $result.highContrast = $accessibility.HighContrast
    if ($ExpectedDpi -gt 0 -and $result.actualDpi -ne $ExpectedDpi) { throw 'Actual window DPI differs from expected DPI.' }
    if ($null -ne $ExpectedHighContrast -and $result.highContrast -ne $ExpectedHighContrast) { throw 'Actual system high contrast differs from expected.' }
    Ensure-Appearance 'GalleryLanguage'
    $originalChinese = (ById 'GalleryLanguage').Current.Name -eq 'English'
    $languageCaptured = $true
    if ($originalChinese) { Button 'GalleryLanguage' }
    Ensure-Appearance 'GalleryTheme'
    $originalTheme = Selection (ById 'GalleryTheme')
    Navigate 'Storage' 'configuration' 'Configuration and options'
    Button 'GalleryRun'
    $accent = Wait-Until { $e = ById 'GalleryOutcome'; if ($e -and $e.Current.Name -match '#[0-9A-Fa-f]{6,8}') { $Matches[0].ToUpperInvariant() } } 'original accent from read-only configuration sample'
    $accent = $accent -replace '^#FF(?=[0-9A-F]{6}$)', '#'
    $presetHex = @('#FFF044','#FF8A1C','#00D9F5','#22D37A','#4C8DFF')
    $presetIndex = [Array]::IndexOf($presetHex, $accent)
    if ($presetIndex -ge 0) { $originalAccentIndex = $presetIndex }
    Record 'original.accent' $accent

    # Exercise the actual search input and keyboard submission; do not navigate by a hidden route.
    $search = (ById 'GallerySearch').FindFirst($descendants, [Windows.Automation.PropertyCondition]::new($automation::ControlTypeProperty, [Windows.Automation.ControlType]::Edit))
    $search.SetFocus(); ($search.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern)).SetValue('IndustrialDataTable')
    [void][GalleryDesktop]::SetForegroundWindow($window)
    if ([GalleryDesktop]::GetForegroundWindow() -ne $window) { throw 'Search keyboard target is not foreground.' }
    [Windows.Forms.SendKeys]::SendWait('{ENTER}')
    Wait-Until { $h = ById 'GallerySampleTitle'; if ($h -and $h.Current.Name -eq 'Data table') { $h } } 'search Data table' | Out-Null
    Record 'search.real-submit'
    $search = (ById 'GallerySearch').FindFirst($descendants, [Windows.Automation.PropertyCondition]::new($automation::ControlTypeProperty, [Windows.Automation.ControlType]::Edit))
    ($search.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern)).SetValue('')

    $samples = @(@('Input','parameters','Parameter editor'), @('Navigation','tabs','Native tab navigation'), @('Data','table','Data table'), @('Hmi','gauge','Radial and level gauge'), @('Feedback','feedback','Native feedback'), @('Security','access','Roles and permissions'), @('Storage','configuration','Configuration and options'), @('Start','getting-started','Getting started and templates'))
    $themes = if ($SkipAppearanceSweep) { @($originalTheme) } else { @('Light','Dark','System') }
    foreach ($theme in $themes) {
        Select-Combo 'GalleryTheme' $theme
        foreach ($sample in $samples) {
            Navigate $sample[0] $sample[1] $sample[2]
            if ($sample[1] -ne 'getting-started' -and !(ById 'PropertiesTitle')) { throw 'Live properties panel missing.' }
            $prefix = $theme + '-' + $sample[1]
            if ($sample[1] -eq 'getting-started') {
                Button 'GalleryTemplateCopy'
                Wait-Until { $e = ById 'GalleryTemplateCopied'; if ($e -and $e.Current.Name -eq 'Copied') { $true } } 'template copy feedback' | Out-Null
                $text = [Windows.Forms.Clipboard]::GetText().Replace("`r`n", "`n")
                $install = (ById 'GalleryInstallCommand').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value
                $create = (ById 'GalleryCreateCommand').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value
                if ($text -ne ($install + "`n`n" + $create)) { throw 'Copied template commands differ from the preview.' }
                [IO.File]::WriteAllText((Join-Path $OutputDirectory ($prefix + '.cli.txt')), $text)
                Record "copy.$prefix.CLI" $text.Length
            }
            else { $xaml = Copy-Code $prefix 'XAML'; $csharp = Copy-Code $prefix 'C#' }
            if ($sample[1] -ne 'getting-started') {
                Select-Combo 'GalleryState' 'Disabled'
                Record "state.$prefix.disabled"
                Select-Combo 'GalleryState' 'Default'
            }
            Screenshot $prefix
            Record "category.$prefix"
        }
    }
    Navigate 'Hmi' 'gauge' 'Radial and level gauge'
    $value = ById 'GalleryValue'
    ($value.GetCurrentPattern([Windows.Automation.RangeValuePattern]::Pattern)).SetValue(72)
    $code = Copy-Code 'gauge-72' 'XAML'
    if (!$code.Contains('Value="72"')) { throw 'Gauge live property did not reach copied markup.' }
    if (!$SkipAppearanceSweep -and $null -ne $originalAccentIndex) { foreach ($index in 0..4) { Button ('GalleryAccent' + $index); Screenshot ('accent-' + $index); Record ('accent.' + $index) } }
    else { Record 'accent.sweep' 'NotRun - appearance sweep skipped or custom color has no preset restoration path' }
    Button 'GalleryLanguage'
    Wait-Until { $h = ById 'GallerySampleTitle'; if ($h -and $h.Current.Name -eq '环形与液位仪表') { $h } } 'same page in Chinese' | Out-Null
    Record 'language.retains-page'
    Button 'GalleryLanguage'
    $result.status = 'PASS_BASIC'
}
catch { $result.status = 'FAIL'; $result.error = $_.Exception.ToString(); throw }
finally {
    try {
        if ($owned) {
            if (!$owned.HasExited) {
                if ($root -and $languageCaptured) {
                    Ensure-Appearance 'GalleryLanguage'
                    if ((ById 'GalleryLanguage').Current.Name -eq 'English') { Button 'GalleryLanguage' }
                    if ($originalTheme) { Select-Combo 'GalleryTheme' $originalTheme }
                    if ($null -ne $originalAccentIndex) { Button ('GalleryAccent' + $originalAccentIndex) }
                    Close-Appearance
                    if ($originalChinese) { Button 'GalleryLanguage' }
                }
                [void]$owned.CloseMainWindow()
                $result.closedNormally = $owned.WaitForExit(20000)
            }
            if (!$result.closedNormally -or !$owned.HasExited -or $owned.ExitCode -ne 0) { $result.status = 'FAIL'; $result.error = 'Owned Gallery exited early or did not close with exit code zero.' }
        }
    } catch { $result.status = 'FAIL'; $result.error = $_.Exception.ToString() }
    # Restoration failures must not skip normal shutdown of the owned process.
    if ($owned -and !$owned.HasExited) {
        try {
            [void]$owned.CloseMainWindow(); $result.closedNormally = $owned.WaitForExit(20000)
            if (!$result.closedNormally -or $owned.ExitCode -ne 0) { $result.status = 'FAIL'; $result.error = 'Owned Gallery shutdown failed.' }
        } catch { $result.status = 'FAIL'; $result.error = $_.Exception.ToString() }
    }
    $env:DOTNET_ROOT = $oldRoot; $env:DOTNET_ROOT_X64 = $oldRoot64
    Save-Result
}
if ($result.status -ne 'PASS_BASIC') { throw $result.error }
