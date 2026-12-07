# WinUI.DFUI.Templates

Template package with no CLR public API. The published `2.0.0` package contains `dfui-app`. This branch adds `dfui-workbench`; until its release is published, install the locally built `.nupkg` to use it. Local verification packages do not replace the published `2.0.0` package.

Create a standalone .NET 10 WinUI 3 application using DFUI's existing host, login, navigation, theme, rolling logging, notifications, runtime tasks and window dialog queue.

```console
dotnet new install WinUI.DFUI.Templates::2.0.0
dotnet new dfui-app -n FactoryConsole --with-sqlite --with-hmi
dotnet build FactoryConsole -c Release -p:Platform=x64
```

Windows and the .NET 10 SDK are required to compile the generated UI. `--with-sqlite` and `--with-hmi` default to false. HMI reuses the existing Controls package and adds no third-party renderer. `--demo-auth` explicitly enables a local example account; without it, connect an `IDfuiAuthenticator` before signing in. The README in the generated application describes the account and integration points.

For the workbench candidate, install the locally packed template and generate a project:

```console
dotnet new install ./artifacts/nuget/WinUI.DFUI.Templates.2.0.0.nupkg
dotnet new dfui-workbench -n FactoryWorkbench --with-sqlite --with-hmi
dotnet new dfui-workbench -n OpenWorkbench --with-auth false
```

`dfui-workbench` provides the host lifecycle, single-instance activation, exception/file logging, startup overlay, industrial navigation rail and Overview / Monitoring / Settings pages. Notifications, tasks and dialogs use the existing DFUI services. Settings supports Chinese/English, light/dark/system appearance, five accents and atomic preference saving. `--with-auth` defaults to `true`; the registered `WorkbenchAuthenticator` deliberately rejects sign-in until connected to an identity provider. `--with-auth false` omits the adapter, login and lock controls and does not manufacture an authenticated session. The starter's `--demo-auth` account is not an option of the workbench.

Both templates support `--with-sqlite`, `--with-hmi` and `--dfui-version`. The verification matrix covers eight actual generated projects: four starter combinations, default/full workbench, and auth-off workbench with/without SQLite and HMI. It builds and publishes from actual NuGet packages for x64 and ARM64; successful generation alone is not a Windows build or desktop acceptance.

`--dfui-version` selects the DFUI package version. For an unpublished development build, install the local template `.nupkg` and supply its companion DFUI package feed when restoring/building the generated project. The template does not install tools, change execution policy, or run post-generation scripts.

License: AGPL-3.0-only; see the repository LICENSE.
