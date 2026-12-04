# WinUI.DFUI 独立控件展厅（Gallery）与 `dotnet new` 脚手架增强目标书

> **用途**：本文件作为自治研发目标书直接交付 AI 代理执行至结束。
> **当前基线**：分支 `main`，版本 `2.0.0` GA，提交 `9650d77`（7 个 NuGet 包已发布，`PublicAPI.Shipped.txt` 兼容合同已锁定）。
>
> **核心诉求**：
> 1. 参考 **WinUI 3 Gallery** 与 **HandyControl Demo**，新建一个**独立、纯粹的控件展示应用 `src/WinUI.DFUI.Gallery`**，打开即直接浏览/搜索/调试全部控件并一键复制代码，不再与业务产线 Demo 混杂；
> 2. 精简 `src/WinUI.DFUI.Demo`，使其回归干净的“工业上位机整机样板间”；
> 3. 增强 `src/WinUI.DFUI.Templates`，让开发者通过 `dotnet new` 既能创建极简起步工程（`dfui-app`），也能一键生成完整工业工作台脚手架（`dfui-workbench`）。

---

## 一、全局硬性约束

1. **严格遵守 2.0.0 API 兼容合同**：非必要不修改已发布的 `Core` / `Controls` / `Storage.Sqlite` / `Diagnostics` 公开 API；若确实需要补充辅助 API，必须严格遵循 `PublicApiAnalyzers` 增量兼容规则（只增不删、不破签名）。
2. **消费真实库能力，不造假展示**：`WinUI.DFUI.Gallery` 必须通过标准 `DfuiHost` + `IDfuiThemeService` + `IDfuiNavigationService` 驱动，支持 `DfuiFromPackage=true` 模式从真实 NuGet 包编译运行，不得在 Gallery 内复制一份私有控件实现。
3. **双语与主题一致**：Gallery 自身遵循终末地工业视觉规范，支持浅色 / 深色 / 高对比度 / 多 DPI 与 `zh-CN` / `en-US` 双语切换。
4. **0 警告 / 0 错误**：解决方案 `WinUI.DFUI.slnx`（纳入 `WinUI.DFUI.Gallery` 后）、所有测试工程与模板生成工程均须满足 0 警告 0 错误。

---

## 二、分阶段执行计划

### 阶段 1：新建独立纯控件展厅 `src/WinUI.DFUI.Gallery`

**设计定位**：对标 **WinUI 3 Gallery**（信息架构 + 实时搜索 + 控件卡片墙 + 代码复制）与 **HandyControl Demo**（工业/丰富控件按功能树状分类 + 实时属性调控 + 主题色即时切换）。

#### 1.1 应用外壳与全局导航
1. **免登录直达主页**：启动不拦截登录门禁（`IndustrialLoginView` 与 `StartupOverlay` 作为展厅中的独立演示条目，在各自详情页内一键弹窗/全屏体验，并可随时退出回到展厅）。
2. **顶栏常驻工具条（TitleBar）**：
   - 全局实时搜索框（`AutoSuggestBox`）：支持按**中文名、英文控件类名、功能关键词**（如“表格”、“DataTable”、“趋势”、“HMI”、“小键盘”、“二次复核”）即时过滤并回车/点击直达对应控件页；
   - 一键快捷切换：浅色 / 深色 / 跟随系统、5 种工业主题色色块、中/英文语言切换（切换时不丢失当前停留页面）。
3. **首页（Gallery Home）**：
   - 顶部紧凑工业风 Hero Banner（展示 `WinUI.DFUI 2.0` 简介、一键跳转到“快速上手 / `dotnet new` 脚手架指南”弹窗或页面）；
   - 按分类组织的**控件卡片墙**（每张卡片含图标、控件名、简短用途描述、所属 NuGet 包标签如 `Controls` / `Core` / `Sqlite`），点击直接进入对应详情页。
4. **左侧清晰分类导航（支持分组折叠与搜索联动）**：
   - **首页（Home）**
   - **基础输入与表单**：原生输入控件隐式样式、`IndustrialFormField`、`IndustrialValidationSummary`、`IndustrialParameterEditor`、`IndustrialNumPad`
   - **导航与工作区**：`IndustrialNavigationRail`、`NativeTabNavigation`、`IndustrialWorkspaceTabs`、`IndustrialSectionHeader`、`IDfuiNavigationService`
   - **数据与集合**：`IndustrialDataTable`（列宽拖拽/排序/筛选）、`IndustrialPagination`、`IndustrialDataList`、`IndustrialTreeDetails`、`FeatureCarousel`
   - **工业 HMI 与监控**：`IndustrialMetricCard`、`IndustrialStatusBadge`、`IndustrialTrendView`、`IndustrialRadialGauge`、`IndustrialLedMatrix`、`IndustrialStepIndicator`
   - **反馈、通知与弹窗**：`IndustrialNotificationCenter`、`IndustrialTaskPanel`、`IndustrialAlarmBanner`、`IndustrialAlarmList`、`IndustrialStateView`、`NativeFeedback`、`IDfuiDialogService`（含文件选择器）
   - **安全与鉴权**：`IndustrialLoginView`（全屏/内嵌体验）、`IndustrialConfirmAction`（长按/滑块防误触）、`Access` 角色与权限附着演示、`IDfuiReAuthService`（就地二次复核弹窗）
   - **诊断、配置与存储**：`IndustrialLogView`、`IDfuiDiagnosticsBundleService`（导出诊断 ZIP）、`IDfuiConfigStore` / `WritableOptions`、SQLite WAL 与审计完整性
   - **快速上手与脚手架（Getting Started）**：展示 NuGet 安装命令与 `dotnet new dfui-app` / `dfui-workbench` 参数生成器（勾选选项实时拼接 CLI 命令并支持一键复制）

#### 1.2 统一控件详情页规范（`GallerySamplePage` 复用组件）
每个控件详情页统一采用标准 3 段式结构（避免每个页面手写重复排版）：
1. **页头区**：控件名称、C# 类名、所属 NuGet 包徽章（如 `WinUI.DFUI.Controls`）、简明说明；
2. **交互预览区 + 右侧实时属性面板**：
   - 左侧/主区为带网格/描边边框的实时控件预览画布；
   - 右侧（窄屏自动折到下方）为**实时属性调试面板**（开关、枚举下拉、滑块、数值框，实时改动控件属性/状态/权限角色）；
3. **代码区（可折叠）**：支持 **XAML / C#** 标签切换，并提供**一键复制到剪贴板**按钮（复制后有轻量反馈提示），代码片段与右侧调试状态尽量保持清晰可读。

---

### 阶段 2：精简 `src/WinUI.DFUI.Demo` 回归纯净“工业整机样板间”

1. 将原本堆在 `WinUI.DFUI.Demo` 中的 20+ 个 `*GalleryPage.xaml(.cs)` 与 `ControlLabPage` 彻底迁出至 `WinUI.DFUI.Gallery`；
2. `WinUI.DFUI.Demo` 只保留聚焦的“装配线 A 工业上位机整机参考实现”（启动转场 → 登录/锁屏 → 生产总览 / 设备状态 / 公告归档 / 任务中心 / 应用设置 + 副窗遥测看板），代码清爽、适合作为业务团队参考的真实整机范例；
3. 同步更新 `WinUI.DFUI.slnx`、`tools/Verify-Demo.ps1` 与相关测试，确保精简后的 Demo 依然 100% 通过编译与桌面验收。

---

### 阶段 3：`WinUI.DFUI.Templates`（`dotnet new` 脚手架）完善与增强

**目标**：让用户安装一次 `WinUI.DFUI.Templates` 后，能按场景用 `dotnet new` 秒建项目并直接运行。

1. **保留并打磨 `dfui-app`（极简起步模板）**：
   - 面向想快速接入 DFUI 的轻量桌面应用；
   - 核对并完善参数：`--with-sqlite`、`--with-hmi`、`--demo-auth`、`--dfui-version`（新增可选 `--with-dialogs` 或默认内置 `IDfuiDialogService` 示例），生成后默认 0 警告 0 错误可直接编译运行。
2. **新增 `dfui-workbench`（完整工业上位机工作台模板）**：
   - 面向工业自动化整机项目，一键生成完整架构：
     - `IHost` + 单实例保护 + 全局异常监控 + 滚动文件日志；
     - `StartupOverlay` 启动阶段编排 + 可选 `IndustrialLoginView` 登录与锁屏（`--with-auth`，默认 `true`）；
     - `IndustrialNavigationRail` 侧栏导航 + 首页总览 / 监控页 / 设置页（含浅深色、主题色、语言切换）；
     - 内置 `IDfuiNotificationService`、`IDfuiTaskService`、`IDfuiDialogService` 与可选 `--with-sqlite`、`--with-hmi`；
   - 生成的工程自带简洁 `README.md`，明确说明如何替换鉴权器、添加页面与打包发布。
3. **模板全矩阵验证**：
   - 在 CI 与本地脚本中执行 `dotnet new install` 打包后的 `.nupkg`，测试：
     - `dotnet new dfui-app`（默认参数 + 全参数组合）
     - `dotnet new dfui-workbench`（默认参数 + `--with-sqlite --with-hmi --with-auth` 组合）
   - 全部消费本地真实 NuGet 包完成 `dotnet restore` + `dotnet build`（0 警告 0 错误），并在至少一个生成产物上跑通启动冒烟。

---

### 阶段 4：全量验收、文档更新与合入 `main`

1. **新增 Gallery 桌面验收脚本 (`tools/Verify-Gallery.ps1`)**：
   - 在 Win11 x64 交互桌面实测 `WinUI.DFUI.Gallery`（要求使用 `DfuiFromPackage=true` 从真实 NuGet 包发布）：
     - 启动直达首页（无登录阻断）；
     - 全局搜索框输入关键词并跳转成功；
     - 依次覆盖全部 8 大分类代表控件页，验证右侧属性面板实时联动、代码块展开与一键复制；
     - 体验登录页/二次复核弹窗/触屏小键盘/诊断包导出/HMI 仪表；
     - 验证顶栏切换浅色、深色、主题色、高对比度与多 DPI 无重叠裁剪，并留存清晰截图；
     - 退出后恢复系统默认主题与 DPI。
2. **同步更新文档与仓库元数据**：
   - 更新 `README.md`（突出 `WinUI.DFUI.Gallery` 展厅运行方式 + `dotnet new dfui-app` / `dfui-workbench` 完整脚手架指引）、`src/WinUI.DFUI.Templates/PACKAGE.md` 与 `.project-atlas.json`。
3. **合入 `main` 并通过双架构 CI**：
   - GitHub Actions（Windows x64 + ARM64）全绿，包含全部单元测试、Demo 回归、Gallery 构建/包消费、以及 `dfui-app` 与 `dfui-workbench` 模板矩阵构建校验。

---

## 三、最终停止条件（Stop Condition）

满足以下全部 5 条即视为完成并正常结束：
1. `src/WinUI.DFUI.Gallery` 已独立建成并纳入 `WinUI.DFUI.slnx`，具备 WinUI 3 Gallery / HandyControl 风格的免登录主页、全局实时搜索、8 大分类导航、统一交互预览 + 实时属性面板 + XAML/C# 一键复制与顶栏主题切换；
2. `src/WinUI.DFUI.Demo` 已移除混杂的 `*GalleryPage` 回归纯净工业整机样板，且既有 Demo 验收通过；
3. `WinUI.DFUI.Templates` 同时提供 `dfui-app` 与 `dfui-workbench` 两个 `dotnet new` 模板，CI 中实测安装、生成与 0 警告构建全通过；
4. Win11 x64 交互桌面完成 `WinUI.DFUI.Gallery` 与 `WinUI.DFUI.Demo` 全量验收及截图留档，测试后恢复 OS 状态，且 GitHub Actions（x64 + ARM64）全绿；
5. 所有改动已合入 `main`，`git status` 干净，ARM64 以 CI 原生编译测试 + 真实 NuGet 包消费完整性核对作为本环境最高通过标准，不得因无 ARM64 物理桌面停滞。
