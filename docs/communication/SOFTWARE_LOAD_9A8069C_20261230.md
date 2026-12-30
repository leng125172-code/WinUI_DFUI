# 9a8069c 八小时软件模拟未通过 / Eight-hour simulation rejected

**不计入长稳通过。** 预热后首末各 10 行的进程线程中位数从 17.5 增至 18，超过“末段不高于首段”的要求。程序完整性检查 `PASS`、进程退出 0，资源资格 `FAIL_OR_REQUIRES_REVIEW`，原审计器退出 1。审计器先检查资格，未运行到后面的逐行断言。独立复算确认，五项稳定性检查中仅线程不合格。

**This run does not qualify.** The process completed with exit code 0, but the final ten-row thread median exceeded the baseline. The original auditor exited 1 on the reported qualification before checking the individual rows. Independent reconstruction identified threads as the only failed stability condition.

- 源码 / Source · `9a8069ce39af3531c43e48a036628ec6f5117889`
- 包 / Packages · `0.0.0-sdkpreview.g9a8069ce39af.n5b8d8d85` · Communication、Abstractions、Simulator、TestKit
- 环境 / Platform · Linux x64 · 8 logical processors · .NET SDK 10.0.402 · runtime 10.0.13
- UTC · 2026-12-29 17:21:25 – 2026-12-30 01:21:26 · 28,800.0241398 s
- 依据 / Criteria · [目标书 P5 和停止条件 6](../WinUI.DFUI-communication-integration-goal.md) · [计划第 8.3 节](../WinUI.DFUI-communication-integration-plan.md) · `tools/communication-package-consumer/CommunicationLoadProbe.cs` 267–305 · `tools/Verify-CommunicationLongLoad.py` 148–152、224–245

## 资源 / Resources

959 行，前 3,600 秒预热 120 行，稳定期 839 行，最大间隔 30.2146 秒。首段为 3,610.8521–3,881.7009 秒，末段为 28,554.5205–28,800.1404 秒。末次采样在流量排空后、宿主停止前。下表列顺序与 [JSON](SOFTWARE_LOAD_9A8069C_20261230.json) 的 `resources.metrics` 一致。

Of 959 snapshots, 120 fell in the first hour and 839 in the stable period. The maximum gap was 30.2146 seconds. The final sample is after traffic drain and before Host stop. Column order matches `resources.metrics`.

| 指标 / Metric | 首行 / First | 末行 / Last | 峰值 / Peak | 首段中位 / Baseline | 末段中位 / End |
|---|---:|---:|---:|---:|---:|
| WorkingSet (B) | 51,773,440 | 98,557,952 | 98,557,952 | 93,050,880 | 92,966,912 |
| 进程线程 / Process | 19 | 19 | 21 | 17.5 | 18 |
| 线程池 / Pool | 9 | 9 | 11 | 8.5 | 9 |
| 逐行差值 / Process minus pool | 10 | 10 | 10 | 9 | 9 |
| 文件描述符 / FDs | 111 | 123 | 123 | 117 | 117 |
| 订阅 / Subscriptions | 60 | 60 | 60 | 60 | 60 |
| 预留 / Reserved (B) | 3,932,160 | 3,932,160 | 3,932,160 | 3,932,160 | 3,932,160 |

首段有 5 行为 17 个进程线程、8 个池线程，末段仅 4 行，排序后第 5 项由 17 变为 18，第 6 项均为 18。线程峰值在 12,396.6857 秒，当时线程池为 11。两个端点窗口的线程池排队均为 0，全程仅 8 行非零，采样峰值 3。进程与线程池先后取数，逐行差值只能辅助判断，不能指认某条非池线程。14 组半小时进程线程中位数介于 17 和 18，差值中位数均为 9。没有线程身份、堆栈或增减事件，无法确认泄漏或具体调度原因。

Five baseline rows and four ending rows had 17 process threads and eight pool threads. The fifth sorted process value rose from 17 to 18 and the sixth remained 18. The pool had 11 threads at the process peak. Neither endpoint window had pending pool work. Eight rows overall had pending work, peaking at three. Counts are non-atomic. Half-hour process medians ranged from 17 to 18, with a median difference of nine throughout. These observations do not identify an OS thread, leak or scheduling cause.

工作集下降 0.09024%。预热后按 1,800 秒分组，14 组各有 59 或 60 行。尾组仅 1 行，按原规则不算独立一档，仍计入末段十行。最长严格递增段为 3 档，低于 6 档。各组原始中位数见 JSON 的 `resources.halfHours`。

Working set decreased by 0.09024%. Fourteen half-hour buckets met the five-row minimum. The trailing single sample remains in the endpoint window. The longest strictly rising run was three buckets, below six.

## 命令、采样和停机 / Commands, samples and stop

20 台模拟设备各 100 点，周期 100 ms，实测每台 10.000061–10.000096 Hz。全局每秒一条模拟写，28,800 次受理、确认、落盘一致。逐行核对唯一操作号、轮换顺序、时间和 ACK，每台 1,440 条。命令峰值 1 条、38 B，I/O 峰值 8，采样时等待数为零，均无拒绝。未记录独立的生产审计存储回放。

Each of 20 simulated devices supplied 100 points every 100 ms. All 28,800 accepted commands had ordered, unique ACK records, 1,440 per device. At most one command and eight I/O operations were active. No separate production audit-store replay was recorded.

19,180 份设备状态未见恢复重连或所有者故障。57,540 份订阅快照和 60 份终态均逐项平衡。每组各 20 个订阅，同一批样本不能跨组相加。

All 19,180 device snapshots retained their initial sessions without owner faults. Each of the 57,540 subscription snapshots and 60 final records balanced. The three groups observe the same stream.

| 每组 / Group | 收到 / Offered | 投递 / Delivered | 合并 / Coalesced | 丢弃 / Dropped |
|---|---:|---:|---:|---:|
| 100 ms | 576,004,400 | 576,000,000 | 2,400 | 2,000 |
| 500 ms | 576,004,400 | 115,200,000 | 460,802,400 | 2,000 |
| FIFO 50，无读者 / no reader | 576,004,400 | 0 | 0 | 576,004,400 |

末采样累计 576,004,000，停机终态 576,006,000，其中 1,600 个未被订阅者观察。流量排空 113.9691 ms、Host.StopAsync 75.4059 ms，释放总计 231.0081 ms，包含前两段。释放后进程线程 18、池线程 8，三个探针任务均成功。会话、作用域、租约、活动调用、命令、I/O、订阅及缓存归零。另一次同包生命周期检查完成 20 轮双宿主，创建和释放各 800 个会话，830 条命令中 820 已确认、10 项结果未定，单独计算。

Final hub accounting reached 576,006,000 samples, 2,000 beyond the last snapshot, including 1,600 unobserved samples. Total teardown of 231.0081 ms includes drain and stop. After release, process/pool counts were 18/8. All three workers succeeded and owned resources returned to zero. The separate 20-cycle, two-Host check created and disposed 800 sessions and accounted for 820 acknowledged and 10 indeterminate commands.

## 复算与后续 / Reproduction and follow-up

核对 49 个冻结输入、四个包内 DLL、消费端源码和原审计器。原审计器重放得到相同的拒绝文本。JSON 的 `inputs` 和 `evidence` 保留 SHA-256。以下命令在仓库根目录读取原归档，第一条预期退出 1。重放不启动负载，不改写原件。

All 49 frozen inputs, four package DLLs, consumer sources and the original auditor were checked. SHA-256 hashes are in `inputs` and `evidence`. Run from the repository root with the original archive. The first command reproduces exit 1. Neither command starts the load or modifies its files.

```sh
rev=9a8069ce39af3531c43e48a036628ec6f5117889
git show "$rev:tools/Verify-CommunicationLongLoad.py" | python3 -B - --source-commit "$rev" --architecture x64 --output "$RAW/load" --package-report "$RAW/report.json" --consumer-dll "$RAW/publish/CommunicationPackageConsumer.dll"
git show "$rev:tools/Analyze-CommunicationLongLoadTrend.py" | python3 -B - "$RAW/load/resources.jsonl"
```

建议在独立短测同步记录线程池增减事件、各设备首次轮询时刻和预算等待分布。`CommunicationPollingLoop.cs` 75–109 为每台设备创建周期定时器并先争用串行权和全局额度。若证实同相唤醒造成瞬时竞争，再验证按设备错开后续轮询相位，保留首读、100 ms 周期、慢读合并和停机语义。修复后须按原判据另跑完整 8 小时。此记录仅涉及软件模拟。

In a separate short run, trace pool adjustment events, first-poll times and budget waits. If concurrent timer wake-ups cause contention, test staggering subsequent device polls while preserving the first read, 100 ms cadence, slow-read coalescing and shutdown. A new eight-hour run under unchanged criteria is required. This result covers software simulation only.
