# 独立通讯包的软件模拟资源观测

本入口验证自主 Runtime/Simulator 的真实时间运行和收尾，不运行 HSL、网络、串口或现场设备。正式通讯包、WinUI 心跳、厂商授权跨 24 小时测试和完整 P5 均不因此通过。四个生产工程仍 `IsPackable=false`，原框架 PublicAPI 不变。

## 负载和证据

- 20 个内存设备，各 100 个 Int64 点，Host 以 100 ms 为读开始到下一次读开始的目标周期，名义约 20,000 点/秒；实际调用超出周期时不并发或补发读取。报告逐设备实际读取 Hz，不把名义 10 Hz 写成精确实测 10 Hz。2026-12-11 以前已冻结的运行仍保留当时“读后再等 100 ms”的源码语义，不能被新源码追认。
- 每设备两个 Latest 订阅：分别每 100 ms / 500 ms 读取；另一个 FIFO 容量 50、故意不读，以验证 DropOldest 溢出。共 60 个订阅，正常停止时尚未读取的数据也计入 Dropped。逐项核对 `Offered = Delivered + Coalesced + Dropped + Buffered`。
- 全 Host 每秒一条模拟写，轮流选设备；不代表每设备每秒一条。逐条等待 ACK，再顺序刷入 `command-receipts.jsonl`；核对接受/ACK/实际回执条数和唯一 OperationId。不将 ACK 当 Applied，也不把此观测文件冒充 DFUI 审计持久化层的验收。
- `resources.jsonl` 保存进程 WorkingSet、PrivateBytes、ManagedBytes、线程、Windows 句柄或 Linux FD、订阅/缓存、IO/命令预算和逐设备采集状态；短测每秒，长测每 30 秒采样。`progress.json` 是进度，不是最终通过报告。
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
