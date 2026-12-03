# dfui-app 应用模板

`WinUI.DFUI.Templates` 是只包含模板资产的 NuGet 包，生成独立 WinUI 3 / .NET 10 项目，复用 Core 与 Controls，不复制 Demo 或重新实现已有控件。

当前开发版本 `2.0.0-preview.82` 尚未发布。使用本地候选时：

```powershell
dotnet pack src/WinUI.DFUI.Templates/WinUI.DFUI.Templates.csproj -c Release -o artifacts/nuget
dotnet new install ./artifacts/nuget/WinUI.DFUI.Templates.2.0.0-preview.82.nupkg
dotnet new dfui-app -n FactoryConsole --with-sqlite --with-hmi
dotnet build ./FactoryConsole -c Release -p:Platform=x64 -p:RestoreAdditionalProjectSources=C:/path/to/companion-feed
```

上面的 feed 必须包含同版本 Core、Controls 和所选的 Storage.Sqlite 真实包。安装模板不等于安装库依赖；生成项目的还原、编译和运行需要 Windows 与 .NET 10 SDK。

| 参数 | 默认 | 效果 |
| --- | --- | --- |
| `--with-sqlite` | false | 增加 SQLite 包、启动迁移、审计与遥测接收器 |
| `--with-hmi` | false | 增加使用已有仪表的 HMI 示例页；不增加渲染器依赖 |
| `--demo-auth` | false | 显式加入本地示例鉴权器，仅用于体验和验收 |
| `--dfui-version` | 当前包版本 | 替换生成项目全部 DFUI 包版本 |

未选择 `--demo-auth` 时没有默认可登录账号。业务方在 `App.xaml.cs` 注册自己的 `IDfuiAuthenticator`。显式演示项目仅接受密码模式的 `operator / dfui-demo`，授予 Operator；验证码、扫码、错误凭据和取消请求均不会被当作该账号登录。部署前替换示例鉴权器。

生成项目包含：

- `DfuiHostLifecycle` 管理启动、单实例、主题初始化、文件日志及有序关停。
- 原生 WinUI TitleBar、登录门禁、导航 Frame；注册的 HomeViewModel 由现有页面工厂绑定。
- 统一 `IndustrialPageLayout` 留白与有限列表视口；窗口通知、确认弹窗、运行期任务、日志查看、浅深切换与退出登录。
- 页面卸载后取消等待与弹窗；宿主任务可继续，并在任务页观察；关窗解除导航与鉴权订阅。
- 每个项目独立生成的稳定 ASCII AppId，和展示名称分离；命名空间使用模板引擎的安全转换，支持项目名称中含点和连字符。
- 中英文 RESW 字符串、现有主题样式与模板；项目不引用 DFUI 仓库路径。

## 自动验证

`tools/Verify-Templates.ps1` 在独立的模板引擎目录中执行本地 `.nupkg` 安装、生成、构建、发布及卸载，不影响用户已安装模板。生成根目录不得继承仓库的 Directory.Build/Packages 文件。检查默认、SQLite、HMI、全部功能四种组合，另检查包版本覆盖；校验选项对应的源文件/DI/依赖、独立 AppId、真实包类型、包 SHA512 和发布运行库 SHA256。

Windows CI 分别生成构建 x64 和 ARM64 四组合，并在原生 ARM64 运行器核对生成应用的 PE 架构和字节摘要；不会把没有运行 UI 的检查描述为 ARM64 桌面验收。HostingTests 直接编译模板中的鉴权器、任务及资源，测试拒绝、最低角色、取消、实际宿主执行与日志。

模板 JSON 与包的内容格式遵循 [.NET 官方模板说明](https://learn.microsoft.com/en-us/dotnet/core/tools/custom-templates)。模板包没有框架运行程序集，因此没有可迁移的 CLR PublicAPI 基线或符号包。当前许可仍为 AGPL-3.0-only。

开发中结果见后续商业模板验收报告；安装/生成通过不能替代 Windows 编译、双架构 CI 与交互桌面门禁。
