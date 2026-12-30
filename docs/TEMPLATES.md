# 应用与工序台模板

`WinUI.DFUI.Templates` 是只包含模板资产的 NuGet 包，生成独立 WinUI 3 / .NET 10 项目，复用 Core 与 Controls，不复制 Demo 或重新实现已有控件。

以下命令使用同一批次的本地 2.2.0 候选包。先把模板、Core、Controls 和 Storage.Sqlite 放在 `artifacts/nuget` 下，再在 Windows 开发机上运行。

```powershell
$feed = (Resolve-Path ./artifacts/nuget).Path
dotnet new install "$feed/WinUI.DFUI.Templates.2.2.0.nupkg"
dotnet new dfui-app -n FactoryConsole -o FactoryConsole --with-sqlite --with-hmi
dotnet new dfui-workbench -n FactoryWorkbench -o FactoryWorkbench
dotnet build ./FactoryConsole -c Release -p:Platform=x64 "-p:RestoreAdditionalProjectSources=$feed"
dotnet build ./FactoryWorkbench -c Release -p:Platform=x64 "-p:RestoreAdditionalProjectSources=$feed"
```

上面的 feed 必须包含同版本 Core、Controls 和所选的 Storage.Sqlite 真实包。安装模板不等于安装库依赖；生成项目的还原、编译和运行需要 Windows 与 .NET 10 SDK。

| 参数 | 默认 | 效果 |
| --- | --- | --- |
| `--with-sqlite` | false | 增加 SQLite 包、启动迁移、审计与遥测接收器 |
| `--with-hmi` | false | 增加使用已有仪表的 HMI 示例页；不增加渲染器依赖 |
| `--demo-auth` | false | 仅适用于 `dfui-app`，加入本地示例鉴权器 |
| `--with-auth` | true | 仅适用于 `dfui-workbench`，保留登录和锁定界面 |
| `--dfui-version` | 当前模板版本 | 指定框架库版本，通讯包版本另选 |
| `--with-communication` | false | 加入通讯宿主和桥接引用。默认不连接设备，不采集，不写入 |
| `--communication-version` | 未指定可用批次 | 仅启用通讯时必填。使用同批次三份通讯包的完整预览版本 |

未选择 `--demo-auth` 时没有默认可登录账号。业务方在 `App.xaml.cs` 注册自己的 `IDfuiAuthenticator`。显式演示项目仅接受密码模式的 `operator / dfui-demo`，授予 Operator；验证码、扫码、错误凭据和取消请求均不会被当作该账号登录。部署前替换示例鉴权器。

工序台模板默认使用 `WorkbenchAuthenticator`，在接入业务身份服务前拒绝登录。显式传入 `--with-auth false` 会移除登录、锁定入口和对应适配器，不会生成已登录身份。

## 通讯包的选择

先核对 [模板包说明](../src/WinUI.DFUI.Templates/PACKAGE.md) 中的三个包名。在还原源中提供同一预览批次，并按桥接包 `.nuspec` 中的 `WinUI.DFUI.Core` 精确依赖选择框架版本。以 [#736](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/52641871125) 的包为例，桥接包要求 `[2.2.0]`。指定 `--dfui-version 2.1.0` 会产生 `NU1605`，两个版本对应的包即使都存在也不能混用。

| 现象 | 核对项 |
| --- | --- |
| 生成工程报 `DFUI1001` | 用 `--communication-version` 提供完整的 `0.0.0-sdkpreview.g<12 位提交摘要>.n<8 位批次号>`，两段均用小写十六进制 |
| 验证脚本报 `DFUI1002` | 比对本批桥接清单的 Core 依赖与框架版本。缺少依赖、重复声明或版本不一致都会停止该批验证 |
| NuGet 报 `NU1101` 或 `NU1102` | 核对还原源、源映射和包版本 |
| NuGet 报 `NU1605` | 按依赖链统一版本，保留降级检查。未启用通讯的工程可以单独选择已验证的框架版本 |

## 生成的项目

- `DfuiHostLifecycle` 管理启动、单实例、主题初始化、文件日志及有序关停。
- 原生 WinUI TitleBar、登录门禁、导航 Frame；注册的 HomeViewModel 由现有页面工厂绑定。
- 统一 `IndustrialPageLayout` 留白与有限列表视口；窗口通知、确认弹窗、运行期任务、日志查看、浅深切换与退出登录。
- 页面卸载后取消等待与弹窗；宿主任务可继续，并在任务页观察；关窗解除导航与鉴权订阅。
- 每个项目独立生成的稳定 ASCII AppId，和展示名称分离；命名空间使用模板引擎的安全转换，支持项目名称中含点和连字符。
- 中英文 RESW 字符串、现有主题样式与模板；项目不引用 DFUI 仓库路径。

## 自动验证

`tools/Verify-Templates.ps1` 在独立目录安装模板包、生成工程、构建、发布和卸载，不影响用户已安装模板。生成根目录不得继承仓库的 Directory.Build/Packages 文件。基础应用覆盖默认、SQLite、HMI 和组合选项。工序台覆盖启用和关闭登录时的基础、完整配置。提供通讯预览包后，两种模板各增加一个通讯工程。脚本核对项目引用、依赖注册、独立 AppId、包 SHA-512 和发布目录里的 DLL SHA-256。

Windows CI 分别构建 x64 和 ARM64。通讯模块的控制台回执、原生 ARM64 模板首窗和 Win11 x64 桌面交互分别留档。[ARM64 实窗记录](communication/F173_TEMPLATE_WINDOWS.md) 标明插桩范围及退出检查。HostingTests 另行验证身份校验、角色、取消、任务及日志。

模板 JSON 与包的内容格式遵循 [.NET 官方模板说明](https://learn.microsoft.com/en-us/dotnet/core/tools/custom-templates)。模板包没有框架运行程序集，因此没有可迁移的 CLR PublicAPI 基线或符号包。当前许可仍为 MIT。

安装和生成命令可在独立目录复跑。Windows 编译、双架构 CI、桌面交互各有单独的验收记录。
