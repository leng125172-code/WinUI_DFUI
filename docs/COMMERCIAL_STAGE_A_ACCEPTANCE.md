# 阶段 A 交付与验收汇总

固定基线为 `2.0.0-preview.81` / `a7e3ced`。阶段 A 仅补目标书列明的商业交互与工控能力，既有表格、列表、趋势、告警、表单和任务通知等基线能力继续复用。

## 交付索引

| 目标项 | 功能和普通 Demo | 验收报告 |
| --- | --- | --- |
| A1.1 统一弹窗、危险确认、文本/数值、后台遮罩、文件/保存/目录选择 | 已集成；同窗口 FIFO、取消与 HWND 所有权 | [交互服务](COMMERCIAL_INTERACTIONS_ACCEPTANCE.md)、[原始弹窗](COMMERCIAL_DIALOGS_ACCEPTANCE.md) |
| A1.2 就地双人复核 | 已集成；角色/权限、当前人与复核人审计、关闭/会话失效 | [双人复核](COMMERCIAL_REAUTH_ACCEPTANCE.md) |
| A1.3 窗口几何与快捷键 | 已集成；按 Key 保存、越界钳制、关闭恢复、冲突和页面/窗口生命周期 | [窗口持久化](WINDOW_PLACEMENT.md)、[快捷键](COMMERCIAL_SHORTCUTS_ACCEPTANCE.md) |
| A1.4 诊断 ZIP | 设置页已集成；日志/配置脱敏、SQLite 摘要、系统环境、后台取消和原子发布 | [诊断导出](COMMERCIAL_DIAGNOSTICS_ACCEPTANCE.md) |
| A2.1 告警横幅 | 已集成；实时级别、未确认数量、切换、确认/消音命令 | [告警横幅](COMMERCIAL_ALARM_BANNER_ACCEPTANCE.md) |
| A2.2 防误触按钮 | 已集成；长按、滑块、键盘与取消 | [防误触](COMMERCIAL_CONFIRM_ACTION_ACCEPTANCE.md) |
| A2.3 触屏数字键盘 | 已集成；符号/小数、范围、退格/清空/确认、关联 NumberBox | [数字键盘](COMMERCIAL_NUMPAD_ACCEPTANCE.md) |
| A2.4 环形/液位、IO 灯矩阵、步骤条 | 已集成；阈值与缺测、多态/虚拟化、有序流程及辅助语义 | [仪表](COMMERCIAL_GAUGE_ACCEPTANCE.md)、[IO](COMMERCIAL_LED_MATRIX_ACCEPTANCE.md)、[步骤](COMMERCIAL_STEPS_ACCEPTANCE.md) |
| A2.5 多标签与双栏工作区 | 已集成；固定/关闭、移栏/合并、布局保存与真实进程重启恢复 | [工作区](COMMERCIAL_WORKSPACE_ACCEPTANCE.md) |

## 系统与阶段门禁

| 门禁 | 可复核证据 |
| --- | --- |
| 单元测试 | Win11 本地与双架构 CI 的 HostingTests，最终每架构 523 项；包含弹窗串行、几何钳制、双人审计、快捷键冲突和诊断脱敏 |
| 真实 NuGet 消费 | 各功能批次独立消费者；最终桌面 DLL/PRI、SHA512、运行库、字体和 PDB 源码核对 |
| A2 浅/深及系统呈现 | [A2 系统专项](COMMERCIAL_SYSTEM_ACCEPTANCE.md)：7 组控件，夜空/沙漠 HC100% 与普通125%，21 组合、27 配色 |
| A1 弹窗系统呈现 | [弹窗系统专项](COMMERCIAL_A1_SYSTEM_ACCEPTANCE.md)：普通100%、夜空HC100%、普通125%，24 配色及实际交互 |
| A1 诊断系统呈现 | [诊断系统专项](COMMERCIAL_DIAGNOSTICS_SYSTEM_ACCEPTANCE.md)：三环境、18 配色、实际 ZIP、取消与隐私校验 |
| A1 窗口/快捷键呈现 | [窗口系统专项](COMMERCIAL_WINDOWS_SYSTEM_ACCEPTANCE.md)：三环境两模式、48 配色、42 窗口采样、18 键控阶段 |
| 运行中变化与缓存/新建页 | [动态系统专项](COMMERCIAL_LIVE_SYSTEM_ACCEPTANCE.md)：实际 HC 与 DPI 两周期，7 阶段、14 窗口、12 路由采样；文字完整可见、绑定与身份保留 |
| 普通 Demo 交付 | `689e78d-desktop`，348 文件、15 项实际交互、10 次登录就绪采样、正常退出；旧目录与策略保留 |

各原功能报告中“阶段 A 未完成”表示当时状态，以上系统报告补足其后续门禁。本汇总不改写早期失败记录，也不把重复观察计为独立窗口或独立控件。

## 最终 CI 与证据封存

最终测试源 `2dd95e92c5c6101a0f311ec6610983e4969ab7fd` 的 [CI 47179247838](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/47179247838) 已完成：**Windows x64 与原生 Windows ARM64 各 523/523，0 失败、0 跳过；构建/API 为 0 警告、0 错误**。打包、真实 NuGet 消费、SQLCipher 和 ARM64 PE/哈希回执均通过，实际 TRX、完整 CI 日志和 ARM64 verification 回执已下载复核。

本批 `verify-final.py` 实际输出 **PASS / StageAComplete=true / StageBComplete=false**，同时核对四份原静态封存的 SHA256。原 dev4 线程/绑定检查保留为通过记录，但其呈现门禁明确标记已被替代；最终只采用 dev5 的 `hc3` / `dpi2`。

证据包 `evidence-verified-live-system.zip` 共 **488 个文件**，SHA256：

`f4e433f7254e2f2d97790efe02bfe3b939cc0c4556abdc91041503355908ee59`

证据保存在本次任务目录 `work/commercial-a-live/`，含两批 guest checkpoint、源码清单、各候选 DLL/PDB、编译日志、截图、TRX、最终复核脚本和封存清单。普通 Demo 更新回执也在其中。最终仅测试代码变化，产品仍与 `689e78d` 一致。

**阶段 A 门禁已完成。** 后续按目标书顺序进入阶段 B，不重复实现基线控件或重跑已验收静态矩阵。

## 阶段边界

范围是目标书要求的实际 Win11 x64 交互、浅/深主题、有限 HC/DPI 矩阵及运行中综合检查，不是任意硬件、所有状态的全面认证。实际单显示器；越界/缺失显示器通过几何规则测试，没有冒称真实拔屏。ARM64 无物理桌面，使用原生运行器及消费者 PE/哈希核验。

阶段 B 尚未完成：`dotnet new` 模板、集中控件实验室、≥500 次导航/≥10,000 通知和 SQLite 长稳基准、启动主题接口、PublicAPI Shipped、`2.0.0` 及 main 合并都必须继续执行。许可仍为 **AGPL-3.0-only**，当前版本仍为未发布开发候选 `2.0.0-preview.82`，PublicAPI 保持 Unshipped。
