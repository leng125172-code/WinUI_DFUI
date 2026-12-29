# Win11 x64 通讯页与包消费 / Demo and PackageSmoke · be8cc975

**中文 Demo 在 30 分钟模拟负载下通过 52 项检查。** 三次 PackageSmoke 均通过。125% 缩放时，浅色亚克力下的窄窗卡片排布仍偏挤。本轮没有在 125% 下检查英文界面。

The Chinese Demo passed 52 checks under a 30-minute in-memory load. All three PackageSmoke runs passed. The narrow cards looked crowded with light Acrylic at 125%. English at 125% remains untested.

## 版本与来源 / Build and provenance

2026-12-29 UTC · Windows 11 x64 `10.0.26300.0` · [Windows #721](BE8_WINDOWS_CI.md) · `be8cc9758af9d7bcdf3481f7ba67f536a3bf474b`

稳定包 / Stable `2.2.0` · 通讯与桥接 / Communication and bridge `0.0.0-sdkpreview.gbe8cc9758af9.nbbc6e10b`

| 包消费 / Package consumer | 还原库 / Libraries | 项目引用 / Project references | 与 CI 相符的 DFUI 包 / Matching package hashes | 发布文件 / Published files | 进程加载与桌面清单一致 / Loaded matches |
| --- | ---: | ---: | ---: | ---: | ---: |
| Demo | 66 | 0 | 9 | 123 | 10 |
| PackageSmoke | 61 | 0 | 4 | 100 | 每次 6 / 6 per run |

两份发布清单记录的资产图和包清单摘要均相符。逐库对照 NuGet 内容摘要，61 份共用包记录一致。每份资产图另声明 `Microsoft.Windows.SDK.NET.Ref 10.0.26100.57`。本次复核依据归档清单，未重新计算原始包文件的摘要。

桌面 Demo 的 EXE 和应用 DLL 与 CI 的应用摘要均不同。主进程加载的 EXE、应用 DLL 和 8 个 DFUI 库与桌面发布清单一致，其中 4 个通讯及桥接 DLL 也与 [CI 记录](BE8_WINDOWS_CI.json)一致。

Both asset graphs and package lists matched their publish manifests. All NuGet content hashes matched the asset graphs. The two apps shared 61 package receipts and declared one additional SDK reference each. This review compared receipts without rehashing package archives. Both desktop Demo application binaries differed from the CI build. The ten loaded files matched the desktop manifest, including four communication and bridge libraries that matched CI.

## 负载与心跳 / Load and dispatcher

20:11:33–20:41:33 UTC · 中文 / Chinese · 浅色 / Light · 100%

| 项目 / Measure | 结果 / Observed | 判据 / Criterion |
| --- | --- | --- |
| 持续时间 / Duration | 1,800.0928 s | ≥ 1,800 s |
| 20 台 × 100 点，每 100 ms 采集 / Devices × points, 100 ms polling | 最低 10.000595 Hz / Minimum | ≥ 9 Hz |
| 订阅 / Subscriptions | 每台 1,800,100 个点值，共 36,002,000。合并、丢弃及最终积压均为 0。 / 36,002,000 delivered without coalescing, drops or backlog | 数量相符，20 个订阅均释放 / Balanced and disposed |
| 页面刷新 / UI updates | 15,643 次，最短间隔 100.017 ms / Minimum spacing | ≤ 10 Hz |
| 50 ms 心跳 / Dispatcher ticks | 36,000 个时隙，等待上次回调时跳过 438 次。投递与执行各 35,562 次，占 98.78%。 / 438 skipped, all posts drained | ≥ 95% |
| 调度延迟 / Delay | P99 50.0681 ms，最大 160.9892 ms / Peak | P99 ≤ 100 ms，最大 ≤ 500 ms |
| 模拟命令 / Simulated commands | 接收及确认各 1,800 次 / Accepted and acknowledged | 两者相等且 ≥ 1,710 / Equal counts |
| 负载停止 / Load stop | 9.3856 ms，资源已释放 / Resources released | ≤ 10,000 ms |

用[同版校验器](../../tools/Verify-Win11CommunicationUiLoad.py)复算 `communication-ui-load-1800`，结果与存档逐字节相同。峰值与投递、执行时间戳相符。P99 取自进程统计，未归档每次回调的延迟。通讯页持续加载，未观察到锁定。截图只能证明采样时的界面状态。

Rerunning the verifier from this commit reproduced the review byte for byte. The peak agreed with the recorded timestamps. Only the aggregate P99 was available. The page stayed loaded without an observed lock. Window samples cannot establish continuous foreground focus.

## 切页与显示 / Navigation and display

- 单设备后台采集与上述负载分开计数。第 3 代连接在负载期间从 284 增至 7,484 个样本。离页后原通讯页卸载、计时器停止，弱引用确认页面已回收。同代样本仍从 7,580 增至 7,674。
- 两次切至设置页，分别改用深色和浅色。返回设备状态页时，页面和数据模型均为原实例，实时绑定继续更新。五次心跳读数为 2,142、2,178、2,203、2,421、2,457。两项标题栏操作高 32 DIP，五个主题色块均为 30 × 30 DIP。
- 负载结束后检查深色云母、浅色亚克力和高对比度。三次 125% 记录的客户区宽度均为 673 像素，约 538.4 DIP。连接按钮禁用，断开及重连可用，趋势和参数区位于视口外。另有温度趋势和只读参数截图。
- 六次采样的窗口 DPI 依次为 96、96、120、120、120、96。第 5 次开启高对比度。恢复后 8 项系统字段与基线一致。Demo 最后保存的主题为跟随系统，背景为默认。

The separate generation-3 session kept sampling after the communication page was collected. The Stations page and model survived both theme changes. At all three 120 DPI checkpoints, disconnect and reconnect were available, while trend and parameter controls were offscreen. High contrast was active at the fifth checkpoint. All eight system fields returned to baseline. The final Demo settings selected the system theme and default backdrop.

## 语言与控件 / Language and controls

另两组 Demo 语言切换各有启动和重启退出回执，4 次退出码均为 0。其中 3 次各核对了 7 个加载模块，首次启动缺少模块回执。两张宽 620 像素的英文截图分别显示密码和扫码登录页，最后保存的语言为 `zh-CN`。

Both language-switch sessions recorded zero exits for the initial and restarted processes. Three of the four processes had seven matching module hashes each. The first launch lacked a module receipt. Two 620-pixel-wide samples showed English password and scan sign-in. The final saved language was Chinese.

| PackageSmoke | 界面预期 / Expected UI | 就绪 / Ready (ms) | 停止 / Stop (ms) | 阶段 / Phases | 退出码 / Exit |
| --- | --- | ---: | ---: | ---: | ---: |
| zh-CN | 中文 / Chinese | 22,357 | 826 | 7 | 0 |
| en-US | 英文 / English | 9,508 | 629 | 7 | 0 |
| fr-FR | 英文回退 / English fallback | 9,483 | 732 | 7 | 0 |

[控件测试](../../tests/WinUI.DFUI.PackageSmoke/App.xaml.cs)在生成通过报告前，检查了模板、本地化、导航释放、Host 隔离和主题色。测试要求 84 DIP 高的状态徽标中，状态点和文字中心各自距徽标垂直中心不超过 1 DIP。回执未保存实测坐标。访问控制测试主动关闭依赖动画，故记录 `AccessDependentAnimations=false`。

The smoke tests exercised templates, localization, navigation disposal, host isolation and accent colors. The status dot and label each had to center within 1 DIP of the 84 DIP badge midpoint. The receipts contain no measured coordinates. The access test intentionally disabled dependent animations.

## 审计、诊断与退出 / Audit, diagnostics and exit

SQLite 只读完整性和外键检查通过。13 条审计记录中，两次连接、一次断开、一次重连均按操作号匹配到完成记录。其余为 3 次主题切换、登录和登出各 1 次。20:55:11 导出的诊断 ZIP 含清单和 9 个内容文件，各文件长度及摘要相符，警告 0。导出时单设备收到并交付 10,754 个样本，合并、丢弃和积压均为 0。20:56:12 登出，20:56:14 主进程以 0 退出。

Read-only SQLite integrity and foreign-key checks passed. All four operations paired with their completions. The nine diagnostic files matched their manifest, with no warnings. The single-device session delivered all 10,754 samples. Sign-out preceded a confirmed zero exit from the main Demo process.

[脱敏摘要](WIN11_BE8_PACKAGE_UI_LOAD.json)记录原件 SHA-256。会话归档 75 个文件与展开副本逐字节相同，其中 74 个文件另与清单核对。截图集合摘要取 10 个 Demo 图像的小写 SHA-256 十六进制串，排序后无分隔拼接，再按 ASCII 计算 SHA-256。

The [redacted index](WIN11_BE8_PACKAGE_UI_LOAD.json) identifies the inputs by SHA-256. All 75 session files matched their expanded copies, and 74 payloads matched the manifest. The image-set digest hashes the sorted, concatenated lowercase hexadecimal digests of the ten Demo images as ASCII.

本次仅验收该提交的 Win11 x64 窗口和内存模拟。未使用 HSL，现场连接和写入关闭。Gallery、ARM64 交互与后续提交另验。

This review covers only Win11 x64 windows and in-memory simulation at the specified commit. HSL was unused. Field connections and writes were disabled. Gallery, ARM64 interaction and later revisions require separate evidence.
