# WinUI.DFUI.Communication

使用 .NET 10 Generic Host 管理设备连接、轮询、订阅和停机。运行时依赖 Abstractions 与 Microsoft.Extensions.Hosting，不要求 WinForms、WinUI、Core、Controls 或厂商 SDK。按[接入指南](../../docs/communication/INTEGRATION.md)可从空缓存运行一个计数器。项目默认不打包，显式启用 [SDK 预览](../../docs/communication/SDK_PREVIEW_BUILD.md)后可生成本地和 CI 验证包。

四个自主程序集现已启用[公共 API 清单与变更检查](../../docs/communication/API_TRACKING.md)：当前全部记录为 Unshipped，构建会拒绝漏登/失效声明，分析器仅为私有构建依赖；这不等同 API 转正或生产包发布。

Host部分实现标准 DI/Options 注册、启动校验、不可变配置目录及真实会话监管。`EnableConnections` 默认false，不创建工厂/会话/启动工作任务。显式启用时，`Host.StartAsync`只安排后台启动；应用通过`CommunicationSupervisor.Ready`观察必需设备就绪，不以Host已启动代替握手成功。设备默认Required，Optional通过AddDevicePolicy显式声明；安全会话故障可单设备离线/重连，资源/基础设施错误仍同批回滚。现有显式Host采集配置与统一读写监管，EnablePolling默认false；Options.Reconnect默认关闭。详见[必需/可选设备策略](../../docs/communication/HOST_DEVICE_POLICY.md)。

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WinUI.DFUI.Communication;

var builder = Host.CreateApplicationBuilder();
builder.Services.AddDfuiCommunication(); // empty configuration is valid; connects nothing
using var host = builder.Build();
await host.StartAsync();
var configuration = host.Services.GetRequiredService<CommunicationConfiguration>();
await host.StopAsync();
```

每次 `AddDfuiCommunication(configure)` 保留该次配置回调，核心注册保持一份；设备通过 `options.AddDevice(new CommunicationDeviceDefinition(...))` 累积。任何重复DeviceId（包括相同配置）均报错，不后注册覆盖。不同模块应各注册自己的唯一设备。默认256设备，配置上限4096；单设备参数最多64项/64KiB逻辑UTF-8，值不进入默认错误文本。

`AddDfuiCommunicationSessionFactory<TFactory>(capabilityId, role, transport)` 登记不可变能力元数据和闭合具体工厂类型。完全相同登记去重，不同能力不互相覆盖；同能力ID但类型/角色/传输冲突会在启动校验拒绝。注册不构造工厂、创建会话或打开端口。工厂默认Scoped；已有Scoped/Transient注册遵循TryAdd保留，拒绝根Singleton工厂（也在启动校验检查后来模块的覆盖）。独立codec不能伪装成会话所有者。

## Host 监管与资源所有权

- 显式启用时，每设备必须提供独立于原始参数的`CommunicationResourceIdentity`；多资源设备使用`CommunicationDeviceDefinition.ForResources`，最多16个唯一资源。TCP/UDP的客户端与监听角色分开，已知DNS大小写/末尾点、IP和COM别名规范化，规范化冲突在启动前拒绝。构造与校验不解析DNS、不打开端口。
- `CommunicationResourceLeases`按Host隔离，整组资源原子获取；释放以独立租约令牌核对，旧句柄不能释放新所有者。它不是跨进程串口锁；DNS别名、通配监听重叠、Unix符号链接及SDK特有别名仍须适配器明确仲裁，不声称这些已解决。
- 每设备固定异步循环，初始Required优先、同组按配置顺序排队，共享MaximumConcurrentStarts启动名额，默认并发4、上限64。默认全Required时顺序不变。Ready超时不释放仍在执行原Open的启动名额；先确认原调用真实结束。该预算仅约束启动，不能冒充读写/串口同步执行的全局预算。
- 每设备独立AsyncServiceScope解析工厂，保留scope、owner和全部租约；只有owner实际Completion结算且ResourcesReleased成功，才Dispose scope并归还租约。scope部分Dispose失败只尝试一次、保留租约并明确失败；未知会话释放状态保留scope/owner，不启动替代连接。
- Stop令牌仅取消调用者等待，不中止收尾。根Host的异步Dispose继续等待真实设备调用、owner任务、scope清理及取消回调。工厂构造必须冷且及时返回；设备IO依赖必须Scoped或会话自持有。子scope无法保住任意根Singleton SDK句柄，注册隐藏在委托中的共享SDK资源也必须遵守此合同。
- 在线会话的Stopped信号提前结束会记录TransportStoppedUnexpectedly并触发同批停止；FailureObserved在首次生命周期故障时通知监管器，不等待故障设备漫长收尾。Stopped失败继续隔离，不能把异常当资源成功释放。监管快照只含设备/会话标识、状态、持有标记、命令队列计数和分类错误，不导出原始endpoint或参数。

若应用直接使用`CommunicationSessionOwner`，工厂及依赖仍由调用方负责保留；Host监管不接管任意外部创建的owner。更完整的边界与验证见[执行进度](../../docs/communication/COMMUNICATION_PROGRESS.md)。

## Options 与快照边界

- 配置回调必须确定性、无副作用、无IO。标准 `IOptions<T>`、`IOptionsMonitor<T>`、`IOptionsSnapshot<T>` 有不同缓存，允许重新执行配置；不承诺回调在所有缓存之间全局恰好一次。
- 默认启动校验使用monitor缓存；目录从同一缓存触发验证，不额外调用IOptions缓存。配置首次验证成功后，当前实例冻结，并在当前Host的状态对象中固定首个有效快照。启动或显式首次解析Options可触发校验，单纯注册/常规Build不触发连接。
- 即使外部清空monitor缓存并创建另一份Options，`CommunicationConfiguration`仍取原固定快照，包括目录第一次解析发生在缓存清空之后的情况。所有公开集合、设备定义、参数和能力元数据均只读；不共享可变静态目录。
- 当前是startup-only API，不提供自动IConfiguration绑定、配置热重载、命名配置或运行中endpoint替换。修改配置应重建Host；不能把monitor的新值当活动设备已经重配。

生命周期接口已有单设备所有者与受控夹具验证，但尚无具体协议驱动；不凭此声明SDK/硬件符合契约。

## 单设备所有者的已实现范围

`CommunicationSessionOwner`构造不调用工厂。显式Start只安排两个固定后台任务（生命周期与中断控制），不等待握手；Ready单独表示就绪。一个实例只启动一次，重复活动Start幂等，停止后禁止重新启动。全部驱动方法在状态锁外运行，Create/Open/Stop/Stopped按顺序实际等待；没有每条读写额外Task.Run。

- 工厂与Open分别计时，默认各10秒；停止宽限默认2秒，允许立即中断。成功返回也核对单调时钟，定时回调迟到不能吞掉已超预算的启动。完成必须早于截止点，恰到截止点视为超时。超时请求取消和Abort，不使原调用凭空完成。
- Start令牌只取消未完成的启动；Ready成功后解除注册，之后取消该令牌不能停止在线会话。Stop令牌只取消调用方的等待，实际收尾保留。尚未就绪时请求Stop会取消Ready等待，但不把Completion/ResourcesReleased提前完成。
- 真正的Open与Stop调用都已返回、Stopped成功、Abort实际调用和SDK取消回调都已结束，才尝试Dispose一次。若Stop/Abort报错但最终Stopped与Dispose均成功，资源释放可成功，生命周期错误仍保留并使Completion失败。
- Stopped信号失败或Dispose失败时，ResourcesReleased失败、所有权标志保留，不重复Dispose、不自动重试/重连。Completion结束或失败本身不等于资源释放；必须看ResourcesReleased.IsCompletedSuccessfully。
- 调用方提供冷工厂，所有者不拥有该工厂及其DI依赖。必须保留它们，直到Completion结算且ResourcesReleased成功。未知释放状态需保留会话/依赖并修复或隔离不可靠驱动，不能直接释放scope或启动替代连接。Dispose等待真实收尾，不能保证唤醒不合作的SDK。
- 快照只含身份、状态、生命周期/中断在途数、动作计数及分类错误。默认日志和对外异常不复制厂商异常消息/InnerException；日志提供者失败不能跳过物理回滚。

单个owner本身不是Host设备注册表或全局预算器；Host监管提供上文的接线、scope保留、Host内租约与启动预算。跨Host/进程的物理串口或原生SDK独占仍须具体适配器/操作系统提供证据。

`EnableConnections` 和 `EnableWrites` 默认关闭。启用写入时必须同时启用连接。全部必需设备就绪后，宿主才会接纳写入。只有实现 `ICommunicationWriteExecutor` 的会话才创建命令队列，其他会话返回 `NotSupported`。详见[有界命令与预算边界](../../docs/communication/COMMAND_SCHEDULING_PRIMITIVES.md)。

权限可能在排队期间改变时，使用 `CommunicationSupervisor.TryEnqueueAuthorized`。宿主取得设备串行访问权和 I/O 配额后、调用驱动前，会调用传入的授权策略。策略应按当前操作者、设备和点位复核请求。策略拒绝或抛出异常时，各点返回 `RejectedBeforeSend` 和 `PermissionDenied`。两个入队入口共用操作编号记录，不能用 `TryEnqueue` 重放已接纳的命令。直接调用 `TryEnqueue` 时，应用自行负责授权。开启写入仍须落实审计并核对现场允许的操作范围。

复核期间队列持有设备串行访问权和 I/O 配额。策略须限制耗时、响应取消，不能再等待同一队列、配额或宿主停机。队列会等策略和取消回调退出后再归还资源。已交给驱动的命令无法靠撤权撤销。

消息接收需要 `EnableMessages=true` 并逐设备配置 `AddMessageReceiver`；单会话收件箱有界，Host 读入口核对当前世代与 Ready。发布另需 `EnablePublishing=true` 和逐设备 `AddPublisher`，默认关闭；Host 复用 IO 预算与会话串行门，发送后取消与未知结果保持 `Indeterminate`，等待原发布调用和取消回调实际结束再释放许可。这个开关只允许显式调度，不授予 Actor/现场写入权限，也不替代审计或厂商协议验收。

预算按Host共享，可通过Options.IoBudget配置；Options.CommandQueue设置每设备条数/逻辑字节与OperationId历史容量。工厂注册可额外声明commandIoKind；原重载的读取均保守按SynchronousFallback，新增重载可独立声明readIoKind，不能从异步写推断异步读。托管读写共享IO总量/同步子预算；启动握手仍用独立启动预算，不将它冒充所有SDK调用均受同一预算约束。

Options.CommandCapacity新增Host级命令总条数/逻辑字节预算，默认1024项/16MiB，含排队、等待IO及在途写入。所有托管设备队列共享同一CommunicationCommandCapacity；每设备预算与Host总预算须同时满足，Host满返回HostCapacityFull（点位原因为QueueFull），不记入去重历史。SDK调用和取消回调实际结束、队列项真正移除后才归还容量；取消外层等待或Abort不能提前归还。快照区分条数/字节拒绝计数，不含请求内容；容量不是进程实际堆大小或会话资源释放证明。

Owner Stop先在入口拒绝新命令，取消并等待实际executor和SDK取消回调，随后才执行session.Stop/Stopped/Dispose；scope和租约最后释放。独立控制任务在队列收尾阻塞时仍能于宽限后Abort；Abort返回不代表原调用完成。根Host异步Dispose遵循同一收尾。直接使用独立队列的调用方仍自行保留executor/scope与共享预算，不属于Host自动托管对象。

新增`CommunicationSampleBatch`和显式`CommunicationSampleHub`有界订阅原语，详见[读数订阅边界](../../docs/communication/SAMPLE_SUBSCRIPTIONS.md)。按固定点位与精确会话/序列过滤，订阅各自合并最新值或保留最近序列，条数/逻辑字节与Hub预留均有限；DisposeAsync等实际读者退出才归还订阅额度。Options.SampleHub配置首个固定快照，根异步Dispose关闭Hub。配置EnablePolling与AddPolling后，Supervisor会为对应owner创建并监管采集和stream，默认不启用。Host.Stop只监管其配置产生的owner，不承诺停止任意手工源或外部owner，不据此声明协议驱动已通过。

独立owner轮询现已接入同会话读写串行、共享IO预算及真实读/取消回调停止，详见[单设备轮询](../../docs/communication/OWNED_POLLING.md)。Host接线通过[采集配置与监管](../../docs/communication/HOST_POLLING.md)启用，新增28项后累计233项本地通过；均为内存合同，不是报文/实机或长稳证据。

新增[结构化故障与纯退避决策](../../docs/communication/RECONNECT_POLICY.md)，累计本地297项通过；未知/授权/配置错误不获得重试资格，超时后晚到故障不会丢失。纯策略不启动连接、不是释放证明；现已通过[Host运行器](../../docs/communication/HOST_RECONNECT.md)显式接入，默认关闭，实际资源释放后才新世代重建。本批累计330项本地通过，旧队列不转移，Host内有界OperationId历史跨世代保留。

新增独立[内存点位模拟器](../../docs/communication/POINT_SIMULATOR.md)，只引用Abstractions/BCL，接入既有Host采集/命令/重连。点位、seed、脚本和容量固定，模拟存储跨世代保留；明确分离实际应用与ACK，Stop等真实延迟退出。新增40项后累计370项本地通过，包含20设备×100点的手动时钟合同，不是实际吞吐/长稳证据。

新增[必需/可选设备策略](../../docs/communication/HOST_DEVICE_POLICY.md)，累计408项本地通过。Ready只要求Required当前在线，新增工作另检查目标在线；Optional离线呈Degraded，逐设备故障保留。所有设备仍参与真实Stop/Dispose，未知释放和不安全收尾不会被可选策略掩盖。

后续仍需P1综合与真实包验收、授权审计/读回、持续运行入口与资源采样、全协议适配。模拟合同测试不计现场验收；手动时钟不作实时压力/长稳证据。

新增[本地验证包与独立Console消费者](../../docs/communication/LOCAL_PACKAGE_CONSUMER.md)：从严格fresh build生成四个真实本地NuGet容器，隔离feed/cache、只PackageReference、核对DLL/PDB/包摘要及实际装载/原生进程架构。Linux x64实际消费通过；生产项目继续不可打包/API未冻结，不把该验证入口当作正式发布或完整P1验收。

## 消息接收容量原语候选

`CommunicationMessageInbox` 是无 UI 的单会话、单读者缓冲。条数、逻辑字节和路由数各自有硬界；容量满时明确拒绝新消息，绝不借用遥测的“丢最旧”或点位合并策略。只有真正接纳的消息才推进该路由序列；旧世代或旧序列不会进入队列。`Complete` 保留待读积压，`DisposeAsync` 唤醒并等待活跃读者后清空，快照明确统计未交付数量。逻辑字节是消息信封的设备/路由 UTF-8 与载荷预算，不代表 CLR 常驻内存或协议帧。

可选 `ICommunicationMessageAdmissionReceiver` 让协议驱动直接调用 Host 的同步准入回调。只有回调返回 `true` 后，驱动才可向对端发协议确认；返回 `false` 时必须拒绝确认并关闭该接收会话。Host 对旧的 `ICommunicationMessageReceiver` 流接口保持原有处理，因此已有接收实现无需改动。驱动仍须自己维护有界的包 ID 去重状态、确认帧 IO 和停止排空；该新接口只解决确认前的 Host 容量与世代栅栏。

目前**没有接入任何通过验收的厂商接收回调**。不能因为此软件合同通过测试就声明 MQTT QoS、告警、审计或现场消息可靠交付。发布端的 `TransportAccepted` 只表示本地发送成功；QoS 1/2 必须等待关联的协议 ACK，不能把 HSL 发布方法的成功返回直接升级为 `ProtocolAcknowledged`。

详见 [设备通讯设计](../../docs/architecture/device-communication.md)。
