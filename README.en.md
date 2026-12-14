# WinUI.DFUI

**WinUI 3 controls and application infrastructure for industrial Windows desktops**

[![Windows CI](https://github.com/leng125172-code/WinUI_DFUI/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/leng125172-code/WinUI_DFUI/actions/workflows/windows.yml)
![WinUI 3](https://img.shields.io/badge/WinUI-3-0078D4)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
[![MIT source](https://img.shields.io/badge/source-MIT-F5C542)](LICENSE)

[中文完整说明](README.md) · English overview

[![WinUI.DFUI industrial Demo with navigation, status cards, and announcements](docs/images/readme/demo-overview.png)](docs/images/readme/demo-overview.png)

*Actual Win11 x64 window from the 2.1.0 acceptance work. Equipment status and metrics are sample data.* [Screenshot provenance](docs/images/readme/README.md)

WinUI.DFUI provides WinUI 3 controls and an application shell for industrial desktop software. It includes replaceable control templates, light and dark themes, `IHost` lifecycle integration, a Gallery, a Demo, and two `dotnet new` templates. Use the Gallery to inspect controls, change sample properties, and copy XAML or C#. The Demo shows how the window, navigation, settings, and monitoring pages fit together. Equipment states and process values in this repository are sample data.

> **Release status:** The accepted Gallery, Demo, and templates were tested with **2.1.0 local packages**. This does not mean those packages are on NuGet.org. The current `main` source is MIT licensed and prepares **2.2.0 candidate packages**, which have not been released. Existing 2.0.0 and 2.1.0 packages retain their original AGPL-3.0-only license. See the [license history](docs/LICENSE_HISTORY.md).

## Start with the examples

These are real application windows with sample data. Open an image at full size, then search its name in the Gallery to change properties and copy a XAML or C# example. The [image inventory](docs/images/readme/README.md) records where each screenshot came from and what it proves.

| Touch input · `IndustrialNumPad` | Gauge · `IndustrialRadialGauge` |
| --- | --- |
| [![Gallery numeric keypad after confirming an input](docs/images/readme/gallery-numpad.png)](docs/images/readme/gallery-numpad.png) | [![Gallery radial gauge showing a warning threshold](docs/images/readme/gallery-gauge.png)](docs/images/readme/gallery-gauge.png) |
| Confirm, cancel, and check ranges. | Change the value, mode, and thresholds. |

| Data grid · `IndustrialDataTable` | Background tasks · `IndustrialTaskPanel` |
| --- | --- |
| [![Gallery industrial table with sorting and filtering](docs/images/readme/gallery-table.png)](docs/images/readme/gallery-table.png) | [![Gallery background task after returning to its page](docs/images/readme/gallery-task-panel.png)](docs/images/readme/gallery-task-panel.png) |
| Sort, filter, resize, and paginate. | Try progress, cancellation, and notifications. |

| Workbench navigation | Application templates |
| --- | --- |
| [![Demo workbench with expanded navigation](docs/images/readme/demo-rail-expanded.png)](docs/images/readme/demo-rail-expanded.png) | [![Gallery template options and generated command](docs/images/readme/gallery-templates.png)](docs/images/readme/gallery-templates.png) |
| Browse the navigation and layout examples. | Choose a starter and copy its `dotnet new` command. |

| Sample permissions | SQLite audit sample |
| --- | --- |
| [![Gallery sample role and action access](docs/images/readme/gallery-access-candidate.png)](docs/images/readme/gallery-access-candidate.png) | [![Gallery isolated SQLite audit example](docs/images/readme/gallery-sqlite-audit.png)](docs/images/readme/gallery-sqlite-audit.png) |
| Try role and protected-action states. This is a 2.2.0 local candidate desktop observation. | Inspect an isolated sample audit record and integrity check from an earlier controlled Gallery run. |

**Try it now:** On Windows 11 x64 with the .NET 10 SDK, run the Gallery without signing in. For a complete workbench using simulated data, run the Demo. The [Gallery steps](#try-the-gallery) and [local package steps](#create-an-application-from-local-packages) provide the longer path.

```powershell
git clone https://github.com/leng125172-code/WinUI_DFUI.git
cd WinUI_DFUI
dotnet run --project src/WinUI.DFUI.Gallery -c Release -p:Platform=x64
```

### Follow an example into your application

| Goal | Try in the Gallery or Demo | Continue with |
| --- | --- | --- |
| Touch parameter entry | Search `IndustrialNumPad`; confirm a decimal, then try cancel and range limits | [Input examples in the Chinese guide](README.md#输入与表单) and the [parameter editor source](src/WinUI.DFUI.Controls/Controls/IndustrialParameterEditor.cs) |
| A status dashboard | Change `IndustrialRadialGauge` thresholds, then open the Demo overview | [HMI examples](README.md#hmi-与监控) and the [Demo overview page](src/WinUI.DFUI.Demo/Pages/OverviewPage.xaml) |
| A task that survives navigation | Submit a sample in `IndustrialTaskPanel`, leave the page, and return | [Task examples](README.md#反馈与任务) and the [Demo workbench](src/WinUI.DFUI.Demo/MainWindow.xaml) |
| A new application | Open “Getting started,” choose `dfui-app` or `dfui-workbench`, and copy the command | [Local package and template steps](#create-an-application-from-local-packages) |

For an existing application, start with the [small XAML example](#add-controls-to-an-existing-winui-3-application). For a full workbench, inspect the Demo and start from `dfui-workbench`. All values in these examples are sample data.

The `feature/communication-integration` branch adds a [Gallery communication simulation](src/WinUI.DFUI.Gallery/Pages/GalleryCommunicationSimulationPage.xaml) and a [Demo connection example](src/WinUI.DFUI.Demo/Pages/CommunicationPage.xaml). Both use a local memory simulator to show collection, trends, alarms, and reconnection. Neither connects to field equipment or sends device writes. See [communication progress](docs/communication/COMMUNICATION_PROGRESS.md) for protocol, licensing, and field acceptance status.

## See it running

These are actual Win11 x64 windows from the 2.1.0 acceptance work, with **simulated** equipment and task data. Click for the full-size images; the [screenshot inventory](docs/images/readme/README.md) records their origin and limits.

### Industrial Demo

The opening image shows a complete application with host lifecycle, navigation, status, announcements, and tasks. Browse the [Demo main window](src/WinUI.DFUI.Demo/MainWindow.xaml) and [overview page](src/WinUI.DFUI.Demo/Pages/OverviewPage.xaml) to see the composition.

The following images show an earlier **Windows x64 Demo consumer verification**: startup progress, a 650 px narrow window, a dark theme with cyan accent, expanded navigation, and a station view. The [image inventory](docs/images/readme/README.md) records their origin and hashes. They illustrate the UI and do not establish acceptance of 2.1.0 or the current 2.2.0 candidate. Station data is simulated.

| Startup | Narrow layout | Dark theme and accent |
| --- | --- | --- |
| [![Demo startup progress](docs/images/readme/demo-startup.png)](docs/images/readme/demo-startup.png) | [![Demo narrow layout](docs/images/readme/demo-narrow.png)](docs/images/readme/demo-narrow.png) | [![Demo cyan accent on a dark workbench](docs/images/readme/demo-cyan.png)](docs/images/readme/demo-cyan.png) |

| Expanded navigation | Station view |
| --- | --- |
| [![Demo expanded navigation rail](docs/images/readme/demo-rail-expanded.png)](docs/images/readme/demo-rail-expanded.png) | [![Demo simulated station states and host heartbeat](docs/images/readme/demo-stations.png)](docs/images/readme/demo-stations.png) |

The Demo also opens a separate device dashboard window. Its heartbeat comes from the sample host, not site equipment. This image is from the 2.1.0 stage 4 candidate evidence bundle. [Source and scope](docs/images/readme/README.md)

[![Demo separate dashboard window with sample host heartbeat](docs/images/readme/demo-secondary.png)](docs/images/readme/demo-secondary.png)

### Searchable Gallery

[![Light Gallery home with searchable examples](docs/images/readme/gallery-home.png)](docs/images/readme/gallery-home.png)

Browse categories, try controls, edit live properties, and copy examples without signing in.

#### Input and HMI

| `IndustrialNumPad` · confirm a value | `IndustrialRadialGauge` · see a threshold |
| --- | --- |
| [![Industrial numeric keypad after confirming 42.5](docs/images/readme/gallery-numpad.png)](docs/images/readme/gallery-numpad.png) | [![Industrial radial gauge in warning state](docs/images/readme/gallery-gauge.png)](docs/images/readme/gallery-gauge.png) |
| Enter a decimal, change its sign, confirm it, then try cancel and range limits. | Move the value across warning and fault thresholds; switch between radial and level modes. |

Both images are **2.1.0 Win11 x64 Gallery windows** with sample values. Device writes require an application integration.

An application page with the industrial theme initialized can place the gauge like this. Bind `Value` to your own state; the constant is for preview only:

```xaml
<dfui:IndustrialRadialGauge Value="78" Unit="MPa"
                            Minimum="0" Maximum="100"
                            WarningThreshold="60" FaultThreshold="80" />
```

The [existing-app example](#add-controls-to-an-existing-winui-3-application) shows the `dfui` namespace and host registration. The [Gallery gauge sample](src/WinUI.DFUI.Gallery/Samples/Legacy/Pages/HmiGalleryPage.xaml) includes binding and level mode.

#### Data and tasks

| `IndustrialDataTable` · work with rows | `IndustrialTaskPanel` · leave and return |
| --- | --- |
| [![Industrial data table with sorting and filtering](docs/images/readme/gallery-table.png)](docs/images/readme/gallery-table.png) | [![Gallery task panel after a sample task completes](docs/images/readme/gallery-task-panel.png)](docs/images/readme/gallery-task-panel.png) |
| Try sorting, filtering, column resizing, pagination, and separate loading or error previews. | Submit a local sample task, navigate away, and return to inspect its result. |

These images come from **2.1.0 Win11 x64 Gallery evidence**. They do not establish equipment collection or field task execution.

More interaction states from earlier bounded Gallery verification batches:

| Table error and retry | Window notification |
| --- | --- |
| [![Gallery data table error preview and retry action](docs/images/readme/gallery-table-error.png)](docs/images/readme/gallery-table-error.png) | [![Gallery dark notification center](docs/images/readme/gallery-notification-dark.png)](docs/images/readme/gallery-notification-dark.png) |
| Preview an error without connecting to equipment. | Show, dismiss, and review a notification in the current window. |

| Input dialog | In-place second review |
| --- | --- |
| [![Gallery text input dialog](docs/images/readme/gallery-dialog-input.png)](docs/images/readme/gallery-dialog-input.png) | [![Gallery in-place second-review dialog](docs/images/readme/gallery-reauth.png)](docs/images/readme/gallery-reauth.png) |
| Try input, confirm, cancel, and window-scoped dialog ordering. | Try a sample second review without leaving the page. |

These images demonstrate UI behavior only. The [screenshot inventory](docs/images/readme/README.md) records their source bundles, hashes, and verification limits.

| Writable configuration | SQLite sample audit |
| --- | --- |
| [![Gallery sample option saved and read back](docs/images/readme/gallery-config-written.png)](docs/images/readme/gallery-config-written.png) | [![Gallery sample SQLite audit integrity result](docs/images/readme/gallery-sqlite-audit.png)](docs/images/readme/gallery-sqlite-audit.png) |
| Change an isolated Gallery option, save it, and read it back. | Submit sample audit rows to an isolated store and check integrity. |

These two images come from an earlier service-example candidate with independent package and interaction checks. They are not evidence for a site database or a 2.2.0 release. [Provenance](docs/images/readme/README.md)

#### Navigation and access

| `NativeTabNavigation` · workspace tabs | `Access` · sample permissions |
| --- | --- |
| [![Gallery navigation tabs and code panel](docs/images/readme/gallery-tabs-candidate.png)](docs/images/readme/gallery-tabs-candidate.png) | [![Gallery sample access roles](docs/images/readme/gallery-access-candidate.png)](docs/images/readme/gallery-access-candidate.png) |
| Switch tabs and preview states while retaining native WinUI interaction. | Change the sample role and required permission to see protected action states. |

These two images come from a **2.2.0 local candidate basic desktop observation**. They do not establish a released package or production identity provider. [Image hashes and scope](docs/images/readme/README.md)

#### Templates and a composed page

| `dfui-app` / `dfui-workbench` | Dark settings page |
| --- | --- |
| [![Gallery application template choices and command](docs/images/readme/gallery-templates.png)](docs/images/readme/gallery-templates.png) | [![Demo dark settings page](docs/images/readme/demo-settings.png)](docs/images/readme/demo-settings.png) |
| Select starter options and copy a `dotnet new` command, then follow the [local package steps](#create-an-application-from-local-packages). | Switch theme, accent, and navigation layout in the Demo. |

These two images come from the **2.1.0 Win11 x64 acceptance work** and contain no commercial communication library.

The [Chinese control catalog](README.md#控件图鉴) covers the Gallery's eight categories, including forms, navigation, HMI, feedback, access, diagnostics, and templates.

### Explore a sample in four steps

1. Search for `IndustrialRadialGauge` in the title bar and open its preview.
2. Change the preview state and value in the properties panel. Try `IndustrialNumPad` to see input and confirmation.
3. Expand the code section, switch between XAML and C#, and copy a snippet. Use the [Controls package guide](src/WinUI.DFUI.Controls/PACKAGE.md) for the full application lifecycle.
4. Open Getting Started, choose `dfui-app` or `dfui-workbench`, then build the generated application from the [local packages below](#create-an-application-from-local-packages).

## Pick the modules you need

| Module | What it provides |
| --- | --- |
| [Core](src/WinUI.DFUI.Core/PACKAGE.md) | Application host, window lifecycle, startup tasks, navigation, authorization, preferences, and logging. |
| [Controls](src/WinUI.DFUI.Controls/PACKAGE.md) | Industrial WinUI controls, themes, login, notifications, task panels, and dialogs. Depends on Core. |
| [Storage.Sqlite](src/WinUI.DFUI.Storage.Sqlite/PACKAGE.md) | Optional WAL storage, telemetry, audit, migrations, and a separate SQLCipher package variant. |
| [Diagnostics](src/WinUI.DFUI.Diagnostics/PACKAGE.md) | Optional diagnostics export and isolated SQLite benchmarking. |
| [Fonts.NotoSansSC](src/WinUI.DFUI.Fonts.NotoSansSC/PACKAGE.md) | Optional Chinese font package under its own SIL OFL 1.1 license. |
| [Templates](src/WinUI.DFUI.Templates/PACKAGE.md) | `dfui-app` and `dfui-workbench` application starters. |

Choose **Controls** for an existing WinUI 3 application, **`dfui-app`** for a small new application, **`dfui-workbench`** for a composed workspace, or **Core** alone for host and service lifecycle without a control theme. Storage, diagnostics, and fonts are optional. The [Chinese architecture diagram and starting-point table](README.md#按应用规模选择起点) show these dependencies; commercial HslCommunication is outside the public packages.

## Try the Gallery

Use a Windows 11 x64 machine with the .NET 10 SDK. This project uses Windows App SDK 2.7. Run the following from a PowerShell terminal:

```powershell
git clone https://github.com/leng125172-code/WinUI_DFUI.git
cd WinUI_DFUI
dotnet run --project src/WinUI.DFUI.Gallery -c Release -p:Platform=x64
```

The Gallery needs no login. To inspect a complete application using demo identities and simulated data, run `dotnet run --project src/WinUI.DFUI.Demo -c Release -p:Platform=x64`.

## Create an application from local packages

Package the current candidate source into a **local feed** first. These commands do not install an already published 2.2.0 release.

```powershell
dotnet pack WinUI.DFUI.slnx -c Release -p:Platform=x64 -o .\artifacts\nuget
$feed = (Resolve-Path .\artifacts\nuget).Path
dotnet new install "$feed\WinUI.DFUI.Templates.2.2.0.nupkg"
dotnet new dfui-workbench -n MyWorkbench -o .\MyWorkbench --with-auth false
dotnet build .\MyWorkbench\MyWorkbench.csproj -c Release -p:Platform=x64 "-p:RestoreAdditionalProjectSources=$feed" -warnaserror
```

`dfui-workbench` provides navigation, startup, settings, notifications, and tasks. The example disables authentication for browsing. The default authenticated template requires an application identity provider before sign-in succeeds. For a smaller starter and optional flags, see the [template guide](src/WinUI.DFUI.Templates/PACKAGE.md).

## Add controls to an existing WinUI 3 application

Install Controls from the same local feed; it brings in Core. Register controls before building the host, then use the `WinUI.DFUI.Controls` XAML namespace:

```powershell
dotnet add .\MyApp\MyApp.csproj package WinUI.DFUI.Controls --version 2.2.0 --source $feed
```

```csharp
var builder = DfuiHost.CreateApplicationBuilder();
builder.Services.AddDfuiControls();
builder.Services.AddDfuiWindow<MainWindow>();
var lifecycle = new DfuiHostLifecycle(builder.Build(), this);
```

```xaml
<StackPanel xmlns:dfui="using:WinUI.DFUI.Controls" Spacing="12">
    <dfui:IndustrialMetricCard Title="Running" IndexTag="LINE.01"
                               Value="12" Unit="STATIONS"
                               Status="Ready" ShowAccent="True" />
    <dfui:IndustrialStatusBadge Label="Line online" Status="Ready" />
</StackPanel>
```

These are integration excerpts, not a complete `App` implementation. See the [Controls package guide](src/WinUI.DFUI.Controls/PACKAGE.md#安装与自动资源初始化), [Core package guide](src/WinUI.DFUI.Core/PACKAGE.md), and [Demo application](src/WinUI.DFUI.Demo/App.xaml.cs) for lifecycle details.

## Themes and customization

Run the Gallery to try light and dark themes, accent colors, and English. The Demo settings page shows these options in a workbench. In your application, register Controls first and call `IDfuiThemeService.SetTheme` or `SetAccentColor` on the UI thread. You can replace individual industrial control templates or apply selected `DfTextBox` and other styles to native WinUI controls. See the [Core theme guide](src/WinUI.DFUI.Core/PACKAGE.md#应用主题与原生标题栏), [Controls style guide](src/WinUI.DFUI.Controls/PACKAGE.md#主题与样式资源themesindustrialxaml), and [Chinese walkthrough](README.md#主题与扩展). Historical screenshots do not replace a fresh system theme, DPI, or language acceptance run for the 2.2.0 candidate.

## Common questions

**Is 2.2.0 available on NuGet.org?** The current MIT source produces local candidate packages. Follow the [local feed steps](#create-an-application-from-local-packages); the older delivered packages keep their original licenses.

**Can I run the Gallery on Linux or macOS?** Gallery and Demo are WinUI 3 desktop programs. The getting-started path uses Windows 11 x64 with the .NET 10 SDK. Native ARM64 results belong to the corresponding CI and acceptance records.

**Are the displayed device values live?** No. Gallery and Demo use sample data. Production communication needs its own integration and acceptance evidence.

## Delivery and licensing

- [2.0.0 acceptance](docs/GA_2_0_0_ACCEPTANCE.md) and [2.1.0 Gallery and template acceptance](docs/GALLERY_STAGE4_ACCEPTANCE.md) document what was actually tested, including packages and Windows desktop checks.
- The public framework source on `main` is [MIT licensed](LICENSE). Older 2.0.0/2.1.0 deliveries remain AGPL-3.0-only; the new license is not retroactive. See the [license history](docs/LICENSE_HISTORY.md).
- Commercially purchased **HslCommunication is separate from this public repository and its MIT license**. The Gallery and Demo do not prove production device connectivity. The communication integration is tracked separately; no commercial HSL source or binary is included here.

For bugs or suggestions, use [GitHub Issues](https://github.com/leng125172-code/WinUI_DFUI/issues). The [full Chinese README](README.md) has the control-by-control catalog, build and package commands, and detailed integration notes.
