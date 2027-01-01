# Win11 x64 通讯页验收 / Demo communication page on Win11 x64

2027-01-01 · Windows 11 Pro 26300 · SDK 10.0.402 · Release · [Windows CI #745](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/53131719910)

## 版本与范围 / Build and scope

应用源码 `3d807e7b31d470fe307971678e240d809849c995`。通讯包 `0.0.0-sdkpreview.g3d807e7b31d4.n857e8882`。本次打开 `DfuiFromPackage`、`DfuiDemoCommunication`、`DfuiDemoAcceptance` 和 `UseAppHost`。核对了 319 个应用输入、66 个还原包、123 个发布文件的清单、11 个 XBF 和 10 个实际加载的应用及 DFUI 模块。还原、发布均以告警作错误。

The acceptance build used the revision and package preview above. Checks covered 319 inputs, a package-only graph with 66 libraries, 123 published file entries including 11 XBF resources, and 10 application and DFUI modules loaded into the process. Restore and publication treated warnings as errors. The acceptance switch distinguishes this run from a desktop release.

## 半小时负载 / Thirty-minute load

英文工作台，系统区域与 UI 文化为 zh-CN，浅色、96 DPI。进程 11116 的 [应用记录](communication-ui-load-1800.json)、[独立复算](review-1800.json)和[窗口观测](observations.json)对应同一轮。时间范围为 UTC 12:02:56 至 12:32:56。

One process, 11116, ran the English workbench with host UI culture zh-CN in light mode at 96 DPI. The process report, independent checks and window observations cover the same run from 12:02:56 to 12:32:56 UTC.

| 指标 / Measure | 结果 / Observed |
| --- | ---: |
| 持续时间 / Elapsed | 1,800.0837824 s |
| 模拟设备 × 每台点数 / Simulated devices × points per device | 20 × 100 |
| 最低读取频率 / Lowest device rate | 10.00009 Hz |
| 交付样本 / Delivered samples | 36,000,700 |
| 模拟命令接收与应答 / Commands accepted and acknowledged | 1,800 / 1,800 |
| UI 更新次数、最短间隔 / UI updates and minimum interval | 15,807 / 100.0174 ms |
| 心跳应到、实到、缺失 / Expected, observed, missing ticks | 36,000 / 36,000 / 0 |
| 上次派发未结束时跳过 / Skipped while a callback was pending | 230 |
| 投递与执行 / Posted and executed callbacks | 35,770 / 35,770 |
| 延迟 P99、最大值 / P99 and peak delay | 45.6533 / 122.8794 ms |
| 停止用时 / Shutdown | 30.8725 ms |

19 组运行中窗口树与截图均能逐台核对增长。第 20 组为结束页，逐台读数已清空。最终交付数取自应用回执。窗口观测可确认页面仍在更新，不能据此认定每次按键都送达。应用报告仅替换机器名和 20 个连接标识。

Each of 19 active window captures showed progress on every device. The final window had cleared the device table. Totals come from the process report. Captures establish visible progress, leaving key delivery unconfirmed. Only the machine label and 20 connection IDs were replaced in the published report.

## 实窗与审计 / Desktop and audit

- [实窗清单](desktop.json)记录中英文两轮共 24 份附加截图的尺寸和摘要。两份关闭后的 SQLite 数据库完整性检查通过。连接、断开、重连及各自的完成记录在每轮各有一条。登录页切换语言会更换进程，7332、8992、7128 的状态与英文负载分开。
- 切换页面后，旧通讯页已卸载、定时器已停且对象已回收。后台采集在第 2 代会话由 356 增至 7,828。工作站缓存页的基线、深浅主题离开和返回共五组断言均通过。
- 深色下将窗口实际 DPI 从 96 改为 120 并恢复到 96。夜间高对比度启用后恢复。系统主题、透明度、放大比例及区域设置与基线一致。7、8、9 秒三项单设备诊断分别记录 140、160、180 个节拍，均与半小时负载分开。
- 导出的 6 项诊断包中，通讯源为内存模拟器，9,998 条样本全部送达，无合并或丢弃。诊断标明现场连接和写入均关闭。不会将设备读写、厂商授权或持续 8 小时的 Host 负载记为本轮通过。

The English and Chinese sessions each wrote one start and completion record for connect, disconnect and reconnect. Both closed SQLite databases passed integrity checks. A language change used separate process identities. The old communication page unloaded, stopped its timer and was collected. Background samples grew from 356 to 7,828 within generation 2. Five cached station page checks passed.

The window changed from 96 to 120 DPI and back. The high-contrast and system settings returned to baseline. Three short single-device observations are separate diagnostics. The six-entry diagnostic export contained 9,998 samples delivered without drops or coalescing. Field access and writes were disabled.

## 离线复核 / Offline verification

```sh
python3 -B tools/Verify-DemoCommunicationWindows.py
python3 -B -m unittest discover -s tools/tests -p 'test_win11_communication*.py'
```

持有原件的验收人员可追加 `--lab` 和原始目录路径，复算发布清单、实窗 UIA 与 PNG、进程回执、诊断和审计。原始桌面路径、截图及数据库保存在受控目录。另见 [Gallery 窄窗与断线恢复](../gallery-c519780/README.md)和[模板首屏](../templates-3d807e7/README.md)。

Reviewers with the originals can pass `--lab` and the lab directory to replay publication, UIA/PNG pairing, process records, diagnostics and audit checks. Screenshots and databases remain in controlled storage.
