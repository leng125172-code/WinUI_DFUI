# 真实包消费者的双 Host 重复启停验收

目的：按完整计划第 8.3 节补资源反复创建/销毁证据。此入口使用自主 Simulator 和实际 NuGet 包，不打开网络/串口、加载厂商 SDK 或改变虚拟机。不是 Win11 交互、现场设备、审计持久化、8 小时或授权 26 小时验收。

## 每轮做什么

- 创建两个真正 Generic Host，严格 DI 校验；各有独立 SimulatorCatalog、20 个同名设备 ×100 点。构造/Build 不打开会话，多模块累积配置后显式 Start，等实际 Ready，再各建 20 个订阅。
- 验证两个 Host 的 40 个 ConnectionId 唯一，各设备实际写入 P0 后独立采集读回。A/B 使用不同值，两个独立目录之间不能串数据。相同模拟设备/资源名只证明 Host 内状态隔离，不能推断真实串口或同一现场设备可任意共享。
- 偶数轮 A 的第 0 设备第二次写在 AfterSend 处故意等待 UntilAbort。先等票据实际 Sent，确认原 IO、scope、lease、目录会话仍被持有，再停止；显式 StopGracePeriod=100ms。此值是探针配置，未修改产品默认 2 秒。
- 取消 A 的停止等待方后，继续等待真正 Host.StopAsync 和根异步 Dispose；取消等待不算关闭。若实际收尾已抢先完成，则只接受资源已经释放的结果，不用调度先后误判失败。
- 此脚本的 held 写在应用前被中断，模拟 AppliedWrites 不增加，框架票据仍须保守地保持 Indeterminate。它不能被包装成未发送拒绝、ACK 或现场已知应用状态。
- 完整关闭 A 后，B 仍必须 Running，并完成一次新写/采集读回；再关闭 B。每 Host 必须准确创建/销毁 20 个会话。检查真实完成任务、原会话 idle/disposed、目录 claim、IO/等待、命令/字节、租约、流/点/身份字节、订阅/缓冲均归零，并核对订阅合并/丢弃账目。
- 关闭后再观察至少 250ms（超过两个名义 100ms 采集周期），实际设备调用计数和资源不再变化。该有限窗口是补充观察，不冒充无限期或任意 SDK 回调证明。

每轮正常 ACK 为 A20+B21，共41；偶数轮多一条已发送不确定写，故该轮接受42、ACK41、Indeterminate1。记录的模拟实际 WriteCalls/AppliedWrites 必须分别与接受/ACK数量一致。写入为纯模拟，ACK后读回也不是 DFUI 桥接层 Applied/审计已验收。

## 运行及报告

干净提交下从实际 SDK 包执行：

```bash
python3 tools/Verify-CommunicationPackages.py --platform x64 --sdk-preview --lifecycle-cycles 100 --output artifacts/communication-cycles-example
```

验证入口允许 2..100 轮，原生 x64/ARM64 CI 各20轮。已验证发布物也可直接执行，独立输出目录允许 2..500 轮：

```bash
dotnet artifacts/communication-cycles-example/publish/CommunicationPackageConsumer.dll cycles x64 100 artifacts/communication-cycles-another-run
```

`cycles.jsonl` 顺序落盘，保存每轮两 Host 的实际零值计数、会话/命令/中断结果、Stop/Dispose耗时、启动后/活动时/销毁后三档进程资源。最多500个数值行、文件16MiB，写入等待实际完成，不建无界观测队列。

`report.json` 汇总实际行和首尾/观察峰值；`progress.json` 是进行状态。WorkingSet、PrivateBytes、ManagedBytes、线程和句柄/FD不强制GC，首轮与尾轮不构成同等预热状态。**内存只观察，不用启动缓存增长判泄漏，也不标八小时通过。** 全局 Host Stop ≤10s，根 Dispose ≤15s 的等待预算分别记录；原动作或资源未知时不能 PASS。

创建 `stop.request` 在当前轮实际收尾后停止；报告 FAIL、已完成轮数小于请求数、进程退出1。资源已经清理也不能补算剩余轮数。循环/观察异常保留失败阶段；无法记录当前轮资源时标 ReleaseStateUnknown。日志/证据写失败不会被计通过，磁盘完全不可写时也可能没有最终报告，应按失败处理。

校验器直接读取 JSONL，拒绝丢行/重序、空会话集假成功、Released=true但数字资源不零、已发送写被抹成ACK、错误架构、汇总与实际行不符、遗漏活动期资源或伪造峰值，以及长稳资格误报。

## 本批候选证据与边界

先前已验证的3770cde四包供离线工具候选编译：100轮、200个Host、4000个会话均销毁；接受4150、ACK4100、Indeterminate50，约51.7秒。逐行校验通过；这不是新源码的fresh包还原，最终干净提交会重新打包/消费。首轮工具编译因误写既有快照属性名报4个CS1061，按真实PublicAPI改为ActiveOperation/AbortRequests后通过，未修改产品API来迁就探针，失败记录保留。

P1正式合同/版本与包兼容、P0 SDK/分发、全协议与DFUI桥接继续待完成。运行中的48799bf八小时发布物保持原样；新循环报告不替代它，也不冒充新提交已运行8小时。

8203fd2 干净提交已用新缓存实际SDK4包/4符号完成同批408合同、5秒负载和100轮循环：4000创建/4000销毁、4150接受=4100ACK+50不确定，资源归零。远端本批CI独立核对；另发现旧Windows产物SourceLink源码checksum受CRLF影响，按[来源修正](SDK_PREVIEW_BUILD.md#跨平台换行符修正)继续收口，不能把循环功能通过当符号来源已通过。
