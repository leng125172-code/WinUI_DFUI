# Win11 x64 · #734 中文负载与趋势 / Chinese UI load and trend checks

**首轮失败，第二轮通过。** 两轮分别运行 30 分钟，均使用内存模拟器。首轮检测到应用锁定，最大派发延迟超过 500 ms。第二轮另起进程，两轮各自的 52 项判定与同版验证器复算结果逐字节一致。

**The first run failed. The second passed.** Each run used the in-memory simulator for 30 minutes. The first observed an application lock and exceeded the 500 ms dispatch limit. The second used a new process. Replaying the matching verifier reproduced both 52-check records byte for byte.

CI #734 · `52638051966` · `8358d3a207f9fe03fd87bd982d4a93fd58199bf6`

DFUI 2.2.0 · Communication `0.0.0-sdkpreview.g8358d3a207f9.n276e077e` · [核对索引 / Evidence index](WIN11_835_LOAD_TRENDS.json)

## 中文 Demo / Chinese Demo

Win11 x64，中文，浅色，100% 缩放。模拟 20 台设备，每台 100 点，轮询周期 100 ms。界面心跳间隔 50 ms，每轮计划 36,000 次。第二轮中途存档的 96 个文件全部与中文最终存档一致，只计一次。

Windows 11 x64, Chinese UI, light theme, 100% scale. The simulator polled 100 points on each of 20 devices every 100 ms. A 50 ms heartbeat gave 36,000 scheduled ticks per run. All 96 files from the second checkpoint matched the final Chinese archive. They represent one run.

| 指标 / Metric | 首轮 / First | 第二轮 / Second |
| --- | ---: | ---: |
| 通过项 / Checks passed | 47/52 | 52/52 |
| 应用锁定 / Application lock | 是 / Yes | 否 / No |
| 心跳 P99 与最大延迟 / P99 and max delay (ms) | 49.8242 / 6,589.1903 | 60.4170 / 326.2233 |
| 漏拍 / Missing ticks | 105 | 70 |
| 回调待处理时跳过 / Skipped while pending | 430 | 847 |
| 已投递且执行 / Posted and executed | 35,465 (98.51%) | 35,083 (97.45%) |
| 最低采集频率 / Minimum read rate (Hz) | 9.9734 | 9.9850 |
| 订阅交付样本 / Samples delivered | 35,903,900 | 35,945,900 |
| 已合并、丢弃、期末积压 / Coalesced, dropped, buffered at end | 100, 0, 0 | 100, 0, 0 |
| 界面刷新次数 / UI refreshes | 15,732 | 15,430 |
| 模拟负载停机 / Load stop (ms) | 8.3372 | 8.8651 |

两轮均已排空投递回调并释放模拟负载，Demo 退出码均为 0。首轮未通过项为应用与心跳总判定、最大延迟，以及两项应用锁定检查。第二轮 39 个编号 UIA 观察点的交付计数持续上升。上述测试未调用 HSL，未接入现场。

Both processes drained all posted callbacks, released the simulated workload and exited with code 0. The first missed the application and heartbeat verdicts, maximum delay and both lock checks. Delivered counts increased across 39 numbered UI Automation observations in the second run. Neither load exercised HSL or field equipment.

## 窗口、页面与趋势 / Window, page lifetime and trends

- 第二轮离开通讯页后，旧页已卸载并回收，刷新定时器已停。同一代连接的采样记录由 48 增至 7,390。设备状态页另做深浅主题离页与返回，验证缓存页和模型复用。
- After navigation in the second run, the old communication page unloaded, its timer stopped and the page was collected. Samples advanced from 48 to 7,390 in the same generation. Separate dark and light theme checks verified reuse of the cached station page and model.
- 真实窗口 DPI 从 96 切换到 120，窄窗客户区为 673 px，约 538.4 DIP。观察了深色、浅色、云母、亚克力和高对比度。回到 96 DPI 后，记录的八个系统字段与初始值一致。模拟参数已读回点数 2，界面标为只读，保存按钮禁用。
- Window DPI changed from 96 to 120. The narrow client measured 673 px, about 538.4 DIP. Captures covered dark and light themes, Mica, Acrylic and high contrast. All eight recorded system fields matched the baseline after returning to 96 DPI. The simulated point count was 2, marked read-only with Save disabled.
- 浅色和高对比度均可见模拟温度曲线，源数据为 1,200 点。高对比度截图显示绘制 120 点，同名 UIA 树为 180 点，两者不能视为同一帧的计数。
- Simulated temperature curves were visible in light and high-contrast views with 1,200 source points. The high-contrast image showed 120 plotted points and its UIA tree reported 180. They do not establish a single frame’s point count.

两次独立 PackageSmoke 趋势测试在 100% 和 125% 下各通过 22 项，均关闭高对比度，含中英文标签检查。每次 10,000 个样本，初始生成 3 个列表容器，核对 6 个进程模块，退出码 0。关闭分别耗时 693 与 1,017 ms。高对比度只在 Demo 中观察。

Two separate PackageSmoke trend runs at 100% and 125% passed 22 checks each, including Chinese and English labels. Both ran with high contrast off. Each started with three realized list containers for 10,000 samples, matched six modules and exited with code 0. Closing took 693 and 1,017 ms respectively. High contrast was observed only in Demo.

## 包来源 / Package provenance

核对 319 个源码文件、12 个 CI 原始包，以及 Demo、Gallery、PackageSmoke 的 66、66、61 项还原记录。60 个外部包按归档摘要比对，未另取包原件。Demo 和 Gallery 各 8 个库 DLL、PackageSmoke 的 4 个库 DLL 均与包内摘要一致。Win11 重发的 Demo 和 Gallery 应用 EXE、DLL 与 CI 启动文件摘要不同。进程按本次 Win11 发布清单核对，两轮 Demo 连接后各匹配 10 个模块。此处仅核对 Gallery 发布清单。

The review matched 319 source files, 12 CI package archives and 66, 66 and 61 restore entries for Demo, Gallery and PackageSmoke. The 60 external packages were checked against recorded digests only. All eight DFUI library DLLs in each of Demo and Gallery and all four in PackageSmoke matched their packages. The Windows republished Demo and Gallery application EXEs and DLLs differ from CI startup hashes. Process checks used the Windows manifests. Both connected Demo processes matched ten modules each. Gallery coverage here is limited to its publish evidence.
