# WinUI默认UI（WinUI.DFUI）· 工业自动化工序台

DF 意为“东风”，取自辛弃疾《青玉案·元夕》：“东风夜放花千树。更吹落、星如雨。”

面向工业自动化 Windows 桌面的原生 WinUI 3 控件库与演示应用，采用微软官方推荐的 `.NET Generic Host`（`IHost`）架构开发，视觉风格高仿终末地工业设计语言（纯白高对比画布、深炭灰面板、信号黄 `#FFF044` 竖向架构条幅与左黄条技术按钮、CMY 校准色带、6×2 微点阵、`//` 技术元数据与 `↘` 节标题徽章）。

## 2.0.0 正式交付（历史基线）

阶段 A、B 全部交付已合入 `main`，所有子包统一为 `2.0.0`，公开 API 已迁入 Shipped。最终 CI #269 的 Windows x64 / 原生 ARM64 各544项通过，真实 NuGet 与 Win11 交互桌面验收已完成。见 [最终验收报告](docs/GA_2_0_0_ACCEPTANCE.md) 与 [全部包 SHA256 清单](docs/RELEASE_2_0_0_SHA256SUMS.txt)。该历史交付当时采用 AGPL-3.0-only，随附字体遵循各自 OFL 许可。

## 2.2.0 许可切换候选（尚未正式发布）

用户已指定将框架自主代码改为 MIT，以便公开 UI 框架和企业内部闭源 hsll 通讯库分别遵守自己的许可。当前分支已更新源码 LICENSE、NuGet 许可元数据门禁和下一版本号；待真实包与双架构验收后才作为新版本交付。此前 2.0.0/2.1.0 的 AGPL 包保持其历史许可，字体仍遵守 OFL，hsll 不包含在公开仓库或公开包。详见 [许可沿革](docs/LICENSE_HISTORY.md)。

## 控件展厅、工业 Demo 与双模板

`WinUI.DFUI.Gallery` 是独立的免登录控件展厅：八类目录、实时搜索、交互预览、属性调节、格式化并着色的 XAML / C#、代码复制和主题/语言切换。`WinUI.DFUI.Demo` 是独立的装配线整机参考，只保留业务页面与设备副窗。两者复用正式库，不共享应用源码。

Gallery 与双模板以兼容 2.0.0 API 的 **2.1.0 配套本地包**交付；不假定 NuGet.org 存在这些包。阶段 1～4 已验收交付并合入 main，main 的严格 x64 / 原生 ARM64 CI 全绿，目标书五项停止条件全部满足，详见 [进度汇总](docs/GALLERY_AND_TEMPLATES_PROGRESS.md)、[双模板验收](docs/GALLERY_STAGE3_ACCEPTANCE.md) 和 [最终验收](docs/GALLERY_STAGE4_ACCEPTANCE.md)。2.0.0 原始交付保持不变。

在 Windows 从仓库运行展厅：

```powershell
dotnet run --project src/WinUI.DFUI.Gallery -c Release -p:Platform=x64
```

用打包后的真实库发布展厅：

```powershell
$feed = (Resolve-Path .\artifacts\nuget).Path
dotnet publish src/WinUI.DFUI.Gallery -c Release -p:Platform=x64 -p:DfuiFromPackage=true "-p:RestoreAdditionalProjectSources=$feed" -o .\artifacts\gallery
.\artifacts\gallery\WinUI.DFUI.Gallery.exe
```

把配套 `.nupkg` 文件放入 `packages` 文件夹，从其父目录打开 PowerShell：

```powershell
$feed = (Resolve-Path .\packages).Path
dotnet new install "$feed\WinUI.DFUI.Templates.2.1.0.nupkg"
dotnet new dfui-app -n MyApp -o MyApp --with-sqlite --with-hmi
dotnet build .\MyApp\MyApp.csproj -c Release -p:Platform=x64 "-p:RestoreAdditionalProjectSources=$feed" -warnaserror

dotnet new dfui-workbench -n FactoryWorkbench -o FactoryWorkbench --with-sqlite --with-hmi
dotnet build .\FactoryWorkbench\FactoryWorkbench.csproj -c Release -p:Platform=x64 "-p:RestoreAdditionalProjectSources=$feed" -warnaserror
```

`dfui-app` 适合极简起步，可显式选择 `--demo-auth`。`dfui-workbench` 提供完整宿主、启动、导航、总览/监控/设置和通知/任务/弹窗；默认 `--with-auth true`，接入自己的鉴权器前拒绝全部账号，显式 `--with-auth false` 可省去登录与锁屏。两者支持 `--dfui-version` 覆盖库版本；该参数不改变已安装的模板包。完整参数、鉴权接入和发布说明见 [Templates 包说明](src/WinUI.DFUI.Templates/PACKAGE.md) 及生成工程 README。

## 后续能力路线

展厅、Demo 与脚手架按 [Gallery 与模板目标](docs/WinUI.DFUI-gallery-and-templates-goal.md) 收口。主流 WPF/WinUI 控件差距、业务表格、工业框架增量与设备通讯预留见 [工业平台补全路线](docs/WinUI.DFUI-industrial-platform-roadmap.md)。路线中的通讯包目前仅预留设计目录，尚无驱动或可安装 NuGet；计划能力不计入交付。

## 项目结构

| NuGet 包 | 内容 | DFUI 依赖 |
| --- | --- | --- |
| `WinUI.DFUI.Core` | Generic Host、窗口生命周期、启动任务、调度、鉴权、主题和原子 JSON 偏好 | 无 |
| `WinUI.DFUI.Controls` | 工业控件、启动转场、侧栏、工业主题、Manrope 和 Space Grotesk 字体 | Core |
| `WinUI.DFUI.Storage.Sqlite` | WAL、业务批量写入、遥测、审计和数据库迁移 | Core |
| `WinUI.DFUI.Storage.Sqlite.SqlCipher` | 可选加密存储，应用提供口令，审计恢复文件使用当前用户的 Windows DPAPI | Core |
| `WinUI.DFUI.Fonts.NotoSansSC` | 可选中文字体及 SIL OFL 1.1 许可证 | 无 |
| `WinUI.DFUI.Diagnostics` | 后台诊断包、脱敏导出与临时 SQLite 基准 | Core |
| `WinUI.DFUI.Templates` | `dotnet new dfui-app` / `dfui-workbench`，含可选 SQLite / HMI / 鉴权 | 生成应用按选项引用模块 |

- `src/WinUI.DFUI.Gallery`：独立控件/服务展厅与双模板命令生成器。
- `src/WinUI.DFUI.Demo`：工业工序台演示应用（基于 `DfuiHost.CreateApplicationBuilder` + `DfuiHostLifecycle` + `IDfuiStartupTask` + `LineTelemetryService` `BackgroundService`）。
- `tests/WinUI.DFUI.HostingTests` 的 MSTest 回归覆盖宿主、启动任务、网络鉴权、线程调度、配置恢复和 SQLite。
- `tools/Verify-Demo.ps1`：Windows 11 交互桌面 UI Automation 验收脚本。

## 在 Windows 构建与测试

环境要求：Windows 11 x64 + .NET 10 SDK（如 `10.0.404`），通过 NuGet 获取 Windows App SDK `2.7.0` 与 Windows SDK BuildTools `10.0.28000.2957`。Debug 和 Release 均为非打包自包含 WinUI 3 桌面程序。

```powershell
dotnet build WinUI.DFUI.slnx -p:Platform=x64
dotnet test --project tests/WinUI.DFUI.HostingTests/WinUI.DFUI.HostingTests.csproj -p:Platform=x64 --report-trx --results-directory ./artifacts/test-results
.\src\WinUI.DFUI.Demo\bin\x64\Debug\net10.0-windows10.0.26100.0\win-x64\WinUI.DFUI.Demo.exe
```

MSTest 通过 Microsoft.Testing.Platform 启动测试程序。每个用例单独分配临时数据目录，串行运行并在退出时清理目录。TRX 报告包括各用例的结果和失败详情。

右上角或侧栏底部按钮可重播启动过程。需要模拟首次加载失败时，在 PowerShell 中设置 `$env:Demo__SimulateFirstLoadFailure = 'true'` 后启动，出现错误后点击「重试」。启动阶段节奏可通过 `Demo:StagePreviewMilliseconds` 配置。

## 打包与独立 NuGet 接入

```powershell
dotnet pack WinUI.DFUI.slnx -c Release -p:Platform=x64 -o .\artifacts\nuget
dotnet pack src/WinUI.DFUI.Storage.Sqlite/WinUI.DFUI.Storage.Sqlite.csproj -c Release -p:Platform=x64 -p:DfuiSqlCipher=true --artifacts-path artifacts/sqlcipher-build -o artifacts/nuget
```

将生成的包放入本地或私有 NuGet 源。从旧单包预览迁移时，将 `WinUI.DFUI` 的引用替换为所需模块。纯宿主应用引用 [Core](src/WinUI.DFUI.Core/PACKAGE.md)。使用窗口控件及工业主题时引用 [Controls](src/WinUI.DFUI.Controls/PACKAGE.md)，在构建宿主前调用 `builder.Services.AddDfuiControls()`。如曾在 `App.xaml` 手动合并旧程序集的主题字典，移除旧路径，或改为 `ms-appx:///WinUI.DFUI.Controls/Themes/Industrial.xaml`。

Windows CI 会执行 Release 构建、公开 API 校验、Gallery 模型与宿主测试、双模板八种组合生成构建、真实 NuGet 消费和长稳回归，并保存 TRX、七个 NuGet 包、五个符号包及 `SHA256SUMS.txt`。代码包的版本、API 评审和授权元数据配置见 [打包与升级说明](docs/RELEASE_AND_UPGRADE.md)。

## 许可证

当前开发分支从计划中的 2.2.0 包起将 WinUI.DFUI 自主代码改为 MIT；既有 2.0.0/2.1.0 交付仍保留其原 AGPL-3.0-only 许可记录，不能回溯改标。第三方字体仍按各自随附的 SIL Open Font License 1.1 授权，其他依赖按自身许可。见 [当前许可证](LICENSE) 与 [许可沿革](docs/LICENSE_HISTORY.md)。

默认中文字体是 Microsoft YaHei UI。引用 [Fonts.NotoSansSC](src/WinUI.DFUI.Fonts.NotoSansSC/PACKAGE.md) 后自动使用 Noto Sans SC。Demo 默认包含该字体，设置 `-p:DfuiDemoUseNotoSansSC=false` 可验证系统字体回退。Demo 支持 `-p:DfuiFromPackage=true` 使用纯 NuGet 引用。

在 Windows 11 交互桌面运行以下命令，验证 Core、Controls、Noto Sans SC 和 SQLite 四种独立 NuGet 接入。测试覆盖依赖闭包、实际字体、中英文本地化与语言回退、权限隔离、控件模板、原生强调色和 Toolkit 无障碍接口。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Verify-NuGet.ps1 -Feed .\artifacts\nuget -OutputDirectory .\artifacts\package-smoke
```

异常检查会点击隔离的测试窗口，触发真实的 WinUI 未处理异常。默认与错误页构建失败两个用例预期以非零状态退出；启用错误页的用例会验证页面可见及原始异常已写入文件，再正常关闭测试进程。

单实例检查会在主窗挂接前后分别启动次实例，核对重定向后的原始参数、交付顺序、UI 线程和数据目录，并验证订阅者异常不会中断后续交付。

## 微软官方推荐的 `IHost` 宿主生命周期

`App` 通过 `DfuiHost.CreateApplicationBuilder()` 构建唯一的 `IHost`（以 `AppContext.BaseDirectory` 为 `ContentRootPath`），通过 DI 注册配置选项、有序启动任务（`IDfuiStartupTask`）、鉴权、后台遥测服务（`BackgroundService` / `IHostedService`）与主窗口，并由 `DfuiHostLifecycle` 统一管理窗口激活、`IDfuiDispatcher` 绑定、`IHost.StartAsync` 启动、重试/重播及 `AppWindow.Closing` 时的取消、`StopAsync` 与释放。

参考文档：[微软 WinUI 架构模式](https://learn.microsoft.com/en-us/windows/apps/develop/architecture-patterns) · [.NET Generic Host](https://learn.microsoft.com/en-us/dotnet/core/extensions/generic-host)

### 应用标识与本地偏好

新应用通过 `DfuiHostOptions.AppId` 设置稳定的 ASCII 标识，通过 `DisplayName` 设置可本地化的显示名。桌面应用的数据默认使用 `%LocalAppData%\<AppId>`，MSIX 应用使用包的本地存储目录。已有应用可先沿用旧名称和目录配置。启用新标识时，可用 `DfuiStorage:DataDirectory` 指向原目录，继续使用已有配置与数据库。

偏好写入使用 `File.Replace`，通过 `IDfuiConfigStore.Snapshot` 可读取不可变快照，通过 `UpdateAsync` 提交更改。未标版本的文件会升级，业务可用 `AddDfuiConfigMigration<T>()` 注册逐版本迁移。将 `DfuiStorage:RememberLastSignedInAccount` 设为 `false` 可清除偏好里的上次账号并关闭后续记忆。暗色、主题色和侧栏固定状态会在首窗显示前恢复，主题与颜色连改时合并写入。

单实例应用在解析主窗口前调用 `await lifecycle.UseSingleInstance()`。返回 `false` 时，另一个进程已接收激活，调用方可释放 lifecycle 并退出。主实例从 `ActivationRedirected` 接收原始参数。诊断日志默认写入数据目录的 `logs`，可在 `DfuiLogging` 中配置级别、滚动大小和保留数量。

使用 `builder.AddDfuiWritableOptions<T>("Section")` 绑定业务设置。读取合并结果可用 `IOptionsMonitor<T>`，本地修改通过 `IDfuiWritableOptions<T>.UpdateAsync` 持久化。启用遥测后默认保留最近 30 天，`DfuiSqlite:TelemetryRetention` 可调整此期限，设为 null 后保留历史。后台清理只处理遥测表。

原先通过 `IDfuiSqliteStore.RunWriteBenchmarkAsync` 调用的压测已迁至可选的 `WinUI.DFUI.Diagnostics` 包。使用 `DfuiSqliteBenchmark.RunAsync` 在临时 WAL 数据库中测量，不同于实际生产库的负载数据。

### 2.0 可选存储与多窗口

应用通过 `IDfuiThemeService` 在 UI 线程切换浅色、深色和强调色。标准 WinUI 控件与 DFUI 工业控件共用应用强调色，标题栏按钮颜色可通过窗口根元素的 XAML 资源配置。具体资源名见 [Core 接入说明](src/WinUI.DFUI.Core/PACKAGE.md#应用主题与原生标题栏)。

使用 `DfuiAuthorizationOptions` 按角色授予命名操作权限，也可注入一个 `IDfuiAuthorizationPolicy`。窗口中的 `Access.RequiredPermission` 与业务启用绑定共同生效，锁屏会收回授权。参见 [操作权限与绑定示例](src/WinUI.DFUI.Controls/PACKAGE.md#将授权和业务条件用于同一个控件)。

侧栏和启动遮罩提供默认 WinUI 模板、可绑定内容及可自定义视觉状态。使用方可以替换模板，继续复用悬停展开、固定布局、启动重试及向右转场。参见 [侧栏接入说明](src/WinUI.DFUI.Controls/PACKAGE.md#侧栏连接导航)和 [启动遮罩模板](src/WinUI.DFUI.Controls/PACKAGE.md#替换启动遮罩模板)。

库内界面、启动提示和鉴权提示提供简体中文与英文。宿主可在初始化 XAML 前设置应用语言，并提供自己的品牌、协议及支持文字。参见 [界面语言与应用文案](src/WinUI.DFUI.Controls/PACKAGE.md#界面语言与应用文案)。

登录视图和公告轮播也可替换 WinUI 模板。登录模式、错误和验证码倒计时由控件提供，轮播绑定可观察集合并保留当前公告。参见 [登录与公告轮播模板](src/WinUI.DFUI.Controls/PACKAGE.md#登录与公告轮播模板)。

宿主、鉴权和偏好可独立运行。需要数据库的应用另装 `WinUI.DFUI.Storage.Sqlite`，调用 `builder.AddDfuiSqlite()`，按需添加遥测与审计模块。既有数据库路径沿用原设置，`DfuiSqlite` 配置节优先于 `DfuiStorage` 中的旧 SQLite 设置。应用可以使用 `IDfuiBatchWriter<T>` 配合迁移持久化业务记录。

将副窗以 `AddDfuiWindow<TWindow>(ServiceLifetime.Transient)` 注册，再调用 `IDfuiWindowManager.OpenSecondary<TWindow>()`。程序主动退出时，调用 `DfuiHostLifecycle.CloseAsync()` 排空后台写入。桌面验收的 `-VerifySecondaryWindow` 会打开设备看板，检查心跳、独立关闭、再次打开与主窗关闭后的进程退出。

### 2.0设置控件与默认模板

设置页直接使用 Community Toolkit 的 `SettingsCard` 和 `SettingsExpander`。工业配色和字阶通过 `DfSettingsCardStyle`、`DfSettingsExpanderStyle` 提供，旧设置控件迁移见 [Controls 包说明](src/WinUI.DFUI.Controls/PACKAGE.md#设置控件迁移与自定义模板)。指标卡、状态徽章与节标题支持通过样式或 `Template` 换模板。

### 2.0导航与 ViewModel

工作台中的五个页面由独立的 DI 路由加载到原生 Frame。通过 `AddDfuiPage<TPage, TViewModel>` 指定页面的 `DataContext`，并用 `IDfuiNavigationServiceFactory` 为每个窗口取得导航服务。侧栏 `MenuItems` 关联路由键，详情的来源由 `SelectionKey` 指定。接入方法见 [Core 包说明](src/WinUI.DFUI.Core/PACKAGE.md#使用-frame-导航)。

## 交互桌面图形验收

在 Windows 11 交互桌面中运行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Verify-Demo.ps1 `
  -DemoPath .\src\WinUI.DFUI.Demo\bin\x64\Debug\net10.0-windows10.0.26100.0\win-x64\WinUI.DFUI.Demo.exe `
  -OutputDirectory .\artifacts\demo-acceptance `
  -RequireAnimatedSweep
```

脚本会验证竖向加载进度、首次失败与重试、GPU Composition 右扫转场、总览指标与 `IHost` 状态、侧栏紧凑/悬停展开/收起/标题栏固定、原生 `TitleBar` 拖动与最小化/最大化/还原、轮播与详情往返、`IHost` `BackgroundService` 实时心跳、设备 5 种状态区分、公告分类筛选与返回保持、650 px 窄窗布局、重播启动与宿主优雅关闭，并保存实机截图与 `verification.json`。

调试应用时，可追加 `-VerifyPersistedStartup`。脚本会用独立的数据目录准备深色和固定侧栏偏好，检查首个可读取的 TitleBar 画面、侧栏让位和启动期间的文件写入。追加 `-VerifySingleInstance` 可启动第二个进程，验证主窗恢复和激活重定向。

追加 `-VerifySecondaryWindow -VerifySettingsAccessibility` 可验证设置页卡片的 Enter 和空格键操作、折叠项的键盘操作与 UI Automation 模式。

追加 `-VerifyFrameNavigation` 可验证两个公告详情入口的侧栏高亮、筛选在返回和重新进入后的保留，以及设置页重新进入后的当前会话与心跳。
