# 有界命令与 IO 预算原语（未冻结发布）

本批是自主编写、无UI/厂商依赖的P1调度实现，不是HSL驱动或已完成的通讯Host。默认注册不连接、不发送。`CommunicationIoBudget`由`AddDfuiCommunication`按Host注册一份，通过不可变`CommunicationOptions.IoBudget`配置；它只管理主动参与的调用，**不自动拦截已有驱动IO**。命令队列现已接入CommunicationSessionOwner/监管器，Host托管写命令有实际收尾测试；完整采集/订阅/重连仍未完成。

## 容量与执行

- IO预算默认最多8个在途，其中同步回退最多2个，等待申请最多256个；硬上限分别256、总并发值、4096，等待可设0。总预算和同步子预算同时检查，不能把两者相加当总量。等待满/已停止明确返回不同Admission，不默默排无限等待。
- 每队列对应一个明确的设备/世代/连接ID，构造冷、Start后一个固定后台任务，串行FIFO执行。同步回退的阻塞发生在此工作任务，必须按真实能力选择`SynchronousFallback`，不能把同步SDK标为异步规避子预算；没有每命令Task.Run。
- 默认每队列最多64项、4MiB逻辑变长负载，两个预算都包括排队和在途命令。硬上限4096项、256MiB。字节数按既有`PayloadSizeBytes`口径，不是CLR堆或协议帧大小；Host合计预算见下一节，两层同时生效。
- `TryEnqueue`显式返回Accepted/QueueFull/Stopping/WrongSession/Cancelled等结果。Accepted只代表本地收下；executor必须在每个外部效果之前调用`TryBeginSend`，失败不得发送。队列只合并唤醒信号，实际命令不使用DropOldest/DropWrite。
- 独立队列的executor由调用方提供且归属同一会话，调用方保留所有依赖到实际Completion。Host托管路径只使用同一lifetime实例上的可选executor，由owner保持唯一队列并在session.Stop之前等待真实队列收尾；scope/租约继续在session实际释放之后清理。

## Host 接线与默认禁写

EnableWrites默认false，true必须同时EnableConnections=true，否则在工厂构造前拒绝配置。全部必需设备Ready前，Supervisor.TryEnqueue返回NotReady；停止后为Stopping；旧世代/连接ID或未配置设备为WrongSession。未启用写入为WritesDisabled（PermissionDenied），只读/消息/服务器lifetime未实现可选写接口则NotSupported。开关不代表设备、点位、Actor权限或现场写入授权已经通过，完整授权/审计桥仍待P4实现。

owner在Open实际返回后、发布Ready之前创建并启动唯一命令队列，借用Host同一IO预算，使用Options.CommandQueue。工厂注册可声明commandIoKind，旧注册重载保守选择SynchronousFallback；不能把同步SDK冒充异步。启动Open/Stop/Abort有各自生命周期控制，目前共享预算覆盖托管命令，不等于所有采集/握手IO统一限流。

owner的请求停止标记与命令入口共用状态锁，随后关闭队列。等待原executor、SDK取消回调和所有排队项结算后，才调用session.Stop/Stopped/Dispose。独立控制任务在队列或回调阻塞时仍会于宽限后请求Abort，不把Abort返回当停止成功。会话未知释放/队列异常不能释放scope或租约；根Host异步Dispose先等待监管器，再停止其借用的预算。

FailureObserved是首次生命周期故障通知，监管器据此及时停止同批设备，即使报错设备仍卡在写入收尾；Completion/ResourcesReleased仍只按实际收尾结算。普通命令结果失败单独保留在Ticket，不自动重放或伪造读回；设备生命周期错误与命令业务结果不能混淆。

## 写入证据与不重放

- 沿用不可变Request、Actor、OperationId、ExpectedRevision及逐点发送栅栏，不额外发明设备CAS、权限通过或Applied。executor应映射真实协议证据；ACK仍只是ACK。
- 不同连接身份明确拒绝。队列保留所有已接受OperationId的有界集合，默认4096、最多65536；不保留完成请求的Payload。重复ID不执行，哪怕请求内容改变；历史满后明确拒绝新操作，不驱逐旧ID去冒险重发。入队前QueueFull/Cancelled/WrongSession不占历史；一旦Accepted，即使后续预算拒绝/取消也保留ID。
- 这是**单队列生命周期**内的不重放，不能冒充跨队列、重连、进程重启的全局幂等账本。调用方必须保证每会话唯一调度入口；Host-wide OperationId与重连后的不确定性仍待实现。
- 取消/停止只把仍待发送点拒绝；跨过发送栅栏的点变为Indeterminate，不能改成未发送。已收到的逐点ACK保留，部分成功不被整体覆盖。executor返回但未提供完整证据时，待发送点拒绝、已发送点不确定，返回IncompleteEvidence；不会自动补ACK或重放。
- executor异常、预算拒绝、SDK取消回调异常均有分类结果；异常消息/InnerException不进入结果，不导出原始参数或工艺值。当前尚未接审计，不能把内存结果当作持久审计。

## Host 命令总容量

`CommunicationOptions.CommandCapacity`为不可变总容量设置，默认最多1024个已接收命令、16MiB逻辑负载；硬上限65536项/1GiB。含所有托管队列的排队、等待IO预算和正在执行的项，不仅统计已经进入SDK的调用。它与每设备CommandQueue容量、IoBudget并发/等待上限各自独立，必须同时满足；启动/采集/订阅缓冲尚不计入命令容量。

`CommunicationCommandCapacity`按Host注册一份，使用首次成功校验的配置快照，monitor缓存清空不能替换活动容量。跨队列预留条数与字节是原子的，满时直接拒绝，没有额外无限等待队列。HostCapacityFull明确区别于本地QueueFull，点位仍为确定未发送的QueueFull；Host拒绝不占本地OperationId历史，可在容量恢复后由应用决定重新提交。未就绪、禁写、旧会话、重复ID、去重满、本地满等拒绝也不占共享容量。条数优先检查，快照分别记录两种拒绝次数及峰值，不存Request/工艺值。

队列项持有独立预留，只有原executor和SDK取消回调已结束、项真正移除才归还，且幂等归还。排队取消但仍滞留队列的项、停止等待被调用方取消的项、Abort返回但原调用没退的项仍占容量。若队列异常导致实际释放无法确认，保留容量与故障所有权，不盲目在finally清零。

容量表只做同步非等待的计数，不拥有worker/IO/设备，不单独停止或中断transport。Host生命周期负责停止所有托管队列；独立队列需要显式传入共享容量，并自行保留/停止executor及其依赖，不能凭借借用Host的计数器变成托管会话。原构造重载继续兼容，独立队列未传容量时只受自己的容量和IO预算限制。

逻辑字节不包括固定元数据、CLR对象/字典开销、协议封装及操作ID历史；它不是实际内存限额。去重历史仍按队列独立有界，不因容量归还而驱逐；跨重连/重启的操作账本及采集容量另行实现。

## 取消与真实收尾

提交时的token可取消此命令。排队取消先标记未发送，项仍占容量直到固定worker收尾；不会在一个阻塞调用旁边另起无限清理任务。`Ticket.Completion.WaitAsync(token)`只取消这一份等待，不能拿它当原调用已结束。

SDK收到的是队列自己的token，调用方取消通过`CancelAsync`异步转发，避免在UI上同步执行SDK回调。Ticket/队列Completion和预算名额必须等原executor任务、调用方注册注销及实际SDK取消回调全部返回，才能结算/归还。CancelAsync回调失败被分类记录，不跳过收尾。

Stop永久关闭队列 admission，拒绝剩余未发送项，取消在途项并等实际结束。Stop的token仅取消当前等待；重复Stop/Dispose继续等待同一个worker，不重复执行命令。停止IO预算只关闭申请、唤醒等待者并等待真实租约归还，不中断transport或强制释放活跃名额。驱动若忽略取消，仍需后续会话所有者的Abort/隔离方案；本原语不能保证唤醒不合作SDK。

## 本批软件验证与未完成项

累计120/120，新增21个用例：固定FIFO、条数/包含在途的字节边界、64项突发精确收拒、多Host预算隔离、总/同步上限、等待满与取消、旧连接、去重历史满、发送前后取消、停止取消等待、部分ACK/缺证据、executor/取消回调错误、阻塞同步回退及阻塞SDK取消回调。所有调用均为自主受控夹具，无端口/厂商SDK/现场操作。

首轮集成测试的额外预算申请曾挡住被测命令，手动结束该测试进程并改为被动观察Waiting状态后全量通过；这是测试等待错误，没有绕过生产容量限制。手动关卡不作为压力/长稳时长。

接线批次累计140/140，新增20项验证默认禁写/只读角色、全部设备就绪、旧连接拒绝、实际写入/SDK回调先于Stop/Dispose收尾、宽限Abort不虚报完成、故障设备在途时及时停止同批、共享总/同步预算、根Host异步Dispose与停止提交竞争。全部使用受控内存夹具，未连接端口/厂商SDK/真实设备。

总容量批次累计154/154，新增14个用例覆盖并发计数/字节边界、跨设备IO等待项、回调排空前容量保留、取消停止等待与Abort、上游/本地拒绝不预留、同ID容量恢复后可重提、不同Host隔离、64项跨设备突发与停止竞争，以及Options缓存清空后的固定快照。

独立owner现有[读写串行和实际读停止](OWNED_POLLING.md)，固定轮询和命令worker按同一顺序先取得会话串行入口、再参与共享IO预算；等待任一原调用/取消回调时两种额度都不提前释放。独立队列原构造重载不自动与外部轮询共享会话入口。

Host显式采集现已[接入配置/根释放](HOST_POLLING.md)，累计本地233项通过，读写分别声明IO模式但共享同一Host预算。

后续：授权/审计/权威读回、重连/旧世代、完整模拟器和真实通讯包消费。原框架包消费和旧批次CI不替代本批/通讯NuGet验收。

Host显式重连后，Supervisor每设备的已接受OperationId历史跨当前Host所有世代保留，复用CommandQueue.MaximumRememberedOperations上限，不淘汰；当前队列快照只含本世代历史，Supervisor快照另给总记忆数。旧队列不复制到新owner，改指向新Session的已知ID也被拒绝。此内存历史不代表跨重启持久去重，见[重连边界](HOST_RECONNECT.md)。
