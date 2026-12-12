# WinUI.DFUI

**WinUI 3 controls and application infrastructure for industrial Windows desktops**

[![Windows CI](https://github.com/leng125172-code/WinUI_DFUI/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/leng125172-code/WinUI_DFUI/actions/workflows/windows.yml)
![WinUI 3](https://img.shields.io/badge/WinUI-3-0078D4)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
[![MIT source](https://img.shields.io/badge/source-MIT-F5C542)](LICENSE)

[中文完整说明](README.md) · English overview

WinUI.DFUI combines templatable industrial controls, light and dark themes, a Generic Host based application shell, a searchable Gallery, a runnable Demo, and two `dotnet new` templates. The Gallery lets you interact with controls, change properties, and copy XAML or C# examples. The Demo shows how navigation, settings, tasks, and monitoring fit together.

> **Release status:** The accepted Gallery, Demo, and templates were tested with **2.1.0 local packages**. This does not mean those packages are on NuGet.org. The current `main` source is MIT licensed and prepares **2.2.0 candidate packages**, which have not been released. Existing 2.0.0 and 2.1.0 packages retain their original AGPL-3.0-only license. See the [license history](docs/LICENSE_HISTORY.md).

## See it running

These are actual Win11 x64 windows from the 2.1.0 acceptance work, with **simulated** equipment and task data. Click for the full-size images; the [screenshot inventory](docs/images/readme/README.md) records their origin and limits.

### Industrial Demo

[![Dark industrial workbench with navigation and status cards](docs/images/readme/demo-overview.png)](docs/images/readme/demo-overview.png)

A complete application with host lifecycle, navigation, status, announcements, and tasks.

The following images show an earlier **Windows x64 Demo consumer verification**: startup progress, a 650 px narrow window, a dark theme with cyan accent, expanded navigation, and a station view. The [image inventory](docs/images/readme/README.md) records their origin and hashes. They illustrate the UI and do not establish acceptance of 2.1.0 or the current 2.2.0 candidate. Station data is simulated.

| Startup | Narrow layout | Dark theme and accent |
| --- | --- | --- |
| [![Demo startup progress](docs/images/readme/demo-startup.png)](docs/images/readme/demo-startup.png) | [![Demo narrow layout](docs/images/readme/demo-narrow.png)](docs/images/readme/demo-narrow.png) | [![Demo cyan accent on a dark workbench](docs/images/readme/demo-cyan.png)](docs/images/readme/demo-cyan.png) |

| Expanded navigation | Station view |
| --- | --- |
| [![Demo expanded navigation rail](docs/images/readme/demo-rail-expanded.png)](docs/images/readme/demo-rail-expanded.png) | [![Demo simulated station states and host heartbeat](docs/images/readme/demo-stations.png)](docs/images/readme/demo-stations.png) |

### Searchable Gallery

[![Light Gallery home with searchable examples](docs/images/readme/gallery-home.png)](docs/images/readme/gallery-home.png)

Browse categories, try controls, edit live properties, and copy examples without signing in.

| Touch input | Data table | Gauge and thresholds |
| --- | --- | --- |
| [![Industrial numeric keypad](docs/images/readme/gallery-numpad.png)](docs/images/readme/gallery-numpad.png) | [![Industrial data table](docs/images/readme/gallery-table.png)](docs/images/readme/gallery-table.png) | [![Industrial radial gauge](docs/images/readme/gallery-gauge.png)](docs/images/readme/gallery-gauge.png) |
| `IndustrialNumPad` | `IndustrialDataTable` | `IndustrialRadialGauge` |

| Navigation | Tasks | Access demo |
| --- | --- | --- |
| [![Gallery navigation tabs](docs/images/readme/gallery-tabs-candidate.png)](docs/images/readme/gallery-tabs-candidate.png) | [![Gallery task panel](docs/images/readme/gallery-task-panel.png)](docs/images/readme/gallery-task-panel.png) | [![Gallery demo access roles](docs/images/readme/gallery-access-candidate.png)](docs/images/readme/gallery-access-candidate.png) |
| `NativeTabNavigation` | `IndustrialTaskPanel` | `Access` with sample identities |

The navigation and access images come from a 2.2.0 **local candidate basic desktop observation**; the task image comes from the accepted 2.1.0 Gallery work. They do not show a production identity provider or device.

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

## Delivery and licensing

- [2.0.0 acceptance](docs/GA_2_0_0_ACCEPTANCE.md) and [2.1.0 Gallery and template acceptance](docs/GALLERY_STAGE4_ACCEPTANCE.md) document what was actually tested, including packages and Windows desktop checks.
- The public framework source on `main` is [MIT licensed](LICENSE). Older 2.0.0/2.1.0 deliveries remain AGPL-3.0-only; the new license is not retroactive. See the [license history](docs/LICENSE_HISTORY.md).
- Commercially purchased **HslCommunication is separate from this public repository and its MIT license**. The Gallery and Demo do not prove production device connectivity. The communication integration is tracked separately; no commercial HSL source or binary is included here.

For bugs or suggestions, use [GitHub Issues](https://github.com/leng125172-code/WinUI_DFUI/issues). The [full Chinese README](README.md) has the control-by-control catalog, build and package commands, and detailed integration notes.
