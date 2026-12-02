# 2.0 商业能力交付进度

目标书：[`WinUI.DFUI-commercial-capability-goal.md`](WinUI.DFUI-commercial-capability-goal.md)。
固定基线：`feature/capability-expansion` / `2.0.0-preview.81` / `a7e3ced`。
基线控件及其验收保持有效，本轮不重做数据表格、告警列表、趋势、参数编辑等已有控件。

## 当前批次：阶段 A / A1.1 弹窗队列

源版本 `2.0.0-preview.82` 为开发候选，尚未发布；阶段 A 尚未完成。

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

## 阶段 A 剩余交付

- A1.1：文件/目录选择器、后台加载遮罩与独立 Demo 页已实现，共用同一窗口队列。源提交 `44df375` 双架构各 258/258；同源便携逻辑回归 26/26。`9aacead` 真实包的原生弹层与 Busy 回归 28 项通过。三个选择器的实际选取/取消、窗口归属与页面离开期间取消仍待完整桌面验收，b01bdba 最终源的真实 NuGet 原生弹层/Busy 28 项复验已通过。
- A1.2：就地双人复核、角色/权限检查和双身份审计。
- A1.3：窗口几何保存、显示器边界校验；窗口/页面级快捷键冲突和生命周期管理。
- A1.4：后台诊断 ZIP、配置脱敏、SQLite 统计与完整性摘要。
- A2：告警横幅、防误触确认、数字键盘、仪表、IO 灯矩阵、步骤条、固定标签与双栏工作区。
- 阶段门禁：全部 Demo 集成；单测、真实 NuGet 消费、x64 + 原生 ARM64 CI；Win11 x64 交互及浅/深/高对比度/DPI 截图。

## 阶段 B（阶段 A 完成后执行）

- 模板包及 `dotnet new install` → 生成 → 构建的 CI 链路。
- 集中控件实验室、状态/权限/主题切换及示例复制。
- ≥500 次导航回收、≥10,000 条通知过期、有界遥测/审计及保留清理的长稳基准。
- 启动主题恢复改为接口能力，验证自定义配置存储。
- PublicAPI 转正、所有子包 `2.0.0`、许可保持原样、升级文档与 SHA256 清单。
- 最终全量桌面与双架构验收后合入 `main`，满足目标书第三节五项停止条件。

没有原生 ARM64 物理桌面时，依目标书以原生 ARM64 CI、真实 NuGet 消费及 PE/哈希核对为上限。

## 供用户体验的虚拟机 Demo

Win11 桌面保留 `WinUI DFUI Demo` 快捷方式，固定启动入口为 `C:\Users\user\Apps\WinUI-DFUI\StartDemo.cmd`。
当前保留的是 `2.0.0-preview.82-b01bdba-desktop` 开发候选，已通过快捷方式启动验证，窗口标题为“工序台”；它不是 `2.0.0` 正式版。
清理临时验收目录时保留此入口和版本目录；后续候选使用独立版本目录更新，不覆盖用户正在运行的程序。

## 设置页与 SQL 响应修正

用户反馈的色块交互变灰和侧栏 About 已修正；SQL 压测补充后台审计/日志、运行反馈与全程计时。最终源 b01bdba 双架构各 260/260，Win11 真实包 28/28；实际可见 SQL 卡片首次及重复压测期间最大 UI 心跳间隔约 49 ms。独立构建的普通 Demo 已通过固定快捷方式启动，验收辅助代码未进入最终普通版。详见 [`SETTINGS_SQL_ACCEPTANCE.md`](SETTINGS_SQL_ACCEPTANCE.md)。此批回归不代表阶段 A 完成。
