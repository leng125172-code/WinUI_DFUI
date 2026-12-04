# WinUI.DFUI.Templates

Version `2.0.0`; template package with no CLR public API.

Create a standalone .NET 10 WinUI 3 application using DFUI's existing host, login, navigation, theme, rolling logging, notifications, runtime tasks and window dialog queue.

```console
dotnet new install WinUI.DFUI.Templates::2.0.0
dotnet new dfui-app -n FactoryConsole --with-sqlite --with-hmi
dotnet build FactoryConsole -c Release -p:Platform=x64
```

Windows and the .NET 10 SDK are required to compile the generated UI. `--with-sqlite` and `--with-hmi` default to false. HMI reuses the existing Controls package and adds no third-party renderer. `--demo-auth` explicitly enables a local example account; without it, connect an `IDfuiAuthenticator` before signing in. The README in the generated application describes the account and integration points.

`--dfui-version` selects the DFUI package version. For an unpublished development build, install the local template `.nupkg` and supply its companion DFUI package feed when restoring/building the generated project. The template does not install tools, change execution policy, or run post-generation scripts.

License: AGPL-3.0-only; see the repository LICENSE.
