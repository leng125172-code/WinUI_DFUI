param(
    [Parameter(Mandatory)][string]$FeedDirectory,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [Parameter(Mandatory)][string]$PackageVersion,
    [ValidateSet('x64','ARM64')][string]$Platform = 'x64',
    [string]$DotnetPath = 'dotnet',
    [string]$DependencySource,
    [string]$FallbackDirectory,
    [string]$WindowsSdkPackageVersionOverride
)
$ErrorActionPreference = 'Stop'
function Invoke-TemplateDotnet([string[]]$Arguments, [string]$LogPath) {
    # Windows PowerShell treats even an empty native stderr line as a terminating
    # error under Stop. Drain both streams and use the actual process exit code.
    $quoted = foreach ($argument in $Arguments) {
        $value = [regex]::Replace($argument, '(\\*)"', '$1$1\"')
        $value = [regex]::Replace($value, '(\\+)$', '$1$1')
        '"' + $value + '"'
    }
    $start = [Diagnostics.ProcessStartInfo]::new()
    $start.FileName = $DotnetPath
    $start.Arguments = $quoted -join ' '
    $start.UseShellExecute = $false
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.StandardOutputEncoding = [Text.UTF8Encoding]::new($false)
    $start.StandardErrorEncoding = [Text.UTF8Encoding]::new($false)
    $process = [Diagnostics.Process]::new()
    $process.StartInfo = $start
    try {
        if (!$process.Start()) { throw 'Could not start the dotnet CLI.' }
        $stdout = $process.StandardOutput.ReadToEndAsync()
        $stderr = $process.StandardError.ReadToEndAsync()
        $process.WaitForExit()
        [IO.File]::WriteAllText($LogPath, $stdout.GetAwaiter().GetResult() + $stderr.GetAwaiter().GetResult(), [Text.UTF8Encoding]::new($false))
        if ($process.ExitCode -ne 0) { throw "dotnet exited $($process.ExitCode); see $LogPath" }
    }
    finally { $process.Dispose() }
}
$feed = (Resolve-Path $FeedDirectory).Path
if (Test-Path $OutputDirectory) { throw 'Use a fresh output directory; preserve existing verification evidence.' }
$root = [IO.Path]::GetFullPath($OutputDirectory)
# Generated applications must never inherit the repository's Directory.Build/Packages files.
$ancestor = [IO.DirectoryInfo]::new($root).Parent
while ($null -ne $ancestor) {
    foreach ($name in 'Directory.Build.props','Directory.Build.targets','Directory.Packages.props') {
        if (Test-Path (Join-Path $ancestor.FullName $name)) { throw "Output inherits build configuration: $($ancestor.FullName)/$name" }
    }
    $ancestor = $ancestor.Parent
}
New-Item -ItemType Directory $root -Force | Out-Null
$hive = Join-Path $root 'template-hive'
$package = Join-Path $feed "WinUI.DFUI.Templates.$PackageVersion.nupkg"
if (!(Test-Path $package)) { throw "Missing local template package: $package" }
$records = @()
Add-Type -AssemblyName System.IO.Compression.FileSystem
$templateZip = [IO.Compression.ZipFile]::OpenRead($package)
try {
    $entry = @($templateZip.Entries | Where-Object { $_.FullName.EndsWith('/.template.config/template.json') })
    if ($entry.Count -ne 2 -or @($templateZip.Entries | Where-Object { $_.FullName -match '(^lib/|/bin/|/obj/)' }).Count) { throw 'Unexpected template package layout' }
    $names = @()
    foreach ($item in $entry) {
        $reader = [IO.StreamReader]::new($item.Open())
        try { $definition = $reader.ReadToEnd() | ConvertFrom-Json }
        finally { $reader.Dispose() }
        $names += $definition.shortName
        if ($definition.symbols.'dfui-version'.defaultValue -ne $PackageVersion) { throw 'Template default version must match its package version' }
        if ($definition.shortName -eq 'dfui-workbench' -and $definition.symbols.'with-auth'.defaultValue -ne 'true') { throw 'Workbench must enable authentication by default' }
    }
    if ((($names | Sort-Object) -join ',') -ne 'dfui-app,dfui-workbench') { throw 'Both template definitions must be present exactly once' }
}
finally { $templateZip.Dispose() }
try {
    Invoke-TemplateDotnet @('new','install',$package,'--debug:custom-hive',$hive) "$root/install.log"
    $cases = @(
        @{ Variant='app-default'; Template='dfui-app'; Sqlite=$false; Hmi=$false; Demo=$false; Auth=$true },
        @{ Variant='app-sqlite'; Template='dfui-app'; Sqlite=$true; Hmi=$false; Demo=$false; Auth=$true },
        @{ Variant='app-hmi'; Template='dfui-app'; Sqlite=$false; Hmi=$true; Demo=$false; Auth=$true },
        @{ Variant='app-full'; Template='dfui-app'; Sqlite=$true; Hmi=$true; Demo=$true; Auth=$true },
        @{ Variant='workbench-default'; Template='dfui-workbench'; Sqlite=$false; Hmi=$false; Demo=$false; Auth=$true },
        @{ Variant='workbench-full'; Template='dfui-workbench'; Sqlite=$true; Hmi=$true; Demo=$false; Auth=$true },
        @{ Variant='workbench-noauth'; Template='dfui-workbench'; Sqlite=$false; Hmi=$false; Demo=$false; Auth=$false },
        @{ Variant='workbench-noauth-full'; Template='dfui-workbench'; Sqlite=$true; Hmi=$true; Demo=$false; Auth=$false }
    )
    foreach ($case in $cases) {
        $variant = $case.Variant
        $template = $case.Template
        $workbench = $template -eq 'dfui-workbench'
        $name = if ($variant -eq 'app-full') { 'Factory.Console-1' } else { 'Template_' + $variant.Replace('-','_') }
        $path = Join-Path $root $variant
        $options = @()
        $sqlite = $case.Sqlite
        $hmi = $case.Hmi
        $demo = $case.Demo
        $auth = $case.Auth
        if ($workbench -and $variant -ne 'workbench-default') { $options += @('--with-auth', $auth.ToString().ToLowerInvariant()) }
        if ($sqlite) { $options += '--with-sqlite' }
        if ($hmi) { $options += '--with-hmi' }
        if ($demo) { $options += '--demo-auth' }
        Invoke-TemplateDotnet (@('new',$template,'-n',$name,'-o',$path,'--debug:custom-hive',$hive) + $options) "$root/$variant-generate.log"
        $project = Join-Path $path "$name.csproj"
        [xml]$xml = Get-Content $project -Raw
        $references = @($xml.Project.ItemGroup.PackageReference)
        if (@($xml.Project.ItemGroup.ProjectReference).Where({ $null -ne $_ }).Count) { throw 'Generated app depends on repository projects' }
        $storage = @($references | Where-Object { $_.Include -eq 'WinUI.DFUI.Storage.Sqlite' })
        if (($storage.Count -eq 1) -ne $sqlite) { throw 'SQLite option/reference mismatch' }
        $entry = Get-Content "$path/App.xaml.cs" -Raw
        if ($entry.Contains('AddDfuiSqlite()') -ne $sqlite) { throw 'Optional SQLite DI registration mismatch' }
        if ($workbench) {
            if ((Test-Path "$path/WorkbenchAuthenticator.cs") -ne $auth -or $entry.Contains('AddDfuiAuthenticator<WorkbenchAuthenticator>') -ne $auth) { throw 'Workbench auth option mismatch' }
            $shell = Get-Content "$path/MainWindow.xaml" -Raw
            $shellCode = Get-Content "$path/MainWindow.xaml.cs" -Raw
            if ($shell.Contains('IndustrialLoginView') -ne $auth -or $shellCode.Contains('IDfuiAuthService') -ne $auth) { throw 'Workbench login source mismatch' }
            if (!$shell.Contains('IndustrialNavigationRail') -or !$shell.Contains('StartupOverlay') -or !$entry.Contains('AddDfuiPage<Pages.SettingsPage>')) { throw 'Workbench shell/route missing' }
            $monitor = Get-Content "$path/Pages/MonitorPage.xaml" -Raw
            if ($monitor.Contains('IndustrialRadialGauge') -ne $hmi) { throw 'Workbench HMI option mismatch' }
            if ((Test-Path "$path/SampleAuthenticator.cs") -or $entry.Contains('SampleAuthenticator')) { throw 'Workbench must not accept starter demo credentials' }
        }
        else {
            if ((Test-Path "$path/Pages/HmiPage.xaml") -ne $hmi -or (Test-Path "$path/SampleAuthenticator.cs") -ne $demo) { throw 'Optional source mismatch' }
            if ($entry.Contains('AddDfuiAuthenticator<SampleAuthenticator>') -ne $demo -or $entry.Contains('AddDfuiPage<Pages.HmiPage>') -ne $hmi) { throw 'Optional DI registration mismatch' }
        }
        foreach ($ref in $references | Where-Object { $_.Include -like 'WinUI.DFUI.*' }) {
            if ($ref.Version -ne $PackageVersion) { throw 'Generated package version differs from local feed' }
        }
        if (Get-ChildItem $path -Recurse -File | Where-Object { $_.Extension -in '.cs','.xaml','.csproj' } | Select-String -Pattern 'DFUI_APP_NAMESPACE|DFUI_PACKAGE_VERSION|namespace DfuiStarter|namespace DfuiWorkbench') { throw 'Unexpanded template token' }
        $publish = Join-Path $root "$variant-publish"
        $restore = @("-p:RestoreAdditionalProjectSources=$feed", '-p:NuGetAudit=false')
        if ($DependencySource) { $restore += "-p:RestoreSources=$DependencySource" }
        if ($FallbackDirectory) { $restore += "-p:RestoreFallbackFolders=$FallbackDirectory" }
        if ($PSBoundParameters.ContainsKey('WindowsSdkPackageVersionOverride')) { $restore += "-p:WindowsSdkPackageVersion=$WindowsSdkPackageVersionOverride" }
        $rid = if ($Platform -eq 'ARM64') { 'win-arm64' } else { 'win-x64' }
        Invoke-TemplateDotnet (@('build',$project,'-c','Release',"-p:Platform=$Platform",'-warnaserror') + $restore) "$root/$variant-build.log"
        Invoke-TemplateDotnet (@('publish',$project,'-c','Release','--no-build',"-p:Platform=$Platform",'-r',$rid,'--self-contained','false','-o',$publish) + $restore) "$root/$variant-publish.log"
        $assetsPath = Join-Path $path 'obj/project.assets.json'
        $assets = Get-Content $assetsPath -Raw | ConvertFrom-Json
        $packageChecks = @()
        foreach ($part in @('Core','Controls') + $(if ($sqlite) { @('Storage.Sqlite') } else { @() })) {
            $lib = $assets.libraries.PSObject.Properties["WinUI.DFUI.$part/$PackageVersion"].Value
            if (!$lib -or $lib.type -ne 'package') { throw "Not a real NuGet consumer: $variant $part" }
            $nupkg = Join-Path $feed "WinUI.DFUI.$part.$PackageVersion.nupkg"
            $hash = [Security.Cryptography.SHA512]::Create()
            $stream = [IO.File]::OpenRead($nupkg)
            try { $packageHash = [Convert]::ToBase64String($hash.ComputeHash($stream)) }
            finally { $stream.Dispose(); $hash.Dispose() }
            if ($packageHash -ne $lib.sha512) { throw 'Generated app restored different package bytes' }
            $zip = [IO.Compression.ZipFile]::OpenRead($nupkg)
            try {
                $dll = @($zip.Entries | Where-Object { $_.FullName -match ('^lib/[^/]+/WinUI\.DFUI\.' + [regex]::Escape($part) + '\.dll$') })
                if ($dll.Count -ne 1) { throw 'Ambiguous DFUI assembly in package' }
                $hash = [Security.Cryptography.SHA256]::Create(); $stream = $dll[0].Open()
                try { $dllHash = ([BitConverter]::ToString($hash.ComputeHash($stream))).Replace('-','').ToLowerInvariant() }
                finally { $stream.Dispose(); $hash.Dispose() }
                if ((Get-FileHash "$publish/WinUI.DFUI.$part.dll" -Algorithm SHA256).Hash.ToLowerInvariant() -ne $dllHash) { throw 'Published app DFUI runtime differs from package' }
                $packageChecks += [pscustomobject]@{ Package="WinUI.DFUI.$part/$PackageVersion"; SHA512=$packageHash; AssemblySHA256=$dllHash; RuntimeMatched=$true }
            }
            finally { $zip.Dispose() }
        }
        if (!(Test-Path "$publish/$name.dll") -or !(Test-Path "$publish/$name.pri")) { throw 'Published WinUI assembly/resources missing' }
        $id = [regex]::Match($entry, 'options.AppId = "([^"]+)"').Groups[1].Value
        if ($id -notmatch '^Dfui\.(App|Workbench)\.[0-9a-fA-F-]{36}$') { throw 'Generated stable ASCII AppId missing' }
        $records += [pscustomobject]@{ Variant=$variant; Template=$template; WithAuth=$auth; Name=$name; Sqlite=$sqlite; Hmi=$hmi; DemoAuth=$demo; AppId=$id; Namespace=$xml.Project.PropertyGroup.RootNamespace; Platform=$Platform; Project=$project; Publish=$publish; AssemblySHA256=(Get-FileHash "$publish/$name.dll" -Algorithm SHA256).Hash.ToLowerInvariant(); AssetsSHA256=(Get-FileHash $assetsPath -Algorithm SHA256).Hash.ToLowerInvariant(); PackageReferences=@($references | ForEach-Object { "$($_.Include)/$($_.Version)" }); PackageChecks=$packageChecks }
    }
    if (@($records.AppId | Sort-Object -Unique).Count -ne $cases.Count) { throw 'Generated applications share the same AppId' }
    # Version overrides must update both templates, including optional storage.
    foreach ($template in 'dfui-app','dfui-workbench') {
        $probe = "$root/version-override-$template"
        Invoke-TemplateDotnet @('new',$template,'-n','VersionProbe','-o',$probe,'--with-sqlite','--dfui-version','9.8.7','--debug:custom-hive',$hive) "$root/version-override-$template.log"
        [xml]$override = Get-Content "$probe/VersionProbe.csproj" -Raw
        if (@($override.Project.ItemGroup.PackageReference | Where-Object { $_.Include -like 'WinUI.DFUI.*' -and $_.Version -ne '9.8.7' }).Count) { throw 'Version override left stale DFUI references' }
    }
    [pscustomobject]@{ Result='PASS'; Platform=$Platform; PackageVersion=$PackageVersion; TemplateSHA256=(Get-FileHash $package -Algorithm SHA256).Hash.ToLowerInvariant(); IndependentProjectCount=$cases.Count; Templates=@('dfui-app','dfui-workbench'); VersionOverride=$true; Variants=$records } | ConvertTo-Json -Depth 8 | Set-Content "$root/verification.json" -Encoding UTF8
}
finally {
    try {
        Invoke-TemplateDotnet @('new','uninstall','WinUI.DFUI.Templates','--debug:custom-hive',$hive) "$root/uninstall.log"
    }
    catch {
        # Preserve a generation/build exception instead of hiding it behind cleanup failure.
        $_ | Out-String | Add-Content "$root/cleanup-error.log"
    }
}
if (Test-Path "$root/cleanup-error.log") { throw 'Template cleanup failed; see cleanup-error.log.' }
Get-Content "$root/verification.json" -Raw
