# 有界命令与 IO 预算原语（未冻结发布）

本批是自主编写、无UI/厂商依赖的P1调度原语，不是HSL驱动或已完成的通讯Host。默认注册不连接、不发送。`CommunicationIoBudget`由`AddDfuiCommunication`按Host注册一份，通过不可变`CommunicationOptions.IoBudget`配置；它只管理主动参与的调用，**不自动拦截已有驱动IO**。`CommunicationCommandQueue`尚未接入`CommunicationSessionOwner`/监管器；不能在此阶段声明Host Stop已覆盖通讯写入。

## 容量与执行

- IO预算默认最多8个在途，其中同步回退最多2个，等待申请最多256个；硬上限分别256、总并发值、4096，等待可设0。总预算和同步子预算同时检查，不能把两者相加当总量。等待满/已停止明确返回不同Admission，不默默排无限等待。
- 每队列对应一个明确的设备/世代/连接ID，构造冷、Start后一个固定后台任务，串行FIFO执行。同步回退的阻塞发生在此工作任务，必须按真实能力选择`SynchronousFallback`，不能把同步SDK标为异步规避子预算；没有每命令Task.Run。
- 默认每队列最多64项、4MiB逻辑变长负载，两个预算都包括排队和在途命令。硬上限4096项、256MiB。字节数按既有`PayloadSizeBytes`口径，不是CLR堆或协议帧大小；Host全部队列合计字节预算仍待接线阶段补充。
- `TryEnqueue`显式返回Accepted/QueueFull/Stopping/WrongSession/Cancelled等结果。Accepted只代表本地收下；executor必须在每个外部效果之前调用`TryBeginSend`，失败不得发送。队列只合并唤醒信号，实际命令不使用DropOldest/DropWrite。
- executor由调用方提供且归属同一会话。队列、executor、scope/transport必须保留到队列实际Completion；之后才可交给生命周期所有者断开/释放。这项所有权顺序尚待Host集成测试，不能只创建两个独立对象就声称安全接线。

## 写入证据与不重放

- 沿用不可变Request、Actor、OperationId、ExpectedRevision及逐点发送栅栏，不额外发明设备CAS、权限通过或Applied。executor应映射真实协议证据；ACK仍只是ACK。
- 不同连接身份明确拒绝。队列保留所有已接受OperationId的有界集合，默认4096、最多65536；不保留完成请求的Payload。重复ID不执行，哪怕请求内容改变；历史满后明确拒绝新操作，不驱逐旧ID去冒险重发。入队前QueueFull/Cancelled/WrongSession不占历史；一旦Accepted，即使后续预算拒绝/取消也保留ID。
- 这是**单队列生命周期**内的不重放，不能冒充跨队列、重连、进程重启的全局幂等账本。调用方必须保证每会话唯一调度入口；Host-wide OperationId与重连后的不确定性仍待实现。
- 取消/停止只把仍待发送点拒绝；跨过发送栅栏的点变为Indeterminate，不能改成未发送。已收到的逐点ACK保留，部分成功不被整体覆盖。executor返回但未提供完整证据时，待发送点拒绝、已发送点不确定，返回IncompleteEvidence；不会自动补ACK或重放。
- executor异常、预算拒绝、SDK取消回调异常均有分类结果；异常消息/InnerException不进入结果，不导出原始参数或工艺值。当前尚未接审计，不能把内存结果当作持久审计。

## 取消与真实收尾

提交时的token可取消此命令。排队取消先标记未发送，项仍占容量直到固定worker收尾；不会在一个阻塞调用旁边另起无限清理任务。`Ticket.Completion.WaitAsync(token)`只取消这一份等待，不能拿它当原调用已结束。

SDK收到的是队列自己的token，调用方取消通过`CancelAsync`异步转发，避免在UI上同步执行SDK回调。Ticket/队列Completion和预算名额必须等原executor任务、调用方注册注销及实际SDK取消回调全部返回，才能结算/归还。CancelAsync回调失败被分类记录，不跳过收尾。

Stop永久关闭队列 admission，拒绝剩余未发送项，取消在途项并等实际结束。Stop的token仅取消当前等待；重复Stop/Dispose继续等待同一个worker，不重复执行命令。停止IO预算只关闭申请、唤醒等待者并等待真实租约归还，不中断transport或强制释放活跃名额。驱动若忽略取消，仍需后续会话所有者的Abort/隔离方案；本原语不能保证唤醒不合作SDK。

## 本批软件验证与未完成项

累计120/120，新增21个用例：固定FIFO、条数/包含在途的字节边界、64项突发精确收拒、多Host预算隔离、总/同步上限、等待满与取消、旧连接、去重历史满、发送前后取消、停止取消等待、部分ACK/缺证据、executor/取消回调错误、阻塞同步回退及阻塞SDK取消回调。所有调用均为自主受控夹具，无端口/厂商SDK/现场操作。

首轮集成测试的额外预算申请曾挡住被测命令，手动结束该测试进程并改为被动观察Waiting状态后全量通过；这是测试等待错误，没有绕过生产容量限制。手动关卡不作为压力/长稳时长。

后续：队列与会话所有者真实接线、采集/写入统一入口及Host总容量、授权/审计/权威读回、超时、重连/旧世代、订阅/慢消费者、完整模拟器和真实通讯包消费。原框架包消费和旧批次CI不替代本批/通讯NuGet验收。
