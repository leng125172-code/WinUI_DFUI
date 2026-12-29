# Win11 x64 通讯页实窗复核 / Demo window · ff41c9b

**30 分钟模拟负载通过 52 项检查。** 2026-12-29 18:44:33–19:14:33 UTC，Windows 11 x64 10.0.26300.0。Demo 使用英文、浅色主题和 100% 缩放。心跳报告中的 `UICulture` 为 `zh-CN`。125% 下的状态点错位另记为界面缺陷。

All 52 checks passed on the English Demo under a 30-minute in-memory load. The status indicator was misaligned at 125% scaling. That visual defect remains on record for this build.

## 构建与复核 / Build and verification

[Windows 构建 52579955556](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/52579955556) 对应提交 `ff41c9bdefd48c3ed0fb2ae1a5ac2691b93fde11`。稳定包为 `2.2.0`，通讯包为 `0.0.0-sdkpreview.gff41c9bdefd4.n16beb2a3`。按[应用包记录](FF41_APP_PACKAGES.md)核对 66 个库、额外的 SDK 引用包和 0 个项目引用。

- 运行进程 4588 的 EXE、应用 DLL 和 8 个 DFUI 库均匹配 Win11 发布清单。另核对 9 份 DFUI 软件包对应的 8 个 DLL 和字体。CI 的应用二进制摘要单列。
- 会话归档的 25 个文件与展开副本逐字节一致。用[同版校验器](../../tools/Verify-Win11CommunicationUiLoad.py)复算 `communication-ui-load-1800`，输出与存档逐字节一致。
- [脱敏记录](WIN11_FF41_PACKAGE_UI_LOAD.json)中的 `sha256` 分别标识原件、发布清单、进程回执、校验器和复核输出。时间采用 UTC，延迟、周期和停机用毫秒。独立的短时诊断不计入本次负载。

The ten loaded files matched the desktop publish manifest. All 25 session files matched the archive, and rerunning the verifier produced an identical report. The index identifies the inputs by digest. It excludes raw audit rows, credentials and screenshots.

## 负载与心跳 / Load and dispatcher

| 检查 / Check | 实测 / Observed | 判据 / Criterion |
| --- | --- | --- |
| 持续时间 / Duration | 1,800.0391 s | ≥ 1,800 s |
| 20 台 × 100 点 / Devices × points | 100 ms 周期，最低报告频率 10.00034 Hz / Minimum reported rate | ≥ 9 Hz |
| 订阅 / Subscriptions | 每台交付 1,800,000 个点值，共 36,000,000。合并、丢弃、最终积压均为 0。 / No coalescing, losses or backlog | 计数相符，20 个订阅均释放 / Balanced and disposed |
| 页面刷新 / UI updates | 15,652 次，最短间隔 100.0401 ms / Minimum spacing | ≤ 10 Hz |
| 50 ms 心跳 / Dispatcher ticks | 36,000 个时隙中 564 次因上一回调挂起而跳过。投递与执行各 35,436 次，占 98.43%。 / 564 skipped, all posts drained | ≥ 95% |
| 调度延迟 / Queue delay | P99 54.3499 ms，最大 166.7987 ms / Peak | P99 ≤ 100 ms，最大 ≤ 500 ms |
| 模拟命令 / Simulated commands | 1,800 次接收，1,800 次确认 / Accepted and acknowledged | 接收与确认相等且至少 1,710 次 / Equal counts, ≥ 1,710 |
| 负载停止 / Load stop | 3.8166 ms，已释放资源 / Resources released | ≤ 10,000 ms |

峰值由投递和执行时间戳交叉核对。P99 采用进程报告的统计量，未保存每次回调的原始延迟。通讯页全程加载，未观察到锁定。界面截图仅代表采样时刻，无法证明窗口始终位于前台。

The peak matched the recorded post and dispatch timestamps. Only the aggregate P99 was available. The page stayed loaded without an observed lock. Sampled images do not establish uninterrupted foreground focus.

## 切页与显示 / Navigation and display

1. 通讯页的单设备后台采集与 20 台负载分开计数。第 3 代连接在压测期间从 232 增至 7,432 个样本。离页后原页面卸载、刷新计时器停止，弱引用确认页面已回收。同代样本从 7,498 增至 7,584。
2. 切换深色和浅色并分别返回设备状态页，页面、数据模型均为原实例，实时绑定持续更新。五次观察的心跳从 2,069 增至 2,209。标题栏两项操作高度均为 32 DIP，五个主题色块均为 30 × 30 DIP。
3. 窗口 DPI 依次为 96、120、120、96。第 3 次启用高对比度。恢复时 8 项系统设置与基线一致。125% 下两次记录中，连接按钮禁用，断开及重连可用。趋势和参数区当时在视口外。实窗观察另发现状态点与文字不齐，修复后的构建需单独复测。

The separate single-device session kept sampling after the communication page was garbage-collected. The Stations page and model survived both theme changes. High contrast was active at 120 DPI. The final display check matched all eight baseline fields. Trend and parameter controls were offscreen at the two 125% checkpoints.

## 审计与诊断 / Audit and diagnostics

只读复核归档的 SQLite 数据库，完整性及外键检查通过。按操作号逐对核对两次连接、一次断开和一次重连，每次都有完成记录。诊断 ZIP 的 5 个内容文件与清单中的长度和摘要一致，警告 0。导出时模拟订阅收到并交付 10,360 个样本，合并、丢弃及积压均为 0。现场连接和写入均关闭。

锁定及登出分别发生于 19:27:24、19:28:11 UTC。按桌面操作记录，锁定后点击关闭，随后进程消失。没有进程退出码。此处只复核该构建的模拟运行，负载未使用 HSL，未连接现场设备。

All four audited operations matched their completion IDs. Five diagnostic payloads matched their manifest, with 10,360 simulated samples delivered. The simulation used no HSL. Field connections and writes were disabled. The process disappeared after the close action following the lock. There was no exit-code receipt.
