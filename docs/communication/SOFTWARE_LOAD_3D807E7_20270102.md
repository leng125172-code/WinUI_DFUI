<!--
============================================================================
文件名称 / File Name   : SOFTWARE_LOAD_3D807E7_20270102.json
项目/模块 / Module      : WinUI.DFUI.Communication
创建人员 / Author      : Codex (AI Assisted)
创建时间 / Created     : 2027-01-02
修改记录 / History     : 2027-01-02 Codex 初始创建 / Initial creation
功能说明 / Description : 记录原进程与冻结验收脚本的独立结论。
                         Record process and auditor outcomes independently.
============================================================================
[AI-Generated]
生成工具 / AI Tool     : Codex / GPT-6
生成时间 / Generated   : 2027-01-02
核心职责 / Core Duty   : 绑定当前构建、资源样本及逐设备命令核对结果。
                         Bind this build, its resource observations and per-device command counts.
关键约束 / Constraints : 仅限本次模拟负载，不复用其他版本结果。
                         Use only the current simulated run. Do not carry over evidence.
审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
============================================================================
-->

# 第六轮八小时模拟负载 · 3d807e7

**资源验收通过。** 进程退出码为 0，原验收器退出码为 0。五项资源检查全部通过。[复算结果](SOFTWARE_LOAD_3D807E7_20270102.json)保留原始清单、包、消费程序和日志的 SHA-256。

**Eight-hour resource check passed.** The process exited 0 and the frozen auditor exited 0. All five checks passed. The linked JSON records the original verdict and digests.

| 执行条件 / Run | 实际值 / Observation |
|---|---|
| 源码 / Commit | `3d807e7b31d470fe307971678e240d809849c995` |
| NuGet | `0.0.0-sdkpreview.g3d807e7b31d4.n2fc8e668` · Communication, Abstractions, Simulator, TestKit |
| Linux x64 | .NET SDK 10.0.402 · runtime 10.0.13 · 8 logical CPUs |
| UTC | 2027-01-01 11:24:30 – 2027-01-01 19:24:30 · 28800.038946 s |
| 负载 / Load | 20 × 100 points · 10 Hz · 1 command/s · 60 subscriptions |
| 冻结输入 / Frozen inputs | 49 files · `a6224f8ccbb6f1f05d56988be2e699148f81104301033b0d1e9f27b7c7b68427` |

## 资源变化 / Resource use

每 30 秒左右采样一次，共 959 行。预热 3,600 秒，排除前 120 行。稳定期 839 行，首尾各取 10 行，时间范围分别为 3,609.714–3,880.5091 / 28,549.1448–28,800.0632 秒。最后一个采样点位于流量排空后、宿主停止前。停止后的资源另行核对。

959 samples include 120 warm-up rows. The two medians use the first and last ten of 839 stable observations. The final observation follows traffic drain and precedes Host shutdown.

| 指标 / Metric | 首行 / First | 末行 / Last | 峰值 / Peak | 首段中位 / Baseline | 末段中位 / End |
|---|---:|---:|---:|---:|---:|
| 工作集 / RSS (B) | 51,597,312 | 97,386,496 | 97,386,496 | 93,863,936 | 94,220,288 |
| 进程线程 / Process threads | 18 | 15 | 18 | 13.5 | 13 |
| 线程池 / Pool threads | 8 | 5 | 8 | 5 | 4 |
| 逐行差值 / Process minus pool | 10 | 10 | 10 | 9 | 9 |
| 句柄 / Handles | 111 | 123 | 123 | 117 | 117 |
| 订阅 / Subscriptions | 60 | 60 | 60 | 60 | 60 |
| 线程池待办 / Pending work | 0 | 0 | 1 | 0 | 0 |
| 托管内存 / Managed (B) | 2,495,008 | 7,494,656 | 10,751,920 | 6,068,668 | 6,907,392 |
| 私有内存 / Private (B) | 152,150,016 | 188,215,296 | 189,243,392 | 185,176,064 | 187,645,952 |

工作集首尾中位数变化 0.3796%（上限 20%）。半小时工作集中位数最长连续递增 5 段（要求少于 6 段）。最大采样间隔 30.9566 秒（上限 61 秒）。线程、句柄末段中位数均须小于或等于首段。原始十行数值见 JSON 的 `resources.endpoints`。

RSS changed by 0.3796%. The longest strictly increasing run of half-hour medians spanned 5 windows. The largest sample gap was 30.9566 s. Final thread and handle medians must each stay at or below baseline.

### 线程与轮询时序 / Threads and polling cadence

[第五轮](SOFTWARE_LOAD_9A8069C_20261230.md)的进程线程中位数从 17.5 升至 18，原判定保留。第六轮采用 [等周期错峰](OWNED_POLLING.md)（`f36b03c`、`11405f5`）。各设备首次立即读取，随后在同一周期内分散触发。慢读期间最多保留一个待处理节拍。两轮用相同资源门槛，各自预热，不拼接样本。

下表统计各轮稳定期全部 839 行。按 100 ms 周期折算各设备最近一次接收时间，再逐行找出 5 ms 内最密集的设备数。该项反映接收时间分布。它不能单独定位某个线程的创建原因。

Both runs used the same acceptance rules. The previous rejection stands. This run staggered periodic polls after an immediate first read. Each row uses the last received timestamps modulo 100 ms. Clustering in a five-millisecond interval describes timing and cannot identify which operation created a thread.

| 稳定期中位数 / Stable medians | [第五轮](evidence/load-3d807e7/round5-phases.json) | [第六轮](evidence/load-3d807e7/phases.json) |
|---|---:|---:|
| 5 ms 内设备峰值 / Peak devices within 5 ms | 11 | 2 |
| 20 台设备最短覆盖时间 / Shortest covering arc (ms) | 24.777 | 93.763 |
| 进程线程 / Process threads | 18 | 14 |
| 线程池 / Pool threads | 8 | 4 |

第六轮稳定期进程线程为 13～16。首尾各十行的线程中位数为 13.5 和 13，末次单点为 15。验收按固定窗口计算，单点数据和全部窗口数据均保留。工作集连续递增最长 5 段，距离 6 段的拒收线还有 1 段。

Stable observations ranged from 13 to 16 process threads. The final sample had 15. Acceptance used the two fixed medians of 13.5 and 13. The longest series of increasing RSS medians was five, one window short of the rejection threshold.

[七项复核](evidence/load-3d807e7/README.md)各自退出 0。原验收器重算回执与冻结文件逐字节一致。 / All seven checks exited zero. The original auditor reproduced the frozen receipt byte for byte.

## 采集、订阅和停机 / Polling, subscriptions and shutdown

- 采集中心接受 576,002,000 个点样本，设备实际频率范围 9.999986–10.000021 Hz。没有订阅者时到达的 2,000 个样本单独计数。表中三组分别接收同一批数据，不能相加作为采集总量。
- The hub accepted 576,002,000 samples. 2,000 arrived with no subscriber. Each group below observes the same stream and has its own accounting.

| 订阅组 / Group | 收到 / Offered | 读出 / Delivered | 合并 / Coalesced | 丢弃 / Dropped |
|---|---:|---:|---:|---:|
| fast | 576,000,000 | 575,999,100 | 0 | 900 |
| fifo | 576,000,000 | 0 | 0 | 576,000,000 |
| slow | 576,000,000 | 115,200,000 | 460,798,400 | 1,600 |

28,800 条命令逐笔核对，每台设备 1,440 条。命令在途峰值 1 条、38 字节，I/O 并发峰值为 8。排空用时 23.4032 ms，Stop 用时 35.8962 ms，宿主拆除用时 70.7157 ms。停止后会话、租约、订阅、在途 I/O 和积压命令均为 0，3 项任务正常结束。

All 28,800 command receipts were checked individually, 1,440 per device. Stop took 35.8962 ms. No sessions, leases, subscriptions, in-flight I/O or queued commands remained.

同一批包另做 100 轮双宿主启停，会话创建和释放各 4,000 次。接收 4,150 条命令，确认 4,100 条，结果未知 50 条。故障注入的结果未知命令不计为成功。

A separate 100-cycle test with two Hosts per cycle opened and disposed 4,000 sessions. Fault injection left 50 commands indeterminate. These are excluded from acknowledgements.

## 复核 / Reproduction

[计划第 8.3 节](../WinUI.DFUI-communication-integration-plan.md) · [原验收器](../../tools/Verify-CommunicationLongLoad.py) · [复算脚本](../../tools/Review-CommunicationFrozenLoad.py)。在仓库根目录将 `RUN` 指向本轮只读原件。复算脚本退出码 0 表示通过，1 表示资源门槛未通过，2 表示证据无效。

Point `RUN` at the frozen run directory. Exit codes 0, 1 and 2 denote pass, resource rejection and invalid evidence respectively.

```sh
python3 -BO tools/Review-CommunicationFrozenLoad.py "$RUN" \
  --source-commit 3d807e7b31d470fe307971678e240d809849c995 \
  --manifest-sha256 a6224f8ccbb6f1f05d56988be2e699148f81104301033b0d1e9f27b7c7b68427 --cycles 100
```

仅限无界面模拟器。授权长稳、实机与现场写入另行记录。 / Headless simulator only. Licensed endurance, physical devices and field writes require separate evidence.
