# WinUI.DFUI

**面向工业桌面的 WinUI 3 控件与应用框架**

[![Windows CI](https://github.com/leng125172-code/WinUI_DFUI/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/leng125172-code/WinUI_DFUI/actions/workflows/windows.yml)
![WinUI 3](https://img.shields.io/badge/WinUI-3-0078D4)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
[![MIT source](https://img.shields.io/badge/source-MIT-F5C542)](LICENSE)

[中文](README.md) · [English](README.en.md)

[![WinUI.DFUI 工业 Demo：深色工作台、导航、指标与公告](docs/images/readme/demo-overview.png)](docs/images/readme/demo-overview.png)

*Win11 x64 实窗 · 2.1.0 阶段验收画面 · 点击看原图。设备状态与指标为演示数据。* [看验收来源](docs/images/readme/README.md)

WinUI.DFUI 提供上位机项目常用的 WinUI 3 控件和应用骨架，包括可替换模板的控件、明暗主题、`IHost` 生命周期、Gallery、Demo 和 `dotnet new` 模板。在 Gallery 中可搜索控件、调整示例属性并复制 XAML / C#；Demo 展示窗口、导航、设置和监控页面的组合方式。

按应用需要安装模块：Core 管理宿主与窗口生命周期，Controls 提供界面控件；SQLite、诊断和字体另行安装。仓库内的设备状态与工艺数值均为演示数据。生产通讯集成的实现和验收进度见[通讯进度](docs/communication/COMMUNICATION_PROGRESS.md)。

DF 意为“东风”，取自辛弃疾《青玉案·元夕》：“东风夜放花千树。更吹落、星如雨。”

> **版本提示：** 已验收的 Gallery、Demo 和双模板使用 **2.1.0 配套本地包**，不表示已发布到 NuGet.org。当前 `main` 源码已切换为 MIT 并准备 **2.2.0 候选包**，尚未正式发布。历史 2.0.0/2.1.0 包保留原 AGPL-3.0-only 许可；详见[许可沿革](docs/LICENSE_HISTORY.md)。

## 先看效果

下面都是实际运行窗口。点图看原尺寸，再到 Gallery 搜索图下的名称，就能操作控件、调整属性并复制示例代码。[每张图的来源和验收范围](docs/images/readme/README.md)单独记录；画面中的设备数据是演示输入。

| 触屏输入 · `IndustrialNumPad` | 仪表与阈值 · `IndustrialRadialGauge` |
| --- | --- |
| [![Gallery 中确认小数输入后的触屏键盘](docs/images/readme/gallery-numpad.png)](docs/images/readme/gallery-numpad.png) | [![Gallery 中显示预警阈值的环形仪表](docs/images/readme/gallery-gauge.png)](docs/images/readme/gallery-gauge.png) |
| [输入与表单](#输入与表单)：输入、确认、取消、范围校验 | [HMI 与监控](#hmi-与监控)：数值、模式、预警与故障区间 |

| 数据列表 · `IndustrialDataTable` | 任务与反馈 · `IndustrialTaskPanel` |
| --- | --- |
| [![Gallery 中可排序和筛选的工业数据表格](docs/images/readme/gallery-table.png)](docs/images/readme/gallery-table.png) | [![Gallery 中跨页面完成的后台任务](docs/images/readme/gallery-task-panel.png)](docs/images/readme/gallery-task-panel.png) |
| [集合与内容](#集合与内容)：排序、筛选、列宽和分页 | [反馈与任务](#反馈与任务)：进度、通知、告警与取消 |

| 工作台导航 · `IndustrialNavigationRail` | 项目起步 · `dfui-workbench` |
| --- | --- |
| [![Demo 中展开侧栏后的工业工作台](docs/images/readme/demo-rail-expanded.png)](docs/images/readme/demo-rail-expanded.png) | [![Gallery 中双模板的选项和生成命令](docs/images/readme/gallery-templates.png)](docs/images/readme/gallery-templates.png) |
| [导航与布局](#导航与布局)：侧栏、标签与页面布局 | [生成项目](#生成项目)：按选项生成应用骨架 |

| 操作权限 · `Access` | 配置与审计 · `DfuiSqlite` |
| --- | --- |
| [![Gallery 中切换演示角色和操作权限](docs/images/readme/gallery-access-candidate.png)](docs/images/readme/gallery-access-candidate.png) | [![Gallery 中提交示例审计记录并核对完整性](docs/images/readme/gallery-sqlite-audit.png)](docs/images/readme/gallery-sqlite-audit.png) |
| [安全操作](#安全操作)：演示角色、受保护按钮和二次复核。此图来自 2.2.0 本地候选包基础桌面观察。 | [诊断与存储](#诊断与存储)：隔离示例库的审计记录和链检查。此图来自早期受控交互批次。 |

**现在就试：** 在装有 .NET 10 SDK 的 Windows 11 x64 机器上运行 Gallery；它不要求登录。Demo 展示完整工作台，数据仍是模拟的。构建与模板安装步骤见[快速开始](#快速开始)。

```powershell
git clone https://github.com/leng125172-code/WinUI_DFUI.git
cd WinUI_DFUI
dotnet run --project src/WinUI.DFUI.Gallery -c Release -p:Platform=x64
```

[看实窗截图](#界面预览) · [四步逛 Gallery](#四步逛完-gallery) · [选模块](#功能与模块) · [运行 Gallery](#快速开始) · [接入现有应用](#把控件放进应用) · [按类别逛 Gallery](#控件图鉴) · [主题与扩展](#主题与扩展) · [常见问题](#常见问题) · [版本与验收](#版本与交付状态) · [许可证](#许可证)

### 从示例走到自己的应用

想先挑控件，可以直接在 Gallery 搜索并试用；要搭完整工作台，可以顺着示例进入 Demo、模板和源码。下面每一行都是一条可操作的路径，不需要先读完这份 README。

| 目标 | 先打开哪个示例 | 在窗口里操作 | 接着看哪里 |
| --- | --- | --- | --- |
| 做触屏参数输入 | Gallery 搜索 `IndustrialNumPad` | 输入小数、确认，再试取消与越界 | [输入与表单](#输入与表单)和[参数编辑器](src/WinUI.DFUI.Controls/Controls/IndustrialParameterEditor.cs)；示例没有设备写入 |
| 做状态与趋势看板 | Gallery 搜索 `IndustrialRadialGauge`，再运行 Demo | 拖动数值跨过阈值；在 Demo 切换总览与工位页 | [HMI 图鉴](#hmi-与监控)和[Demo 总览页](src/WinUI.DFUI.Demo/Pages/OverviewPage.xaml) |
| 做跨页任务与反馈 | Gallery 搜索 `IndustrialTaskPanel` | 提交演示任务、离开页面、返回查看进度；再试通知与弹窗 | [反馈与任务](#反馈与任务)和[Demo 工作台](src/WinUI.DFUI.Demo/MainWindow.xaml) |
| 起一个完整项目 | Gallery 打开“快速上手” | 选择 `dfui-app` 或 `dfui-workbench`，复制生成命令 | [本地包与模板步骤](#再从本地包生成应用)；按需加入 SQLite、HMI 与鉴权 |

如果目标是**接入已有应用**，从[最小 XAML 示例](#两个控件先看到效果)开始；如果目标是**组织整机应用**，从 `dfui-workbench` 模板和 Demo 开始。Gallery 的示例可交互、可复制代码；Demo 展示窗口、页面与宿主服务如何配合。两者都只使用演示数据。

当前 `feature/communication-integration` 分支增加了[Gallery 通讯模拟](src/WinUI.DFUI.Gallery/Pages/GalleryCommunicationSimulationPage.xaml)和[Demo 设备接入示例](src/WinUI.DFUI.Demo/Pages/CommunicationPage.xaml)。两页使用本机内存模拟器，可观察采集、趋势、告警及断线重连；不连接现场设备，也不进行设备写入。协议适配、厂商许可和现场验收的具体状态见[通讯进度](docs/communication/COMMUNICATION_PROGRESS.md)。

| 我想先做什么 | 从这里开始 |
| --- | --- |
| 看实际运行效果 | 打开下方 [Demo 与 Gallery 截图](#界面预览)，然后在 Windows 运行 Gallery |
| 找一个控件或服务 | 查看 [控件图鉴](#控件图鉴)，在 Gallery 搜索名称、改属性、复制 XAML / C# |
| 建一个可运行项目 | 使用 [快速开始](#快速开始) 中的 `dfui-app` 或 `dfui-workbench` 模板 |
| 接入现有 WinUI 3 应用 | 参考 [最小接入示例](#把控件放进应用) 和各包的 `PACKAGE.md` |
| 核对能否用于交付 | 先看 [版本与交付状态](#版本与交付状态)及[许可证](#许可证) |

## 界面预览

点击图片可以查看原图。首页 Demo 与下面的 Gallery 首页来自 **2.1.0 阶段的 Win11 x64 实窗验收**，不是设计稿；设备、工位与指标为演示数据。下方[控件图鉴](#控件图鉴)继续展示触屏输入、表格、仪表、反馈、权限和模板等实际画面。全部图片的来源和验收范围见[最终验收记录](docs/GALLERY_STAGE4_ACCEPTANCE.md)与[图片清单](docs/images/readme/README.md)。

### 工业 Demo · 深色工作台

首页的大图是 Demo 总览：同一宿主管理窗口、登录、后台心跳与跨页任务。可从 [Demo 主窗](src/WinUI.DFUI.Demo/MainWindow.xaml)、[总览页](src/WinUI.DFUI.Demo/Pages/OverviewPage.xaml)和[设备页](src/WinUI.DFUI.Demo/Pages/StationsPage.xaml)查看页面组合；设备和指标是模拟产线数据。

#### Demo 从启动到工作台

下面五张来自较早的 **Windows x64 Demo 独立消费者实窗验证**，展示启动进度、650 px 窄窗、深色青色强调色、侧栏和工位页。它们用于说明可见的界面状态；具体来源、日期与校验值在[图片清单](docs/images/readme/README.md)，不把这些历史画面算作 2.1.0 或当前 2.2.0 的完整验收。

| 启动与宿主准备 | 窄窗与紧凑侧栏 | 深色与强调色 |
| --- | --- | --- |
| [![Demo 启动进度画面：正在读取工作区配置](docs/images/readme/demo-startup.png)](docs/images/readme/demo-startup.png) | [![Demo 650 像素窄窗：紧凑导航和生产总览](docs/images/readme/demo-narrow.png)](docs/images/readme/demo-narrow.png) | [![Demo 深色青色强调色：总览、指标和公告](docs/images/readme/demo-cyan.png)](docs/images/readme/demo-cyan.png) |
| 启动任务有进度、失败提示和重试入口。 | 导航让出内容区域，仍保留指标与公告操作。 | 主题色应用到导航、公告和状态强调。 |

| 展开工作区导航 | 监控页的工位状态 |
| --- | --- |
| [![Demo 展开的侧栏：页面入口和账户操作](docs/images/readme/demo-rail-expanded.png)](docs/images/readme/demo-rail-expanded.png) | [![Demo 深色设备状态页：工位、宿主心跳和多种状态](docs/images/readme/demo-stations.png)](docs/images/readme/demo-stations.png) |
| 点击标题栏导航按钮展开侧栏后可以看到完整页面入口。 | `IHost` 心跳与六个模拟工位状态在同一页面展示。 |

**独立设备看板窗口**也有实窗记录：它和主窗口各自管理显示与关闭，画面里的心跳来自演示宿主，不是设备遥测。下图来自 2.1.0 阶段 4 候选验收包，来源见[图片清单](docs/images/readme/README.md)。

[![Demo 独立设备看板窗口：显示演示宿主心跳](docs/images/readme/demo-secondary.png)](docs/images/readme/demo-secondary.png)

### Gallery · 可搜索的控件展厅

[![浅色 Gallery 首页：八类目录与搜索](docs/images/readme/gallery-home.png)](docs/images/readme/gallery-home.png)

免登录搜索控件，打开示例后试交互、调属性、复制 XAML / C#。

### 精选示例 · 从画面找到操作

下面每张图片都能点开原尺寸。在 Gallery 搜索标题中的名称，打开示例后可改右侧属性、操作预览，并复制示例代码；图片只展示一部分目录项，[完整图鉴](#控件图鉴)列出了八类入口。

#### 触屏输入与仪表

| `IndustrialNumPad` · 输入确认 | `IndustrialRadialGauge` · 阈值预警 |
| --- | --- |
| [![触屏数字键盘：小数输入、确认与属性调节](docs/images/readme/gallery-numpad.png)](docs/images/readme/gallery-numpad.png) | [![环形仪表：阈值、预警和示例代码](docs/images/readme/gallery-gauge.png)](docs/images/readme/gallery-gauge.png) |
| 输入小数、切换符号、确认 `42.5`；再试取消与范围限制。[查看输入示例](#输入与表单) | 拖动数值到预警和故障阈值，切换环形 / 液位模式，查看对应 XAML。[查看 HMI 示例](#hmi-与监控) |

这两张是 **2.1.0 阶段 Win11 x64 实窗画面**。数值是演示输入；参数写入设备要由业务应用另行接入。

例如，已初始化工业主题的页面可以这样放一个仪表；`Value` 应绑定应用自己的状态，下面的常量只用于预览：

```xaml
<dfui:IndustrialRadialGauge Value="78" Unit="MPa"
                            Minimum="0" Maximum="100"
                            WarningThreshold="60" FaultThreshold="80" />
```

`dfui` 的命名空间声明和宿主注册见[最小接入示例](#把控件放进应用)；[Gallery 的仪表样例](src/WinUI.DFUI.Gallery/Samples/Legacy/Pages/HmiGalleryPage.xaml)展示了绑定和液位模式。

#### 数据与后台任务

| `IndustrialDataTable` · 列表操作 | `IndustrialTaskPanel` · 跨页任务 |
| --- | --- |
| [![工业表格：排序、筛选与列宽](docs/images/readme/gallery-table.png)](docs/images/readme/gallery-table.png) | [![跨页后台任务：返回页面后的完成状态](docs/images/readme/gallery-task-panel.png)](docs/images/readme/gallery-task-panel.png) |
| 试列排序、筛选、拖动列宽和翻页；加载、空值与错误状态也能单独预览。[查看集合示例](#集合与内容) | 提交本地演示任务，离开页面再返回，观察任务完成状态与进度。[查看任务示例](#反馈与任务) |

表格来自 **2.1.0 阶段 Gallery 实窗**，任务图来自同阶段的交互回执；这不是设备采集或现场任务完成记录。

#### 导航、权限与模板

| `NativeTabNavigation` · 工作区切换 | `Access` · 操作权限演示 |
| --- | --- |
| [![原生标签导航：预览、属性和代码](docs/images/readme/gallery-tabs-candidate.png)](docs/images/readme/gallery-tabs-candidate.png) | [![Gallery 演示角色与权限状态](docs/images/readme/gallery-access-candidate.png)](docs/images/readme/gallery-access-candidate.png) |
| 切换标签与预览状态，查看原生 WinUI 标签如何套用工业主题。[查看导航示例](#导航与布局) | 切换演示角色与所需权限，观察受保护按钮的状态。[查看安全操作](#安全操作) |

这两张是 **2.2.0 本地候选包在 Win11 x64 的基础桌面观察**，不代表正式发布或生产身份授权。[逐图来源与校验值](docs/images/readme/README.md)

| `dfui-app` / `dfui-workbench` · 生成应用 | 深色工作台设置 |
| --- | --- |
| [![双项目模板：选项和生成命令](docs/images/readme/gallery-templates.png)](docs/images/readme/gallery-templates.png) | [![Demo 深色设置页与强调色选项](docs/images/readme/demo-settings.png)](docs/images/readme/demo-settings.png) |
| 在 Gallery 的“快速上手”里勾选选项、复制 `dotnet new` 命令。[查看模板与实际构建步骤](#再从本地包生成应用) | 在 Demo 切换主题、强调色和侧栏，再看页面如何组合控件。[查看页面组合](#把控件组合成页面) |

模板与设置图来自 **2.1.0 阶段 Win11 x64 实窗验收**。它们展示的是公开框架及演示应用，不包含商业通讯库。

### 四步逛完 Gallery

Gallery 不是一组静态截图；搜索、预览、实时属性和代码区都可以操作。先按[快速开始](#快速开始)启动，再按这个顺序试：

| 步骤 | 在窗口中操作 | 可以看到什么 |
| --- | --- | --- |
| 1. 搜索 | 在顶部搜索框输入 `IndustrialRadialGauge`，打开仪表项 | 示例详情页出现真实控件预览 |
| 2. 改属性 | 在右侧调整预览状态和数值；再试 `IndustrialNumPad` 的输入与确认 | 仪表阈值或输入结果随操作变化，状态与代码入口仍在同一页 |
| 3. 复制代码 | 展开下方示例代码，切换 XAML / C# 并点击复制 | 得到该示例的接入片段；完整应用生命周期见[包说明](src/WinUI.DFUI.Controls/PACKAGE.md) |
| 4. 创建项目 | 打开“快速上手”，选择 `dfui-app` 或 `dfui-workbench` 的选项 | 生成 `dotnet new` 命令，再按[本地包步骤](#再从本地包生成应用)构建 |

可按[输入与表单](#输入与表单)、[导航与布局](#导航与布局)、[集合与内容](#集合与内容)、[HMI 与监控](#hmi-与监控)、[反馈与任务](#反馈与任务)、[安全操作](#安全操作)、[诊断与存储](#诊断与存储)、[生成项目](#生成项目)继续逛完整八类目录。截图只展示其中一些条目，所有当前目录名以 [GalleryCatalog.cs](src/WinUI.DFUI.Gallery/Models/GalleryCatalog.cs) 为准。

想看整机应用时可运行 Demo，切换主题、侧栏和页面，观察指标、公告、任务和副窗；设备数据是模拟输入。图片只覆盖部分示例，其余控件可以在本机 Gallery 中打开。

### 一个可照着做的看板例子

假设要做一页产线总览：先在 Gallery 打开 `IndustrialMetricCard`、`IndustrialStatusBadge` 和 `IndustrialRadialGauge`，分别调整数值、状态和阈值，确认它们在浅色与深色下的表现，再复制对应的 XAML。接着运行 Demo，看[总览页](src/WinUI.DFUI.Demo/Pages/OverviewPage.xaml)如何把指标、状态、任务与公告放进同一页面；[页面 ViewModel](src/WinUI.DFUI.Demo/Pages/WorkbenchViewModels.cs)展示演示数据如何进入绑定。最后用 `dfui-workbench` 生成自己的应用，把绑定源换成自己的服务。

这条路径只验证页面组合和应用生命周期。若要把真实读数接进来，需要另外提供协议会话、质量和时间戳处理，并完成对应设备验收；[当前通讯工作进度](docs/communication/COMMUNICATION_PROGRESS.md)记录了这些边界。

## 功能与模块

| 想做的事 | 对应部分 |
| --- | --- |
| 做一个有工业视觉、导航、表格、仪表和反馈控件的 WinUI 应用 | [Controls](src/WinUI.DFUI.Controls/PACKAGE.md)：主题、可换模板控件、登录、通知、任务和窗口弹窗 |
| 让应用启动、鉴权、后台采集、多窗口与配置持久化有统一生命周期 | [Core](src/WinUI.DFUI.Core/PACKAGE.md)：`IHost`、启动任务、窗口管理、鉴权、偏好和日志 |
| 为业务数据增加本地存储、遥测或审计 | [Storage.Sqlite](src/WinUI.DFUI.Storage.Sqlite/PACKAGE.md)，按需选择 SQLCipher 变体与 [Diagnostics](src/WinUI.DFUI.Diagnostics/PACKAGE.md) |
| 先浏览控件，或直接生成一个应用 | [Gallery](src/WinUI.DFUI.Gallery) 与 [Templates](src/WinUI.DFUI.Templates/PACKAGE.md)：`dfui-app`、`dfui-workbench` |

控件使用原生 WinUI 3 外壳与可替换模板；默认工业视觉采用浅色画布、深炭面板、信号黄强调、细网格和技术标签。Gallery 展示的状态、代码与复制按钮可直接帮助定位接入点；具体契约仍以各包说明和公开 API 为准。

只需要托管生命周期、配置和鉴权时可以单独引用 Core；需要工业控件时引用 Controls，它会依赖 Core。SQLite、SQLCipher、中文字体和诊断包按需添加。这样既能从一张空白 WinUI 页面开始，也能用完整工作台模板起步。

### 按应用规模选择起点

| 起点 | 适合什么应用 | 下一步 |
| --- | --- | --- |
| 现有 WinUI 3 应用，只想加入工业控件 | 保留自己的窗口与业务结构，引用 Controls（自动依赖 Core） | [现有应用接入](#把控件放进应用)与[控件图鉴](#控件图鉴) |
| 新建轻量桌面应用 | 从 `dfui-app` 选配 SQLite、HMI，自己组织导航与业务页 | [从本地包生成项目](#再从本地包生成应用) |
| 新建完整上位机工作台 | 从 `dfui-workbench` 起步，查看导航、启动、设置、任务和鉴权的组合 | [从本地包生成项目](#再从本地包生成应用)与[Demo 页面组合](#把控件组合成页面) |
| 只需要宿主和服务生命周期 | 引用 Core，按需加入存储、诊断；无需加载控件主题 | [Core 包说明](src/WinUI.DFUI.Core/PACKAGE.md) |

包的依赖关系如下。Gallery、Demo 是可运行示例，模板用于生成应用；商业 hsll 不在公开包依赖图中。

```mermaid
flowchart LR
    App[你的 WinUI 3 应用] --> Controls[Controls · 工业控件与主题]
    Controls --> Core[Core · IHost 与应用服务]
    App -. 按需 .-> Storage[Storage.Sqlite / SqlCipher]
    App -. 按需 .-> Diagnostics[Diagnostics]
    App -. 按需 .-> Fonts[Fonts.NotoSansSC]
    Storage --> Core
    Diagnostics --> Core
```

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

接着使用下面的 [XAML 控件示例](#两个控件先看到效果)。现有应用若已有自己的宿主、认证或页面导航，按 [Core 接入说明](src/WinUI.DFUI.Core/PACKAGE.md)逐项接入，不必照搬 Demo 的业务数据。控件工业主题的资源路径、换模板方式及后台服务投递 UI 的约束均在包说明中。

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

## 控件图鉴

Gallery 将**控件、服务演示和项目模板**放在同一个可搜索目录中。下面逐项列出当前公开 `main` 的八类入口：启动 Gallery 后输入表中的名称，即可打开交互预览、修改属性并查看 XAML / C# 示例。服务类示例展示接入方式，并非每项都是一个独立控件。名称、分类和搜索词对照 [Gallery 目录源码](src/WinUI.DFUI.Gallery/Models/GalleryCatalog.cs)；完整 API 与模板部件见 [Controls](src/WinUI.DFUI.Controls/PACKAGE.md) 和 [Core](src/WinUI.DFUI.Core/PACKAGE.md) 接入说明。

[输入与表单](#输入与表单) · [导航与布局](#导航与布局) · [集合与内容](#集合与内容) · [HMI 与监控](#hmi-与监控) · [反馈与任务](#反馈与任务) · [安全操作](#安全操作) · [诊断与存储](#诊断与存储) · [生成项目](#生成项目)

### 输入与表单

[![Gallery 触屏小键盘：确认 42.5 后的数值与实时属性](docs/images/readme/gallery-numpad.png)](docs/images/readme/gallery-numpad.png)

这是 **2.1.0 阶段 Win11 x64 实窗验收**的 `IndustrialNumPad`：小数输入已确认，右侧仍可切换预览状态。可在 Gallery 里继续试取消、越界阻断与草稿恢复；图中数值是演示输入。

| 搜索名称 | 在 Gallery 里试什么 |
| --- | --- |
| `NativeInput` | 同一工业主题下的原生文本、数字、选择与开关输入。 |
| [IndustrialFormField](src/WinUI.DFUI.Controls/Controls/IndustrialFormField.cs) | 字段标题、提示、错误和验证摘要的组合。 |
| [IndustrialParameterEditor](src/WinUI.DFUI.Controls/Controls/IndustrialParameterEditor.cs) | 参数草稿、类型与范围校验；设备读写由应用接入。 |
| [IndustrialNumPad](src/WinUI.DFUI.Controls/Controls/IndustrialNumPad.cs) | 触屏数字输入，试小数、符号和范围限制。 |

### 导航与布局

[![Gallery 原生标签导航：预览、属性和示例代码](docs/images/readme/gallery-tabs-candidate.png)](docs/images/readme/gallery-tabs-candidate.png)

上图是 **2.2.0 本地候选包**在 Win11 x64 的基础桌面观察，并非正式发布或通讯集成验收；来源见[图片清单](docs/images/readme/README.md)。

| 搜索名称 | 在 Gallery 里试什么 |
| --- | --- |
| [IndustrialNavigationRail](src/WinUI.DFUI.Controls/Controls/IndustrialNavigationRail.cs) | 标题栏按钮展开、固定侧栏与选中反馈。 |
| `NativeTabNavigation` | 原生文档标签、切换和键盘操作。 |
| [IndustrialWorkspaceTabs](src/WinUI.DFUI.Controls/Controls/IndustrialWorkspaceTabs.cs) | 固定标签、工作区切换与双栏布局。 |
| [IndustrialPageLayout](src/WinUI.DFUI.Controls/Controls/IndustrialPageLayout.cs) | 页边距、标题区与内容区域的布局。 |
| `IndustrialSectionHeader` | 标题、技术编号和操作入口的排布。 |
| `IDfuiNavigationService` | 通过 DI 装载页面和 ViewModel，观察导航生命周期。 |

### 集合与内容

[![Gallery 工业数据表格：排序、筛选、列宽和属性](docs/images/readme/gallery-table.png)](docs/images/readme/gallery-table.png)

表格也可以切换到加载、空结果和错误预览。下面是较早的独立表格批次实窗，显示**错误态**和重试入口；它说明控件的展示形态，不表示当前候选包或现场数据已重新验收。[图片来源](docs/images/readme/README.md)

[![Gallery 工业数据表格错误态与重试入口](docs/images/readme/gallery-table-error.png)](docs/images/readme/gallery-table-error.png)

| 搜索名称 | 在 Gallery 里试什么 |
| --- | --- |
| [IndustrialDataTable](src/WinUI.DFUI.Controls/Controls/IndustrialDataTable.cs) | 排序、筛选、列宽拖动与滚动。 |
| [IndustrialPagination](src/WinUI.DFUI.Controls/Controls/IndustrialPagination.cs) | 受控页码与异步加载状态。 |
| `IndustrialDataList` | 集合更新、稳定选择与加载状态。 |
| `IndustrialTreeDetails` | 分层选择与主从详情。 |
| [FeatureCarousel](src/WinUI.DFUI.Controls/Controls/FeatureCarousel.cs) | 公告卡片轮播和键盘控制。 |

### HMI 与监控

`IndustrialRadialGauge` 可以切换环形 / 液位模式。下面三张 **2.1.0 阶段 Win11 x64 实窗图**展示环形预警、液位预警和 Windows 夜空高对比度外观：

| 环形 · 预警 | 液位 · 预警 | 环形 · 夜空高对比度 |
| --- | --- | --- |
| [![Gallery 环形仪表预警状态：78 MPa、阈值与示例代码](docs/images/readme/gallery-gauge.png)](docs/images/readme/gallery-gauge.png) | [![Gallery 液位仪表预警状态：65 MPa 超过预警阈值](docs/images/readme/gallery-gauge-level-warning.png)](docs/images/readme/gallery-gauge-level-warning.png) | [![Gallery 夜空高对比度模式下的环形仪表](docs/images/readme/gallery-gauge-high-contrast.png)](docs/images/readme/gallery-gauge-high-contrast.png) |

在 Gallery 拖动数值、切换仪表模式并调整阈值，可观察正常、预警、故障和越界状态。高对比度图来自阶段 1 系统矩阵；这些历史画面不表示当前 2.2.0 候选包已完成新的系统矩阵。

| 搜索名称 | 在 Gallery 里试什么 |
| --- | --- |
| [IndustrialMetricCard](src/WinUI.DFUI.Controls/Controls/IndustrialMetricCard.cs) | 数值、单位、状态和强调色。 |
| [IndustrialStatusBadge](src/WinUI.DFUI.Controls/Controls/IndustrialStatusBadge.cs) | 运行、注意、故障与中性状态。 |
| [IndustrialTrendView](src/WinUI.DFUI.Controls/Controls/IndustrialTrendView.cs) | 有界曲线与缺测间隔。 |
| [IndustrialRadialGauge](src/WinUI.DFUI.Controls/Controls/IndustrialRadialGauge.cs) | 预警、故障、越界区间与仪表模式。 |
| `IndustrialLedMatrix` | 正常、告警、离线和脉冲灯态。 |
| `IndustrialStepIndicator` | 等待、运行、完成和故障工序。 |

这些示例的数值来自演示输入，不代表已接入生产设备。通讯模拟示例只在独立集成分支验收中；当前公开 `main` 不含生产协议驱动。

### 反馈与任务

[![Gallery 深色反馈页：进度、信息栏与实时属性](docs/images/readme/gallery-feedback-candidate.png)](docs/images/readme/gallery-feedback-candidate.png)

上图同样来自 **2.2.0 本地候选包**的基础桌面观察，尚非正式发布验收。

下面是 **2.1.0 阶段 Win11 x64 实窗验收**中的反馈与任务示例：

| 深色反馈与信息栏 | 跨页完成的后台任务 |
| --- | --- |
| [![Gallery 深色原生反馈：信息栏、进度和实时属性](docs/images/readme/gallery-feedback-dark.png)](docs/images/readme/gallery-feedback-dark.png) | [![Gallery 任务面板：跨页后完成的任务与进度](docs/images/readme/gallery-task-panel.png)](docs/images/readme/gallery-task-panel.png) |
| 在 `NativeFeedback` 试进度、信息栏和展示状态。 | 在 `IndustrialTaskPanel` 提交任务、离开页面，再返回查看完成状态；任务是本地演示。 |

| 窗口级通知 · `IndustrialNotificationCenter` | 输入弹窗 · `IDfuiDialogService` |
| --- | --- |
| [![Gallery 深色通知中心与通知历史](docs/images/readme/gallery-notification-dark.png)](docs/images/readme/gallery-notification-dark.png) | [![Gallery 窗口内文本输入弹窗](docs/images/readme/gallery-dialog-input.png)](docs/images/readme/gallery-dialog-input.png) |
| 在通知中心试显示、关闭和历史；通知会跟随当前窗口。 | 在弹窗与文件选择示例里试输入、确认、取消和窗口内排队。 |

这两张来自早期已验证的 Gallery 交互批次，分别对应阶段 1 通知回执和弹窗限定批次；[图片清单](docs/images/readme/README.md)记录原件摘要与验收边界。

| 搜索名称 | 在 Gallery 里试什么 |
| --- | --- |
| [IndustrialNotificationCenter](src/WinUI.DFUI.Controls/Controls/IndustrialNotificationCenter.cs) | 窗口级通知和历史。 |
| [IndustrialTaskPanel](src/WinUI.DFUI.Controls/Controls/IndustrialTaskPanel.cs) | 进度、取消与任务详情。 |
| `IndustrialAlarmBanner`、`IndustrialAlarmList` | 实时未确认告警、确认与恢复。 |
| `IndustrialStateView`、`NativeFeedback` | 内容、空、忙碌、失败、信息栏与进度。 |
| `IDfuiDialogService` | 窗口内顺序弹窗、输入与系统选择器。 |
| `StartupOverlay` | 启动进度、失败提示和重试。 |

### 安全操作

[![Gallery 角色与权限：演示角色、受保护操作及代码入口](docs/images/readme/gallery-access-candidate.png)](docs/images/readme/gallery-access-candidate.png)

上图的角色是 Gallery 演示数据，不代表真实身份源或生产授权。

下图展示**就地二次复核**：页面仍在原处，弹窗要求另一位有权角色确认。截图只使用 Gallery 模拟身份，来自阶段 1 实窗回执；它不是生产身份源或设备写入的验收。

[![Gallery 就地二次复核弹窗与取消入口](docs/images/readme/gallery-reauth.png)](docs/images/readme/gallery-reauth.png)

| 搜索名称 | 在 Gallery 里试什么 |
| --- | --- |
| [IndustrialLoginView](src/WinUI.DFUI.Controls/Controls/IndustrialLoginView.cs) | 免登录浏览展厅，再单独体验登录视图。 |
| [IndustrialConfirmAction](src/WinUI.DFUI.Controls/Controls/IndustrialConfirmAction.cs) | 长按或右滑确认危险操作。 |
| `Access` | 切换演示角色和所需权限，观察按钮可用性。 |
| `IDfuiReAuthService` | 保持当前页面的二次复核流程。 |

### 诊断与存储

| 可写配置 · `IDfuiConfigStore` | SQLite 审计 · `DfuiSqlite` |
| --- | --- |
| [![Gallery 保存并读回演示配置选项](docs/images/readme/gallery-config-written.png)](docs/images/readme/gallery-config-written.png) | [![Gallery 提交示例审计记录并核对完整性](docs/images/readme/gallery-sqlite-audit.png)](docs/images/readme/gallery-sqlite-audit.png) |
| 修改演示采集周期，保存后读回；使用的是隔离的 Gallery 配置。 | 在示例库提交审计记录并检查链完整性；画面里的行数是样例结果。 |

这两张来自早期服务示例候选批次，已做独立包消费和受控交互；不代表现场数据库或当前 2.2.0 的新验收。[来源与摘要](docs/images/readme/README.md)

| 搜索名称 | 在 Gallery 里试什么 |
| --- | --- |
| [IndustrialLogView](src/WinUI.DFUI.Controls/Controls/IndustrialLogView.cs) | 有界日志与级别筛选。 |
| `IDfuiDiagnosticsBundleService` | 脱敏配置、日志与系统信息的诊断导出。 |
| `IDfuiConfigStore` | 配置快照与可写选项。 |
| `DfuiSqlite` | WAL 写入与审计示例；数据库模块按需安装。 |

### 生成项目

[![Gallery 双模板选项与生成命令](docs/images/readme/gallery-templates.png)](docs/images/readme/gallery-templates.png)

| 搜索名称 | 在 Gallery 里试什么 |
| --- | --- |
| [`dfui-app`、`dfui-workbench`](src/WinUI.DFUI.Templates/PACKAGE.md) | 勾选起步选项，复制对应的 `dotnet new` 命令。 |

图库中的“原生”示例是对 WinUI 控件应用工业主题，保留原生交互和无障碍模式。

### 把控件组合成页面

[![工业 Demo 深色设置页：主题、强调色、侧栏与权限状态](docs/images/readme/demo-settings.png)](docs/images/readme/demo-settings.png)

这张 **2.1.0 Win11 x64 实窗截图**展示了 Demo 如何组合控件和设置服务；各项状态均为演示输入。

| 页面或操作 | 推荐从哪些示例开始 | 在哪里看完整组合 |
| --- | --- | --- |
| 产线总览 | `IndustrialMetricCard`、`IndustrialStatusBadge`、`FeatureCarousel`、`IndustrialTrendView` | [Demo 总览页](src/WinUI.DFUI.Demo/Pages/OverviewPage.xaml)展示指标、公告和宿主状态如何绑定 |
| 参数编辑 | `IndustrialFormField`、`IndustrialParameterEditor`、`IndustrialNumPad`、`IndustrialValidationSummary` | Gallery 中逐个试输入、草稿、校验与触屏输入；业务读写由应用接入 |
| 告警与后台任务 | `IndustrialAlarmBanner`、`IndustrialAlarmList`、`IndustrialNotificationCenter`、`IndustrialTaskPanel` | Gallery 中试告警与通知；[Demo 设备页](src/WinUI.DFUI.Demo/Pages/StationsPage.xaml)展示跨页任务 |
| 工作台导航与设置 | `IndustrialNavigationRail`、`IndustrialWorkspaceTabs`、`IndustrialPageLayout`、Toolkit 设置卡片 | [Demo 主窗](src/WinUI.DFUI.Demo/MainWindow.xaml)和[设置页](src/WinUI.DFUI.Demo/Pages/SettingsPage.xaml)展示主题、侧栏与窗口布局 |

Gallery 负责控件预览，Demo 负责应用组合。两者的示例身份、设备状态和任务数据只用于演示；生产身份源、设备通信和现场操作需要应用另行接入与验收。

## 主题与扩展

运行 Gallery 后可直接在标题栏切换明暗主题、强调色与 English，观察同一批原生 WinUI 控件和 DFUI 控件的外观。Demo 的设置页展示完整工作台里的主题与侧栏偏好。图库里的[深色设置](docs/images/readme/demo-settings.png)、[夜空高对比度仪表](docs/images/readme/gallery-gauge-high-contrast.png)分别来自既有实窗记录；当前 2.2.0 候选包仍需按自己的验收矩阵检查实际系统主题、DPI 和语言。

在自己的应用里，先按[现有应用接入](#把控件放进应用)注册 Controls，再用 `IDfuiThemeService` 在 **UI 线程**切换主题与强调色。应用可以替换工业控件的 `Template`，也可以只选择 `DfTextBox` 等原生控件样式，不必把自己的全部控件改成同一外观。具体资源键、初始化顺序和高对比度边界见 [Core 主题说明](src/WinUI.DFUI.Core/PACKAGE.md#应用主题与原生标题栏)及 [Controls 样式说明](src/WinUI.DFUI.Controls/PACKAGE.md#主题与样式资源themesindustrialxaml)。

| 想改什么 | 从哪里开始 |
| --- | --- |
| 全局浅色、深色、跟随系统与强调色 | `IDfuiThemeService.SetTheme`、`SetAccentColor`；看 [Demo 设置页](src/WinUI.DFUI.Demo/Pages/SettingsPage.xaml.cs) |
| 单个工业控件的形状与内容 | 参考 [Controls 模板与样式](src/WinUI.DFUI.Controls/PACKAGE.md#工业自动化-ui-控件winuidfuicontrols)；先在 Gallery 调属性、复制样例 |
| 保留原生 WinUI 交互，只换工业样式 | 对所需控件使用 `DfTextBox`、`DfToggleSwitch` 等样式；参见 [原生输入样式](src/WinUI.DFUI.Controls/PACKAGE.md#native-input-and-selection-presets) |
| 中文与英文界面 | 在初始化 XAML 前设置应用语言，并提供自己的品牌与业务文案；参见 [界面语言说明](src/WinUI.DFUI.Controls/PACKAGE.md#界面语言与应用文案) |

## 常见问题

**能直接从 NuGet.org 安装 2.2.0 吗？** 当前文档对应 MIT 源码和本地候选包，没有宣称正式发布。按[本地打包与模板步骤](#再从本地包生成应用)构建，并让生成项目的还原源指向同一 feed；历史包的许可见[许可沿革](docs/LICENSE_HISTORY.md)。

**Linux 或 macOS 能运行 Gallery 吗？** Gallery 与 Demo 是 WinUI 3 桌面程序，入门运行环境是 Windows 11 x64。纯文档可跨平台阅读；构建与交互验收按 [Windows 步骤](#在-windows-构建与测试)执行，原生 ARM64 的实际验证以对应 CI 和验收记录为准。

**为什么控件有数值，设备却没有连接？** Gallery 与 Demo 使用演示输入。应用需要自己接入数据源；正在进行的通讯集成有独立的协议、许可和现场验收要求，不能从截图推断生产设备读写已可用。

**已有 WinUI 应用一定要换成 Demo 的窗口和登录流程吗？** 不需要。可先[只引用 Controls](#把控件放进应用)，从 Gallery 复制单个控件示例；窗口、身份源、导航和存储仍由应用按需组合。需要完整宿主生命周期时再看 [Core 接入说明](src/WinUI.DFUI.Core/PACKAGE.md)。

## 文档与验收

- [Core 接入说明](src/WinUI.DFUI.Core/PACKAGE.md) · [Controls 与控件示例](src/WinUI.DFUI.Controls/PACKAGE.md) · [模板选项](src/WinUI.DFUI.Templates/PACKAGE.md)
- [2.0.0 正式交付报告](docs/GA_2_0_0_ACCEPTANCE.md) · [2.1.0 Gallery 与双模板验收](docs/GALLERY_STAGE4_ACCEPTANCE.md)
- [历史交付、打包和升级](docs/RELEASE_AND_UPGRADE.md) · [Core 的 PublicAPI 基线](src/WinUI.DFUI.Core/PublicAPI.Shipped.txt) · [许可沿革](docs/LICENSE_HISTORY.md)
- [工业场景文案约定](docs/INDUSTRIAL_LANGUAGE.md)：新增或修改界面、README 与验收记录时的术语和证据检查。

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

侧栏和启动遮罩提供默认 WinUI 模板、可绑定内容及可自定义视觉状态。使用方可以替换模板，继续复用按钮展开、固定布局、启动重试及向右转场。参见 [侧栏接入说明](src/WinUI.DFUI.Controls/PACKAGE.md#侧栏连接导航)和 [启动遮罩模板](src/WinUI.DFUI.Controls/PACKAGE.md#替换启动遮罩模板)。

库内界面、启动提示和鉴权提示提供简体中文与英文。宿主可在初始化 XAML 前设置应用语言，并提供自己的品牌、协议及支持文字。参见 [界面语言与应用文案](src/WinUI.DFUI.Controls/PACKAGE.md#界面语言与应用文案)。

登录视图和公告轮播也可替换 WinUI 模板。登录模式、错误和验证码倒计时由控件提供，轮播绑定可观察集合并保留当前公告。参见 [登录与公告轮播模板](src/WinUI.DFUI.Controls/PACKAGE.md#登录与公告轮播模板)。

宿主、鉴权和偏好可独立运行。需要数据库的应用另装 `WinUI.DFUI.Storage.Sqlite`，调用 `builder.AddDfuiSqlite()`，按需添加遥测与审计模块。既有数据库路径沿用原设置，`DfuiSqlite` 配置节优先于 `DfuiStorage` 中的旧 SQLite 设置。应用可以使用 `IDfuiBatchWriter<T>` 配合迁移持久化业务记录。

将副窗以 `AddDfuiWindow<TWindow>(ServiceLifetime.Transient)` 注册，再调用 `IDfuiWindowManager.OpenSecondary<TWindow>()`。程序主动退出时，调用 `DfuiHostLifecycle.CloseAsync()` 排空后台写入。桌面验收的 `-VerifySecondaryWindow` 会打开设备看板，检查心跳、独立关闭、再次打开与主窗关闭后的进程退出。

### 2.0 设置控件与默认模板

设置页直接使用 Community Toolkit 的 `SettingsCard` 和 `SettingsExpander`。工业配色和字阶通过 `DfSettingsCardStyle`、`DfSettingsExpanderStyle` 提供，旧设置控件迁移见 [Controls 包说明](src/WinUI.DFUI.Controls/PACKAGE.md#设置控件迁移与自定义模板)。指标卡、状态徽章与节标题支持通过样式或 `Template` 换模板。

### 2.0 导航与 ViewModel

工作台中的五个页面由独立的 DI 路由加载到原生 Frame。通过 `AddDfuiPage<TPage, TViewModel>` 指定页面的 `DataContext`，并用 `IDfuiNavigationServiceFactory` 为每个窗口取得导航服务。侧栏 `MenuItems` 关联路由键，详情的来源由 `SelectionKey` 指定。接入方法见 [Core 包说明](src/WinUI.DFUI.Core/PACKAGE.md#使用-frame-导航)。

## 交互桌面图形验收

在 Windows 11 交互桌面中运行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Verify-Demo.ps1 `
  -DemoPath .\src\WinUI.DFUI.Demo\bin\x64\Debug\net10.0-windows10.0.26100.0\win-x64\WinUI.DFUI.Demo.exe `
  -OutputDirectory .\artifacts\demo-acceptance `
  -RequireAnimatedSweep
```

脚本会验证竖向加载进度、首次失败与重试、GPU Composition 右扫转场、总览指标与 `IHost` 状态、侧栏紧凑/按钮展开/收起/固定、原生 `TitleBar` 拖动与最小化/最大化/还原、轮播与详情往返、`IHost` `BackgroundService` 实时心跳、设备 5 种状态区分、公告分类筛选与返回保持、650 px 窄窗布局、重播启动与宿主优雅关闭，并保存实机截图与 `verification.json`。

调试应用时，可追加 `-VerifyPersistedStartup`。脚本会用独立的数据目录准备深色和固定侧栏偏好，检查首个可读取的 TitleBar 画面、侧栏让位和启动期间的文件写入。追加 `-VerifySingleInstance` 可启动第二个进程，验证主窗恢复和激活重定向。

追加 `-VerifySecondaryWindow -VerifySettingsAccessibility` 可验证设置页卡片的 Enter 和空格键操作、折叠项的键盘操作与 UI Automation 模式。

追加 `-VerifyFrameNavigation` 可验证两个公告详情入口的侧栏高亮、筛选在返回和重新进入后的保留，以及设置页重新进入后的当前会话与心跳。
