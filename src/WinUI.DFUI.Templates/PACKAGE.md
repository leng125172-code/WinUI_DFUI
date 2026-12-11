# WinUI.DFUI.Templates

Planned version `2.2.0` (MIT license transition, not yet published), compatible with the 2.0.0 library API contract. This is a package-bundle delivery; do not assume these packages have been uploaded to NuGet.org. Extract the companion `.nupkg` files into a `packages` folder. The original 2.0.0 delivery remains unchanged.

Create a standalone .NET 10 WinUI 3 application using DFUI's existing host, login, navigation, theme, rolling logging, notifications, runtime tasks and window dialog queue.

```powershell
$feed = (Resolve-Path .\packages).Path
dotnet new install "$feed\WinUI.DFUI.Templates.2.2.0.nupkg"
dotnet new dfui-app -n FactoryConsole -o FactoryConsole --with-sqlite --with-hmi
dotnet build FactoryConsole/FactoryConsole.csproj -c Release -p:Platform=x64 "-p:RestoreAdditionalProjectSources=$feed"
```

Windows and the .NET 10 SDK are required to compile the generated UI. `--with-sqlite` and `--with-hmi` default to false. HMI reuses the existing Controls package and adds no third-party renderer. `--demo-auth` explicitly enables a local example account; without it, connect an `IDfuiAuthenticator` before signing in. The README in the generated application describes the account and integration points.

The same installed package also provides the industrial workbench:

```console
dotnet new dfui-workbench -n FactoryWorkbench -o FactoryWorkbench --with-sqlite --with-hmi
dotnet new dfui-workbench -n OpenWorkbench -o OpenWorkbench --with-auth false
```

`dfui-workbench` provides the host lifecycle, single-instance activation, exception/file logging, startup overlay, industrial navigation rail and Overview / Monitoring / Settings pages. Notifications, tasks and dialogs use the existing DFUI services. Settings supports Chinese/English, light/dark/system appearance, five accents and atomic preference saving. `--with-auth` defaults to `true`; the registered `WorkbenchAuthenticator` deliberately rejects sign-in until connected to an identity provider. `--with-auth false` omits the adapter, login and lock controls and does not manufacture an authenticated session. The starter's `--demo-auth` account is not an option of the workbench.

Both templates support `--with-sqlite`, `--with-hmi` and `--dfui-version`. The verification matrix covers eight actual generated projects: four starter combinations, default/full workbench, and auth-off workbench with/without SQLite and HMI. It builds and publishes from actual NuGet packages for x64 and ARM64; successful generation alone is not a Windows build or desktop acceptance.

`--dfui-version` selects the library package version; it does not change the template package you installed. For example, the 2.2.0 template can generate a project explicitly targeting the compatible 2.0.0 libraries when those original packages are supplied in the restore feed. For an unpublished development build, install the local template `.nupkg` and supply its companion DFUI package feed when restoring/building the generated project. The template does not install tools, change execution policy, or run post-generation scripts.

License: MIT; see the repository LICENSE.
