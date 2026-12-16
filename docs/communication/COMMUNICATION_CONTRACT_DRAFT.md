# 独立通讯合同设计草案 0

状态：独立合同设计；故障分类与退避297项已通过严格x64/原生ARM64 CI。显式Host重连运行器与跨世代去重本地330项通过，默认禁用重连；完整模拟器/P1综合未完成，未冻结PublicAPI、不含厂商源码。详见[执行进度](COMMUNICATION_PROGRESS.md)，不代表P0/P1整体或HSL驱动已验收。以下按批次记录历史边界。

## 身份、能力与拥有者

- `DeviceId` 是应用配置的稳定键，显示名另存，不从 IP/端口或中文名称推导；不同模块的配置按键合并，冲突则校验失败。
- `SourceId` 只标识来源文件，见逐文件去向 CSV。真正 `CapabilityId` 必须依据公开具体类型、协议、角色与传输人工核实，不能拿文件组数/文件数当协议数。
- 能力至少分寄存器读写、发布订阅、协议服务端；共享 codec/helper 关联为依赖，不伪装成驱动。配置、角色/传输和所需 SDK/RID 分别描述。
- 每个 endpoint 的所有者是一个 Host 内的监管器；页面拿快照/命令服务，不持有厂商设备实例。全局授权/静态选项不能伪装成按 Host 隔离，存在冲突时明确拒绝。

## 会话和数据模型

连接状态草案：Offline → Connecting → Online；可进入 Degraded / Reconnecting / Stopping / Faulted。新连接创建递增世代，旧世代的结果、订阅回调与延迟任务一律不得更新新会话。

读数不可只包含 `Value`：同时包含点位键、类型、单位、Quality、源时间（未知可空）、接收时间、序号和连接世代。Good 必须有有效类型化值；Bad/Stale 不替换成 0。保留上次好值时必须同时显示其过期质量/原时间，不能冒充新读数。

公共合同仅 BCL，不暴露厂商 OperateResult、Socket、SerialPort、WinUI 控件或 Dispatcher；驱动适配位于独立层。具体类型和枚举命名在 P1 合同测试后评审。

## 命令和确认语义

| 阶段 | 必须表达的事实 |
| --- | --- |
| Queued | 只进入本地有界队列，设备尚未确认 |
| RejectedBeforeSend | 配置/权限/修订冲突、队列满、发送前取消，没有已发送事实 |
| Sent | 可能已到达设备；此后超时/取消/断线不能推导未执行 |
| Acknowledged | 收到协议响应；仍不等价于权威读回 |
| ReadBackConfirmed | 经过在途栅栏后的权威读回确认；满足桥接合同才能 Applied |
| Indeterminate | 不能确认最终状态，需要读回/人工核对，不盲目重放 |

保留 OperationId/Actor/ExpectedRevision；本地版本号不代表设备支持 CAS。无设备侧条件写的能力必须显式标注，外部写入者的竞争不能靠本地锁消除。

## 调度与停止设计

1. 注册仅登记工厂/配置。Host 启动校验配置后安排后台监管；连接就绪是单独可等待状态，有明确超时，不阻塞 UI 构造。
2. 同 endpoint 的 connect/read/write/reconnect/config-replace/stop 经单一调度入口。轮询不能产生无限排队，跨 endpoint 并发有全局上限。
3. 停止时关闭入口并取消轮询/退避；等待在途任务宽限期，必要时由所有者执行 transport abort；等待原任务真实收尾后才断开/释放。
4. Abort 引发的发送后失败保留 Indeterminate。只取消 `WaitAsync` 但底层仍运行，不能释放所有权、复用端口或报告停止成功。
5. 串口/native 无法可靠唤醒时，需经验证的独立无 UI worker 方案或明确阻塞；不得丢弃还在使用锁/句柄的任务。兼容进程不是默认实现，需独立验证和依赖许可。
6. 慢 UI 订阅允许按点位合并，公开合并/丢弃/滞后计数；命令、告警、审计使用独立不静默丢弃通道。页面退订不停止 Host 采集。

## 模拟器应覆盖的可判定场景

模型使用可控时钟、预定故障、确定序号和生命周期计数，而不是随机延时来凑测试：重复注册/设备冲突、多 Host、启动失败回滚、读中停止、写前取消、写后断线、ACK 无读回、部分写、旧世代、坏质量/过期、慢消费者、队列满、重连抖动/取消、释放一次、停止后无新回调、授权拒绝及显式设备侧无 CAS。

每个场景的预期结果必须同时断言状态、队列/任务计数、输出数据/操作结果和资源释放，不只判断任务“没有抛异常”。模拟器不能证明真实 SDK/串口或现场硬件支持。

## 已实现的写入首片（未冻结发布）

- `CommunicationWriteRequest` 复制批次，固定 Session / OperationId / Actor / nullable ExpectedRevision；点位键使用 Ordinal 比较，拒绝空批次、重复/未知点和非法输入。ExpectedRevision 保留为应用前置条件，不宣称设备支持 CAS。
- 单请求点数与逻辑字节独立限额：默认256点/64KiB，配置硬上限4096点/16MiB。逻辑字节包括设备 ID、Actor、点位键的严格 UTF-8，及 Text/Bytes/固定宽度类型值；不等同于协议报文、CLR 内存或整个队列容量。非法 Unicode 拒绝，合法空 Text/Bytes 保留。
- 当前 PendingSend 只表示尚未发送的本地意图；上文 Queued 入队状态仍需生产运行时的真实有界队列证据，不以构造对象冒充入队。
- `CommunicationWriteAttempt` 逐点记录 PendingSend / RejectedBeforeSend / Sent / Acknowledged / Indeterminate。批量发送栅栏在同一锁内全部通过或全部不变，取消只拒绝仍 PendingSend 的点；旧 Host/连接/世代不能发送或确认另一会话的尝试。
- 栅栏与真实 IO 调用之间不是不可分割的机器操作。跨过栅栏后发生取消，即使底层实际调用尚未发生，也必须保守地保留 Sent/Indeterminate，不能重标为确定未发送。调用所有者需真实记录进一步证据。
- 部分写保留已 ACK、未知和未发送点，状态快照不可变。当前没有 Applied、权威读回确认、Host-wide OperationId 去重、自动重试、队列或后台任务所有权。另建 attempt 不等于获得重放许可。
- `ControlledWriteScenario` 是无 SDK/端口的单次测试夹具，提供发送前、栅栏后调用前、调用在途三个手动关卡。它可脚本化 ACK 不应用、应用后断线和发送前拒绝，模拟值只是测试观测，不是设备权威读回。取消外层 token 后，故意忽略取消的在途关卡仍要等待释放，不能冒充已停止。

33项测试包括原12项读数测试、新12项请求/栅栏测试及9项受控故障场景。它们不替代 Host 注册、真实停止/释放、多 Host、设备工厂、订阅、重连、轮询模拟器或协议报文/实机验收。两个新工程均尚不可打包，现有 Shipped API 未修改。

## 已实现的 Host 配置首片（未冻结发布）

- `WinUI.DFUI.Communication` 建立独立net10.0工程，标准Host/DI/Options/ILogger/TimeProvider，不引用Core/Controls/WinUI/WinForms/厂商SDK。BCL设备定义、会话能力元数据与生命周期接口放Abstractions；工厂类型只保存在Runtime内部登记。
- `AddDfuiCommunication` 核心幂等，每次显式配置回调仍累积；相同工厂/能力/角色/传输登记去重，不同能力保留。同能力ID冲突、任何重复设备ID、未知能力、无效容量在默认Options首次验证或`Host.StartAsync`时报错，不能后注册覆盖。
- 闭合具体工厂类型先做静态检查；配置/启动校验不构造工厂或调用Create，不接触端口。没有空通讯IHostedService。`EnableConnections=true`当前明确失败，直到真实监管实现，不能把未执行的连接当启动成功。
- `CommunicationConfiguration`固定当前Host首个有效的不可变配置。默认启动校验与目录使用同一monitor缓存，不重复求值；不同标准Options缓存仍可重新执行纯配置回调。配置必须确定性、无副作用、无IO，不保证所有Options缓存之间全局exactly-once。
- 启动配置实例被冻结，嵌套参数/集合防御性复制。状态对象在验证时固定快照，外部清空monitor缓存甚至在首次解析目录之前都不能替换原配置。命名配置、自动IConfiguration绑定、热重载、运行中重配置尚不支持；需重建Host。
- 默认设备容量256、硬上限4096，单设备参数64项/64KiB逻辑UTF-8。设备ID与显示名分开；参数值不进入默认错误文本。会话元数据存在不等于工厂可以运行、平台兼容或协议已验收。
- 生命周期接口目前只有契约：Create不得连接，Open显式开始，RequestAbort不等于已停止，Stopped必须在真实收尾/资源释放后成功完成。具体驱动实现、单所有者、停止/回滚/重连/订阅均尚待测试，不能凭接口存在算通过。

新增19项注册/配置/依赖边界测试，与前33项共52项通过；x64严格构建和ARM64交叉构建均零警告错误。新Host批次仍需单独远端验收，交叉构建不当原生执行。标准Host包来自实际NuGet还原，但新通讯工程不可打包：这不是通讯NuGet消费者验收。

## 已实现的单设备生命周期所有者（未接入Host全局监管）

`CommunicationSessionOwner`显式持有一个会话的Create/Open/Stop/Stopped/Dispose控制，不暴露厂商对象。构造不调用工厂，Start安排固定生命周期/中断任务并立即返回；Ready独立观察握手，启动令牌只在Ready成功前有效，之后停止必须显式Stop。每实例只运行一次，不重新连接或自动重放。

冷工厂与Open分别有单调时钟预算，缺省各10秒；超时不是原调用完成。成功返回也核对实际观察到的耗时，完成必须早于截止点（恰好截止也算超时），避免定时回调排队迟到后误变Online。冷工厂挂起记FactoryTimedOut，不伪装成Open超时。

Stop请求持久化，传入token只取消当前等待。收尾严格等待原Open、Stop、Stopped信号、实际Abort调用和SDK取消回调全部结束，再Dispose一次；取消回调尚未退也受停止宽限中断策略覆盖。默认宽限2秒，仅请求中断，不是强行释放。驱动代码/日志均在状态锁外调用。

Completion是所有者实际任务的结算，可能失败；ResourcesReleased只有明确安全回收后才成功。Open失败可回滚后释放，但生命周期故障保留。Stopped失败或Dispose失败则保留所有权/实例，释放任务失败，不重复Dispose或创建替代连接。所有对外异常/默认日志只包含分类错误与设备身份，不复制SDK异常消息、InnerException或参数值。

工厂与其DI依赖不由该原语拥有；调用方须保留到Completion结算且ResourcesReleased成功。Host全局registry、endpoint租约、factory/scope保活、跨设备全局并发限制尚未接入，本批不启用Host的EnableConnections门禁，不声称多Host/端口所有权已经完成。

新增26项生命周期测试，累计78/78；受控夹具可故意阻塞、提前错误信号或抛错，手动时钟只用于软件合同。没有实设备/SDK验收，不作为真实压力/长稳时长。本批仍须独立严格x64/原生ARM64 CI，P1整体未完成。

## 已实现的 Host 生命周期监管（未冻结发布）

`CommunicationSupervisor`由真正的IHostedService转发Start/Stop。默认禁用，显式启用才以固定数量工作任务打开配置设备；Ready与Host.Start返回分开，全部设备暂为必需设备，任何启动/在线终止故障触发同批停止。启动预算默认4、上限64，仅约束启动，不替代采集/命令全局IO预算。启动失败后要等待原调用及清理实际完成才归还名额。

每设备独立scope、owner和资源组租约，先原子获取整组，再构造Scoped/Transient工厂。拒绝根单例工厂，包括后来模块的注册覆盖；工厂构造必须冷且及时返回，设备IO依赖必须Scoped或由session持有。不能保证任意根Singleton SDK句柄、闭包或共享对象被scope保住。

资源身份不从可能含凭据的原始参数推断；已知DNS大小写/末尾点、IP与COM别名规范化。Host内租约按不重复令牌释放，不实现跨进程串口锁；DNS别名、通配监听、Unix链接、SDK特殊别名仍由适配器处理。多Host的软件状态隔离不是物理资源允许并发使用的证据。

Stop取消仅影响当前等待，根Host异步Dispose继续真实收尾。只有owner.Completion结算、ResourcesReleased成功、scope成功Dispose，才归还资源租约。scope部分Dispose失败不重复调用并保留租约；会话释放未知保留scope/owner/租约。在线Stopped意外结束会记录失败并停止同批，Stopped失败不冒充成功释放。监管异常不复制SDK消息/InnerException或endpoint。

本批99项累计测试覆盖启动并发、超时占用、scope保留、部分构造/释放失败、根Host异步Dispose、运行中终止、同批回滚、资源规范化/组原子性与多Host。具体证据见执行进度，通讯NuGet、厂商驱动及整个P1仍未验收。

## 有界命令与 IO 预算原语

新增显式单会话命令队列、包含在途的条数/逻辑字节容量、可参与的Host内总/同步IO预算及有界等待。接受不等于发送，满载/停止/旧会话/重复ID/去重容量满均明确返回；已发送后取消仍不确定，实际executor及SDK取消回调返回前不结算Ticket或归还名额。不自动ACK、Applied、重放或持久审计。

累计120项本地软件测试通过；完整行为和当前缺口见[调度原语说明](COMMAND_SCHEDULING_PRIMITIVES.md)。队列未与生命周期所有者接线，单队列不重放不是Host/重连/重启的全局幂等；尚无采集、读写统一入口、Host总待办字节容量或真实协议验收。

## Host 命令所有权接线

命令队列在Open返回且未停止时由owner唯一创建，使用Host共享预算。EnableWrites默认false，true要求EnableConnections=true；全体必需设备Ready后才开放Supervisor.TryEnqueue，同一设备/世代/连接ID校验，缺少可选executor的会话明确不支持。写开关不替代现场范围、Actor/点位授权与审计；工厂命令IO分类默认为保守的同步子预算，可显式声明真实异步模式。

停止先关闭入口并取消队列，等原executor、SDK取消回调和排队结果全部收尾，再执行session.Stop/Stopped/Dispose，最后才释放scope/资源租约。独立控制任务可在命令或回调阻塞时于宽限后Abort，不把中断返回当实际完成。FailureObserved在首次生命周期故障时通知Host停止同批，不等待故障设备的在途写入结束；Completion/ResourcesReleased仍按真实收尾结算。

累计140项本地测试、其中新增20项接线场景通过；本批CI另核验，不算协议/SDK/设备测试。Host总待办字节、采集/写入统一调度、超时、重连、订阅、完整模拟器及真实通讯包仍未完成。

## Host 共享命令总容量

增加CommandCapacity选项和Host内共享的条数/逻辑字节预留，默认1024项/16MiB，硬上限65536项/1GiB。所有托管队列同时遵守本地与总量预算；计数包括排队、等待IO及执行/回调在途命令。原调用/取消回调真正结束并移除队列项后才归还，调用方取消等待或Abort不能提前归还。

满时明确HostCapacityFull，未接收的ID不占去重历史；未就绪/禁写/旧会话/本地满等上游拒绝不预留容量。表内不存请求内容、没有等待者/worker/IO生命周期，Host仍通过owner关闭并排空托管队列；独立使用者自行保持生命周期。逻辑字节不代表CLR堆限额或会话资源已释放，跨重连/重启的操作账本另行实现。

累计154项本地软件测试通过，新增14项跨设备边界/回调保留/并发停止/隔离及快照回归。采集/订阅容量、读写统一调度、超时/重连/慢消费者、完整模拟器和整阶段验收仍待完成。

## 有界读数批次与订阅原语

新增严格逻辑字节/条数的单会话唯一点输入批次、固定点集合流、Host名额与预留缓冲预算、单读者有界订阅。遥测显式按点合并最新或保留最近序列，合并/丢弃/滞后计量可核对；命令/告警/审计不使用该淘汰策略。精确会话、按点序列、完整未知点校验和会话替换清缓冲防止旧数据覆盖新连接。

释放等待实际读任务与此前开始退场的订阅，再归还名额/身份/预留。输入/输出样本不伪造坏质量为0；已有交付数据带原Session，UI桥仍须再次检查世代。Hub按首个有效Options快照注册，但尚未接入owner/真实采集、读写统一入口或协议驱动。完整边界见[订阅说明](SAMPLE_SUBSCRIPTIONS.md)。

累计178项本地软件测试通过、其中新增24项；修正上一ARM64夹具读未发布Task的竞态，保留失败证据，本批严格双架构CI仍须独立验证。

## 单设备采集接线

新增显式ReadPlan/ReadExecutor与owner polling context，读写共用串行入口与共享IO预算；固定延迟不补跑，返回证据先校验，真实读/SDK取消回调退出后才关闭与释放。具体默认、边界和未覆盖项见[单设备轮询](OWNED_POLLING.md)。Host全局采集接线仍待完成，不将独立owner等同于根Host托管采集。

## Host 显式采集接线

独立owner采集现已通过EnablePolling/AddPolling接入Host首个固定配置、共享Hub/IO预算与Supervisor，读写分别声明模式；根释放先排空真实读/回调再释放scope/租约与Hub。默认不开启采集，具体边界见[Host采集](HOST_POLLING.md)，并不代表重连或协议支持已完成。

## 故障分类与重连决策

新增显式脱敏种类与最终只读Faults，未知错误不猜测为网络故障；停止中晚到的许可/未知错误与无关取消保留，不能仅凭首次超时重试。纯策略计算次数/指数/抖动的有界资格，仍不执行Host重连或证明资源释放；详见[重连决策边界](RECONNECT_POLICY.md)。

## Host重连与世代

纯决策已通过显式Options.Reconnect接入唯一每设备循环，旧owner/原IO/取消回调、scope和租约实际释放后才退避/新世代；新队列不转移旧命令，Host内有界OperationId历史跨世代保留。新增在线故障源只是明确通知，不是Stopped或释放证明。详见[运行器边界](HOST_RECONNECT.md)。

## 独立点位模拟器

无厂商/UI依赖的Simulator现通过原有会话合同接入Host；目录内状态跨世代保留，seed/质量/故障脚本确定，读写独占和状态总容量有界。实际应用与ACK分离，取消和停止按真实延迟完成，不用外层等待代替释放。新增40项后累计370项本地通过；具体[配置、故障顺序与未完成门槛](POINT_SIMULATOR.md)。模拟存储Revision只代表独占内存模型，不证明真实设备CAS；手动时钟不作现场/压力/长稳证据。

## 必需/可选设备策略

默认Required，AddDevicePolicy显式Optional并固定首份配置；首次Required优先，Root Ready只看Required当前在线，目标写/订阅另检查本设备在线。Optional安全会话故障可以离线降级/单设备重连，Root呈Degraded；未知释放、不安全收尾、DI解析与租约等基础设施错误仍全局失败。所有配置设备仍真实Stop/Dispose。新增38项后累计408项本地通过，详见[策略与验证边界](HOST_DEVICE_POLICY.md)。

## 消息角色的独立合同候选

为 MQTT、推送订阅及其他消息角色新增不依赖 UI/厂商的 `CommunicationMessageEnvelope`、`CommunicationPublishRequest` 和 `CommunicationPublishAttempt`，与寄存器 `CommunicationReadPlan`/逐点写入区分。消息以应用路由 ID 标识，不将原始 topic 或 endpoint 作为默认日志标签；载荷在两端防御性复制。单消息默认 64 KiB，具体路由可显式提高预算，不据此删减协议容量。发布请求含操作 ID 与 Actor，发送栅栏区分发送前拒绝、可能发生外部效果、协议 ACK 与未知结果；协议 ACK 不等于订阅者收到或业务处理。接收流必须有界并由真实所有者排空，旧世代消息不得污染新连接。

本批只建立无界面合同和受控并发/越界测试，**未接入 Host 消息泵、厂商 MQTT/SECS/推送实现或真实消息对端**。后续需按协议角色分别实现配置 Schema、工厂、缓冲/丢弃计数、取消和停止、报文/回环及平台验收；不能把合同测试提升为 P3 运行支持。

接收侧下一批新增独立 `CommunicationMessageInbox` 容量原语：单会话/单读者，消息数、逻辑字节和路由数分别设界，满队列明确拒绝新消息且不推进序列；旧会话/旧序列拒绝，完成时保留待读消息，最终释放记录未交付数并等待活跃读者退出。它既不把告警/审计消息塞进会丢旧样本的遥测缓冲，也不证明厂商协议的 ACK 与业务交付。

后续候选把消息接收器按设备显式接入 Generic Host：默认关闭，启动前校验设备、重复项和收件箱总容量；独立消息工作任务在 Open 后启动，停止时等待原始枚举器及取消回调完成，之后才能 Stop/Dispose 会话并归还 scope/lease。Host 读入口要求当前世代且 Ready，缓冲满导致会话故障并记录未交付数。这是自有合同及受控夹具验证；厂商协议的接收 ACK、背压/拒绝映射、发布侧 Host 接线和真实对端运行仍待实施。

发布侧独立候选新增 `CommunicationPublishQueue`：单会话、有界待发条数/逻辑字节及操作 ID 历史，发送前拒绝与发送后不确定结果分开。一个固定工作任务借用现有 IO 预算；Stop 和取消外层等待不提前归还在途许可，必须等待原 `PublishAsync` 与取消回调完成。协议 ACK 必须由实际发布实现记录，方法返回却没有 ACK 或否定证据时标为 `IncompleteEvidence`，不能猜测交付成功。该队列仍未接入 Host 授权、审计和厂商发布接口，受控合同不能替代真实 broker/peer 验收。

再下一批候选把发布队列按设备显式接入 Host，默认关闭、启动前核对目录/重复项/总容量，保守默认同步 IO 类别；Host 读写与发布在同一会话上共享串行门和 IO 预算。Host 拒绝旧世代，跨重连记住已接纳的发布 OperationId，且与寄存器写入 OperationId 互斥。Stop 等待原发布调用真正结束再释放 scope、lease 和 IO 许可。此处仅开放显式调度，**未提供 Actor 授权、现场写入许可、审计、厂商协议 ACK 或真实对端交付**；它们必须在后续桥接与适配验收补齐。
