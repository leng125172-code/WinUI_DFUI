# 同周期设备的轮询错峰 / Poll scheduling for devices with equal intervals

[第五轮](SOFTWARE_LOAD_9A8069C_20261230.md)运行了八小时。预热后的首末各十行，进程线程中位数由 17.5 增至 18，线程池线程由 8.5 增至 9。该轮仍不合格。后续 `f173b38376d59d7d25b49aedd66f5528ade26ece` 的长测最后一行在 25,710.17 秒，缺停机报告和退出记录，不能计入八小时。

The fifth run failed on process thread growth. A later run on `f173b38` ended without a stop report or exit record. Neither run qualifies. The two short probes below ran in separate processes. Their elapsed time does not count towards any endurance run.

## 两个独立进程 / Independent probes

Linux x64，8 个逻辑处理器，.NET 10.0.13。每次 20 台模拟设备，每台 100 个点，周期 100 ms，每秒一条模拟命令。两次都收到 185 条确认且释放了全部资源。以下是运行期间的中位数，剔除首行与排空行。

Both probes used the same simulator workload. Medians exclude startup and the drained sample. Each probe acknowledged 185 commands and released all resources.

| 观测 / Observation | 原调度 / Previous | 错峰 / Staggered |
| --- | ---: | ---: |
| 通讯包版本 / Package | `0.0.0-sdkpreview.gf173b38376d5.n70822967` | `0.0.0-sdkpreview.gc4d008464456.n97fafa5c` |
| 采样行 / Running rows | 182 | 181 |
| 每周期内最密集的 5 ms 中包含的设备数 / Peak devices in 5 ms | 12 | 2 |
| 覆盖 20 台设备的最短时间弧 / Shortest span on a 100 ms cycle | 23.01905 ms | 89.8003 ms |
| 进程线程 / Process threads | 21 | 15 |
| 线程池线程 / Pool threads | 11 | 5 |
| 每秒完成的线程池工作项 / Completed work items per second | 253.56 | 522.34 |
| 停机耗时 / Stop latency | 35.7572 ms | 44.2567 ms |

首读仍在连接后立即执行。后续轮询按同周期设备的标识排序，依据同一宿主的单调时钟分配时段。迟到或重连时沿用原安排。一次读取期间至多保留一个待处理节拍。见 [时段分配](../../src/WinUI.DFUI.Communication/CommunicationPollingPhase.cs) 和 [读取循环](../../src/WinUI.DFUI.Communication/CommunicationPollingLoop.cs)。

设备时刻取自慢订阅队列里最早一批样本的接收时间。它反映批次到达的集中程度，不能据此认定线程增长的唯一原因。错峰后样本分散，线程较少，每秒执行的工作项却增加。处理器耗时、长期资源趋势须另测。新一轮八小时单独使用 `3d807e7b31d470fe307971678e240d809849c995`，保持原判据。

The first read remains immediate. Subsequent reads use stable slots relative to the Host clock, including late joins and reconnects. At most one missed tick is retained. Phase estimates come from the oldest batch in each slow subscriber's queue. They describe clustering, without establishing a cause for thread growth. The staggered probe used fewer threads and executed more work items. CPU cost and eight-hour resource behavior require separate measurements.

## 复核 / Reproduction

[记录](SOFTWARE_LOAD_PHASES_20270101.json)依次对应 `f173b38` 短测、`c4d00846445678e056f661d55e0d79ac6e01f438` 短测及第五轮 `9a8069c`。各进程的报告和资源日志摘要分开保存。第三项的首末窗口使用原门槛的取样范围。

Run the diagnostic on the two short probe directories and the fifth run, in this order. Each needs its own report and resource journal. The archive records their separate digests.

```sh
python3 -B tools/Analyze-CommunicationLoadPhases.py "$previous" "$staggered" "$fifth" > review.json
cmp review.json docs/communication/SOFTWARE_LOAD_PHASES_20270101.json
```
