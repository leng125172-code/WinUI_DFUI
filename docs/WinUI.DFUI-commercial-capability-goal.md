# WinUI.DFUI 2.0 商业级剩余补齐与 GA 交付目标书（基线：preview.81）

> **用途**：本文件作为自治研发目标书直接交付 AI 代理执行至结束。
> **当前基线**：分支 `feature/capability-expansion`，版本 `2.0.0-preview.81`，提交 `a7e3ced`（CI 双架构 232/232 通过）。
>
> **已在基线中完成（禁止重复造轮子、禁止回退）**：
> - 五包拆分与 `PublicApiAnalyzers`：`Core`、`Controls`、`Storage.Sqlite`、`Diagnostics`、`Fonts.NotoSansSC`；
> - 托管、主题、导航、鉴权、消息、模块、任务、通知、SQLite 审计与死信回放；
> - **已落地主力控件**：`IndustrialDataTable`（列宽拖拽 + 分页 `IndustrialPagination`）、`IndustrialDataList`、`IndustrialTrendView`（`DfuiTrendPlot` / `DfuiTrendStore`）、`IndustrialAlarmList`（`DfuiAlarmService`）、`IndustrialLogView`（`DfuiLogBuffer`）、`IndustrialFormField`、`IndustrialValidationSummary`、`IndustrialParameterEditor`、`IndustrialTreeDetails`、`IndustrialStateView`、`IndustrialNotificationCenter`、`IndustrialTaskPanel`、`NativeTabNavigation`、`NativeFeedback` 及原生输入/弹窗/高对比度/多 DPI 实时联动。

---

## 一、全局硬性约束（每阶段必须遵守）

1. **控件规范**：所有新增控件必须为可继承 **Templated Control**（`: Control` / `: ContentControl` / `: ButtonBase`），样式统一写入 `Themes/Generic.xaml` 与 `Themes/Industrial.xaml`，一律走 `{ThemeResource DfXxx}` + `VisualStateManager`，严禁 code-behind 硬编码画刷或中文字符串（全部走 `Strings/zh-CN` 与 `en-US` `Resources.resw`）。
2. **线程与生命周期**：所有面向 UI 的服务事件经 `IDfuiDispatcher` 投递；IO 与压缩/打包操作必须在后台线程执行并满足 `CA2007`；窗口级服务必须在窗口关闭时零泄漏释放。
3. **DI 幂等与核心纯净**：所有注册方法必须使用 `TryAdd*` / `TryAddEnumerable`，重复注册不得崩溃；重型新增控件（HMI 仪表等）保持零第三方重依赖或独立可选子包，不污染 `WinUI.DFUI.Core`。
4. **每阶段门禁**：每阶段结束必须补齐 `WinUI.DFUI.HostingTests` 单元测试、`WinUI.DFUI.PackageSmoke` 真实 NuGet 消费者回归、`PublicAPI.Unshipped.txt` 更新，并通过 0 警告构建、GitHub Actions（x64 + ARM64）与 Win11 x64 交互桌面验收。

---

## 二、剩余 2 阶段执行计划

### 阶段 A：商业级交互底座、工控安全控件与 HMI 仪表补齐

**目标**：一次性补齐相对于商业上位机框架剩余的交互服务、安全防误触、诊断导出与 HMI 可视化控件。

#### A1. 窗口级交互与安全服务（`WinUI.DFUI.Core` + `Controls`）
1. **统一弹窗与文件选择服务 (`IDfuiDialogService`)**：
   - 窗口作用域异步模态确认框（含危险操作警示样式）、文本/数值输入框、异步阻塞加载遮罩；
   - 同窗口串行排队，杜绝 WinUI `ContentDialog` 并发打开异常；
   - 封装 `FileOpenPicker` / `FileSavePicker` / `FolderPicker`（自动绑定目标窗口 `HWND`，业务层无需手写 `InitializeWithWindow`）。
2. **高危操作就地二次复核服务 (`IDfuiReAuthService`)**：
   - 不中断/切出当前页面，就地弹出复核弹窗（按指定 `DfuiRole` 或 `RequiredPermission` 验证复核人密码/凭证）；
   - 复核通过/拒绝自动记录审计事件（包含当前操作员 + 复核人双人身份与目标动作）。
3. **窗口多屏几何持久化与全局快捷键路由**：
   - 扩展 `IDfuiWindowManager`：按窗口 Key 持久化位置、尺寸与最大化状态；恢复时校验当前所有显示器工作区边界，防止拔掉副屏后窗口越界不可见；
   - 新增 `IDfuiShortcutService`：窗口作用域全局快捷键注册、冲突检测与随窗口/页面生命周期自动注销。
4. **一键故障诊断包导出服务 (`IDfuiDiagnosticsBundleService`)**（`WinUI.DFUI.Diagnostics`）：
   - 后台异步打包 ZIP：近期滚动日志文件、脱敏后的配置快照、SQLite 统计与审计完整性摘要、系统与 DPI/版本信息；可与 `IDfuiDialogService` 联动选择保存路径。

#### A2. 工控现场安全与 HMI 可视化控件（`WinUI.DFUI.Controls` 或可选子包 `WinUI.DFUI.Hmi`）
1. **`IndustrialAlarmBanner`**：顶部常驻实时告警横幅，对接 `DfuiAlarmService`，支持级别色条、未确认数量、上一条/下一条切换与一键确认/消音。
2. **`IndustrialConfirmAction`**：工业防误触安全按钮，支持“长按 N 秒进度确认”与“滑块右滑解锁”两种模式，完整支持键盘无障碍触发与中途取消。
3. **`IndustrialNumPad`**：工控触屏虚拟数字小键盘，支持整数/小数/正负号、最小/最大值范围防呆、退格/清空/确认，支持独立嵌入或弹出关联数值输入。
4. **HMI 仪表与状态控件**：
   - `IndustrialRadialGauge`：工业环形表盘 / 柱状液位条（正常/预警/故障区间色段 + 数值/单位显示）；
   - `IndustrialLedMatrix`：IO 点位状态灯矩阵（正常/警告/故障/离线/脉冲状态，支持虚拟化展示上百点位）；
   - `IndustrialStepIndicator`：产线工艺流程步骤条（等待/运行中/完成/异常）。
5. **多标签与双栏分屏工作区 (`IndustrialWorkspaceTabs`)**：
   - 支持打开/关闭/固定多标签与双栏并排分屏对比，并可持久化布局状态。

#### 阶段 A 验收标准（DoD）
- Demo 集成上述所有新服务与控件（含高危操作触发二次复核弹窗、导出诊断 ZIP、告警横幅联动、长按/滑块确认、触屏小键盘、HMI 仪表与分屏展示）；
- 单元测试覆盖：`ContentDialog` 并发排队、越界窗口坐标钳制、双人复核成功/失败审计、快捷键冲突、诊断 ZIP 内容脱敏校验；
- Win11 x64 桌面完成交互验收、浅/深/高对比度/DPI 核查与截图留档；CI x64 + ARM64 全绿。

---

### 阶段 B：开发者体验（DX）、7×24 长稳基准与 `2.0.0` GA 正式发布

**目标**：补齐商业化交付的最后一块拼图，完成 `2.0.0-preview.*` → `2.0.0` 正式版转正与合入 `main`。

#### B1. 开发者体验与长稳基准
1. **`dotnet new` 项目模板包 (`WinUI.DFUI.Templates`)**：
   - 提供 `dotnet new dfui-app` 模板（支持 `--with-sqlite`、`--with-hmi` 等开关），一键生成标准 `IHost` + 导航 + 登录 + 主题 + 日志 + 通知/任务/弹窗工程；
   - CI 中实测 `dotnet new install` → `dotnet new dfui-app` → `dotnet build` 全链路通过。
2. **交互式控件实验室（Gallery 页面）**：
   - 在 Demo 中提供“控件实验室”入口，集中展示全部 DFUI 控件，支持在线切换状态、主题、主题色、权限角色，并可一键复制 XAML/C# 示例片段。
3. **7×24 长稳与内存/句柄泄漏基准测试**：
   - 在 `HostingTests` / `PackageSmoke` 中新增自动化长稳测试：
     - 连续 ≥ 500 次页面导航往返 + 强制 GC 后断言页面/ViewModel 弱引用正常回收；
     - 连续 ≥ 10,000 条通知入队与过期清理后断言有界集合与定时器句柄无持续增长；
     - 高频遥测 + 审计批量写入与保留期清理后断言 SQLite 空间与内存平稳。

#### B2. `2.0.0` GA 正式发版收尾
1. **解耦启动前主题恢复**：将 `DfuiHostLifecycle.RestoreInitialTheme` 中对具体实现类 `DfuiJsonConfigStore` 的类型判断改为接口能力，确保业务方替换自定义 `IDfuiConfigStore` 同样支持无闪烁启动。
2. **Public API 基线转正**：将所有可打包项目的 `PublicAPI.Unshipped.txt` 合并迁入 `PublicAPI.Shipped.txt`（保持 0 `RS0016`/`RS0017`/`RS0024` 告警）。
3. **版本升级与文档同步**：
   - 将 `DfuiPackageVersion` 升级为 `2.0.0`（保持仓库当前 `LICENSE`，不得擅自修改许可证，仅在发布说明中明确标注当前许可）；
   - 同步更新 `README.md`、各子包 `PACKAGE.md`、`docs/RELEASE_AND_UPGRADE.md` 与 `.project-atlas.json`。
4. **合入 `main` 与最终交付**：
   - 将 `feature/capability-expansion` 合并至 `main` 并清理临时验证痕迹，保持工作区干净；
   - 输出全部 `.nupkg` / `.snupkg` 产物列表与 SHA256 校验清单。

---

## 三、最终停止条件（Stop Condition）

满足以下全部 5 条即视为任务彻底完成并正常结束：
1. 阶段 A 与阶段 B 全部交付项已落地并合入 `main`，`git status` 干净；
2. 所有子包（`Core`、`Controls`、`Storage.Sqlite`、`Diagnostics`、`Fonts.NotoSansSC`、`Templates` 及新增可选子包）均以 `2.0.0` 版本通过 **0 警告 / 0 错误**构建、`PublicApiAnalyzers` 校验与真实 NuGet 消费者冒烟；
3. GitHub Actions CI（Windows x64 + ARM64）全绿，包含 `dotnet new dfui-app` 模板生成构建验证与 7×24 长稳内存/句柄回归通过；
4. Win11 x64 交互桌面完成全量 UI Automation 验收与关键页面截图留档（含浅/深/主题色/高对比度/DPI、二次复核弹窗、诊断包导出、HMI 仪表与控件实验室），测试后恢复系统默认主题与 DPI；
5. 若当前环境无原生 Windows 11 ARM64 物理桌面，ARM64 以“CI 原生编译测试全绿 + 真实 NuGet 包消费与 PE/哈希完整性核对通过”作为最高可验证标准，不得因缺少 ARM64 物理桌面无限循环或停滞。
