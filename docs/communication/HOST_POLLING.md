# Host 显式采集配置与统一资源监管

当前为自主无厂商依赖的 P1 原型，不可打包、API 未冻结；没有 HSL 驱动、报文或实机支持声明。它在[单设备轮询](OWNED_POLLING.md)基础上接入标准 Host 配置、共享资源和完整收尾。自动重连现已显式[接入Host](HOST_RECONNECT.md)，默认关闭；可选设备策略与完整故障模拟器仍待完成。

## 注册、配置与启用

- `CommunicationOptions.EnablePolling` 默认 false，true 必须同时 `EnableConnections=true` 且至少配置一个读计划；仅启用连接、仅注册工厂或仅添加计划都不会自动采集。`EnableWrites` 仍独立默认 false，采集不隐式获得写权限。
- 通过 `options.AddPolling(new CommunicationPollingDefinition(deviceId, readPlan, pollingOptions))` 为已有设备明确增加一份不可变配置。不同模块可累积不同设备计划；重复 DeviceId 的计划报错，不覆盖，即使内容完全相同。没有计划的设备保持原生命周期/命令行为，不强迫服务器或消息通道轮询。
- 配置最多 4096 份，设备必须存在于当前目录。启用时预先检查样本流数量、总点数、总身份字节和每流 64 KiB 身份上限，以及每批最小身份字节是否能容纳；在构造工厂或连接前拒绝不可能配置。地址仍由适配器解释，默认错误不回显地址/参数值。
- 禁用时允许保留有效设备计划用于后续显式启用；不会创建 stream 或调用读取。其结构、重复和设备引用仍校验，但不预留活跃采集额度。
- 首份有效 Options 快照冻结，包括 EnablePolling、所有计划与间隔/超时；标准 Options 缓存清空不能替换正在运行的采集配置。修改须重建 Host，没有热重载或在线修改 endpoint/计划。

工厂注册原重载全部保留。新的泛型和 Type 重载可分别指定 `commandIoKind`、`readIoKind`；旧的三参数和仅指定命令模式的重载，**读取均使用 SynchronousFallback**，不会因为写入声明异步就推断读取也是异步。真实异步证据由适配器负责；完整重复登记去重，任意角色/传输/类型/读写模式冲突仍在启动时拒绝。

启用采集和连接只是软件调度选择，不是现场地址、点位、Actor 或写入窗口的授权。本批测试仅使用内存工厂，没有连接真实设备。

## 启动与订阅

Supervisor 把固定配置、当前唯一 Session、同一 Host 的 IO 预算和 SampleHub 交给同一 owner；工厂依赖仍在该设备的 AsyncServiceScope 中。Open 真正成功后才能建立 stream/启动采集。若实际 session 没有实现读取合同，则 ReadNotSupported 明确失败并回滚，不提供空采集器。

每个 owner Ready 后即可开始自己的采集；其他必需设备可能仍在握手。Supervisor.Ready首次等所有必需owner当前就绪，但不保证第一份好质量读数已到达；之后该Task保留历史结果，重连阶段用当前State观察，新增入口仍检查所有设备当前在线。对外 `Supervisor.TrySubscribe(session, options)` 要求全体必需设备 Ready，并精确匹配 DeviceId/Generation/ConnectionId；页面不用自行注册同名流或拿到原 executor。

| 订阅结果 | 语义 |
| --- | --- |
| Created | 已取得该 owner 的有界订阅 |
| NotReady | 正在启动，或 owner 尚未发布 |
| PollingDisabled | Host 未启用采集 |
| NotSupported | 已登记设备没有采集计划 |
| WrongSession | 未知设备或非当前精确会话，包括来自另一 Host 的身份 |
| Closed | 已开始停止；不再接受订阅 |
| CapacityFull | 订阅数量或预留缓冲预算不足 |

停止与订阅竞争由 Supervisor/owner 两级入口栅栏处理；或者明确拒绝，或者创建后随 owner 关闭、等待真实读者退出。页面注销订阅不停止采集；无消费者的周期不缓存重放，只计未观测样本。慢消费者使用既有有界策略，不把轮询结果塞进命令/告警/审计渠道。

配置预检不能阻止应用在之后手工占用共享 Hub：此类运行期容量或同设备流冲突会得到 ReadStreamUnavailable 并正常收尾；不会移除不属于该 owner 的流。

## 真实收尾与根 Host 释放

托管读写共用同一 owner 串行入口和 Host IO 预算；读模式分别计入总额度/同步子额度。等待全局预算的采集也只占一个固定 worker，不增加无界轮询队列。无时间关键优先级或硬实时公平保证；详细时序沿用单设备说明。

`Host.StopAsync`/Supervisor.StopAsync 关闭入口、取消轮询等待和在途读；原读调用、SDK 取消回调和写队列实际结束之后，才 transport Stop/Stopped/Dispose，再 Dispose 工厂作用域和归还资源租约。读取错误/超时通过已有 FailureObserved 及时触发同批停止，不等待故障设备拖长的收尾才通知其他设备。Abort 返回不能假作 IO 结束；取消外层停止等待也不会丢弃收尾任务或提早释放 scope/额度。

默认 DI 必须先解析 Hub/IO 预算、再捕获 Supervisor，因此根 Host 异步 Dispose 会先排空 Supervisor/owners，再释放借用的 Hub/预算。测试覆盖首次外部解析 Hub 发生在 Supervisor 之前和之后两种顺序。调用方替换成外部自持有实例时，仍须自行保证其寿命；子 scope 不保证任意根 Singleton SDK 句柄的安全。

Host 只监管自身配置产生的 owner。直接构造的外部 owner/手工发布源，仍由调用方停止与保活；根 Hub Dispose 能结束缓冲/读者，不能证明任意 SDK 生产者已经停止。

快照新增每设备 Polling 计数和 Host Samples 汇总；后者包括手工注册流，不全是托管流。各项分开瞬时采样，不是事务快照或释放屏障；物理资源释放仍以 owner/Supervisor 的实际 Completion 与 ResourcesReleased 为准。快照不含地址和工艺值。

## 验证范围

新增 28 项，累计本地 233/233、零失败/零跳过：默认冷启动、显式启用约束、设备/计划/预算配置失败、模块累积与固定快照、旧注册默认同步与独立读写模式、全体 Ready/精确会话/未配置设备、读写串行、跨设备共享预算、读取/取消回调在途时 scope/租约/permit 保留、根 Dispose 顺序、取消停止等待、同批故障回滚、超时/Abort 不早释放、握手中停止、订阅释放/停止竞争、多 Host 隔离，以及实际 Hub 冲突和不支持读取的 session 回滚。

全部是受控内存合同，不是原生 SDK、协议报文、现场、实时压力或 8/26 小时长稳。严格构建、ARM64 交叉构建、原 API/依赖/公私隔离及本批远端双架构结果分别留证，交叉构建不计原生执行。P0 的 SDK/分发核实与 P1 其余能力、P2～P5继续待完成。
