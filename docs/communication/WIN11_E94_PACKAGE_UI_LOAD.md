# Windows 11 x64 桌面验证 / Desktop verification · e94f24a2

**中文 Demo 的 30 分钟模拟负载通过 52 项检查，三次 PackageSmoke 均通过。** 本版仍有两处窄窗问题，另有一处 Gallery 版本文字差异。后续修复单独验收。

**The Chinese Demo passed 52 checks during a 30-minute simulation. All three PackageSmoke runs passed.** This build still exhibited two narrow-window issues and a Gallery version label discrepancy. Later fixes require their own evidence.

2026-12-29 UTC · Windows 11 x64 `10.0.26300.0` · [Windows #728](E94_WINDOWS_CI.md) · `e94f24a2b39222664271848410f8614e515ba9ea`

稳定包 / Stable `2.2.0` · 通讯与桥接 / Communication and bridge `0.0.0-sdkpreview.ge94f24a2b392.nabc5838b`

## 包与桌面进程 / Packages and desktop processes

| 应用 / App | 还原库 / Libraries | 项目引用 / Project references | 与 #728 相符的自有包 / Matching packages | 发布清单文件 / Published entries | 加载记录匹配 / Matched loaded files |
| --- | ---: | ---: | ---: | ---: | --- |
| Demo | 66 | 0 | 9 | 123 | 中文连接前 9、连接后 10 / Chinese 9 before connection, 10 after |
| Gallery | 66 | 0 | 9 | 134 | 10 |
| PackageSmoke | 61 | 0 | 4 | 100 | 每次 6 / 6 per run |

319 份应用输入摘要与 Git 原件一致。复算 #728 三份归档中的 12 个 nupkg，均与桌面输入清单匹配。三份还原图与包清单逐项相符，共用 61 条包记录，另各声明 SDK 引用 `10.0.26100.57`。桌面端按清单复核，未独立读取桌面包缓存。**Demo 和 Gallery 的桌面 EXE、应用 DLL 均与 CI 版本不同。** 中文 Demo 与 Gallery 的加载记录匹配桌面发布清单，各有 8 个 DFUI 库与 #728 包内 DLL 一致。英文 Demo 仅有启动、退出及界面、诊断记录，缺少加载摘要。

All 319 application input hashes matched Git. Rehashing 12 nupkgs from three #728 archives confirmed the desktop input manifest. All restore graphs matched their package lists, with 61 shared receipts and one additional SDK reference per app. Desktop package caches were unavailable for rehashing. **Both desktop EXEs and application DLLs differed from CI for Demo and Gallery.** The Chinese Demo and Gallery process receipts matched their desktop manifests, including eight DFUI DLLs each from #728. The English Demo has launch, exit, UI and diagnostic evidence but no module hashes.

## 负载、心跳与页面释放 / Load, dispatcher and page release

21:59:48–22:29:48 UTC · 中文 / Chinese · 浅色 / Light · 100% · 20 台 × 100 点 / 20 devices × 100 points · 100 ms

| 指标 / Measure | 实测 / Observed | 判据 / Criterion |
| --- | --- | --- |
| 持续时间 / Duration | 1,800.1264597 s | ≥ 1,800 s |
| 最低读取频率 / Lowest read rate | 10.000409 Hz | ≥ 9 Hz |
| 投递 / Delivery | 36,002,000，合并、丢弃和积压均为 0 / Zero coalesced, dropped or buffered | 20 个订阅收支相符并释放 / 20 balanced and disposed |
| 页面更新 / UI updates | 15,652 次，最短间隔 100.012 ms / Minimum spacing | ≤ 10 Hz |
| 50 ms 心跳 / Dispatcher ticks | 36,000 个时隙，等待期间跳过 492，投递与执行各 35,508 / 492 skipped pending, 35,508 posted and executed | 98.63% ≥ 95% |
| 调度延迟 / Delay | P99 52.9782 ms，最大 / peak 159.3188 ms | P99 ≤ 100 ms，最大 / peak ≤ 500 ms |
| 模拟命令 / Simulated commands | 1,800 条受理并确认 / Accepted and acknowledged | 相等且 ≥ 1,710 / Equal and ≥ 1,710 |
| 停止 / Stop | 15.0263 ms，资源已释放 / Resources released | ≤ 10,000 ms |

运行[同版校验器](../../tools/Verify-Win11CommunicationUiLoad.py)后，输出与保存的复核结果逐字节相同。峰值对应投递和执行时间戳，P99 仅有进程汇总。35 个 UI 自动化（UIA）采样中的交付总数从 178,000 递增至 35,974,000。通讯页保持加载，未观察到锁定。采样无法证明始终处于前台。

The [same-commit verifier](../../tools/Verify-Win11CommunicationUiLoad.py) reproduced the saved review byte for byte. The peak matched its timestamps. Only the aggregate P99 was retained. Across 35 UI Automation (UIA) samples, the displayed total rose from 178,000 to 35,974,000. The page stayed loaded without an observed lock. Continuous foreground focus was not measured.

单设备第 3 代连接另计。心跳期间样本从 84 增至 7,284。页面生存期检查的前后读数为 44 和 7,414，连接代次保持不变。离页后原页卸载，刷新计时器停止，弱引用确认原页已回收。切换深色和浅色后返回设备状态页，原页面、模型和实时绑定均保留，五次心跳读数为 2,021、2,062、2,088、2,241、2,269。标题栏两个操作均高 32 DIP，五个强调色块均为 30 × 30 DIP。

The separate generation-3 session advanced from 84 to 7,284 samples during the heartbeat. The broader lifetime check recorded 44 and 7,414 samples in the same generation. The old communication page unloaded, stopped its refresh timer and was collected. Returning to Stations after both theme changes preserved the cached page, model and live bindings. Five heartbeat values rose from 2,021 to 2,269. Both title actions measured 32 DIP high and the five swatches measured 30 × 30 DIP.

## 语言与显示 / Languages and display

| PackageSmoke | 界面预期 / Expected UI | 就绪 / Ready (ms) | 停止 / Stop (ms) | 阶段 / Phases | 退出码 / Exit |
| --- | --- | ---: | ---: | ---: | ---: |
| zh-CN | 中文 / Chinese | 21,242 | 682 | 7 | 0 |
| en-US | 英文 / English | 10,968 | 764 | 7 | 0 |
| fr-FR | 英文回退 / English fallback | 10,266 | 784 | 7 | 0 |

[控件测试](../../tests/WinUI.DFUI.PackageSmoke/App.xaml.cs)检查本地化、宿主隔离、模板、导航释放和强调色，要求状态点与标签分别距徽标垂直中心不超过 1 DIP。未保存实测坐标。访问控制检查主动禁用依赖动画。六次系统记录的窗口 DPI 为 96、96、120、120、120、96。第五次启用高对比度，最后 8 项系统字段均恢复至基线。

[PackageSmoke](../../tests/WinUI.DFUI.PackageSmoke/App.xaml.cs) covered localization, host isolation, templates, navigation disposal and accent colors. The status dot and label each had to center within 1 DIP of the badge midpoint. Coordinates were not saved. The access test deliberately disabled dependent animations. The six window DPI readings were 96, 96, 120, 120, 120 and 96. High contrast was active at the fifth checkpoint. All eight system fields returned to baseline.

- **趋势 / Trend**　125% 时客户区宽 673 px，约 538.4 DIP。窄窗观察显示折线越过底边并覆盖时间文字，读参数前后均存在。UIA 另确认已读取修订 0，配置点数 2，只读且保存禁用。图像和 UIA 为独立采样。

  At 125%, a 673 px client width corresponded to 538.4 DIP. The curve crossed the lower border and overlapped the time labels before and after a parameter read. Separate UIA evidence showed revision 0, two configured points, read-only help and disabled Save.
- **标题 / Title**　英文窄窗记录的宽度为 620 DIP。四份 UIA 文本均同时出现 `NarrowTitle` 和 `PART_TitleText` 两个 `Workbench` 标题。UIA 只证实两个文本节点，宽度来自实窗记录。

  Four English narrow-window UIA samples exposed the same `Workbench` text in both title nodes. The reported 620 DIP width comes from the window observation. UIA confirms the duplicate text.

## Gallery 与英文 Demo / Gallery and English Demo

Gallery 中文界面从运行中进入重连，活动告警从 0 增至 1，断线按钮禁用。恢复后活动告警归零，保留 1 条记录、2 次状态变化。英文恢复采样显示 3 条记录、6 次变化。切回中文、离页再进入后，最后一次显示 1,006 个样本、503 个趋势点、0 缺口、0 忽略、0 活动告警。仅首轮有明确的重连中采样。两份首页 UIA 文本仍写 `WinUI.DFUI 2.1`，本次稳定包为 `2.2.0`。

The Chinese Gallery showed a reconnecting state, one active alarm and a disabled disconnect button. Recovery cleared the active alarm and retained one record and two transitions. A later English snapshot showed three records and six transitions. After returning to Chinese and revisiting the page, the final sample showed 1,006 samples, 503 trend points and zero gaps, ignored samples or active alarms. Only the first reconnecting state was captured. Two home-page UIA samples displayed `WinUI.DFUI 2.1` with the `2.2.0` feed.

英文 Demo 的两份审计界面含同一组记录。按操作号去重后，连接和重连各有一对请求与完成记录。断开后界面显示采集停止，未取得对应审计配对。22:54:36 UTC 导出的诊断 ZIP 包含清单和 5 个内容文件，逐项长度与 SHA-256 均匹配，警告 0。导出时单设备提供并交付各 722 个样本，合并、丢弃和积压均为 0，现场连接和写入关闭。Gallery、中文 Demo、英文 Demo 均以 0 退出。

The two English audit views repeated the same records. Deduplication by operation ID yielded one matched request/completion pair each for connect and reconnect. The UI reported collection stopped after disconnect. No corresponding audit pair was available. The 22:54:36 UTC diagnostic ZIP contained a manifest and five payloads with matching sizes and SHA-256 digests, with zero warnings. The single device offered and delivered 722 samples with no coalescing, drops or backlog. Field connections and writes were disabled. Gallery and both Demo processes exited with code 0.

[脱敏索引](WIN11_E94_PACKAGE_UI_LOAD.json)中的会话归档摘要沿用采集阶段已核对的值。本次复核未重读整包或用户数据库。负载 UIA 集合摘要按 001–035 顺序拼接各文件小写 SHA-256 十六进制串，再对 ASCII 字节计算 SHA-256。本记录仅涵盖此版 x64 内存模拟，未验证现场设备、ARM64 桌面或 8 小时长稳。

The [redacted index](WIN11_E94_PACKAGE_UI_LOAD.json) retains the session archive digest supplied by the capture review. This pass excluded the full archive and user database. The UIA load digest hashes the concatenated lowercase hexadecimal SHA-256 values in sample order 001–035 as ASCII. Scope is limited to this x64 memory simulation. Field devices, ARM64 desktop behavior and eight-hour qualification remain outside this record.
