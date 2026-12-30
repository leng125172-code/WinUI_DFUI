# ============================================================================
# 文件名称 / File Name   : Verify-Templates.ps1
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-04
# 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
#                          2026-12-21 Codex 核对可选登录参数说明 / Verify optional authentication parameter docs
#                          2026-12-30 Codex 检查登录覆盖层和初始标题 / Check sign-in coverage and initial captions
#                          2026-12-30 Codex 从实际桥接包核对 Core 版本 / Check the Core version from the actual bridge
# 功能说明 / Description : 执行 Verify-Templates.ps1 对应的工程核验。
#                          Runs the project checks defined by Verify-Templates.ps1.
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
执行 Verify-Templates.ps1 对应的工程核验。 / Runs the project checks defined by Verify-Templates.ps1.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER FeedDirectory
本次核验使用的 FeedDirectory，按声明类型传入。 / Supply FeedDirectory using its declared parameter type.
.PARAMETER OutputDirectory
本次核验使用的 OutputDirectory，按声明类型传入。 / Supply OutputDirectory using its declared parameter type.
.PARAMETER PackageVersion
本次核验使用的 PackageVersion，按声明类型传入。 / Supply PackageVersion using its declared parameter type.
.PARAMETER Platform
本次核验使用的 Platform，按声明类型传入。 / Supply Platform using its declared parameter type.
.PARAMETER DotnetPath
本次核验使用的 DotnetPath，按声明类型传入。 / Supply DotnetPath using its declared parameter type.
.PARAMETER DependencySource
本次核验使用的 DependencySource，按声明类型传入。 / Supply DependencySource using its declared parameter type.
.PARAMETER FallbackDirectory
本次核验使用的 FallbackDirectory，按声明类型传入。 / Supply FallbackDirectory using its declared parameter type.
.PARAMETER WindowsSdkPackageVersionOverride
本次核验使用的 WindowsSdkPackageVersionOverride，按声明类型传入。 / Supply WindowsSdkPackageVersionOverride using its declared parameter type.
.PARAMETER CommunicationFeedDirectory
本次核验使用的 CommunicationFeedDirectory，按声明类型传入。 / Supply CommunicationFeedDirectory using its declared parameter type.
.PARAMETER CommunicationBridgeFeedDirectory
本次核验使用的 CommunicationBridgeFeedDirectory，按声明类型传入。 / Supply CommunicationBridgeFeedDirectory using its declared parameter type.
.PARAMETER CommunicationPackageVersion
本次核验使用的 CommunicationPackageVersion，按声明类型传入。 / Supply CommunicationPackageVersion using its declared parameter type.
.PARAMETER NuGetConfigPath
本次核验使用的 NuGetConfigPath，按声明类型传入。 / Supply NuGetConfigPath using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>

param(
    [Parameter(Mandatory)][string]$FeedDirectory,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [Parameter(Mandatory)][string]$PackageVersion,
    [ValidateSet('x64','ARM64')][string]$Platform = 'x64',
    [string]$DotnetPath = 'dotnet',
    [string]$DependencySource,
    [string]$FallbackDirectory,
    [string]$WindowsSdkPackageVersionOverride,
    [string]$CommunicationFeedDirectory,
    [string]$CommunicationBridgeFeedDirectory,
    [string]$CommunicationPackageVersion,
    [string]$NuGetConfigPath
)
$ErrorActionPreference = 'Stop'
<#
.SYNOPSIS
Get-ArchiveHashes  读取当前环境的核验输入。 / Reads verification inputs from the current environment.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Path
本次核验使用的 Path，按声明类型传入。 / Supply Path using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Get-ArchiveHashes([string]$Path) {
    $sha256 = [Security.Cryptography.SHA256]::Create()
    $sha512 = [Security.Cryptography.SHA512]::Create()
    $stream = [IO.File]::OpenRead($Path)
    try {
        $hash256 = ([BitConverter]::ToString($sha256.ComputeHash($stream))).Replace('-','').ToLowerInvariant()
        $stream.Position = 0
        $hash512 = [Convert]::ToBase64String($sha512.ComputeHash($stream))
        return [pscustomobject]@{ SHA256=$hash256; SHA512=$hash512 }
    }
    finally { $stream.Dispose(); $sha256.Dispose(); $sha512.Dispose() }
}
<#
.SYNOPSIS
Get-ReviewedPackageIndex  读取当前环境的核验输入。 / Reads verification inputs from the current environment.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER ConfigPath
本次核验使用的 ConfigPath，按声明类型传入。 / Supply ConfigPath using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Get-ReviewedPackageIndex([string]$ConfigPath) {
    [xml]$config = Get-Content $ConfigPath -Raw
    $base = Split-Path $ConfigPath
    $index = @{}
    foreach ($item in @($config.configuration.packageSources.add)) {
        $value = [string]$item.value
        if (!$value -or $value -match '^[a-zA-Z][a-zA-Z0-9+.-]*://') { throw 'Template evidence requires only local NuGet package sources.' }
        $source = if ([IO.Path]::IsPathRooted($value)) { [IO.Path]::GetFullPath($value) } else { [IO.Path]::GetFullPath((Join-Path $base $value)) }
        if (!(Test-Path $source -PathType Container)) { throw "NuGet package source is missing: $source" }
        foreach ($archivePath in Get-ChildItem $source -Filter '*.nupkg' -File) {
            if ($archivePath.Name.EndsWith('.snupkg', [StringComparison]::OrdinalIgnoreCase)) { continue }
            $archive = [IO.Compression.ZipFile]::OpenRead($archivePath.FullName)
            try {
                $nuspec = @($archive.Entries | Where-Object { $_.FullName -notmatch '/' -and $_.FullName.EndsWith('.nuspec', [StringComparison]::OrdinalIgnoreCase) })
                if ($nuspec.Count -ne 1) { throw "Package has an ambiguous nuspec: $($archivePath.Name)" }
                $reader = [IO.StreamReader]::new($nuspec[0].Open())
                try { [xml]$metadata = $reader.ReadToEnd() }
                finally { $reader.Dispose() }
                $id = [string]$metadata.package.metadata.id
                $version = [string]$metadata.package.metadata.version
                if (!$id -or !$version) { throw "Package identity is missing: $($archivePath.Name)" }
                # [AI-Note] 只读取桥接清单，不从模板默认值推断其他预览批次的 Core 版本。
                # [AI-Note] Read the selected bridge manifest. Other previews may require another Core version.
                $corePins = @()
                if ($id -eq 'WinUI.DFUI.Communication.DfuiBridge') {
                    $corePins = @($metadata.SelectNodes("/*[local-name()='package']/*[local-name()='metadata']/*[local-name()='dependencies']//*[local-name()='dependency']") |
                        Where-Object { $_.id -eq 'WinUI.DFUI.Core' } | ForEach-Object { [string]$_.version })
                }
            }
            finally { $archive.Dispose() }
            $key = ($id + '/' + $version).ToLowerInvariant()
            $hashes = Get-ArchiveHashes $archivePath.FullName
            if ($index.ContainsKey($key) -and $index[$key].SHA256 -ne $hashes.SHA256) { throw "Conflicting reviewed package bytes: $id/$version" }
            $index[$key] = [pscustomobject]@{ Id=$id; Version=$version; Path=$archivePath.FullName; SHA256=$hashes.SHA256; SHA512=$hashes.SHA512; CorePins=$corePins }
        }
    }
    return $index
}
<#
.SYNOPSIS
Test-RestoredPackages  判断当前输入是否满足验证条件。 / Tests whether the current input meets the validation criteria.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Assets
本次核验使用的 Assets，按声明类型传入。 / Supply Assets using its declared parameter type.
.PARAMETER CacheDirectory
本次核验使用的 CacheDirectory，按声明类型传入。 / Supply CacheDirectory using its declared parameter type.
.PARAMETER ReviewedPackages
本次核验使用的 ReviewedPackages，按声明类型传入。 / Supply ReviewedPackages using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
function Test-RestoredPackages([object]$Assets, [string]$CacheDirectory, [hashtable]$ReviewedPackages) {
    $verified = @()
    foreach ($library in $Assets.libraries.PSObject.Properties) {
        if ($library.Value.type -ne 'package') { continue }
        $separator = $library.Name.LastIndexOf('/')
        if ($separator -le 0) { throw "Invalid package asset key: $($library.Name)" }
        $id = $library.Name.Substring(0, $separator)
        $version = $library.Name.Substring($separator + 1)
        $key = $library.Name.ToLowerInvariant()
        if (!$ReviewedPackages.ContainsKey($key)) { throw "Resolved package is absent from reviewed local feeds: $($library.Name)" }
        $reviewed = $ReviewedPackages[$key]
        $packageRoot = Join-Path (Join-Path $CacheDirectory $id.ToLowerInvariant()) $version.ToLowerInvariant()
        $cachedArchive = Join-Path $packageRoot ($id.ToLowerInvariant() + '.' + $version.ToLowerInvariant() + '.nupkg')
        $cachedSha512 = Join-Path $packageRoot ($id.ToLowerInvariant() + '.' + $version.ToLowerInvariant() + '.nupkg.sha512')
        if (!(Test-Path $cachedArchive -PathType Leaf) -or !(Test-Path $cachedSha512 -PathType Leaf)) { throw "Fresh cache archive evidence is missing: $($library.Name)" }
        $cached = Get-ArchiveHashes $cachedArchive
        if ($cached.SHA256 -ne $reviewed.SHA256 -or $cached.SHA512 -ne $reviewed.SHA512 -or
            (Get-Content $cachedSha512 -Raw).Trim() -ne $reviewed.SHA512) { throw "Fresh cache differs from reviewed package bytes: $($library.Name)" }
        $verified += [pscustomobject]@{ Package=$library.Name; SHA256=$reviewed.SHA256; SHA512=$reviewed.SHA512 }
    }
    return @($verified)
}
<#
.SYNOPSIS
Invoke-TemplateDotnet  执行检查并保留进程结果。 / Runs a check and retains its outcome.
.DESCRIPTION
仅对当前输入与运行环境作结论，错误不得被当作成功。 / Scope results to the supplied inputs and environment. Propagate failures.
.PARAMETER Arguments
本次核验使用的 Arguments，按声明类型传入。 / Supply Arguments using its declared parameter type.
.PARAMETER LogPath
本次核验使用的 LogPath，按声明类型传入。 / Supply LogPath using its declared parameter type.
.INPUTS
按参数声明接收输入。 / Inputs follow the parameter block.
.OUTPUTS
结果供调用方判定，错误按脚本的异常策略处理。 / The caller consumes the result under the script error policy.
#>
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
$communicationArguments = @($CommunicationFeedDirectory, $CommunicationBridgeFeedDirectory, $CommunicationPackageVersion, $NuGetConfigPath)
$communicationEnabled = @($communicationArguments | Where-Object { ![string]::IsNullOrWhiteSpace($_) }).Count -gt 0
if ($communicationEnabled -and @($communicationArguments | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count -gt 0) {
    throw 'Communication template evidence requires both feeds, its exact preview version, and the reviewed NuGet config.'
}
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
if ($communicationEnabled) {
    $communicationFeed = (Resolve-Path $CommunicationFeedDirectory).Path
    $communicationBridgeFeed = (Resolve-Path $CommunicationBridgeFeedDirectory).Path
    $nugetConfig = (Resolve-Path $NuGetConfigPath).Path
    $reviewedPackages = Get-ReviewedPackageIndex $nugetConfig
    $sdkReferencePackages = @($reviewedPackages.Values | Where-Object { $_.Id -eq 'Microsoft.Windows.SDK.NET.Ref' })
    if ($sdkReferencePackages.Count -ne 1) { throw 'Reviewed feeds must contain exactly one Windows SDK reference version.' }
    $reviewedWindowsSdkVersion = $sdkReferencePackages[0].Version
    if ($PSBoundParameters.ContainsKey('WindowsSdkPackageVersionOverride') -and
        $WindowsSdkPackageVersionOverride -ne $reviewedWindowsSdkVersion) {
        throw 'Windows SDK override differs from the reviewed offline package.'
    }
    $WindowsSdkPackageVersionOverride = $reviewedWindowsSdkVersion
    foreach ($identity in 'WinUI.DFUI.Communication.Abstractions','WinUI.DFUI.Communication','WinUI.DFUI.Communication.DfuiBridge') {
        if (!$reviewedPackages.ContainsKey(($identity + '/' + $CommunicationPackageVersion).ToLowerInvariant())) {
            throw "Reviewed feeds do not contain the required communication package: $identity/$CommunicationPackageVersion"
        }
    }
    $bridgeKey = ('WinUI.DFUI.Communication.DfuiBridge/' + $CommunicationPackageVersion).ToLowerInvariant()
    $pins = $reviewedPackages[$bridgeKey].CorePins
    if ($pins.Count -ne 1 -or $pins[0] -cne "[$PackageVersion]") {
        throw "DFUI1002 DfuiBridge $CommunicationPackageVersion requires WinUI.DFUI.Core '$($pins -join ', ')'. Check --dfui-version $PackageVersion and the exact bridge pin."
    }
}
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
        if ($definition.symbols.'with-communication'.defaultValue -ne 'false' -or $definition.symbols.'communication-version'.defaultValue -ne '0.0.0-sdkpreview') { throw 'Communication template option must remain explicit and disabled by default' }
        if ($definition.shortName -eq 'dfui-workbench' -and $definition.symbols.'with-auth'.defaultValue -ne 'true') { throw 'Workbench must enable authentication by default' }
    }
    if ((($names | Sort-Object) -join ',') -ne 'dfui-app,dfui-workbench') { throw 'Both template definitions must be present exactly once' }
}
finally { $templateZip.Dispose() }
try {
    Invoke-TemplateDotnet @('new','install',$package,'--debug:custom-hive',$hive) "$root/install.log"
    $cases = @(
        @{ Variant='app-default'; Template='dfui-app'; Sqlite=$false; Hmi=$false; Demo=$false; Auth=$true; Communication=$false },
        @{ Variant='app-sqlite'; Template='dfui-app'; Sqlite=$true; Hmi=$false; Demo=$false; Auth=$true; Communication=$false },
        @{ Variant='app-hmi'; Template='dfui-app'; Sqlite=$false; Hmi=$true; Demo=$false; Auth=$true; Communication=$false },
        @{ Variant='app-full'; Template='dfui-app'; Sqlite=$true; Hmi=$true; Demo=$true; Auth=$true; Communication=$false },
        @{ Variant='workbench-default'; Template='dfui-workbench'; Sqlite=$false; Hmi=$false; Demo=$false; Auth=$true; Communication=$false },
        @{ Variant='workbench-full'; Template='dfui-workbench'; Sqlite=$true; Hmi=$true; Demo=$false; Auth=$true; Communication=$false },
        @{ Variant='workbench-noauth'; Template='dfui-workbench'; Sqlite=$false; Hmi=$false; Demo=$false; Auth=$false; Communication=$false },
        @{ Variant='workbench-noauth-full'; Template='dfui-workbench'; Sqlite=$true; Hmi=$true; Demo=$false; Auth=$false; Communication=$false }
    )
    if ($communicationEnabled) {
        $cases += @{ Variant='app-communication'; Template='dfui-app'; Sqlite=$false; Hmi=$false; Demo=$false; Auth=$true; Communication=$true }
        $cases += @{ Variant='workbench-communication'; Template='dfui-workbench'; Sqlite=$false; Hmi=$false; Demo=$false; Auth=$true; Communication=$true }
    }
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
        $communication = $case.Communication
        if ($workbench -and $variant -ne 'workbench-default') { $options += @('--with-auth', $auth.ToString().ToLowerInvariant()) }
        if ($sqlite) { $options += '--with-sqlite' }
        if ($hmi) { $options += '--with-hmi' }
        if ($demo) { $options += '--demo-auth' }
        if ($communication) { $options += @('--with-communication','--communication-version',$CommunicationPackageVersion) }
        Invoke-TemplateDotnet (@('new',$template,'-n',$name,'-o',$path,'--debug:custom-hive',$hive) + $options) "$root/$variant-generate.log"
        $project = Join-Path $path "$name.csproj"
        [xml]$xml = Get-Content $project -Raw
        $references = @($xml.Project.ItemGroup.PackageReference)
        if (@($xml.Project.ItemGroup.ProjectReference).Where({ $null -ne $_ }).Count) { throw 'Generated app depends on repository projects' }
        $storage = @($references | Where-Object { $_.Include -eq 'WinUI.DFUI.Storage.Sqlite' })
        if (($storage.Count -eq 1) -ne $sqlite) { throw 'SQLite option/reference mismatch' }
        $communicationReferences = @($references | Where-Object { $_.Include -in 'WinUI.DFUI.Communication.Abstractions','WinUI.DFUI.Communication','WinUI.DFUI.Communication.DfuiBridge' })
        if (($communicationReferences.Count -eq 3) -ne $communication -or
            ($communication -and @($communicationReferences | Where-Object { $_.Version -ne "[$CommunicationPackageVersion]" }).Count)) { throw 'Communication option/reference mismatch' }
        $communicationSource = "$path/Communication/CommunicationModule.cs"
        if ((Test-Path $communicationSource) -ne $communication) { throw 'Communication option/source mismatch' }
        $entry = Get-Content "$path/App.xaml.cs" -Raw
        if ($entry.Contains('AddDfuiSqlite()') -ne $sqlite) { throw 'Optional SQLite DI registration mismatch' }
        if ($entry.Contains('AddTemplateCommunication()') -ne $communication) { throw 'Optional communication DI registration mismatch' }
        if ($communication) {
            $module = Get-Content $communicationSource -Raw
            foreach ($guard in 'options.EnableConnections = false','options.EnablePolling = false','options.EnableWrites = false') {
                if (!$module.Contains($guard)) { throw "Communication template lost its fail-closed default: $guard" }
            }
            if (!$module.Contains('AddTemplateCommunicationObservability')) { throw 'Communication template lost its explicit DFUI bridge hook' }
        }
        # [AI-Note] 首帧由模板展开后的 XAML 决定，启动回调晚于窗口激活。
        # [AI-Note] Check generated XAML because the window activates before the startup callback runs.
        $shell = Get-Content "$path/MainWindow.xaml" -Raw
        $layout = ([xml]$shell).SelectSingleNode("/*[local-name()='Window']/*[local-name()='Grid']")
        $caption = $layout.SelectSingleNode("*[local-name()='TitleBar']")
        $workspaceName = if ($workbench) { 'IndustrialNavigationRail' } else { 'NavigationView' }
        $workspace = $layout.SelectSingleNode("*[local-name()='$workspaceName']")
        $login = $layout.SelectSingleNode("*[local-name()='IndustrialLoginView']")
        $startupName = if ($workbench) { 'StartupOverlay' } else { 'ProgressRing' }
        $startupLayer = $layout.SelectSingleNode("*[local-name()='$startupName']")
        if (!$caption -or $caption.GetAttribute('Title') -or $caption.GetAttribute('Background') -ne 'Transparent' -or
            $caption.GetAttribute('AutomationProperties.AutomationId') -ne 'AppTitleBar' -or
            !$workspace -or $workspace.GetAttribute('Visibility') -ne 'Collapsed' -or $workspace.GetAttribute('IsEnabled') -ne 'False' -or
            !$startupLayer -or $startupLayer.GetAttribute('Grid.RowSpan') -ne '2') {
            throw "Template exposes workspace or caption at startup ($variant)"
        }
        if (([bool]$login -ne $auth) -or ($auth -and ($login.GetAttribute('Grid.RowSpan') -ne '2' -or
            $login.GetAttribute('Grid.Row') -notin @('', '0') -or $login.GetAttribute('AutomationProperties.AutomationId') -ne 'LoginGate'))) {
            throw "Template sign-in coverage mismatch ($variant)"
        }
        if ($workbench) {
            $sessionLabel = $caption.SelectSingleNode(".//*[local-name()='TextBlock']")
            if ($caption.GetAttribute('IsPaneToggleButtonVisible') -ne 'False' -or !$sessionLabel -or
                $sessionLabel.GetAttribute('Visibility') -ne 'Collapsed') { throw "Initial menu or session is visible ($variant)" }
            if ((Test-Path "$path/WorkbenchAuthenticator.cs") -ne $auth -or $entry.Contains('AddDfuiAuthenticator<WorkbenchAuthenticator>') -ne $auth) { throw 'Workbench auth option mismatch' }
            $shellCode = Get-Content "$path/MainWindow.xaml.cs" -Raw
            if ($shell.Contains('IndustrialLoginView') -ne $auth -or $shellCode.Contains('IDfuiAuthService') -ne $auth) { throw 'Workbench login source mismatch' }
            if ($shellCode.Contains('<param name="auth">') -ne $auth) { throw 'Workbench login parameter documentation mismatch' }
            if (!$shell.Contains('IndustrialNavigationRail') -or !$shell.Contains('StartupOverlay') -or !$entry.Contains('AddDfuiPage<Pages.SettingsPage>')) { throw 'Workbench shell/route missing' }
            $monitor = Get-Content "$path/Pages/MonitorPage.xaml" -Raw
            if ($monitor.Contains('IndustrialRadialGauge') -ne $hmi) { throw 'Workbench HMI option mismatch' }
            if ((Test-Path "$path/SampleAuthenticator.cs") -or $entry.Contains('SampleAuthenticator')) { throw 'Workbench must not accept starter demo credentials' }
        }
        else {
            if ((Test-Path "$path/Pages/HmiPage.xaml") -ne $hmi -or (Test-Path "$path/SampleAuthenticator.cs") -ne $demo) { throw 'Optional source mismatch' }
            if ($entry.Contains('AddDfuiAuthenticator<SampleAuthenticator>') -ne $demo -or $entry.Contains('AddDfuiPage<Pages.HmiPage>') -ne $hmi) { throw 'Optional DI registration mismatch' }
        }
        foreach ($ref in $references | Where-Object { $_.Include -like 'WinUI.DFUI.*' -and $_.Include -notlike 'WinUI.DFUI.Communication*' }) {
            if ($ref.Version -ne "[$PackageVersion]") { throw 'Generated package version is not exact-pinned to the local feed' }
        }
        if (Get-ChildItem $path -Recurse -File | Where-Object { $_.Extension -in '.cs','.xaml','.csproj' } | Select-String -Pattern 'DFUI_APP_NAMESPACE|DFUI_PACKAGE_VERSION|DFUI_COMMUNICATION_PACKAGE_VERSION|namespace DfuiStarter|namespace DfuiWorkbench') { throw 'Unexpanded template token' }
        $publish = Join-Path $root "$variant-publish"
        $restore = @("-p:RestoreAdditionalProjectSources=$feed", '-p:NuGetAudit=false')
        if ($DependencySource) { $restore += "-p:RestoreSources=$DependencySource" }
        if ($FallbackDirectory) { $restore += "-p:RestoreFallbackFolders=$FallbackDirectory" }
        if ($PSBoundParameters.ContainsKey('WindowsSdkPackageVersionOverride')) { $restore += "-p:WindowsSdkPackageVersion=$WindowsSdkPackageVersionOverride" }
        $rid = if ($Platform -eq 'ARM64') { 'win-arm64' } else { 'win-x64' }
        $packageCache = Join-Path (Join-Path $root 'nuget-cache') $variant
        if ($communicationEnabled) {
            $sdkReferenceProperty = "-p:WindowsSdkPackageVersion=$WindowsSdkPackageVersionOverride"
            $runtimePackProperty = '-p:EnableRuntimePackDownload=false'
            Invoke-TemplateDotnet @('restore',$project,'--configfile',$nugetConfig,'--packages',$packageCache,'--runtime',$rid,"-p:Platform=$Platform",$sdkReferenceProperty,$runtimePackProperty,'-p:SelfContained=false','-p:NuGetAudit=false','--force-evaluate','-warnaserror') "$root/$variant-restore.log"
            Invoke-TemplateDotnet @('build',$project,'-c','Release',"-p:Platform=$Platform",$sdkReferenceProperty,$runtimePackProperty,'-p:SelfContained=false','--no-restore','-warnaserror') "$root/$variant-build.log"
            Invoke-TemplateDotnet @('publish',$project,'-c','Release','--no-build',"-p:Platform=$Platform",$sdkReferenceProperty,$runtimePackProperty,'-r',$rid,'--self-contained','false','-o',$publish) "$root/$variant-publish.log"
        }
        else {
            Invoke-TemplateDotnet (@('build',$project,'-c','Release',"-p:Platform=$Platform",'-warnaserror') + $restore) "$root/$variant-build.log"
            Invoke-TemplateDotnet (@('publish',$project,'-c','Release','--no-build',"-p:Platform=$Platform",'-r',$rid,'--self-contained','false','-o',$publish) + $restore) "$root/$variant-publish.log"
        }
        $assetsPath = Join-Path $path 'obj/project.assets.json'
        $assets = Get-Content $assetsPath -Raw | ConvertFrom-Json
        $verifiedPackages = if ($communicationEnabled) { @(Test-RestoredPackages $assets $packageCache $reviewedPackages) } else { @() }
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
        if ($communication) {
            foreach ($identity in 'WinUI.DFUI.Communication.Abstractions','WinUI.DFUI.Communication','WinUI.DFUI.Communication.DfuiBridge') {
                $lib = $assets.libraries.PSObject.Properties["$identity/$CommunicationPackageVersion"].Value
                if (!$lib -or $lib.type -ne 'package') { throw "Not a real communication NuGet consumer: $variant $identity" }
                $packageFeed = if ($identity -eq 'WinUI.DFUI.Communication.DfuiBridge') { $communicationBridgeFeed } else { $communicationFeed }
                $nupkg = Join-Path $packageFeed "$identity.$CommunicationPackageVersion.nupkg"
                $packageHashes = Get-ArchiveHashes $nupkg
                if ($packageHashes.SHA512 -ne $lib.sha512) { throw "Generated app restored different communication package bytes: $identity" }
                $zip = [IO.Compression.ZipFile]::OpenRead($nupkg)
                try {
                    $dll = @($zip.Entries | Where-Object { $_.FullName -match ('^lib/[^/]+/' + [regex]::Escape($identity) + '\.dll$') })
                    if ($dll.Count -ne 1) { throw "Ambiguous communication assembly in package: $identity" }
                    $hash = [Security.Cryptography.SHA256]::Create(); $stream = $dll[0].Open()
                    try { $dllHash = ([BitConverter]::ToString($hash.ComputeHash($stream))).Replace('-','').ToLowerInvariant() }
                    finally { $stream.Dispose(); $hash.Dispose() }
                    if (!(Test-Path "$publish/$identity.dll") -or (Get-FileHash "$publish/$identity.dll" -Algorithm SHA256).Hash.ToLowerInvariant() -ne $dllHash) { throw "Published communication runtime differs from package: $identity" }
                    $packageChecks += [pscustomobject]@{ Package="$identity/$CommunicationPackageVersion"; SHA512=$packageHashes.SHA512; AssemblySHA256=$dllHash; RuntimeMatched=$true }
                }
                finally { $zip.Dispose() }
            }
        }
        if (!(Test-Path "$publish/$name.dll") -or !(Test-Path "$publish/$name.pri")) { throw 'Published WinUI assembly/resources missing' }
        $id = [regex]::Match($entry, 'options.AppId = "([^"]+)"').Groups[1].Value
        if ($id -notmatch '^Dfui\.(App|Workbench)\.[0-9a-fA-F-]{36}$') { throw 'Generated stable ASCII AppId missing' }
        $verifiedFingerprint = $null
        if ($verifiedPackages.Count) {
            $joined = @($verifiedPackages | Sort-Object Package | ForEach-Object { "$($_.Package)|$($_.SHA256)" }) -join "`n"
            $algorithm = [Security.Cryptography.SHA256]::Create()
            try { $digest = $algorithm.ComputeHash([Text.Encoding]::UTF8.GetBytes($joined)) }
            finally { $algorithm.Dispose() }
            $verifiedFingerprint = ([BitConverter]::ToString($digest)).Replace('-','').ToLowerInvariant()
        }
        $records += [pscustomobject]@{ Variant=$variant; Template=$template; WithAuth=$auth; Name=$name; Sqlite=$sqlite; Hmi=$hmi; DemoAuth=$demo; Communication=$communication; AppId=$id; Namespace=$xml.Project.PropertyGroup.RootNamespace; Platform=$Platform; Project=$project; Publish=$publish; AssemblySHA256=(Get-FileHash "$publish/$name.dll" -Algorithm SHA256).Hash.ToLowerInvariant(); AssetsSHA256=(Get-FileHash $assetsPath -Algorithm SHA256).Hash.ToLowerInvariant(); PackageReferences=@($references | ForEach-Object { "$($_.Include)/$($_.Version)" }); PackageChecks=$packageChecks; VerifiedPackageCount=$verifiedPackages.Count; VerifiedPackageFingerprint=$verifiedFingerprint }
    }
    if (@($records.AppId | Sort-Object -Unique).Count -ne $cases.Count) { throw 'Generated applications share the same AppId' }
    # Version overrides must update both templates, including optional storage.
    foreach ($template in 'dfui-app','dfui-workbench') {
        $probe = "$root/version-override-$template"
        Invoke-TemplateDotnet @('new',$template,'-n','VersionProbe','-o',$probe,'--with-sqlite','--dfui-version','9.8.7','--debug:custom-hive',$hive) "$root/version-override-$template.log"
        [xml]$override = Get-Content "$probe/VersionProbe.csproj" -Raw
        if (@($override.Project.ItemGroup.PackageReference | Where-Object { $_.Include -like 'WinUI.DFUI.*' -and $_.Version -ne '[9.8.7]' }).Count) { throw 'Version override left stale or non-exact DFUI references' }
    }
    if ($communicationEnabled) {
        foreach ($template in 'dfui-app','dfui-workbench') {
            $probe = "$root/communication-version-override-$template"
            Invoke-TemplateDotnet @('new',$template,'-n','CommunicationVersionProbe','-o',$probe,'--with-communication','--communication-version','9.8.7','--debug:custom-hive',$hive) "$root/communication-version-override-$template.log"
            [xml]$override = Get-Content "$probe/CommunicationVersionProbe.csproj" -Raw
            $communicationReferences = @($override.Project.ItemGroup.PackageReference | Where-Object { $_.Include -in 'WinUI.DFUI.Communication.Abstractions','WinUI.DFUI.Communication','WinUI.DFUI.Communication.DfuiBridge' })
            if ($communicationReferences.Count -ne 3 -or @($communicationReferences | Where-Object { $_.Version -ne '[9.8.7]' }).Count) { throw 'Communication version override left stale or non-exact preview references' }
        }
    }
    [pscustomobject]@{ Result='PASS'; Platform=$Platform; PackageVersion=$PackageVersion; CommunicationPackageVersion=$(if ($communicationEnabled) { $CommunicationPackageVersion } else { $null }); TemplateSHA256=(Get-FileHash $package -Algorithm SHA256).Hash.ToLowerInvariant(); IndependentProjectCount=$cases.Count; CommunicationProjectCount=@($records | Where-Object Communication).Count; Templates=@('dfui-app','dfui-workbench'); VersionOverride=$true; CommunicationVersionOverride=$communicationEnabled; LocalMappedFeeds=$communicationEnabled; FreshPackageCaches=$communicationEnabled; Variants=$records } | ConvertTo-Json -Depth 8 | Set-Content "$root/verification.json" -Encoding UTF8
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
