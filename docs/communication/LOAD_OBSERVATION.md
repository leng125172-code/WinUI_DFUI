# 独立通讯包的软件模拟资源观测

本入口验证自主 Runtime/Simulator 的真实时间运行和收尾，不运行 HSL、网络、串口或现场设备。正式通讯包、WinUI 心跳、厂商授权跨 24 小时测试和完整 P5 均不因此通过。四个生产工程仍 `IsPackable=false`，原框架 PublicAPI 不变。

## 2026-12-29 冻结包

[ba5a542 的 8 小时记录](SOFTWARE_LOAD_BA5A542_20261229.md)通过两次独立核对。28,800 个操作编号各有一条确认，预热后工作集增长 2.29%，线程和文件描述符中位数持平。原始负载不含后续的订阅批量投递变更。

## 负载和证据

- 20 个内存设备，各 100 个 Int64 点，Host 以 100 ms 为读开始到下一次读开始的目标周期，名义约 20,000 点/秒；实际调用超出周期时不并发或补发读取。报告逐设备实际读取 Hz，不把名义 10 Hz 写成精确实测 10 Hz。2026-12-11 以前已冻结的运行仍保留当时“读后再等 100 ms”的源码语义，不能被新源码追认。
- 每设备两个 Latest 订阅：分别每 100 ms / 500 ms 读取；另一个 FIFO 容量 50、故意不读，以验证 DropOldest 溢出。共 60 个订阅，正常停止时尚未读取的数据也计入 Dropped。逐项核对 `Offered = Delivered + Coalesced + Dropped + Buffered`。
- 全 Host 每秒一条模拟写，轮流选设备；不代表每设备每秒一条。逐条等待 ACK，再顺序刷入 `command-receipts.jsonl`；核对接受/ACK/实际回执条数和唯一 OperationId。不将 ACK 当 Applied，也不把此观测文件冒充 DFUI 审计持久化层的验收。
- `resources.jsonl` 保存进程 WorkingSet、PrivateBytes、ManagedBytes、线程、Windows 句柄或 Linux FD、订阅/缓存、IO/命令预算和逐设备采集状态；短测每秒，长测每 30 秒采样。新运行同时被动记录 .NET GC 的堆大小、碎片、已提交字节和各代收集次数；Linux 额外读取 `/proc/self/smaps_rollup` 的驻留、私有/共享及匿名页分类。诊断字段不参与通过判定，不调用强制 GC；历史运行没有这些字段，不能补写。`progress.json` 是进度，不是最终通过报告。
- 不保留全部原始点值、不强制 GC；内存只保留最多 4096 个数值资源行。两个 JSONL 文件分别限制 64 MiB，写入顺序等待，无无界观测队列。报告目录至少需要 256 MiB 空间。磁盘/写入失败会使测试失败。
- 先停止负载生产并等待已接受命令及回执，再计量真实 `Host.StopAsync`（≤10 秒）。另报 `TrafficDrainMilliseconds` 和 `HostTeardownMilliseconds`，不隐藏 Stop 之前的等待。最后 Dispose 并验证模拟会话、在途 IO、等待、命令、租约、流和订阅实际归零。

## 运行方式

短测由真实包消费者工具完成，默认不运行负载；CI 两个原生平台各运行 5 秒：

```bash
python3 tools/Verify-CommunicationPackages.py --platform x64 --load-seconds 15 --output artifacts/communication-load-example
```

该入口会 fresh 严格构建、打四个自主本地验证 NuGet 包，并在隔离缓存中仅通过 PackageReference 还原、发布、实际加载。短测额外比对 JSONL 实际回执/资源行，拒绝不匹配计数、错误架构、未释放资源或假称八小时通过。每次使用新目录。

通过短测的同一发布目录可启动真实时钟八小时观测：

```bash
dotnet artifacts/communication-load-example/publish/CommunicationPackageConsumer.dll load x64 28800 artifacts/communication-load-8h-example
```

长测须保存对应包报告、来源提交/dirty 标记、包摘要、发布 DLL 摘要、进程 PID/开始时间和标准输出；不能将不同源码或上次结果拼成同一次报告。创建观测目录中的 `stop.request` 可让它正常收尾，报告仍为未完成/FAIL，不会补算剩余时长。仅杀外层进程不算实际释放通过。

## 八小时判定口径

按完整计划第 8.3 节：**总运行 8 小时，首小时预热，稳定窗口约 7 小时**。`ActualSeconds`、`WarmupSeconds` 和 `StableObservationSeconds` 均保留。短测、提前结束、故障或不足 8 小时均标 `NOT_RUN_DURATION_BELOW_8H_OR_INCOMPLETE`。

稳定期首尾各 10 个采样（约 5 分钟）分别取中位数。WorkingSet 的尾/首增长须 ≤20%，线程及句柄/FD 尾部中位数不能增加；订阅持续固定 60 且有界。PrivateBytes 和 ManagedBytes 保存原始值，**不声称其已按 WorkingSet 的 20% 阈值判定**。报告保留首尾资源、稳定期首尾采样、峰值和半小时 WorkingSet 中位数。

持续增长另用半小时中位数序列检查：出现连续 6 档严格递增（约 3 小时）即不自动通过；采样最大间隔 >61 秒也不自动通过。此为可复核的自动初筛，需结合原始趋势复核，不以均值掩盖增长。`Result=PASS` 仅表明负载完整运行和真实收尾；长稳必须另看 `EightHourResourceQualification`，失败项保留 `FAIL_OR_REQUIRES_REVIEW`。

完整运行自行结束后，使用 `tools/Verify-CommunicationLongLoad.py` 对启动收据、真实包报告及发布 DLL 摘要、终态、逐条 ACK、资源原始行和稳定窗口重新计算。传入本轮 `--output`、`--package-report`、`--consumer-dll`、40 位 `--source-commit` 和 `--architecture x64`；可指定新的 `--evidence` 路径保存核验结果。核验器拒绝时保留原始报告和失败原因，不修改采样窗口或判据。它已在历史 `86b63f0` 合格原始数据上接受，并在历史资源不合格数据被改写成 `PASS` 的负例中拒绝；各轮终态与核验结论见下文。此工具只接受自主软件模拟的八小时资源门，不能签发 HSL、现场、Win11 或 26 小时授权长稳验收。

[双Host重复创建/销毁](LIFECYCLE_CYCLES.md)已有独立真实包入口，包含UntilAbort软件故障和逐轮释放。它与Win11 30分钟UI心跳、协议/现场不响应设备及厂商 ≥26小时合法授权长稳均单列，不能用这个纯内存八小时过程替代。

## 本批实际验证

Linux x64 候选 15 秒：408 项合同测试通过，20 设备/2000 点/60 订阅，15 条写入均有 ACK 和实际文件回执；Host Stop 约 17.3 ms，实际资源归零。该轮来自未提交候选，未算八小时通过。之后的最终同提交包复验/远端结果独立记录在执行进度中。

前一提交 `b110a77` 的 CI [48029470490](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/48029470490) 因夹具时序断言失败：发生 AbortFailed 时健康 Required 可以合法地先停止并归还租约，旧测试仍期望两个租约。现用 Required 的真实 StopGate 保留该租约，继续验证 Optional 原 Open 返回前不能释放其 scope/lease，之后整个 Host 仍失败并清理。生产语义未修改，原失败日志保留；不把该次尚未执行的包消费或跳过的 ARM64 算通过。

## Win11 前台负载首轮失败与节奏修正候选（2026-12-11）

在 Win11 x64 的真实包 Demo 验收构建中新增可见的 20 设备×100 点、100 ms 名义轮询、最多 10 Hz 批量 UI 读数和同进程 50 ms Dispatcher 心跳入口；仍只用托管内存模拟，不接现场。验收构建从旧通讯预览包消费，[构建记录](evidence/2026-12-11-win11-ui-load-build-before-cadence.json) SHA256 `f5dffefeace08b87f99720caea3ee8db4f8fc91411d4b6ff2a582a35c0fdbc04`。15 秒短测中实际 UI 自动化找到可见的批量读数控件，[控制器收据](evidence/2026-12-11-win11-ui-load-ui-before-cadence.json) SHA256 `c897d38a9e1e995804ac15d4db1ef5551dbf40dc735b57930c0f8885029fbe37`，但读频率不足，明确失败。

[60 秒应用内原始报告](evidence/2026-12-11-win11-ui-load-60-before-cadence.json) SHA256 `c9cf4dc730d528afccd0b2edcb1d66415bc45499d77d0149da1cd5258a6f5fa6` 仍为 `FAIL`：20 台设备各 100 点均实际到达，60 次模拟命令均 ACK，535 次 UI 批量刷新，Host Stop 2.0944 ms 且受管资源归零；最低设备读频率 8.9316 Hz，低于探针 9 Hz 线。检查生产轮询循环发现它在每次读取完成后又等待完整 100 ms；约 11 ms 的调用与发布开销叠加到名义周期。现将剩余等待计算为“100 ms 减本次真实读取及发布耗时”，读超周期时不重叠读；手动时钟合同新增 40 ms 读取后只等 60 ms 的实测用例。本地 409/409 通过，当前源码的新包、Win11 60 秒/30 分钟复验和双架构 CI 仍待完成，旧包失败不得改标通过。

先前自主 8 小时软件模拟仍由冻结的旧源码和旧发布物运行；即使它通过，也不覆盖本次轮询节奏修改后的 8 小时门槛。合法授权下 ≥26 小时厂商长稳及完整 P5 继续单列。

### 读开始节奏包的真实 Win11 复验

`0cf46462a464a1bcc60e44b35ca724c9beb6feba` 的四个自主预览包在 Linux x64 完成严格构建、409 项合同、实际 NuGet 消费、15 秒短负载和生命周期门禁；同版本可选 DFUI 桥接在 Win11 x64 本地构建封包，Demo 经同版本五包重新还原并发布。构建收据 [JSON](evidence/2026-12-11-win11-ui-load-build-readstart-cadence.json) SHA256 `306f6a784a258cce1ecf5de67acda67a86d85efd268ed7a4fd737f77fa97d57b`。这是受控 SDK 预览，不是正式通讯包或厂商二进制发布。

Win11 实际窗口的 [60 秒应用内报告](evidence/2026-12-11-win11-ui-load-60-readstart-cadence.json) SHA256 `50ba6095ac0b395e0e465884b94fdae6a06371f10ef651ed0a50425bc6c2cb4c` 和 [UI 自动化收据](evidence/2026-12-11-win11-ui-load-ui-readstart-cadence.json) SHA256 `12af947bcd1ff0e0936932bb0f0dc18c19b8752af5d6a9b86f054f2c425303a0` 均明确 `FAIL`：20×100 点、60/60 模拟命令 ACK、535 次可见 UI 批量刷新、同进程 1200/1200 心跳、Host Stop 24.4186 ms 及受管资源释放均实测，但最低读频率 8.9643 Hz，仍未到 9 Hz。来宾机补测请求 90 ms 的 100 次 .NET 延时平均约 96.99 ms，说明每次重新起算的延时误差会累积；这项单独诊断不是产品验收。

下一候选改用随 `TimeProvider` 注入的固定周期计时器：慢读取或排队写入期间的 tick 合并，同一设备仍只允许一条读取在途。手动时钟和 409 项合同本地通过；需新包、新 Win11 60 秒及 30 分钟、同源码 x64/原生 ARM64 CI 才能判定效果。旧版和读开始版的两份失败报告均保留。

### 固定周期包的 Win11 复验与锁屏边界

`bb71ba7` 的四个自主预览 NuGet 包在 Linux x64 完成严格构建、409 项合同、真实包消费和短负载；同版本桥接包由 Win11 x64 构建，Demo 以五个同版本真实包还原发布。[构建收据](evidence/2026-12-11-win11-ui-load-build-periodic.json) SHA256 `81ad02dd6de0ba391a82143f43db6fbd17a40cf01599cb5900081063baf1d410`。公开提交 `00755ab` 只修正心跳报告中对同进程 20×100 负载的文字标签，不改变本轮生产包或负载计算。

实际窗口的 [60 秒应用内报告](evidence/2026-12-11-win11-ui-load-60-periodic.json) SHA256 `a9efa7aba70cab426de9fe8ab9dc630a8b34249f77ca9bfb514b619a098b3560` 与 [UI 自动化收据](evidence/2026-12-11-win11-ui-load-ui-periodic.json) SHA256 `634fa231a09803b20fc98316533ccf769adff75690acda3e4fa59822f55fc244` 保留 `DIAGNOSTIC`：20 台设备各 100 点、最低读频率 10.0134 Hz、60/60 模拟命令 ACK、535 次可见 UI 批量刷新、1200/1200 同进程心跳、p99 5.106 ms、Host Stop 23.0847 ms、受管资源归零。未达到 30 分钟时长，因此不能据此标为 P5 长时通过。心跳子报告旧版 `Workload` 字段误称没有 20×100 负载；同份外层报告及页面实际读数显示真实负载，文字错误已在后续 `00755ab` 修正，需新应用重测。

同进程 30 分钟运行已于 2026-12-11 13:41:19 UTC 启动，[请求收据](evidence/2026-12-11-win11-ui-load-1800-request-periodic.json)。约 15 分钟后，Win11 [中途窗口截图](evidence/2026-12-11-win11-ui-load-midpoint-periodic.png) 显示 Demo 的闲置锁定层覆盖通讯页；[UIA 收据](evidence/2026-12-11-win11-ui-load-midpoint-periodic.json) 仍能读取被覆盖的页面摘要，不能用 `IsOffscreen=false` 推断前台始终可交互。该轮可用于后台负载和停止指标观察，**不满足全程可交互的 30 分钟 UI 验收**。后续以真实窗口输入和定时截图复验，不修改产品的 15 分钟闲置锁定策略；复验报告必须与后续精确 Demo DLL 绑定。

[30 分钟应用内原始报告](evidence/2026-12-11-win11-ui-load-1800-periodic-locked.json) SHA256 `7b16b2734ebf29f6327c912a01a6a1e0e4e2826d39b0573a7208c69117b4fbea` 为 `PASS`：实际 1800.0179 秒、20 设备各 100 点、最低实际读频率 10.0005 Hz、1800/1800 模拟命令 ACK、16069 次 UI 批量刷新、36000/36000 Dispatcher 心跳、p99 6.0758 ms、最大 16.9056 ms、Host Stop 3.1652 ms、受管资源归零。其 [UIA 完成收据](evidence/2026-12-11-win11-ui-load-1800-ui-periodic-locked.json) SHA256 `3ebd6c7861fa1c3dd32bba7edaa9ef6b904e61e6284302f4dc51385e8adb5326` 也返回 `PASS_UI_LOAD`，但该检查器只检验底层控件存在和报告指标，未识别覆盖层，因此**不能用这个状态覆盖中途锁屏的反证**。自有 Demo 进程 10352 随后通过窗口关闭，[收据](evidence/2026-12-11-win11-ui-load-close-periodic-locked.json)记录约 592 ms 内退出。

`00755ab` 的 [P1 严格 CI](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/48796552328) 在 Windows x64 和原生 ARM64 均成功；同一提交的 [完整 Windows 包消费 CI](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/48796552446) x64 作业成功，其原生 ARM64 作业按默认工作流条件跳过。两条 CI 不包含本机 Win11 30 分钟交互，不能替代下面的实际桌面复验。

从该提交的两个修正后验收源码重新发布的 Win11 Demo 仍消费 `bb71ba7` 同版本五包；[新构建收据](evidence/2026-12-11-win11-ui-load-build-interactive.json) SHA256 `2bc7e55b6ce86faec3e3109b2324782447d235bd7cddc42a3b5e97e5f5259503`。新进程的 [60 秒原始报告](evidence/2026-12-11-win11-ui-load-60-interactive.json) SHA256 `7ab05605e8a415550c8558e51c4c67e8742284d7aaa38f452a7dbb58421cc736` 为 `DIAGNOSTIC`，最低实际读频率 10.0071 Hz，心跳内层 `Workload` 已正确说明 20×100 同进程负载；[UIA 收据](evidence/2026-12-11-win11-ui-load-ui-interactive.json) SHA256 `594ed7485e4ddf3109e9a410f25c6a37f82e0b76cfebb8cd8be55829361433f6` 找到真实读数控件。该进程于 14:15:38 UTC 请求 1800 秒复验，并在实际窗口每约 4 分钟产生鼠标输入及截图；复验结束前不能判定全程交互通过。

复验的 [启动收据](evidence/2026-12-11-win11-ui-load-1800-request-interactive.json) SHA256 `345fcd46d87a435610336b47d0e8627e9a1c39af26d3efedd76d24264bf075c6` 绑定进程 760 与 Demo DLL SHA256 `8c535a313749b1a7ae50ddc0d4258b76a7bac9a31b5f747ecae6c115a5ea18c5`。[截至第 28 分钟的监控原件](evidence/2026-12-11-win11-ui-load-interactive-through-28m.json) SHA256 `ca8391a5b46a7cbb1b42c638e09043825d830a7e3446c2b1622045d957899fa5` 保存 0/4/8/12/16/20/24/28 分钟的真实窗口输入、前台状态、锁定控件状态、逐设备累计读数和截图摘要；上述各点前台均为 Demo、未出现登录控件、读数增长。[第 0 分钟](evidence/2026-12-11-win11-ui-load-interactive-minute-00.png)、[第 16 分钟](evidence/2026-12-11-win11-ui-load-interactive-minute-16.png)及[第 24 分钟](evidence/2026-12-11-win11-ui-load-interactive-minute-24.png)截图已实际目检，页面均无遮盖。

在预定第 30 分钟附近（约 14:45:40 UTC），Win11 来宾同时失去 SSH 连通与 VMware Tools 心跳；虚拟机宿主进程仍在，地址的 DHCP 租约未变化。第 30 分钟截图、应用原始终态报告及正常停止记录尚未取得，**本次交互复验状态为未完成/待恢复取证，不能据前 28 分钟或上一轮锁屏的 `PASS` 推断通过**。已保留来宾原磁盘与进程，未强制关闭或重启；待恢复后先读取原始终态和监控结果，再决定复测或故障调查。

## `331b6fd` 八小时软件负载终态（2026-12-11）

由精确提交 `331b6fd65c76beee221d38d0f6732d82e21c5ce6` 的真实预览包独立 Console 消费者，在 Linux x64 上从 09:26:10 至 17:26:10 UTC 自行运行 28800.039375 秒，未提前停止；原 PID 1175571 已退出，`process.log` 报 `PASS_COMMUNICATION_LOAD_PROBE`。这是**固定周期修复 `bb71ba7` 之前**的读后等待轮询源码；20 台设备的实际读取频率为 9.9428～9.9439 Hz，不能冒充新源码的 10 Hz 节奏验收。

[原始证据包](evidence/2026-12-11-software-load-331b6fd-8h.tar.gz) SHA256 `2081fba0a5be2362390cd7a171070486598cb17d2fa550128e7f095c4798b80f`，包含启动收据、真实包报告、发布 DLL、完整 28800 条命令回执、959 行资源 JSONL、终态、进程输出和独立核验结果；九项归档条目已逐字节回比原件。终态报告 SHA256 `c2a4d84eb9c0c32d94cd4f5131e43cea6a7a70ffa0b401dbddcb746d4089b1c3`，由 `tools/Verify-CommunicationLongLoad.py` 对同轮包报告/DLL 摘要和原始数据重新计算，返回 `PASS_EIGHT_HOUR_SOFTWARE_ONLY_INDEPENDENT_AUDIT`。

28,800 条命令均有 ACK 和唯一回执；60 个订阅的计数平衡，Stop 32.2353 ms、流量排空 39.2616 ms、Host 拆除 79.7168 ms，最终 IO、命令、租约、会话、Scope、订阅与缓存归零。稳定期 WorkingSet 首尾中位数 104048640→91783168 字节，增长率 −11.79%；线程 21.5→20，FD 117→117，最大采样间隔 30.134 秒。半小时内存中位数曾从约 99.2 MiB 上行至 106.1 MiB，随后降至约 87 MiB；最长严格递增段为五档，未触及六档拒绝线。峰值约 106.5 MiB、35 线程、123 FD。按冻结的资源判据该**旧节奏的软件模拟子门通过**，中途上行趋势原样保留供复核。

当前固定周期 `bb71ba7` 的另一轮八小时进程仍需独立终态和审计；本轮也不覆盖 HSL 客户端、现场设备、Win11 UI、合法授权下 ≥26 小时或 P5 整体验收。

## `bb71ba7` 固定周期八小时软件负载：资源资格需复核（2026-12-11）

精确源码 `bb71ba77c636d8905dd0015342434bfceeeb053f` 的原进程 PID 1815214 自 13:46:58 至 21:46:58 UTC 自行跑满 28800.0332627 秒，未提前停止。20 台×100 点的读取频率各约 10.0000 Hz；28,800 条模拟命令均有唯一 ACK 回执，959 条资源记录的最大间隔 30.1044 秒。Stop 34.4925 ms，最终 IO、命令容量、订阅缓存、租约和会话/Scope 所有权均归零。进程输出为 `PASS_COMMUNICATION_LOAD_PROBE`，终态 `Result=PASS` 仅表示负载完成与收尾。

**八小时资源子门没有通过。** 终态 `EightHourResourceQualification=FAIL_OR_REQUIRES_REVIEW`，独立的 `Verify-CommunicationLongLoad.py` 拒绝签发资格（退出码 1）。稳定期首尾 WorkingSet 中位数增长率为 −26.46%，线程/FD 尾部没有超限，但第 7～12 个半小时档的 WorkingSet 中位数连续六档严格上升：72,781,824 → 73,637,888 → 76,500,992 → 76,857,344 → 77,707,264 → 77,934,592 字节；第 13 档回落至 76,533,760 字节。同段 PrivateBytes 大致保持在 273～275 MB，ManagedBytes 中位数在约 8.9～9.7 MB 间波动。这些反向证据可供分析，**不更改“连续 6 档上升即不自动通过”的判据，也不把本轮改标为长稳通过**。

[11 项原始与派生证据归档](evidence/2026-12-11-software-load-bb71ba7-8h-review.tar.gz) SHA256 `c7fcac40898945ad733c912286a788a551108ba6208eda2703f69d996efe1c2d`，含启动与包/DLL 摘要、完整命令回执和资源 JSONL、终态报告、进程输出、独立拒绝结果及趋势复算；归档每项与原件 SHA256 回比通过。原终态报告 SHA256 `4b2c8202d50f38f173a8a2510f0a2bb5d0c71ee31a4f407ed2748695659232a9`。下一步核对周期性分配/GC 与工作集曲线，形成可复核的修复或重测方案；不能靠挑选一轮结果、缩短窗口或强制 GC 放行。此轮完全是 Linux x64 自主软件模拟，不是 HSL、Win11 前台、现场或合法授权 ≥26 小时厂商长稳。

离线复算该轮 14 个完整半小时档：WorkingSet 曾由约 103.33 MiB 突降到 68.10 MiB，同档 PrivateBytes 约 258.63→258.70 MiB、ManagedBytes 约 8.46→8.18 MiB，线程与 FD 中位数未变；随后触发拒绝的六档 WorkingSet 从约 69.41 升至 74.32 MiB。这更像需要区分驻留页回填与实际保留量增长的诊断线索，不是根因或合格证明。下一轮会用上述被动 GC/Linux 页分类随同原阈值再测，原始失败仍保持失败。

### GC 与驻留页分类诊断复测（运行中）

公开提交 `da7edb31cc133baf1ace0a431c6689ea8da386aa` 仅给负载消费者增加上述被动观测，不改变拓扑、周期或八小时判据。本机 Linux x64 的真实四包 NuGet 消费及 15 秒短负载已通过；短测原始资源行包含 GC 和 `/proc/self/smaps_rollup` 字段，终态资格仍正确为 `NOT_RUN_DURATION_BELOW_8H_OR_INCOMPLETE`。精确包报告 SHA256 为 `06a01273bc21e491ce74f1f28c80415fda8b622b1af3f9a0547af9912d766a8b`，实际发布消费者 DLL SHA256 为 `c07bd9a7f3a0d2ccf181e36ead7b1849737ea239f3f2734b1ac74b17eadc8544`。

新的独立 28,800 秒进程 PID `2913698` 已由同一已核验包消费者启动，启动收据和逐次原始数据位于本机 `artifacts/communication-load-gc-smaps-da7edb3-8h-20261212/`。此刻只有进度和资源样本；没有终态报告或独立审计结论，**不计八小时长稳通过**。运行结束后按原审计器核对完整时长、固定周期、命令回执、资源趋势与真实收尾，再保存原件及结果。

用 `python3 tools/Analyze-CommunicationLongLoadTrend.py <本轮 resources.jsonl>` 只读复算趋势。`resourcesSha256` 标记这次读取的原始字节。运行中追加采样后摘要会变化，应以进程自然结束时的文件为准。

工具跳过首小时，按半小时列出工作集、私有字节、托管内存和可用的 Linux 页分类。GC 已提交内存与碎片分别见 `gcCommittedMiB` 和 `gcFragmentedMiB`。`gcHeapLessFragmentationMiB` 先按每条记录计算堆大小减碎片，再取中位数。该值不能用于推断某类对象仍被引用。`processThreads` 和 `poolThreads` 分别取进程和线程池计数的中位数，两者非原子采样，不能相减判断具体线程归属。

收到工作集连续增长提示后，先看 `longestWorkingSetRises`。它列出并列最长的上升区间，起点计入、终点不计入。只有一个完整窗口或没有上升时，列表为空。用 `samplesPerWindow` 核对每窗采样条数。`medianChanges` 按末窗中位数减去首窗中位数计算，单位为字节。区间内任一窗口缺少某项观测时，该项变化量为 null。工作集、匿名页和 GC 已提交内存可能重叠，不可累加，也不能据此确认泄漏。

窗口内诊断字段缺失时，对应项为 null。完整窗口才参与工作集连续上升统计，比较时保留原始字节，整窗缺失时重新计数。半小时趋势不代替首尾各十条采样的线程和句柄判据。正式验收仍以原始报告和独立八小时审计为准。

命令行按原始时间戳核对连续性。窗口内相邻两行，或窗口边界与最近行相隔超过 61 秒，该窗口在趋势表中标为不完整。相邻窗口还会比较前一窗末行和后一窗首行。即使两个窗口各自完整，跨窗间隔超过 61 秒也会断开上升段。用 `gapFromPreviousSeconds` 查跨窗间隔，用 `maxGapWithinWindowSeconds` 查窗内间隔。程序接口的 `continuous=False` 仅供稀疏观测的区间运算，输出标为 `elapsed_only`，不能用于长稳判定。

较早的表格可继续读取 `longestRunStartSeconds`、`longestRunEndSeconds` 和 `gcHeapMinusFragmentationMiB`。前两项取并列最长段中的第一段，最后一项与 `gcHeapLessFragmentationMiB` 使用同一组逐行差值。分配测量和 12 月 26 日那轮八小时记录的范围见[原始记录说明](evidence/2026-12-26-software-load-5334a4c.json.md)。

2026-12-12 中途只读诊断已看到六个完整半小时 WorkingSet 中位数连续严格上升，因此本次 `da7edb3` 运行即使后续回落，也无法满足固定的“最长严格上升段小于六档”资源判据。原进程继续采样到自然终态，届时仍用同一独立审计器保存实际失败与收尾结果。诊断期同档 GC 已提交字节、Linux 私有脏页也上升；它们是定位线索，不足以确定泄漏根因。公开 `6c7854d` 减少采样订阅读路径每次读取的一次临时列表及复制分配，严格构建、24 项定向测试、本地完整 P1 核验及 Windows x64/原生 ARM64 P1 CI 均通过。该优化尚无八小时资源证据，不能改变原运行的判定；新一轮须由干净新包独立启动并按原 28,800 秒窗口测量。

新一轮的包/消费者准备工作已在干净提交 `8ddc191` 完成。首次本地验证包报告 `artifacts/communication-subscription-8ddc191-package-x64/report.json` 为 `PASS`，但 `committedInputBytesVerified=false`；随后同一提交的实际 SDK 预览包报告 `artifacts/communication-subscription-8ddc191-sdk-preview-x64/report.json` 为 `PASS`，严格比对提交输入字节，409/409 合同测试，四包隔离 NuGet 还原、发布并实际加载，Linux x64 消费者受管资源归零。后一报告 SHA256 `967675e912ab7aad41b7655741ce828cc62dab95d383c8a65323dad723471836`，发布消费者 DLL SHA256 `0d0619a2bf4edbad71cd843b5058963d06cb5ce43198641ec2674d683ac3a515`，作为后续长稳固定候选；尚未执行 15 秒短负载或新八小时长稳，也不是正式发布包。原 `da7edb3` 进程仍在自然运行，待终态和独立审计后再安排新负载，避免两轮互相干扰。

### `da7edb3` 被动诊断八小时终态与新轮启动（2026-12-12）

原 PID `2913698` 自然运行 `28800.0172786` 秒并退出，报告 `Result=PASS` 仅表示负载和收尾完成；`28800` 条命令各有回执，959 行资源原件最大采样间隔 `30.1429` 秒。真实 Host Stop 为 `49.0947` ms，流量排空 `51.486` ms，最终 IO、容量、会话、租约、订阅与缓存归零。**八小时资源子门仍失败**：稳定期 WorkingSet 首尾中位数 `98.777 → 67.320 MiB`（−31.85%），但完整半小时档最长连续严格上升 **8 档**，线程首尾中位数 `23.5 → 24`，FD `117 → 117`；不可用尾部回落改写中途趋势。被动观测同一首尾窗口的 PrivateBytes 为 `251.865 → 256.535 MiB`，GC 堆为 `6.937 → 10.629 MiB`，Linux PSS 为 `89.775 → 58.422 MiB`；这些是诊断线索，不单独证明泄漏根因或资源合格。终态 `EightHourResourceQualification=FAIL_OR_REQUIRES_REVIEW`，独立审计明确返回 `REJECT_EIGHT_HOUR_SOFTWARE_LOAD Terminal report does not qualify the software load`。

[本轮 11 项原始与派生证据归档](evidence/2026-12-12-software-load-da7edb3-8h-gc-smaps-review.tar.gz) SHA256 `ec6e29258b302cf3a0cffd23c20472f87dbda5ebc28b7c2ae8e3ad56779eb2d2`，含启动收据、真实包报告与发布 DLL、完整命令和资源 JSONL、终态、进程输出、独立拒绝和趋势复算；归档成员逐字节回比原件。终态报告 SHA256 `36363c1a3364f1747a73fffb82f8d8cf3af4dc912fd1ca5a4d7e431f0a732909`。本轮完全是 Linux x64 自主软件模拟，不覆盖 hsll、Win11、现场或授权长稳。

在原进程终止后，精确提交 `8ddc191b10a8f76c5415136e469855bbeae3a1ee` 的四包实际 SDK 预览 NuGet 消费者先完成独立 15 秒短测：`15.0775` 秒、15 条命令回执、资源真实释放，`Result=PASS`、`EightHourResourceQualification=NOT_RUN_DURATION_BELOW_8H_OR_INCOMPLETE`；短测报告 SHA256 `695dd5736c0054410296e0faacb5f851b406ccd76ae986752522b81d38c99143`。同一已核验包/发布 DLL 随后启动**新** 28,800 秒进程 PID `4120590`，启动收据和原始行在 `artifacts/communication-load-subscription-8ddc191-8h-20261212/`。它正在运行，尚无八小时终态和独立审计，不能预先判为修复或通过；新轮不继承旧轮任何时长、样本或资格。

### `8ddc191` 真实预览包订阅负载八小时独立审计通过（2026-12-12）

上述原进程 PID `4120590` 已自行退出，未提前结束：实际运行 `28800.0362199` 秒，日志为 `PASS_COMMUNICATION_LOAD_PROBE`，终态资源子门为 `PASS`。独立审计器用启动收据重新核对精确源码提交、真实 SDK 预览包报告 SHA256 `967675e912ab7aad41b7655741ce828cc62dab95d383c8a65323dad723471836` 与实际发布消费者 DLL SHA256 `0d0619a2bf4edbad71cd843b5058963d06cb5ce43198641ec2674d683ac3a515`，逐条复算 **28800 条唯一命令 ACK 回执**与 **959 行原始资源采样**，最大采样间隔 `30.1119` 秒，20 台设备各自观测读取 `9.999987～10.000022 Hz`，60 个订阅的交付/合并/丢弃账目平衡。

稳定期首尾 WorkingSet 中位数为 `101.762 → 82.238 MiB`（−19.19%），线程中位数 `23 → 23`、文件描述符 `117 → 117`，14 个完整半小时档的最长严格上升段为 **4 档**，低于固定的 6 档复核线。停止 `29.7442 ms`、流量排空 `32.0629 ms`、Host 拆除 `75.6462 ms`；结束后 IO、命令容量、订阅缓冲、会话所有权、Scope 与租约均归零。独立审计返回 `PASS_EIGHT_HOUR_SOFTWARE_ONLY_INDEPENDENT_AUDIT`；终态报告 SHA256 `92a637d5bc5ed21f7eac412f0e8bc507f670b93ea8de1ed6a4bfb2d79301a708`。此前 `bb71ba7` 与 `da7edb3` 失败轮次的原判据和结论不变；本轮仅给精确 `8ddc191` 候选签发这项软件资源子门，不推断所有后续源码都通过。

[13 项原始与复算证据归档](evidence/2026-12-12-software-load-8ddc191-8h-subscription-pass.tar.gz) SHA256 `66de78bd61219d8be916a912033d69874624360062e93d337357b8eb004267e3`，包含启动/终态、命令与资源原始行、真实包报告、实际消费者 DLL、独立审计和趋势工具/结果；每项归档成员与本机原件逐字节回比。它是 **Linux x64 自主软件模拟**，不覆盖 hsll 厂商运行、Win11 前台、设备现场、合法授权下 ≥26 小时厂商长稳，也不关闭 P0～P5 或八条停止条件。

### `398fd0d` 真实预览包八小时软件负载终态（2026-12-13）

干净公开提交 `398fd0d327d1cd442d4d346431b6f412a2cd8740` 重新以 SDK 10.0.402 严格构建四个真实预览 NuGet 包，经 452/452 自主软件合同、隔离包消费者、15.066 秒短负载和释放检查通过。报告在本机 `artifacts/communication-current-398fd0d-sdk-preview/report.json`，SHA256 `190bf32863bef8cbbd33be6af87eb97ab5ee941e4339877baef55eaae100ac73`；同一发布消费者 DLL SHA256 `2cf9fd6c1544c796455232870556986a4752df41a627a2926c3c8d1c96b6ac9c`。原进程 PID `1536672` 自然运行 **28800.0276435 秒**并退出，终态 `Result=PASS`、`EightHourResourceQualification=PASS`、`ResourcesReleased=true`。本轮仅为 Linux x64 自主软件模拟，不覆盖 HSL 厂商运行、Win11 全程交互或合法授权下 ≥26 小时厂商长稳。

终态[独立审计工具](../../tools/communication_load_independent_audit.py)按启动收据重新核对来源、包报告与运行 DLL 摘要，逐条复算 **28,800** 条唯一 ACK 命令回执、**959** 行原始资源采样、最长采样间隔 **30.113 秒**，WorkingSet 稳定窗口增长 **−1.88%**、半小时中位数最长连续上升 **5 档**，拒绝项为空，返回 `PASS_EIGHT_HOUR_SOFTWARE_ONLY_INDEPENDENT_AUDIT`。真实 Host Stop **24.513 ms**，流量排空 **18.816 ms**，最终 IO、命令容量、订阅和租约归零。完整启动、终态、原始行、包报告、发布 DLL、审计脚本和结果的[十项证据归档](evidence/2026-12-13-software-load-398fd0d-8h-pass.tar.gz) SHA256 `eeb60f62db82db760d6915e0a97d00c05c5a26db8fed680ed845239ae7dfb8d4`；归档成员已按清单逐字节回比。

源版本边界：本轮启动后，公开通讯层的消息会话代码在 `220edfd`、`b169d6b`、`c093393`、`d0336e6` 发生运行时改动。因此 `398fd0d` 的通过只覆盖该精确提交与包，不能作为这些后续源码的八小时证据；两轮不拼接时长或资源行。

### `f56b64b` 后续源码的真实预览包八小时软件终态（2026-12-14 复核）

干净公开提交 `f56b64b8447d1b46538b1cee0199e7388d16b37c` 的四个真实 SDK 预览 NuGet 包在 Linux x64 通过严格构建、隔离消费者、15 秒短测及释放检查；包报告 SHA256 `d2521072c42d6ad203d59ab961572523caf86db3b052acfd3c7e46a5f11341cc`，发布消费者 DLL SHA256 `d57d267429fd6da441493e6f639c4ab545252d6386d96776604e31dd8ec195ed`。同源[通讯 SDK x64/原生 ARM64 CI #49044426864](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/49044426864)和[完整 Windows CI #49044426826](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/49044426826)均已核对成功，前者各原生作业含真实包 20 轮生命周期检查。

原进程 PID `3026866` 于 UTC 2026-12-13 00:42:36 启动，2026-12-13 08:42:36 自然运行 **28800.0492308 秒**后完成，未提前停止。终态 `Result=PASS` 且 `EightHourResourceQualification=PASS`。更新后的[独立审计器](../../tools/Verify-CommunicationLongLoad.py)明确读取原 `start-receipt.json`，复核来源提交、包报告与运行 DLL 摘要、启动命令和软件模拟范围，再逐条复算 **28,800** 个唯一 ACK 命令回执、**959** 行原始资源采样，最大间隔 **30.115 秒**。WorkingSet 稳定期首尾中位数增长 **6.98%**，半小时中位数最长连续严格上升 **4 档**；线程中位数首尾均 **23**。Host Stop **19.905 ms**，流量排空 **11.920 ms**，最终 IO、命令容量、订阅、缓冲和租约归零。审计结果 `PASS_EIGHT_HOUR_SOFTWARE_ONLY_INDEPENDENT_AUDIT`；篡改启动收据的软件模拟范围会被拒绝。

原始报告 SHA256 `346c58e1a175ecc070f561a8a87de65d637afd7d324b65221401bd2922a5ebea`；[十项原件及逐成员校验清单归档](evidence/2026-12-14-software-load-f56b64b-8h-pass.tar.gz) SHA256 `0eae9f7207523749c4eff594ddf4b3c9367be861176cface32caeae78eeffa09`。本轮资格仅绑定 `f56b64b` 源码、真实预览包消费者和 **Linux x64 自主软件模拟**。它不覆盖私有 hsll、Win11 前台交互、合法授权下 ≥26 小时厂商长稳或现场设备；后续代码若改动运行路径，需重新取得相应长稳证据。

### 稳定期首尾对照

`stableEndpoints` 从第 3,600 秒开始取样。少于 20 条返回 null，避免两组重叠。首尾各 10 条包含探针停止前的最后一次采样，即使它略晚于第 28,800 秒。半小时窗口仍按左闭右开统计。

`metrics` 中的 `firstMedian`、`lastMedian`、`delta` 分别是首组中位数、末组中位数和末组减首组的差值。`peak` 是整个稳定期的最大观测值。内存单位为字节。`processHandles` 在 Linux 上指打开的文件描述符。某指标在中段缺失只影响峰值，首尾组缺测还会影响对应中位数和差值。

[2026-12-28 的 8 小时记录](SOFTWARE_LOAD_D81ED65_20261228.md)中，首尾增长没有超过 20%，但连续 6 个半小时窗口的工作集中位数上升。两个条件需要分别检查。

### 分代采样

探针在每条资源记录的 `Gc` 中写入最近一次已完成回收的序号、回收代、压缩标志、固定对象数量及 `Generations` 数组。数组按第 0、1、2 代、大对象堆和固定对象堆排列。每项保留回收前后的大小和碎片字节数。序号为 0 表示尚无已完成的回收，数组为空。采样不会主动触发 GC。

趋势工具按采样时刻汇总回收后的大小和碎片。同一回收序号可以连续出现多次，`generationObservations.distinctSnapshots` 只计一次。采样之间可能发生多次回收，不能把观察到的序号数当成实际回收次数。旧记录不补分代数据。窗口中任一行没有可用分代数据时，该窗口对应的中位数留空。

稳定期工作集、线程及句柄仍取自原始资源行。分代字段仅用于诊断。探针按运行时长和原采样间隔预留数值行，分代数组写盘后不加入常驻列表。
