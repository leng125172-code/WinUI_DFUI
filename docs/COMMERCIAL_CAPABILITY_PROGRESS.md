# 2.0 商业能力交付进度

目标书：[`WinUI.DFUI-commercial-capability-goal.md`](WinUI.DFUI-commercial-capability-goal.md)。
固定基线：`feature/capability-expansion` / `2.0.0-preview.81` / `a7e3ced`。
基线控件及其验收保持有效，本轮不重做数据表格、告警列表、趋势、参数编辑等已有控件。

## 当前阶段

阶段 A 已完成目标书内交付与验收：最终源 `2dd95e9`，CI 47179247838 的 x64 / 原生 ARM64 各 523/523，0 警告/错误；实际包、静态系统矩阵、运行中 HC/DPI、缓存/新建页和普通 Demo 均通过。详见 [`COMMERCIAL_STAGE_A_ACCEPTANCE.md`](COMMERCIAL_STAGE_A_ACCEPTANCE.md)。阶段 B1 的模板、控件实验室与长稳基准均已完成；最终长稳源 `53b2bfc` 的 CI #267 两架构各537/537、六类产物/真实包/符号与源码复核通过。详见 [`COMMERCIAL_SOAK_ACCEPTANCE.md`](COMMERCIAL_SOAK_ACCEPTANCE.md)。阶段 B2 仍待完成：源 `68c62c8` 的CI #268已通过x64/原生ARM64各544/544，Shipped API、12个正式包、8个独立模板工程与有限长稳基准均已复核。实验室缓存状态修复源12efcee已通过真实包76项及普通Demo15步，修复源CI #269正在运行，之后完成最终系统桌面矩阵和用户入口。见 [`COMMERCIAL_STAGE_B_ACCEPTANCE.md`](COMMERCIAL_STAGE_B_ACCEPTANCE.md)。当前仍为2.0.0正式版候选，尚未完成发布与main合并。

下列批次说明保留原发生时状态；其“专项待完成”等历史表述以当前阶段和最终汇总为准。

## 阶段 A 历史批次：弹窗基础能力

源版本 `2.0.0-preview.82` 为未发布开发候选；本节记录弹窗最初交付时状态。

- 新增 Core 窗口弹窗注册与有界 FIFO 队列，重复 DI 注册只有一个服务，不同宿主和窗口独立。
- 接入现有 `IDfuiWindowContribution`，窗口关闭或宿主释放时解除上下文，取消显示与排队请求。
- 调用方取消当前弹窗时等待原生关闭后才交付下一项，排队满明确返回 `QueueFull`。
- 释放后的上下文清除 presenter / dispatcher 引用；后台取消与窗口关闭并发有回归覆盖。
- Controls 复用已有 `DfContentDialog`、`DfTextBox`、`DfNumberBox` 样式，呈现危险操作确认、文本和数值输入。
- 默认按钮、告警提示和输入校验保留原生语义；确认/取消/警示文案使用中英文 RESW。
- 开启中的弹窗跟随窗口主题变化，关闭时解除主题监听。
- 新增 `HostingTests/DialogTests.cs` 的 13 项回归；同源逻辑通过 Linux 辅助运行器，0 警告、0 错误。该辅助运行器不代替 Windows 单元测试与桌面验收。
- `PackageSmoke/DialogChecks.cs` 补充真实包消费者原生弹窗队列、危险确认、输入校验、取消和即时主题检查，纳入已有弹层回归入口；是否通过以实际 Windows 运行报告为准。
- 源提交 `a289ac1` 已通过双架构 CI：Windows x64 与原生 ARM64 各 245/245。Win11 x64 独立 NuGet 消费者的 23 项原生弹层检查通过，包含 7 项新弹窗服务检查，正常关闭退出码为 0。
- 首轮真实包发现的取消回调封送异常已修复：取消经 `IDfuiDispatcher` 和托管闭包执行原生关闭，并覆盖 UI 及后台线程取消。详见 [`COMMERCIAL_DIALOGS_ACCEPTANCE.md`](COMMERCIAL_DIALOGS_ACCEPTANCE.md)。本批仅完成弹窗基础能力，不代表 A1.1 或阶段 A 全部验收完成。

## 阶段 A 交付批次与后续验收

- A1.1：文件/目录选择器、后台加载遮罩与独立 Demo 页已实现，共用同一窗口队列。最终代码 `d5e8ef8` 双架构各 260/260，Win11 真实 NuGet 原生弹层 30/30；三个选择器实际选取/取消、HWND 归属、混合 FIFO、页面离开期间取消及返回后新任务已通过桌面验收。独立普通 Demo 再次通过 15 项主检查。阶段 A 全量高对比度、多 DPI 门禁仍待完成。详见 [`COMMERCIAL_INTERACTIONS_ACCEPTANCE.md`](COMMERCIAL_INTERACTIONS_ACCEPTANCE.md)。
- A1.2：已实现就地双人复核、角色/权限检查、独立验证次数限制、会话/窗口失效检查及双身份审计。复用既有窗口 FIFO；SQLite 接收器等待实际提交，无确认接收器时不批准。最终源 `dc5866d` 双架构 CI 各 283/283、0 警告/0 错误；同源 CI 包原生消费者 35/35，验收 Demo 与独立普通 Demo 的真实复核交互、六次持久化双身份审计均通过。阶段 A 全量高对比度/DPI 仍待完成。详见 [`REAUTH_SERVICE.md`](REAUTH_SERVICE.md) 和 [`COMMERCIAL_REAUTH_ACCEPTANCE.md`](COMMERCIAL_REAUTH_ACCEPTANCE.md)。
- A1.3：窗口位置部分已接入按 Key 保存/启动恢复、显示器工作区校验、最大化/最小化正常矩形保留及关闭排空。源 `3b65b4b` Windows 最终构建 0 警告/0 错误、316/316 单测，真实开发包窗口检查 6/6、NuGet Demo 的实际 UIA 移动/缩放、关窗重开及跨进程恢复 6 项主检查通过；267 项源文件及五包 SHA512/运行库哈希已核对。最终源双架构 CI 46894282977 已全绿，Windows x64 / 原生 ARM64 各 316/316；后续同源 CI 46908061199 包的 Win11 x64 原生位置 6/6、Demo 6/6 和正常退出后实际配置读回也已通过。窗口/页面快捷键已实现冲突、范围注销、模态暂停及停机保护；产品源 `65f1ded` 双架构 CI 46908061199 各 342/342、0 失败/0 跳过。同次 CI 包 Win11 x64 六组真实键盘检查、现有 Demo 五项主检查均通过，包 SHA512/运行库/字体与驱动来源已核对；新增 Demo/消费者源码集成 `7ee7101` 的完整 CI 46914058079 也已通过，x64/原生 ARM64 各 342/342。见 [`SHORTCUT_SERVICE.md`](SHORTCUT_SERVICE.md) 与 [`COMMERCIAL_SHORTCUTS_ACCEPTANCE.md`](COMMERCIAL_SHORTCUTS_ACCEPTANCE.md)。物理多屏、高对比度和 DPI 完整矩阵仍待阶段 A 专项；本项未整体完成。详见 [`WINDOW_PLACEMENT.md`](WINDOW_PLACEMENT.md)。
- A1.4：已实现后台诊断 ZIP、默认配置/日志隐私投影、SQLite/SQLCipher 摘要来源、显式部分可用状态、有界日志及原子发布；设置页复用窗口 FIFO、保存选择器和取消遮罩。新增 `SaveFilePath` 模式仅选择目标，不先创建空文件。产品源 `3451603` Windows 构建 0 警告/0 错误，本地及 CI x64/原生 ARM64 各 357/357 通过；真实包服务 10 项、原生保存/覆盖后取消及恢复流程、普通 Demo 亮/深导出与 9 项主检查均正常退出。见 [`DIAGNOSTICS_BUNDLES.md`](DIAGNOSTICS_BUNDLES.md) 和 [`COMMERCIAL_DIAGNOSTICS_ACCEPTANCE.md`](COMMERCIAL_DIAGNOSTICS_ACCEPTANCE.md)。阶段 A 全量主题/DPI 专项仍待完成。
- A2.1：告警横幅功能已交付，复用告警服务与发生记录 ID，提供实时级别/数量、循环切换、应用确认/消音命令与跨页展示。最终集成源 `c1f2ada` 双架构 CI 47037645229 各 367/367；真实包 13 项、实际键盘与普通 Demo 7 项通过，宽/窄留白复用同一页面尺度。见 [`ALARM_BANNER.md`](ALARM_BANNER.md) 与 [`COMMERCIAL_ALARM_BANNER_ACCEPTANCE.md`](COMMERCIAL_ALARM_BANNER_ACCEPTANCE.md)。本批实际比例 100%、高对比度关闭，全量专项仍待完成。
- A2.2：防误触确认已交付，模板化长按/右滑、键盘/辅助激活、取消/失效版本及真实手柄位移已完成。产品源 `a1116d1`，CI 47049046446 x64/原生 ARM64 各 387/387，0 警告/0 错误；真实包 13 项与实际键鼠、普通 Demo 6 项通过。见 [`CONFIRM_ACTION.md`](CONFIRM_ACTION.md) 和 [`COMMERCIAL_CONFIRM_ACTION_ACCEPTANCE.md`](COMMERCIAL_CONFIRM_ACTION_ACCEPTANCE.md)。本批实际比例 100%、高对比度关闭，阶段 A 全量专项仍待完成。
- A2.3：数字小键盘已完成草稿/确认分离、整数/小数/正负号、范围防呆和单次关联 NumberBox 弹层。产品源 `0d24eab`，CI 47055793152 x64/原生 ARM64 各 409/409；真实包 10 项、Win11 实际键鼠 6 项主检查、普通 Demo 5 项通过，300 份源文件与 76 份普通 Demo PDB 仓库文档核对一致。见 [`NUMERIC_KEYPAD.md`](NUMERIC_KEYPAD.md) 和 [`COMMERCIAL_NUMPAD_ACCEPTANCE.md`](COMMERCIAL_NUMPAD_ACCEPTANCE.md)。本批实际比例 100%、高对比度关闭，全量专项仍待完成。
- A2.4（仪表）：`IndustrialRadialGauge` 的环形/液位模式已交付，含高侧阈值、原始越界/缺测、只读 UIA、实体分界与窄尺寸读数回退。产品源 `32798d2`，CI 47065256121 x64/原生 ARM64 各 433/433，真实包 11 组、实际 UIA/键盘 6 项主检查、普通 Demo 6 项通过。见 [`HMI_GAUGE.md`](HMI_GAUGE.md) 与 [`COMMERCIAL_GAUGE_ACCEPTANCE.md`](COMMERCIAL_GAUGE_ACCEPTANCE.md)。本批 100% 且高对比度关闭，全量专项仍待完成；矩阵和步骤条见后续子项。
- A2.4（IO 矩阵）：`IndustrialLedMatrix` / `IndustrialLedCell` 与稳定身份的五态模型已交付，复用原生 GridView / ItemsWrapGrid 和数据列表合约。最终集成源 `f3f541d`，CI 47080275231 x64/原生 ARM64 各 451/451；真实包 9 组、实际键盘/UIA 6 项主检查、普通 Demo 5 项与既有列表/布局 29 项通过。见 [`HMI_LED_MATRIX.md`](HMI_LED_MATRIX.md) 与 [`COMMERCIAL_LED_MATRIX_ACCEPTANCE.md`](COMMERCIAL_LED_MATRIX_ACCEPTANCE.md)。本批 100%、高对比度关闭，阶段 A 全量专项仍待完成。
- A2.4（步骤条）：`IndustrialStepIndicator` / `IndustrialStepItem` 与不可变步骤快照已交付，支持四态、按 ID 复用、有序集合变更、横向/紧凑纵向、只读 UIA、长文案与模板重入防护。产品源 `14ab817`，CI 47094573192 x64/原生 ARM64 各 473/473；真实包 10 组、实际键盘/UIA 7 项主检查、普通 Demo 5 项通过。见 [`HMI_STEPS.md`](HMI_STEPS.md) 与 [`COMMERCIAL_STEPS_ACCEPTANCE.md`](COMMERCIAL_STEPS_ACCEPTANCE.md)。本批 100%、高对比度关闭，全量专项仍待完成。
- A2.5（工作区功能已交付）：`IndustrialWorkspaceTabs` 原生双栏模板和普通 Demo 支持固定/关闭、移栏/合并、紧凑可用高度与滚动、模板重入清理和宿主关窗排空。产品源 `6983280`，CI 47122651232 x64/原生 ARM64 各 523/523；Win11 构建/API 0 警告/错误，真实包 10 组、实际键盘/UIA 8 项、普通 Demo 6 项及严格进程重启 7 项通过。修复延迟原生选择回报覆盖活动栏，完整布局（包含活动栏）在重启、调整窗口、正常关窗后保持一致。328 源/测试文件、4 根构建文件、执行 DLL/PDB 和 16 包资产已核对，348 文件桌面版与真实快捷方式启动已验收。见 [`HMI_WORKSPACE.md`](HMI_WORKSPACE.md) 与 [`COMMERCIAL_WORKSPACE_ACCEPTANCE.md`](COMMERCIAL_WORKSPACE_ACCEPTANCE.md)。
- A2 系统专项第一批：7 组新增控件在实际夜空/沙漠 HC（100%）与无 HC 125% 共 21 个组合通过，27 份配色采样，高对比度启用文字最低采样 7.269:1。测试源 `a134712`，最终 CI 47136175441 双架构各 523/523，包来源、PDB、系统恢复和 17 个任务清理已核对。产品 src 保持 `6983280`，桌面入口不变。见 [`COMMERCIAL_SYSTEM_ACCEPTANCE.md`](COMMERCIAL_SYSTEM_ACCEPTANCE.md)。
- A1 系统专项第一批：确认、文本/数值输入、加载和双人复核在实际普通100%、夜空HC100%、普通125%三环境通过；每环境17组包内检查、15项外部真实交互、8份配色。修复原生弹窗按钮的六个主题角色，按钮文字最低6.376:1；最终源 `689e78d` 的 CI 47151783909 双架构各523/523，0警告/错误。真实包、Core/消费者PDB、12任务清理与恢复已核对，普通桌面入口未更新。见 [`COMMERCIAL_A1_SYSTEM_ACCEPTANCE.md`](COMMERCIAL_A1_SYSTEM_ACCEPTANCE.md)。
- A1 诊断系统专项：实际普通100%、夜空HC100%、普通125%三环境均通过，每环境10组既有包内功能、10项外部真实交互、6份配色；真实ZIP的环境、脱敏、内容摘要与取消保护独立复核通过。测试源 `7773b75`，CI 47158241992 x64/原生ARM64各523/523、0警告/错误；330源文件、8包资产、PDB及5任务清理/系统恢复已核对。产品代码不变，普通桌面入口未更新。见 [`COMMERCIAL_DIAGNOSTICS_SYSTEM_ACCEPTANCE.md`](COMMERCIAL_DIAGNOSTICS_SYSTEM_ACCEPTANCE.md)。
- A1 窗口/快捷键静态专项：实际普通100%、夜空HC100%、普通125%的两模式共6组合、48配色、42窗口身份、18键控阶段通过；子窗口隔离/关闭注销、缓存A→B→A、正常关窗后的几何配置读回已核对。源 `aa04146`，CI 47166200219 x64/原生ARM64各523/523、0警告/错误；最终每条窗口采样均在真实工作区内，7任务清理并恢复系统。见 [`COMMERCIAL_WINDOWS_SYSTEM_ACCEPTANCE.md`](COMMERCIAL_WINDOWS_SYSTEM_ACCEPTANCE.md)。
- 阶段 A 动态收尾：运行中无→夜空→沙漠→无和100%→125%→100%两周期通过，7阶段、14窗口、12路由、142阶段断言和96文字布局采样；真实缓存/首次新建页绑定与完整读数保留。最终源 `2dd95e9` 的 CI 47179247838 双架构各523/523；10任务清理且恢复无HC/96DPI。普通 Demo 已更新并通过15项交互和入口10次就绪采样。阶段 A 已完成，见 [`COMMERCIAL_LIVE_SYSTEM_ACCEPTANCE.md`](COMMERCIAL_LIVE_SYSTEM_ACCEPTANCE.md) 与阶段汇总。
- 阶段门禁：全部 Demo 集成；单测、真实 NuGet 消费、x64 + 原生 ARM64 CI；Win11 x64 交互及浅/深/高对比度/DPI 截图。

## 阶段 B（下一阶段）

- B1 模板候选：新增 `WinUI.DFUI.Templates` / `dfui-app`，提供独立宿主、登录、导航、原生标题栏、主题、日志、通知/任务/弹窗及可选 SQLite/HMI/显式演示鉴权。Win11 单测528/528、两架构各四组合首轮生成构建、中间CI47186102751双架构各528/528及最终窗口候选x64四组合、真实桌面12项通过。最终源 `1d90fb1` 的 CI47188618250双架构各528/528、0警告错误，八个生成应用与原生ARM64四应用PE/哈希通过；20对PDB/源码、662文件证据已核对封存。本模板子项已交付，控件实验室和长稳基准待完成。见 [`COMMERCIAL_TEMPLATES_ACCEPTANCE.md`](COMMERCIAL_TEMPLATES_ACCEPTANCE.md)。
- B1 控件实验室已开始：完成35控件/24组的只读目录、基础示例元数据与双语标题，6项本地目录测试通过；页面、交互状态、角色/主题切换、复制及Windows门禁仍待完成。见 [`CONTROL_LAB.md`](CONTROL_LAB.md)。
- 模板包及 `dotnet new install` → 生成 → 构建的 CI 链路。
- 集中控件实验室、状态/权限/主题切换及示例复制。
- ≥500 次导航回收、≥10,000 条通知过期、有界遥测/审计及保留清理的长稳基准。
- 启动主题恢复改为接口能力，验证自定义配置存储。
- PublicAPI 转正、所有子包 `2.0.0`、许可保持原样、升级文档与 SHA256 清单。
- 最终全量桌面与双架构验收后合入 `main`，满足目标书第三节五项停止条件。

没有原生 ARM64 物理桌面时，依目标书以原生 ARM64 CI、真实 NuGet 消费及 PE/哈希核对为上限。

## 供用户体验的虚拟机 Demo

Win11 桌面保留 `WinUI DFUI Demo` 快捷方式，固定启动入口为 `C:\Users\user\Apps\WinUI-DFUI\StartDemo.cmd`。
当前入口为普通体验版 `2.0.0-preview.82-689e78d-desktop`，包含全部阶段 A 功能及弹窗原生强调按钮的主题角色修正。产品源 `689e78d`；普通 Demo 输入为 `dbd6d08`、来自 Win11 本地真实 NuGet 包，未启用验收编译开关。最终集成测试源 `2dd95e9` 的 CI 47179247838 双架构各523/523，CI 包和本地安装包来源明确区分。

348 文件已逐项核对，15 项普通交互检查通过；读取真实快捷方式目标/参数执行相同启动命令，连续10次登录就绪采样及正常退出通过。13个旧版目录保留，执行策略未改。详见 [`COMMERCIAL_LIVE_SYSTEM_ACCEPTANCE.md`](COMMERCIAL_LIVE_SYSTEM_ACCEPTANCE.md)。它不是 `2.0.0` 正式版。
清理临时验收目录时保留此入口和版本目录；后续候选使用独立版本目录更新，不覆盖用户正在运行的程序。

## 设置页与 SQL 响应修正

用户反馈的色块交互变灰和侧栏 About 已修正；SQL 压测补充后台审计/日志、运行反馈与全程计时。最终源 b01bdba 双架构各 260/260，Win11 真实包 28/28；实际可见 SQL 卡片首次及重复压测期间最大 UI 心跳间隔约 49 ms。独立构建的普通 Demo 已通过固定快捷方式启动，验收辅助代码未进入最终普通版。详见 [`SETTINGS_SQL_ACCEPTANCE.md`](SETTINGS_SQL_ACCEPTANCE.md)。此批回归不代表阶段 A 完成。

## 开源仓库状态

2026-12-03 经用户确认将仓库调整为 Public，AGPL v3 保持不变；未登录访问已核验。后续使用公开仓库的标准 Windows x64/ARM64 运行器，完整门禁每批仅触发一次，避免 push 与手动运行重复。
