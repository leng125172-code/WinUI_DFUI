# WinUI.DFUI

**面向工业桌面的 WinUI 3 控件与应用框架**

[![Windows CI](https://github.com/leng125172-code/WinUI_DFUI/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/leng125172-code/WinUI_DFUI/actions/workflows/windows.yml)
![WinUI 3](https://img.shields.io/badge/WinUI-3-0078D4)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
[![MIT source](https://img.shields.io/badge/source-MIT-F5C542)](LICENSE)

**从一个控件到一套上位机工作台。** WinUI.DFUI 提供工业风格的 WinUI 3 控件、明暗主题、`IHost` 应用宿主、可运行的 Gallery / Demo，以及 `dotnet new` 项目模板。先在 Gallery 中搜索、试用、调整属性并复制示例，再按需把控件和服务装进自己的 Windows 桌面应用。

DF 意为“东风”，取自辛弃疾《青玉案·元夕》：“东风夜放花千树。更吹落、星如雨。”

> **版本提示：** 已验收的 Gallery、Demo 和双模板使用 **2.1.0 配套本地包**，不表示已发布到 NuGet.org。当前 `main` 源码已切换为 MIT 并准备 **2.2.0 候选包**，尚未正式发布。历史 2.0.0/2.1.0 包保留原 AGPL-3.0-only 许可；详见[许可沿革](docs/LICENSE_HISTORY.md)。

[看界面](#界面预览) · [逛控件](#控件图鉴) · [运行 Gallery](#快速开始) · [接入现有应用](#把控件放进应用) · [选模块](#功能与模块) · [版本与验收](#版本与交付状态) · [许可证](#许可证)

| 我想先做什么 | 从这里开始 |
| --- | --- |
| 看实际运行效果 | 打开下方 [Demo 与 Gallery 截图](#界面预览)，然后在 Windows 运行 Gallery |
| 找一个控件或服务 | 查看 [控件图鉴](#控件图鉴)，在 Gallery 搜索名称、改属性、复制 XAML / C# |
| 建一个可运行项目 | 使用 [快速开始](#快速开始) 中的 `dfui-app` 或 `dfui-workbench` 模板 |
| 接入现有 WinUI 3 应用 | 参考 [最小接入示例](#把控件放进应用) 和各包的 `PACKAGE.md` |
| 核对能否用于交付 | 先看 [版本与交付状态](#版本与交付状态)及[许可证](#许可证) |

## 界面预览

点击图片可以查看原图。这六张画面均来自 **2.1.0 阶段的 Win11 x64 实窗验收**，不是设计稿；设备、工位与指标为演示数据。截图来源和验收范围见[最终验收记录](docs/GALLERY_STAGE4_ACCEPTANCE.md)与[图片清单](docs/images/readme/README.md)。

| 工业 Demo · 深色工作台 | Gallery · 八类控件入口 |
| --- | --- |
| [![深色 Demo 总览：侧栏、指标、公告、任务与 IHost 心跳](docs/images/readme/demo-overview.png)](docs/images/readme/demo-overview.png) | [![浅色 Gallery 首页：目录与搜索](docs/images/readme/gallery-home.png)](docs/images/readme/gallery-home.png) |
| 同一宿主管理窗口、登录、后台心跳与跨页任务；数值为模拟产线数据。 | 免登录搜索控件，打开示例后试交互、调属性、复制 XAML / C#。 |
| Gallery · 工业环形仪表 | Gallery · 数据表格 |
| [![环形仪表预览、属性与示例代码](docs/images/readme/gallery-gauge.png)](docs/images/readme/gallery-gauge.png) | [![工业数据表格与属性面板](docs/images/readme/gallery-table.png)](docs/images/readme/gallery-table.png) |
| 试数值、阈值和模式；展示状态由应用数据驱动。 | 试排序、筛选、列宽和滚动，再查看对应示例代码。 |
| Gallery · 两种项目模板 | 工业 Demo · 深色设置 |
| [![双模板参数与生成命令](docs/images/readme/gallery-templates.png)](docs/images/readme/gallery-templates.png) | [![深色设置页的主题、强调色、侧栏与权限状态](docs/images/readme/demo-settings.png)](docs/images/readme/demo-settings.png) |
| 选择轻量应用或完整工作台，按选项生成 `dotnet new` 命令。 | 在真实设置页切换主题和强调色，查看侧栏与当前权限状态。 |

### 更多控件画面：2.2.0 源码候选

以下画面来自 Win11 x64 上的 **2.2.0 本地候选包** Gallery 基础桌面检查，展示实际窗口中的控件预览和属性面板。它们不是正式发布或通讯集成验收；图片来源、摘要和检查边界见[图片清单](docs/images/readme/README.md)。点击图片可查看原尺寸。

| 标签导航 | 反馈与进度 | 角色与权限 |
| --- | --- | --- |
| [![浅色 Gallery 的原生标签导航与示例代码入口](docs/images/readme/gallery-tabs-candidate.png)](docs/images/readme/gallery-tabs-candidate.png) | [![深色 Gallery 的进度条、信息栏和实时属性](docs/images/readme/gallery-feedback-candidate.png)](docs/images/readme/gallery-feedback-candidate.png) | [![深色 Gallery 的角色权限示例和受保护按钮](docs/images/readme/gallery-access-candidate.png)](docs/images/readme/gallery-access-candidate.png) |
| 试文档标签与键盘导航；下方可切换 XAML / C# 示例。 | 在属性面板调整严重级别、进度和信息栏。 | 切换演示角色与所需权限，观察操作可用状态。 |

### 从哪里开始试

1. **想先看控件：** 运行免登录 Gallery，在搜索框输入 `IndustrialRadialGauge` 或 `IndustrialDataTable`。详情页有可操作预览、实时属性和代码复制。
2. **想看整机应用：** 运行 Demo，切换明暗主题、侧栏和页面，观察指标、公告、任务和副窗。设备数据是模拟输入。
3. **想直接创建项目：** 在 Gallery 打开“快速上手”查看双模板选项，然后按下方[快速开始](#快速开始)从本地包安装。

Gallery 的八类入口和示例名称来自[目录源码](src/WinUI.DFUI.Gallery/Models/GalleryCatalog.cs)。已验收的截图只覆盖上面六个画面；其他控件可在本机 Gallery 中查看，不把未截取的画面冒充实窗证据。

## 控件图鉴

下面按实际 Gallery 目录列出入口。名称可以直接输入 Gallery 搜索框；表中链接指向控件实现或服务接入说明，便于从预览继续追到代码。更多 API、模板部件与生命周期细节见 [Controls 接入说明](src/WinUI.DFUI.Controls/PACKAGE.md)和 [Core 接入说明](src/WinUI.DFUI.Core/PACKAGE.md)。这里的“原生”表示给 WinUI 控件配置工业样式，仍使用原生交互与无障碍模式。

| 场景 | Gallery 里的示例 | 可以试什么 |
| --- | --- | --- |
| 输入与表单 | `NativeInput`、[IndustrialFormField](src/WinUI.DFUI.Controls/Controls/IndustrialFormField.cs)、[IndustrialParameterEditor](src/WinUI.DFUI.Controls/Controls/IndustrialParameterEditor.cs)、[IndustrialNumPad](src/WinUI.DFUI.Controls/Controls/IndustrialNumPad.cs) | 输入样式、校验、参数编辑、触屏小键盘 |
| 导航与布局 | [IndustrialNavigationRail](src/WinUI.DFUI.Controls/Controls/IndustrialNavigationRail.cs)、`NativeTabNavigation`、[IndustrialWorkspaceTabs](src/WinUI.DFUI.Controls/Controls/IndustrialWorkspaceTabs.cs)、[IndustrialPageLayout](src/WinUI.DFUI.Controls/Controls/IndustrialPageLayout.cs)、`IndustrialSectionHeader` | 悬停与固定侧栏、标签、双栏、标题动作区 |
| 集合与内容 | [IndustrialDataTable](src/WinUI.DFUI.Controls/Controls/IndustrialDataTable.cs)、[IndustrialPagination](src/WinUI.DFUI.Controls/Controls/IndustrialPagination.cs)、`IndustrialDataList`、`IndustrialTreeDetails`、[FeatureCarousel](src/WinUI.DFUI.Controls/Controls/FeatureCarousel.cs) | 排序筛选、分页、树形详情、公告轮播 |
| HMI 与监控 | [IndustrialMetricCard](src/WinUI.DFUI.Controls/Controls/IndustrialMetricCard.cs)、[IndustrialStatusBadge](src/WinUI.DFUI.Controls/Controls/IndustrialStatusBadge.cs)、[IndustrialTrendView](src/WinUI.DFUI.Controls/Controls/IndustrialTrendView.cs)、[IndustrialRadialGauge](src/WinUI.DFUI.Controls/Controls/IndustrialRadialGauge.cs)、`IndustrialLedMatrix`、`IndustrialStepIndicator` | 状态语义、趋势、仪表模式、灯矩阵和工序步骤 |
| 反馈与任务 | [IndustrialNotificationCenter](src/WinUI.DFUI.Controls/Controls/IndustrialNotificationCenter.cs)、[IndustrialTaskPanel](src/WinUI.DFUI.Controls/Controls/IndustrialTaskPanel.cs)、`IndustrialAlarmBanner`、`IndustrialAlarmList`、`IndustrialStateView`、`StartupOverlay` | 通知、跨页任务、告警、空状态、启动失败重试 |
| 安全操作 | [IndustrialLoginView](src/WinUI.DFUI.Controls/Controls/IndustrialLoginView.cs)、[IndustrialConfirmAction](src/WinUI.DFUI.Controls/Controls/IndustrialConfirmAction.cs)、`Access`、`IDfuiReAuthService` | 登录、角色与权限、危险操作二次复核 |
| 诊断与存储 | [IndustrialLogView](src/WinUI.DFUI.Controls/Controls/IndustrialLogView.cs)、`IDfuiDiagnosticsBundleService`、`IDfuiConfigStore`、`DfuiSqlite` | 日志、脱敏诊断包、配置与可选审计 |
| 生成项目 | [`dfui-app` 与 `dfui-workbench`](src/WinUI.DFUI.Templates/PACKAGE.md) | 生成轻量应用或带导航的工作台 |

完整条目与路由以 [Gallery 目录源码](src/WinUI.DFUI.Gallery/Models/GalleryCatalog.cs)为准。通讯模拟示例仍在独立集成分支验收中，当前公开 `main` 的 Gallery 不包含它。

### 把控件组合成页面

| 页面或操作 | 推荐从哪些示例开始 | 在哪里看完整组合 |
| --- | --- | --- |
| 产线总览 | `IndustrialMetricCard`、`IndustrialStatusBadge`、`FeatureCarousel`、`IndustrialTrendView` | [Demo 总览页](src/WinUI.DFUI.Demo/Pages/OverviewPage.xaml)展示指标、公告和宿主状态如何绑定 |
| 参数编辑 | `IndustrialFormField`、`IndustrialParameterEditor`、`IndustrialNumPad`、`IndustrialValidationSummary` | Gallery 中逐个试输入、草稿、校验与触屏输入；业务读写由应用接入 |
| 告警与后台任务 | `IndustrialAlarmBanner`、`IndustrialAlarmList`、`IndustrialNotificationCenter`、`IndustrialTaskPanel` | Gallery 中试告警与通知；[Demo 设备页](src/WinUI.DFUI.Demo/Pages/StationsPage.xaml)展示跨页任务 |
| 工作台导航与设置 | `IndustrialNavigationRail`、`IndustrialWorkspaceTabs`、`IndustrialPageLayout`、Toolkit 设置卡片 | [Demo 主窗](src/WinUI.DFUI.Demo/MainWindow.xaml)和[设置页](src/WinUI.DFUI.Demo/Pages/SettingsPage.xaml)展示主题、侧栏与窗口布局 |

Gallery 负责控件预览，Demo 负责应用组合。两者的示例身份、设备状态和任务数据只用于演示；生产身份源、设备通信和现场操作需要应用另行接入与验收。

### 两个控件，先看到效果

在已初始化 DFUI 工业主题的 WinUI 页面里声明命名空间，再放入指标卡与状态标签：

```xaml
<Page x:Class="MyApp.Pages.OverviewPage"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
      xmlns:dfui="using:WinUI.DFUI.Controls">
    <StackPanel Spacing="12" Padding="24">
        <dfui:IndustrialMetricCard Title="运行中" IndexTag="LINE.01"
                                   Value="12" Unit="STATIONS"
                                   Status="Ready" ShowAccent="True" />
        <dfui:IndustrialStatusBadge Label="产线在线" Status="Ready" />
    </StackPanel>
</Page>
```

`Ready`、`Attention`、`Fault` 和 `Neutral` 是控件的展示状态。实际数值与状态应由你的 ViewModel 或服务提供；可以在 [Demo 总览页源码](src/WinUI.DFUI.Demo/Pages/OverviewPage.xaml)中看到绑定方式，在 Gallery 中看换模板和更多控件。

## 功能与模块

| 想做的事 | 对应部分 |
| --- | --- |
| 做一个有工业视觉、导航、表格、仪表和反馈控件的 WinUI 应用 | [Controls](src/WinUI.DFUI.Controls/PACKAGE.md)：主题、可换模板控件、登录、通知、任务和窗口弹窗 |
| 让应用启动、鉴权、后台采集、多窗口与配置持久化有统一生命周期 | [Core](src/WinUI.DFUI.Core/PACKAGE.md)：`IHost`、启动任务、窗口管理、鉴权、偏好和日志 |
| 为业务数据增加本地存储、遥测或审计 | [Storage.Sqlite](src/WinUI.DFUI.Storage.Sqlite/PACKAGE.md)，按需选择 SQLCipher 变体与 [Diagnostics](src/WinUI.DFUI.Diagnostics/PACKAGE.md) |
| 先浏览控件，或直接生成一个应用 | [Gallery](src/WinUI.DFUI.Gallery) 与 [Templates](src/WinUI.DFUI.Templates/PACKAGE.md)：`dfui-app`、`dfui-workbench` |

控件使用原生 WinUI 3 外壳与可替换模板；默认工业视觉采用浅色画布、深炭面板、信号黄强调、细网格和技术标签。Gallery 展示的状态、代码与复制按钮可直接帮助定位接入点；具体契约仍以各包说明和公开 API 为准。

只需要托管生命周期、配置和鉴权时可以单独引用 Core；需要工业控件时引用 Controls，它会依赖 Core。SQLite、SQLCipher、中文字体和诊断包按需添加。这样既能从一张空白 WinUI 页面开始，也能用完整工作台模板起步。

## 快速开始

需要 **Windows 11 x64、.NET 10 SDK**；项目使用 Windows App SDK 2.7。下面的命令在仓库根目录执行。ARM64 的原生 CI 与验收记录见下方文档，入门命令以 x64 为例。

### 先运行控件展厅

```powershell
git clone https://github.com/leng125172-code/WinUI_DFUI.git
cd WinUI_DFUI
dotnet run --project src/WinUI.DFUI.Gallery -c Release -p:Platform=x64
```

Gallery 无需登录。整机 Demo 使用演示身份与模拟数据；从源码运行它可使用 `dotnet run --project src/WinUI.DFUI.Demo -c Release -p:Platform=x64`。

### 再从本地包生成应用

当前 2.2.0 是源码候选版，先由本仓库打包到本地 feed，再安装与它配套的模板；不要把下面的命令理解为 NuGet.org 已有 2.2.0。

```powershell
dotnet pack WinUI.DFUI.slnx -c Release -p:Platform=x64 -o .\artifacts\nuget
$feed = (Resolve-Path .\artifacts\nuget).Path
dotnet new install "$feed\WinUI.DFUI.Templates.2.2.0.nupkg"
dotnet new dfui-workbench -n MyWorkbench -o .\MyWorkbench --with-auth false
dotnet build .\MyWorkbench\MyWorkbench.csproj -c Release -p:Platform=x64 "-p:RestoreAdditionalProjectSources=$feed" -warnaserror
```

`dfui-workbench` 包含导航、启动、设置、通知与任务；上例关闭鉴权，仅供快速浏览。默认启用鉴权时，接入自己的身份提供方前会拒绝登录。轻量模板 `dfui-app` 可按需加上 `--with-sqlite`、`--with-hmi`；完整参数见[模板说明](src/WinUI.DFUI.Templates/PACKAGE.md)。

## 把控件放进应用

如果已有 WinUI 3 项目，可从上面生成的本地 feed 安装 Controls。它会带入 Core；下面展示的是**已有应用的接入片段**，完整的 `App` 生命周期请看 [Controls 包示例](src/WinUI.DFUI.Controls/PACKAGE.md#安装与自动资源初始化)或 [Demo 的 App](src/WinUI.DFUI.Demo/App.xaml.cs)。

```powershell
dotnet add .\MyApp\MyApp.csproj package WinUI.DFUI.Controls --version 2.2.0 --source $feed
```

在构建 `IHost` 前注册控件，DFUI 生命周期会在创建窗口前初始化工业主题：

```csharp
var builder = DfuiHost.CreateApplicationBuilder();
builder.Services.AddDfuiControls();
builder.Services.AddDfuiWindow<MainWindow>();
var lifecycle = new DfuiHostLifecycle(builder.Build(), this);
```

然后使用上面的 [XAML 控件示例](#两个控件先看到效果)。现有应用若已有自己的宿主、认证或页面导航，按 [Core 接入说明](src/WinUI.DFUI.Core/PACKAGE.md)逐项接入，不必照搬 Demo 的业务数据。控件工业主题的资源路径、换模板方式及后台服务投递 UI 的约束均在包说明中。

## 文档与验收

- [Core 接入说明](src/WinUI.DFUI.Core/PACKAGE.md) · [Controls 与控件示例](src/WinUI.DFUI.Controls/PACKAGE.md) · [模板选项](src/WinUI.DFUI.Templates/PACKAGE.md)
- [2.0.0 正式交付报告](docs/GA_2_0_0_ACCEPTANCE.md) · [2.1.0 Gallery 与双模板验收](docs/GALLERY_STAGE4_ACCEPTANCE.md)
- [历史交付、打包和升级](docs/RELEASE_AND_UPGRADE.md) · [Core 的 PublicAPI 基线](src/WinUI.DFUI.Core/PublicAPI.Shipped.txt) · [许可沿革](docs/LICENSE_HISTORY.md)

有问题或改进建议可使用仓库的 [Issues](https://github.com/leng125172-code/WinUI_DFUI/issues)。

## 版本与交付状态

| 版本 / 范围 | 已验证状态 | 许可与取得方式 |
| --- | --- | --- |
| **2.0.0** 框架 | 阶段 A/B 已验收；公开 API 迁入 Shipped，Windows x64 与原生 ARM64、真实包和 Win11 桌面有[最终报告](docs/GA_2_0_0_ACCEPTANCE.md)及[包摘要](docs/RELEASE_2_0_0_SHA256SUMS.txt) | 历史 AGPL-3.0-only 交付 |
| **2.1.0** Gallery、Demo、双模板 | 阶段 1～4 已验收并合入 main；[完整验收](docs/GALLERY_STAGE4_ACCEPTANCE.md)含实际包消费、桌面与双架构结果 | 配套本地包；历史 AGPL-3.0-only，不假定 NuGet.org 可下载 |
| **2.2.0** 当前源码候选 | MIT 许可变更已独立合入 main；可以从本仓库构建候选包，**尚未正式发布** | 自主代码 MIT；字体按各自 OFL；见[许可沿革](docs/LICENSE_HISTORY.md) |

后续工业平台增量见[路线图](docs/WinUI.DFUI-industrial-platform-roadmap.md)。设备通讯处于独立集成工作中，**当前公开 main 不提供生产设备驱动或可公开分发的 hsll 包**；Demo 与截图里的设备数据均为模拟数据。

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

当前 `main` 的 WinUI.DFUI 自主源码采用 [MIT](LICENSE)，计划中的 2.2.0 新包也按 MIT 构建，但尚未正式发布。既有 2.0.0/2.1.0 交付仍保留原 AGPL-3.0-only 许可，不能回溯改标。第三方字体仍按各自随附的 SIL Open Font License 1.1 授权，其他依赖按自身许可。商业购买的 hsll 不属于本仓库或公开包，MIT 不授予其修改、部署或分发权。详见[许可沿革](docs/LICENSE_HISTORY.md)。

默认中文字体是 Microsoft YaHei UI。引用 [Fonts.NotoSansSC](src/WinUI.DFUI.Fonts.NotoSansSC/PACKAGE.md) 后自动使用 Noto Sans SC。Demo 默认包含该字体，设置 `-p:DfuiDemoUseNotoSansSC=false` 可验证系统字体回退。Demo 支持 `-p:DfuiFromPackage=true` 使用纯 NuGet 引用。

在 Windows 11 交互桌面运行以下命令，验证 Core、Controls、Noto Sans SC 和 SQLite 四种独立 NuGet 接入。测试覆盖依赖闭包、实际字体、中英文本地化与语言回退、权限隔离、控件模板、原生强调色和 Toolkit 无障碍接口。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Verify-NuGet.ps1 -Feed .\artifacts\nuget -OutputDirectory .\artifacts\package-smoke
```

异常检查会点击隔离的测试窗口，触发真实的 WinUI 未处理异常。默认与错误页构建失败两个用例预期以非零状态退出；启用错误页的用例会验证页面可见及原始异常已写入文件，再正常关闭测试进程。

单实例检查会在主窗挂接前后分别启动次实例，核对重定向后的原始参数、交付顺序、UI 线程和数据目录，并验证订阅者异常不会中断后续交付。

## 深入接入：`IHost` 宿主生命周期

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
