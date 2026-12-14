# 5a308a1 Win11 包发布与通讯页负载

2026-12-15，在 Win11 x64 交互桌面检查公开提交 `5a308a1e1cf45fa74f0f2040aced0ca3a70b5e87` 的 Demo。此提交修正侧栏品牌区在展开时的菜单起点跳动。来源归档与包源摘要见[包清单](evidence/5a308a1-win11-ui-load/package-manifest.json)。[完整 Windows CI #49355510673](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/49355510673) 的 x64 打包与消费者作业通过；[通讯 SDK CI #49355510757](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/49355510757) 的 x64、原生 ARM64 消费者作业均通过。

Win11 使用上述 CI 的 12 个实际 NuGet 包，在独立包缓存还原，以 `DfuiFromPackage=true`、`DfuiDemoCommunication=true`、`DfuiDemoAcceptance=true` 严格发布 Demo。[发布收据](evidence/5a308a1-win11-ui-load/publish-status.json)为 `PASS`，Demo DLL SHA-256 为 `3b8d60e2a0c5233a61a19e595b923afe4e56d956ec671fbb60dfb9d07948a0c0`。交互进程 PID 3184 中八个 DFUI 模块的字节摘要与各自已还原包一致，见[模块收据](evidence/5a308a1-win11-ui-load/loaded-modules.json)；发布目录未发现 HSL 文件。测试使用独立的 Demo 数据目录，不覆盖用户原有数据。

登录演示账号后打开“可选设备接入”，明确连接本机模拟设备。15 秒[短测原始报告](evidence/5a308a1-win11-ui-load/communication-ui-load-15.json)为 `DIAGNOSTIC`：20 台 × 100 点的读取频率下限约 10 Hz，资源已释放；它不计入 30 分钟资格。

30 分钟负载请求于 2026-12-14 18:52:39 UTC 发给同一进程。第 14 分钟检查点的后续页面读取超时；该时刻的截图已保存并与来宾文件摘要一致，但没有形成完整的前台与页面校验记录。第 15 分 43 秒补拍窗口、补发前台输入，通讯页与模拟连接仍可见，第 16 分钟自动检查点恢复。原始超时和补拍分别保留在[检查点账本](evidence/5a308a1-win11-ui-load/checkpoint-ledger.jsonl)、[第 14 分钟部分收据](evidence/5a308a1-win11-ui-load/checkpoint-07-partial.json)与[补拍收据](evidence/5a308a1-win11-ui-load/checkpoint-07-recovery.json)。监控脚本之后收到外部终止信号，续跑脚本沿用原请求时间和 Demo PID，没有重新发出负载命令。此处只记录监控过程；应用负载资格以原进程的终态报告和独立复算为准。

[原始终态报告](evidence/5a308a1-win11-ui-load/communication-ui-load-1800.json)为 `PASS`，SHA-256 为 `0b9525eacaf9f5df90584e55a805a7f2a1ccf63c657d34db3f9d00e7e5aab79a`。[独立复算](evidence/5a308a1-win11-ui-load/communication-ui-load-1800-review.json)的 51 项规则全部通过，包括页面留驻、应用未锁定、心跳与资源排空。16 个计划时间点的截图均与来宾文件摘要一致，其中 15 次具完整前台和页面校验；第 14 分钟仅有截图，其后续读取超时，由第 15 分 43 秒补拍完整校验，补拍图摘要也一致。[开始](evidence/5a308a1-win11-ui-load/checkpoints/checkpoint-00.png)、[补拍](evidence/5a308a1-win11-ui-load/checkpoints/checkpoint-07-recovery.png)、[第 30 分钟](evidence/5a308a1-win11-ui-load/checkpoints/checkpoint-15.png)均显示通讯页和模拟连接，样本持续增长；离散截图不等于每一毫秒的桌面可见性证明。

| 项目 | 原进程结果 |
| --- | ---: |
| 20 台 × 100 点，实际时长 | 1800.0558574 秒 |
| 各设备最低读取频率 | 10.000245 Hz |
| UI 合批刷新次数、最小间隔 | 16087 次、100.2267 ms |
| 50 ms UI 心跳延迟 p99、最大 | 8.5795 ms、115.8731 ms |
| 命令接收、ACK | 1800、1800 |
| 停止耗时 | 5.9402 ms |
| 锁定、页面留驻、资源释放 | 未锁定、留驻、已释放 |

负载期间应用主题为 Light、语言为 zh-CN、XAML 缩放为 1。负载结束后在同一发布版打开设置页，实际切到[深色默认](evidence/5a308a1-win11-ui-load/theme-dark.png)、[深色云母](evidence/5a308a1-win11-ui-load/theme-dark-mica.png)和[深色亚克力](evidence/5a308a1-win11-ui-load/theme-dark-acrylic.png)；设置页分别显示“已切换至云母”和“已切换至亚克力”，对应截图可见背景与图标颜色变化。随后恢复[浅色、默认背景和收起侧栏](evidence/5a308a1-win11-ui-load/theme-restored.png)，返回通讯页明确断开，页面显示[未连接、已停止](evidence/5a308a1-win11-ui-load/comm-disconnected-final.png)，并关闭测试进程。此处是设置页与通讯页的目视抽查，不是所有页面、控件和高对比度的视觉矩阵。

随后另起同一发布版 Demo（PID 11148），在 Win11“显示”设置中实切 **100% → 125% → 100%**。三个系统设置画面分别留存为[初始 100%](evidence/5a308a1-win11-ui-load/display-100.png)、[125%](evidence/5a308a1-win11-ui-load/display-125.png)、[恢复 100%](evidence/5a308a1-win11-ui-load/display-restored-100.png)。[125% 的 Demo 实窗](evidence/5a308a1-win11-ui-load/demo-dpi-125.png)和[恢复后的实窗](evidence/5a308a1-win11-ui-load/demo-dpi-restored-100.png)均可见通讯页与模拟连接；恢复后通过界面断开并退出 PID 11148。系统缩放已还原为 100%。

| 系统缩放 | 应用 XAML 缩放 | 会话代数 | 样本数 | 原始短时收据 |
| --- | ---: | ---: | ---: | --- |
| 100% | 1 | 1 → 1 | 74 → 82 | [初始](evidence/5a308a1-win11-ui-load/dpi-heartbeat-100.json) |
| 125% | 1.25 | 1 → 1 | 404 → 416 | [切换后](evidence/5a308a1-win11-ui-load/dpi-heartbeat-125.json) |
| 恢复 100% | 1 | 1 → 1 | 628 → 644 | [恢复后](evidence/5a308a1-win11-ui-load/dpi-heartbeat-restored.json) |

三份收据均绑定 x64 PID 11148，`Result=DIAGNOSTIC`、`Qualification=DURATION_BELOW_30_MINUTES`，各请求只有 2–4 秒。这组记录证明实际系统缩放切换后应用继续响应、模拟采集未重建会话；它不作为另一轮 30 分钟资格或全部页面的 DPI 视觉矩阵。前述 30 分钟资格仍仅属于 PID 3184 的 100% 缩放运行。

负载只使用公开的托管内存模拟器，没有连接 PLC 或执行 HSL。全应用英文、完整主题及高对比度矩阵、厂商协议和现场验收仍需完成；P0 分发门禁和目标书其他停止条件仍开放。通讯页释放结果另见下节。

## 英文界面与通讯页释放复查

同一 `5a308a1` 包发布版以独立数据目录和 `DFUI_DEMO_ACCEPTANCE_LANGUAGE=en-US` 启动 x64 PID 5712。通过实际英文登录界面进入通讯页，明确点击 Connect。[英文通讯页实窗](evidence/5a308a1-win11-ui-load/en-communication.png)显示英文导航、页面标题、按钮、状态及写入边界；但[英文设置页实窗](evidence/5a308a1-win11-ui-load/en-settings-mixed.png)仍显示中文“应用设置”“外观与主题”等。登录品牌标题和总览页也观察到中文。因此**同版全应用英文验收失败**；不能以通讯页英文代替整体通过。

连接后在通讯页发出[页面基线请求](evidence/5a308a1-win11-ui-load/en-lifetime-baseline.json)，记录 `ProcessId=5712`、64 个样本、会话代数 1，页面刷新计时器运行。随后实际点击导航进入设置页，再发出[离页收据](evidence/5a308a1-win11-ui-load/en-lifetime-detached.json)：`Result=PASS`，原页面触发 `Unloaded`、计时器停止、弱引用被回收；后台样本 64→168，代数仍为 1，导航堆栈无旧页。重新进入通讯页后模拟连接仍运行，最后通过界面断开并关闭该进程。此项只证明该发布版通讯页离开时的 UI 资源释放与后台继续采集；强制 GC 在离页后执行，未混入前述 30 分钟心跳。

## 系统高对比度抽查

另起同版中文实例 PID 11852，Win11 设置的“对比度主题”初始为[无](evidence/5a308a1-win11-ui-load/contrast-none.png)，通过设置界面选“夜空”并应用；[系统设置实窗](evidence/5a308a1-win11-ui-load/contrast-night-sky.png)显示选中夜空。[Demo 总览页](evidence/5a308a1-win11-ui-load/contrast-demo-overview.png)与[设置页](evidence/5a308a1-win11-ui-load/contrast-demo-settings.png)在该主题下可见，标题、导航、按钮与卡片边界未在截图中丢失。设置页选择 Mica 后，[应用实窗](evidence/5a308a1-win11-ui-load/contrast-demo-mica-fallback.png)显示“高对比度已开启，暂用默认背景”，而选择器保留 Mica，明确区分用户偏好与当时生效的背景。

测试后在 Demo 设置页将背景偏好改回默认，再在 Win11 设置中将对比度主题改回[无](evidence/5a308a1-win11-ui-load/contrast-restored-none.png)；[Demo 恢复实窗](evidence/5a308a1-win11-ui-load/contrast-demo-restored.png)显示浅色默认背景。测试进程经标题栏正常关闭。该抽查覆盖夜空主题下的总览与设置、Mica 的高对比度回退和恢复，不覆盖所有页面、其余系统对比度主题或新源码提交的视觉验收。
