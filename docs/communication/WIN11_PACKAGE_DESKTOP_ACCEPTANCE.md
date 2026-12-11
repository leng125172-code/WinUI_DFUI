# Win11 x64 真实包 Demo 通讯页交互与 30 分钟心跳

日期：2026-12-11。状态：**单设备模拟通讯页的 30 分钟 UI Dispatcher、双语通讯路径与离页对象释放子项通过；P5 桌面矩阵和通讯集成均未完成**。原始进程报告保存在 [心跳 JSON](evidence/2026-12-11-win11-demo-heartbeat-30m.json)，SHA256 为 `6f09d6fef69b3f307eb60401d25fde9b01d0f5762c9c8846e98ac34bb567f60b`。

## 构建与运行身份

- Win11 x64 来宾为 Windows `10.0.26300.0`，.NET SDK `10.0.404`。源码为已提交的公开 `dfaacc8c270020d81bb0a7ee098785d4351ba797` 归档；它与当前功能提交 `331b6fd65c76beee221d38d0f6732d82e21c5ce6` 在 `src/`、`tests/`、`tools/` 下没有代码差异。归档只包含公开源码。
- 稳定的 2.2.0 候选包来自公开 main `58f90e0` 的 Windows CI，通讯预览和桥接包来自 `dfaacc8` 的 Windows CI；12 个 nupkg 逐一与报告 SHA256 对应。来宾收到的固定 feed ZIP SHA256 为 `300ccd1fcc35f764946fba7f5d9213922fc159fc1a93cd6b163c9db043334fac`。本轮使用本地映射 feed 安装 `WinUI.DFUI.*`，外部依赖从来宾已有的 NuGet 缓存还原。
- `DfuiFromPackage=true`、`DfuiDemoCommunication=true`、`DfuiDemoAcceptance=true`、`Platform=x64`、`UseAppHost=true` 发布成功，构建 0 警告/0 错误。还原资产中九个 DFUI 包均为 `package`，与固定 feed 的 SHA512 对应，`projectReferences` 为空；这是真实包 Demo 运行，不是项目引用运行。保留 Windows App SDK 的框架依赖，使用本机已安装运行时。
- 同样的包图若 `UseAppHost=false`，发布物没有 Demo EXE，以 `dotnet WinUI.DFUI.Demo.dll` 启动时实测无法解析 `ms-appx:///WinUI.DFUI.Core/Hosting/WindowTheme.xaml`。重新发布带 apphost EXE 后，同一组包在实际桌面启动成功。该失败记录保留，不把单独 DLL 的发布成功等同于桌面可运行。

## 实际交互与测量

以交互登录会话中的 `WinUI.DFUI.Demo.exe` 进程 `11228` 为对象，UI Automation 实际点击演示身份登录、导航到设备接入、点击“连接”。初始未连接变成“已连接（模拟）”，连接世代为 1，断开按钮可用。测量期间实际进入设置并切到深色，返回通讯页仍连接；随后进入设备页，再切回浅色并返回，连接仍在、同一进程未退出。操作没有接触现场设备或进行写入。

| 指标 | 原始报告 |
| --- | ---: |
| 请求 / 实际生产时长 | 1800 s / 1800.0156607 s |
| 计划 / 观察到的 50 ms tick | 36000 / 35993（漏 7） |
| 跳过待处理 / 已投递 / 已执行 | 19 / 35974 / 35974；回调排空 |
| UI 队列延迟 p99 / 最大 | 5.2949 ms / 243.8322 ms |
| 连接世代 | 1 → 1 |
| 通讯样本数 | 162 → 7200 |
| 结束时主题 / XAML 缩放 / UI 语言 | Light / 1 / zh-CN |

报告结果为 `PASS`，资格标记为 `30_MINUTE_UI_DISPATCHER`；本轮 p99 小于 100 ms、最大值小于 500 ms。30 分钟期间负载是 Demo 可选的单设备托管内存模拟，不是规定的 20 设备×100 点、10 Hz 前台刷新，也不是 hsll 厂商内核、物理串口、真实设备或授权写入。

计时结束后，在同一 Win11 交互会话中操作系统设置的真实控件：选择显示缩放 `100% → 125% → 100%`，Demo 窗口的 `GetDpiForWindow` 实测 `96 → 120 → 96`，125% 时通讯页仍显示已连接（模拟）；[原始 DPI 收据](evidence/2026-12-11-win11-dpi-100-125-100.json) SHA256 `dc6af038b313a79a5e8436778bf0f026d9bb3fe0f98b8932618f459302701d1c`。随后选择系统对比度主题 `无 → 夜空 → 无`，Windows `AccessibilitySettings.HighContrast` 实测 `false → true → false`，开启期间通讯页仍显示已连接（模拟）；[原始对比度收据](evidence/2026-12-11-win11-contrast-none-night-none.json) SHA256 `07e979f09a02e98ae02cac7760107e635181c30b6711e80262ff9f4e33ec2fb4`。两项均已恢复原设置。这些读数证实本次实际切换及存活状态，尚不证明高对比度每个控件的视觉、键盘与无障碍矩阵。

英文 Demo 通讯页已在同一 Win11 交互会话用独立验收实例实测，但结果为 **失败**：[原始混合语言收据](evidence/2026-12-11-win11-english-mixed-locale.json) SHA256 `1c509683a3176231e8d1ed89d6327abff904e92ea6238c89491857d4df9f4f70` 记录进程 `12272`，英文登录按钮为 `Sign in`，进入通讯页后的导航、页标题和连接按钮仍分别是中文“设备接入”“可选设备接入”“连接”。这证明控件资源响应了英文语言设置，但 Demo 自有文案尚未完成本地化；不能将英文界面记为通过。验收语言覆盖只在 `DfuiDemoAcceptance=true` 的构建中通过 `DFUI_DEMO_ACCEPTANCE_LANGUAGE=en-US` 启用，普通 Demo 没有该环境变量路径。

## 双语通讯路径修正与复验

公开功能提交 `3a263bb` 将工作台壳和通讯页的自有文案接入 Demo 双语资源；不改变控件库的旧 PublicAPI。Win11 x64 从已核对的包源以 `DfuiFromPackage=true`、`DfuiDemoCommunication=true`、`DfuiDemoAcceptance=true`、`UseAppHost=true` 重新发布。传入来宾的九份修改文件 ZIP SHA256 为 `67a91a2a50b82b4c5c339c68f5aa188d77050276d89fc7ed22672ede7c887fd4`，已逐文件与提交内容复核一致；[构建原始结果](evidence/2026-12-11-win11-localized-demo-build.json) SHA256 `37baba8522ecb71e53f12c26b9f429a7d39d2b30c654984b422a83d41615ae24`。实际还原图的[脱敏摘要](evidence/2026-12-11-win11-localized-demo-assets.json) SHA256 `93c92ef1f29bd27e1b85b9acf5635595a4a428dbf8dc6bc596cbea267488a69f`：九个 DFUI 依赖全为 `package`，`projectReferences` 为空。

- [英文实窗 UI Automation 原始结果](evidence/2026-12-11-win11-english-communication-path.json) SHA256 `64b6e34d9290a845aa02ac35387f277a5c930b80b611ff9f400dac22242fb7f3`：独立进程 `7576`，登录 `Sign in`，通讯导航 `Device connection`，页标题 `Optional device connection`，按钮 `Connect`，点击后 `Connected (simulation)`，本次通讯路径 `PASS_COMMUNICATION_PATH`。实际可见 UIA 名称中还出现演示用户姓名“李明”和系统滚动条的“垂直”；前者是专有姓名，后者是来宾系统控件的语言，不将这份结果扩大为整个 Demo 的英文界面验收。
- [中文实窗 UI Automation 原始结果](evidence/2026-12-11-win11-chinese-communication-path.json) SHA256 `12188aea7c1331457fb17ac176843a2062453a3f038430ade9bbd38c67c3e685`：同一发布物的独立进程 `3144`，登录、导航、页标题和连接按钮均为中文；实际点击连接、断开、再次连接和重连，状态依次为“已连接（模拟）→未连接→已连接（模拟）→已连接（模拟）”，本次路径 `PASS_COMMUNICATION_PATH`。
- [英文进程的实际切页往返结果](evidence/2026-12-11-win11-communication-page-roundtrip.json) SHA256 `2d084f5dc528ab68912bcf1a1be3e24acb319b61d0a3393e7c80246e474cba04`：从通讯页切到设置页 4 秒后返回，原通讯页不再可见；样本计数 `1404 → 1424`，仍显示模拟连接，Supervisor 世代保持 1。本项证明该次离页期间应用级采集继续进行；它未测量旧页面对象是否被 GC 回收，也不能单凭 UIA 证明刷新计时器已停止。
- [本轮自有 Demo 窗口正常关闭记录](evidence/2026-12-11-win11-owned-demo-close.json) SHA256 `803e5463a106b3d9f16e35bd91e7f2ddc2133a4e2b5e83639a0ada6b335d3a71`：以 UI Automation 的 `WindowPattern.Close` 分别关闭四个精确 PID 的验收实例，全部在约 0.6 秒内退出；随后来宾不再有 `WinUI.DFUI.Demo` 进程。进程退出证明应用未残留为活动 Demo，但没有单独证明底层厂商资源或页面对象的释放，因为本轮仅是托管内存模拟。

以上为独立 Demo 模拟配置的中英交互子路径。其他 Demo 页面、整套控件的可见/键盘/屏幕阅读器矩阵、真实协议与现场设备、20×100 前台负载仍需各自验收。该路径的远端 x64/原生 ARM64 CI 需以 `3a263bb` 的完成结果单独核对。

## 通讯页对象释放与后台采集

在同一 Win11 x64 交互会话，验收构建从上述真实 NuGet 包图重新严格发布（0 警告/0 错误、`--no-restore` 沿用已核对的还原资产；本轮不声称全新还原）。[构建结果](evidence/2026-12-11-win11-communication-page-release-build.json) SHA256 `f85e29d8adbf072849ee6e33d9dc74354a8a826fc6de73559399bcf0bb23c773` 逐项记录五个改动源码文件与本地工作树相同的 SHA256，运行 DLL SHA256 `74d8e2e5aa55f151b97c4ca91eaf26ee5505a30eff0b1bebe345cd79114b753c`。Demo 通讯页改为瞬态注册，卸载时停止计时器并解除 Tick 订阅；Host 仍由应用级服务持有。仓库中的四份收据仅将来宾原始 JSON 的 BOM/CRLF 规范化为 UTF-8/LF，字段和值未修改；来宾保留原字节。

首轮弱引用探针把 `TryGetTarget` 放在每次强制 GC 之前，实际堆转储仍见旧页对象，但 `gcroot` 返回 0 个根引用。修正探针为先完成 GC、最后检查一次弱引用；此诊断转储只留在来宾本地，不上传仓库。验收控制器还将 UI 自动化切页与回收请求拆到两个进程，避免控制器本身持有旧页面代理。失败轮次保留在隔离的来宾诊断目录，均未记通过。

最终以真实 UI Automation 点击进入通讯页并连接，单次切到设置页；[切页阶段收据](evidence/2026-12-11-win11-communication-page-release-phase1.json) SHA256 `7364cd9c3b8b44b5e5e5f9a2c04112495b347873954b5e4d55f7ad0aac75b591` 记录进程 `4076`、同一发布 DLL、基线样本 310、世代 1、计时器运行和设置页确已显示。控制器退出后，[应用内离页收据](evidence/2026-12-11-win11-communication-page-release.json) SHA256 `8f0d01461696bc5a07b14378e2373ea70717b6015c5b569e587c95d7b4c6a2fc` 返回 `PASS`：旧页发生 `Unloaded`、计时器已停止、旧页弱引用在 GC 后失效；导航历史栈 0、旧页不在导航表；同一连接世代 1 的后台样本 `310 → 408`。此证据属于单设备托管内存演示，不证明厂商会话或 20×100 前台负载。该实例随后经 UI Automation 正常关闭，[收据](evidence/2026-12-11-win11-communication-page-release-close.json) SHA256 `deb6cde2de5ef0f04a479096c430e87374469adba982ce80b9d4b4e15881dc49`，进程 4076 在 570 ms 内退出；来宾未留 Demo 进程。

125% 与高对比度的完整窗口截图/视觉矩阵仍待执行；上述 DPI 与对比度系统设置切换已恢复。Linux x64 8 小时自主模拟仍在独立运行，尚不能计为通过；合法授权下 ≥26 小时长稳未开始。

P0 权利/SDK/授权、全部协议运行支持、生产包、完整 Win11 矩阵、原生 ARM64 厂商运行和最终双仓 main 收口继续按[目标书](../WinUI.DFUI-communication-integration-goal.md)验收。
