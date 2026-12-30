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

## 可选通讯预览 / Optional communication preview

默认或显式指定 `--with-communication false` 时，两种模板都不引用通讯包。启用通讯前，在同一批已核对的包源中找到以下三个包共有的完整版本号。

Both templates omit communication packages by default and with `--with-communication false`. To opt in, select one exact preview version available for all three packages in the same verified feed.

- `WinUI.DFUI.Communication.Abstractions`
- `WinUI.DFUI.Communication`
- `WinUI.DFUI.Communication.DfuiBridge`

```powershell
$preview = Read-Host 'Communication preview version'
dotnet new dfui-app -n LineMonitor --with-communication --communication-version "$preview"
dotnet new dfui-workbench -n LineWorkbench --with-communication --communication-version "$preview"
```

格式为 `0.0.0-sdkpreview.g<12 位提交摘要>.n<8 位批次号>`，两段均为小写十六进制。省略版本或格式不对时，还原前报 `DFUI1001`。若 NuGet 找不到包，请检查项目还原源和三份包的版本。`--dfui-version` 只设置框架版本。启用通讯模板不会自动连接、轮询或写入设备。

Use `0.0.0-sdkpreview.g<12 commit digits>.n<8 nonce digits>` with lowercase hexadecimal digits. A missing or malformed version stops restore with `DFUI1001`. If NuGet cannot find a package, check the configured feeds and all three pins. `--dfui-version` only selects the framework version. The generated host leaves connections, polling and writes disabled.

**启用通讯时怎样选框架版本**　查看所选 `DfuiBridge` 包中 `.nuspec` 对 `WinUI.DFUI.Core` 的依赖。若写的是 `[2.2.0]`，请用 `--dfui-version 2.2.0`。这时指定 `2.1.0` 会触发 NuGet 的 `NU1605`。要沿用 2.1.0，请选用依赖相符的桥接包，或按默认方式生成不含通讯的项目。

**Choosing a framework version with communication enabled**　Read the `WinUI.DFUI.Core` dependency in the selected bridge's `.nuspec`. A pin of `[2.2.0]` requires `--dfui-version 2.2.0`. Overriding it with 2.1.0 causes NuGet error `NU1605`. To use 2.1.0, select a matching bridge if available or omit communication.

验证矩阵有八个基础组合，提供通讯预览包时再为两种模板各加一个通讯组合。生成、构建和发布均不能证明窗口已经启动。

The base matrix covers four starter variants and four workbench variants, including two without authentication. A preview feed adds one communication variant per template. Generation, build and publish results alone cannot establish window startup.

`--dfui-version` selects the framework libraries independently of the installed template version. For a local development build, supply the companion DFUI feed when restoring the generated project. The template does not install tools, change execution policy or run post-generation scripts.

License: MIT; see the repository LICENSE.
