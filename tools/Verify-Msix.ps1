[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Feed,
    [Parameter(Mandatory)][string]$OutputPath,
    [string]$DotNet = 'dotnet.exe',
    [string]$MakeAppx = 'makeappx.exe'
)

$ErrorActionPreference = 'Stop'
$feedPath = (Resolve-Path -LiteralPath $Feed).Path
$project = Join-Path (Split-Path -Parent $PSScriptRoot) 'tests\WinUI.DFUI.MsixSmoke\WinUI.DFUI.MsixSmoke.csproj'
$runId = [Guid]::NewGuid().ToString('N').Substring(0, 12)
$identity = "WinUI.DFUI.MsixProbe.$runId"
$work = Join-Path ([IO.Path]::GetTempPath()) "dfui-msix-$runId"
$publish = Join-Path $work 'publish'
$archive = Join-Path $work 'storage-probe.msix'
$output = [IO.Path]::GetFullPath($OutputPath)
New-Item -ItemType Directory -Path $work | Out-Null
$installed = $null
try {
    $publishArgs = @('publish', $project, '-c', 'Release', '-p:Platform=x64', '-r', 'win-x64', '--self-contained', 'true',
        '--artifacts-path', "$work\build", "-p:RestoreAdditionalProjectSources=$feedPath", '-o', $publish, '--verbosity', 'minimal')
    & $DotNet @publishArgs
    if ($LASTEXITCODE -ne 0) { throw 'Could not publish the MSIX consumer.' }
    $assets = Get-Content (Join-Path $work 'build\obj\WinUI.DFUI.MsixSmoke\project.assets.json') -Raw | ConvertFrom-Json

    $hashes = [ordered]@{}
    $references = @($assets.libraries.PSObject.Properties | Where-Object Name -like 'WinUI.DFUI.*/*')
    $modules = @($references | ForEach-Object { $_.Name.Split('/')[0] })
    if (Compare-Object @('WinUI.DFUI.Core', 'WinUI.DFUI.Storage.Sqlite') $modules) {
        throw "Unexpected package dependency closure: $($modules -join ', ')."
    }
    foreach ($reference in $references) {
        if ($reference.Value.type -ne 'package') { throw "Not a NuGet package: $($reference.Name)" }
        $package = Join-Path $feedPath (($reference.Name -replace '/', '.') + '.nupkg')
        $sha = [Security.Cryptography.SHA512]::Create()
        $stream = [IO.File]::OpenRead($package)
        try { $actual = [Convert]::ToBase64String($sha.ComputeHash($stream)) }
        finally { $stream.Dispose(); $sha.Dispose() }
        if ($actual -cne $reference.Value.sha512) { throw "Unexpected restored bytes: $($reference.Name)" }
        $hashes[$reference.Name] = (Get-FileHash $package -Algorithm SHA256).Hash.ToLowerInvariant()
    }

    Add-Type -AssemblyName System.Drawing
    foreach ($size in 44, 50, 150) {
        $icon = [Drawing.Bitmap]::new($size, $size)
        $graphics = [Drawing.Graphics]::FromImage($icon)
        try {
            $graphics.Clear([Drawing.Color]::Black)
            $icon.Save((Join-Path $publish "Logo$size.png"), [Drawing.Imaging.ImageFormat]::Png)
        }
        finally { $graphics.Dispose(); $icon.Dispose() }
    }

    @"
<?xml version="1.0" encoding="utf-8"?>
<Package xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10"
 xmlns:uap="http://schemas.microsoft.com/appx/manifest/uap/windows10"
 xmlns:rescap="http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities"
 IgnorableNamespaces="uap rescap">
  <Identity Name="$identity" Publisher="CN=DFUIStorageProbe, OID.2.25.311729368913984317654407730594956997722=1"
   Version="1.0.0.0" ProcessorArchitecture="x64" />
  <Properties><DisplayName>DFUI Storage Probe</DisplayName><PublisherDisplayName>DFUI</PublisherDisplayName><Logo>Logo50.png</Logo></Properties>
  <Dependencies><TargetDeviceFamily Name="Windows.Desktop" MinVersion="10.0.19041.0" MaxVersionTested="10.0.26100.0" /></Dependencies>
  <Resources><Resource Language="en-US" /></Resources>
  <Applications>
    <Application Id="App" Executable="WinUI.DFUI.MsixSmoke.exe" EntryPoint="Windows.FullTrustApplication">
      <uap:VisualElements DisplayName="DFUI Storage Probe" Description="Temporary package storage test"
       Square150x150Logo="Logo150.png" Square44x44Logo="Logo44.png" BackgroundColor="transparent" />
    </Application>
  </Applications>
  <Capabilities><rescap:Capability Name="runFullTrust" /></Capabilities>
</Package>
"@ | Set-Content (Join-Path $publish 'AppxManifest.xml') -Encoding UTF8

    & $MakeAppx pack /d $publish /p $archive /o | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'MakeAppx could not create the storage probe.' }
    if (Get-AppxPackage -Name $identity) { throw 'The generated fixture identity already exists.' }
    Add-AppxPackage -Path $archive -AllowUnsigned
    $installed = Get-AppxPackage -Name $identity
    if (!$installed) { throw 'The probe was not registered for the current Windows user.' }
    $packageFamily = $installed.PackageFamilyName
    $packageState = Join-Path $env:LOCALAPPDATA "Packages\$packageFamily\LocalState"

    Add-Type @'
using System;
using System.Runtime.InteropServices;

[ComImport, Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")]
internal class DfuiStorageActivationManager { }

[ComImport, Guid("2e941141-7f97-4756-ba1d-9decde894a3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IDfuiStorageActivationManager
{
    [PreserveSig] int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string appId,
      [MarshalAs(UnmanagedType.LPWStr)] string arguments, uint options, out uint processId);
}

public static class DfuiMsixStorageProbe
{
    public static uint Activate(string appId)
    {
        uint processId;
        var manager = (IDfuiStorageActivationManager)new DfuiStorageActivationManager();
        Marshal.ThrowExceptionForHR(manager.ActivateApplication(appId, "", 0, out processId));
        return processId;
    }
}
'@

    $runs = foreach ($name in 'first', 'restart') {
        $reportPath = Join-Path $packageState "probe-$name.json"
        $processId = [DfuiMsixStorageProbe]::Activate("$packageFamily!App")
        $process = Get-Process -Id $processId -ErrorAction SilentlyContinue
        if ($process) {
            try {
                if (!$process.WaitForExit(45000)) {
                    $process.Kill()
                    [void]$process.WaitForExit(5000)
                    throw "The $name probe did not finish."
                }
            }
            finally { $process.Dispose() }
        }
        if (!(Test-Path -LiteralPath $reportPath)) { throw "The $name probe did not write a report." }

        $result = Get-Content -LiteralPath $reportPath -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($result.Result -ne 'PASS' -or $result.PackageFamily -cne $packageFamily -or $result.ProcessId -ne $processId) {
            throw "The $name probe failed: $($result.Error)"
        }
        $result
    }
    if ($runs[0].RunId -cne $runs[1].PreviousRunId -or $runs[0].RunId -ceq $runs[1].RunId) {
        throw 'The second activation did not observe persisted state from the first launch.'
    }

    New-Item -ItemType Directory -Path (Split-Path -Parent $output) -Force | Out-Null
    [ordered]@{ Result = 'PASS'; PackageType = 'Temporary unsigned MSIX'; PackageHashes = $hashes; Activations = $runs } |
        ConvertTo-Json -Depth 9 | Set-Content -LiteralPath $output -Encoding UTF8
    $output
}
finally {
    if ($installed) {
        Remove-AppxPackage -Package $installed.PackageFullName
    }
    Remove-Item -LiteralPath $work -Recurse -Force
}
