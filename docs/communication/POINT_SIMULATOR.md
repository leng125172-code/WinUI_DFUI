# 确定性内存点位模拟器（P1 原型）

此模块是自主、无 UI、无厂商实现的**软件模拟**。它不是 PLC、线协议、串口、SDK 或原生架构支持证明；目前没有通讯 NuGet 发布、实机写入或 Win11 通讯交互验收。

## Host 接入

下面使用尚未发布的工程引用，不能当作真实 NuGet 消费已经通过。Simulator 仅依赖 Abstractions/BCL；DI 与 Host 的使用由消费端承担。不要复用一个目录来无意共享两个 Host 的模拟设备。

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.Simulator;

var device = new SimulatorDevice("sim-1", [
    new SimulatorPoint("temperature", CommunicationValue.FromFloat64(20),
        signal: SimulatorSignal.Counter, cycleLength: 50),
    new SimulatorPoint("setpoint", CommunicationValue.FromInt64(10), writable: true)
], allowWrites: true);

var builder = Host.CreateApplicationBuilder();
builder.Services.AddSingleton(new SimulatorCatalog([device]));
builder.Services.AddDfuiCommunicationSessionFactory<SimulatorSessionFactory>(
    SimulatorSessionFactory.CapabilityId, "PointClient", "SimulatedMemory",
    CommunicationIoKind.Asynchronous, CommunicationIoKind.Asynchronous);
builder.Services.AddDfuiCommunication(options =>
{
    options.EnableConnections = true; // Explicit simulated-memory activation.
    options.EnablePolling = true;
    // EnableWrites remains false unless explicitly enabled by the application.
    options.AddDevice(new CommunicationDeviceDefinition(device.Id, "模拟设备",
        SimulatorSessionFactory.CapabilityId, null,
        CommunicationResourceIdentity.Named("simulation", device.Id)));
    options.AddPolling(new CommunicationPollingDefinition(device.Id, device.ReadPlan));
});
var host = builder.Build();
try
{
    await host.StartAsync();
    var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
    await runtime.Ready;
    // Subscribe to the current exact session; dispose subscriptions on page/consumer release.
    await host.StopAsync();
}
finally { await ((IAsyncDisposable)host).DisposeAsync(); }
```

构造/注册/工厂 Create 不占设备、不启动计时器。Open 才独占该目录中的一个设备；同一目录不允许两个活动会话。失败的另一个会话不能释放原会话的占用。工厂只接受已存在设备和 `simulator:points` 能力，参数必须为空；不存在秘密 endpoint 连接开关。

## 数值、状态和确定性

支持 Boolean/Int64/UInt64/Float64/Decimal/Text/Bytes。点位 Schema 固定，读计划必须匹配 ID、`sim/{pointId}` 地址和类型；返回值还受请求字节上限约束。字节值防御性复制，文本使用既有严格 UTF-8 合同。

- Constant 返回初始或已写值。Counter 只适用四种数值类型，以 `initial + step × position` 生成有界循环；Toggle 只适用 Boolean。循环长度 2～1,000,000，数值范围在配置时验证。
- position 由设备成功读取次数和 seed 决定：`(successfulReads + seed) % cycleLength`，使用取模分步计算避免整数溢出。整批成功后成功读取次数才增加，失败/取消不消费信号位置。
- 调用次数按设备/操作跨连接世代累积；样本 Sequence 每新会话从 0 开始，随成功及已进入生成阶段的读取递增，身份必须包含新 ConnectionId。失败计划可以消耗 Sequence，不保证连续无缺口。
- 接收时间来自注入的 TimeProvider，SourceTimestamp 未知，不伪造设备时钟。Bad/Stale 为 null；Uncertain 可保留类型化值，不能当 Good。
- 成功应用的写入覆盖该点信号，之后保持写值。目录内状态、Revision 和脚本调用次数跨重连保留；没有自动重放、定时复位或跨进程持久化。
- `GetStoredValue` 是显式模拟存储检查，动态信号在读取时生成，检查存储不推进信号。它不是设备权威读回或 DFUI 参数桥，不能用它把真实写入标成 Applied。

## 明确预算

每设备默认最多256点/64KiB逻辑样本与状态预算，硬上限4096点/16MiB；ReadPlan 另受现有64KiB配置预算。脚本最多128个唯一 `(operation, call)`，按1起始设备全局调用序号命中一次。枚举输入边复制边限制，不接受无限增长的点位/设备/脚本集合。

目录默认最多256设备/65,536点/16MiB**预留状态逻辑字节**；硬上限4096设备/1,048,576点/1GiB。创建目录时按每设备配置的最大状态字节总额预留，写入前按实际替换差额检查，不等到写后溢出。逻辑状态字节包含每点设备ID、点ID和存储值，计量口径与样本一致。

这些是逻辑容量，不是CLR堆限额：还会保留不可变配置/初值、字典、写入覆盖集合和临时样本。初值与覆盖值可以同时存活，实际堆包含两份有界值集合及容器开销。活动读/写每会话最多一个；调用并发直接拒绝，不在模拟器内再建无界任务/等待队列。Host 原有订阅、IO、命令和 OperationId 历史预算仍独立生效。

## 故障脚本与写入证据

`SimulatorFault` 可指定 Open/Read/Write 的某次调用。单次延迟0～1分钟；默认无延迟。结构化 FailureBefore 在延迟与取消检查后发生，先通知故障再抛脱敏异常。ReadQuality 仅覆盖该次读取。前置失败/拒绝不允许同时设置无法到达的结果覆盖、应用/ACK/断开或发送后延迟，也不能同时指定失败和拒绝；构造期报错，避免脚本静默跳过预期效果。

延迟取消方式：

- Cooperative：响应调用者、Stop 或 Abort；调用者取消的异常保留准确令牌。
- UntilAbort：故意忽略调用者和 Stop，等待 Abort 或原延迟到期；用于验证宽限中断。
- Uninterruptible：故意忽略全部取消，等 TimeProvider 延迟实际到期；Stop/Stopped/Dispose 和目录占用都必须继续等待。手动时钟测试必须推进时钟才能收尾，不能用外层 WaitAsync 冒充释放。

写入先检查会话、设备与点可写、类型/字节、修订条件和状态总量；拒绝时不越过发送栅栏。默认设备写关闭，点默认只读；模拟写开关不等于现场授权。`SupportsCompareAndSwap` 默认false，请求携带 ExpectedRevision 时明确 UnsupportedOperation；显式true时只保证这个独占内存存储的比较与写入顺序，不能推广为 PLC 原子 CAS。一次非空实际应用使 Revision/AppliedWrites 增加一次，部分应用也算一次。

按点ID的 Ordinal 排序，独立配置 ApplyPoints 和 AcknowledgePoints 前缀，可表达：

| 场景 | 实际存储 | 回执/结果 |
| --- | --- | --- |
| apply=0、ACK=全部 | 保持原值 | ACK 已收，但不能推断 Applied |
| apply=全部、ACK=0 | 已改值 | 未确认；Host 队列结算为 Indeterminate |
| apply=1、ACK=1 | 仅首点改变 | 首点ACK，其余缺证据，逐点保留 |
| DisconnectAfterWrite | 先应用配置前缀，再报告断开 | 在任何ACK之前断开；不允许同时设置ACK前缀 |

脚本延迟可位于 BeforeSend、AfterSend、AfterApply。发出后取消始终保留已跨栅栏状态，不能倒改成未发送。直接调用 executor 只更新实际证据；Host 队列负责把剩余 Sent 结算为 Indeterminate，把剩余 PendingSend 结算为发送前拒绝。脚本无外部回调或自由执行代码。

Stop 禁止新调用，取消合作延迟并等待原调用真实退出；Abort 只请求中断，不发布 Stopped、不释放目录占用。最后一道同步栅栏关闭新 Abort，捕获并等待已发布取消任务后才发布 Stopped；Dispose 在此后释放取消源。Stop令牌仅取消等待，重复Stop/Dispose幂等，释放后Abort为no-op。Fault通知不等同于Stopped。

## 本批证据与未完成门槛

新增40项测试，累计370/370、零失败/跳过：覆盖七种类型、Schema/预算/无限输入、seed/时钟/坏质量、独占/新世代、真实停止、并发Abort/Dispose、CAS/发送栅栏/部分ACK、原调用超时保留、Host跨世代未知写不重放和两Host隔离。

固定负载合同使用20设备×100点、20个虚拟100ms帧：每个快订阅接收2000样本；每个慢订阅100样本缓冲/1900合并；50项FIFO为1950丢弃；计数逐项核对、20次命令无静默丢失，停止后预算/租约/订阅/计时器归零。**这只是2秒虚拟时间，不是20设备实时吞吐额定能力、30分钟UI压力或8小时/26小时长稳。**

完整P1综合、可选设备启动策略、API冻结/真实NuGet消费者、持续运行入口和资源采样报告仍待完成。厂商内核/全协议、SDK/RID/分发权限和P2～P5门禁均保留；没有将此模拟器记成协议运行/现场验收通过。
