# P1 生命周期语义候选与冻结依据

本页记录当前可复核的合同，不因整理文字就宣布正式 API 冻结或完整 P1 通过。四个通讯程序集仍为 Unshipped / 显式 SDK 预览；原框架 2.1.0 Shipped API 不变。以下不要求厂商源码公开，也不代表某个 SDK 已满足这些条件。

接续状态见[P1独立底座综合复核](P1_BASELINE_REVIEW.md)：本页当前语义已接受供后续适配，软件基线已重新验证；P0未关闭，顺序阶段不提前完成，正式发行与P5长稳/交互继续各自验收。

## 所有权与完成信号

| 边界 | 当前语义 | 代表测试 |
| --- | --- | --- |
| 注册/Build/Create | 注册和构造冷，Create 不打开传输；工厂依赖属于调用者，必须保留到实际完成和成功释放 | `CommunicationSessionOwnerTests.ConstructionDoesNotCreateASessionAndExplicitStartDoesNotWaitForHandshake` |
| FactoryTimeout | 同步 Create 的失败观测预算，不能强制中断；原 Create 未返回不能归还 scope/lease。晚返回后不再 Open，仍按真实清理链收尾 | `ColdFactoryDeadlineIsSeparateAndCannotFabricateCompletionOfTheOriginalCreate` |
| Start/Ready | Start 排入工作，Ready 才表示必需设备首次就绪；Ready 是历史完成信号，不表示所有可选设备在线或现在仍可写 | `CommunicationSupervisorTests.HostStartReturnsWhileHandshakeIsBlockedAndScopeRemainsUntilActualShutdown`、设备策略用例 |
| Open 超时/取消 | 请求停止、按 grace 请求中断；原 Open 和取消回调未真正返回前不得 Dispose 或声称释放 | `VirtualOpenDeadlineRequestsAbortButKeepsTheOriginalCallAndOwnershipUntilItReallyEnds`、`AStillRunningCancellationCallbackMustReturnBeforeSessionDisposal` |
| 启动 token | Ready 后不再作为在线会话的停止控制；在线停止显式调用 Stop | `CancellingTheStartupTokenAfterReadyDoesNotStopAnOnlineSession` |
| Stop 等待方 token | 只取消该次等待；同一后台清理继续，不重复创建清理链或凭取消声明成功 | `CancellingOneStopWaitKeepsTheSameUnderlyingTeardownAndDoesNotDisposeAnOpenCall` |
| RequestAbort | 必须线程安全、及时返回，不等待 Stopped；grace 只表示请求中断的时点，不是驱动一定停止的总 SLA | `VirtualStopGraceRequestsAbortExactlyOnceWithoutReturningFalseShutdownSuccess`、`ABrokenBlockingAbortMustAlsoReturnBeforeDisposalCanBegin` |
| 释放顺序 | drain 原 IO/回调 → Stop 方法返回 → Stopped 成功 → session Dispose 成功 → scope 清理 → lease 归还；早到 Stopped 不跳过其他步骤 | `StopWaitsForTheActualStopMethodEvenIfStoppedWasSignalledEarly`、`StopMethodReturningWithoutStoppedDoesNotReleaseOrDispose` |
| 未知释放 | Stopped fault、Dispose/scope 失败等保留失败和归属，不擅自重试部分清理，不允许新世代抢用资源 | `DisposalFailureIsNotRetriedAndDoesNotPretendThatOwnershipWasReleased`、`CommunicationSupervisorTests.ScopeDisposalFailureKeepsTheLeaseAndDoesNotRepeatPartialScopeDisposal` |

无穷挂住的 Create、Open、Abort 或不可关闭 SDK 调用，不存在本合同可凭空提供的有限停止保证。必须让具体适配器满足预算，或提供已验证的隔离/关闭方案；不能靠取消外层等待、丢弃 Task、吞异常来满足验收。目标中的标准 Host Stop ≤10s 是要实测的验收指标，不能从默认2s grace推导出来。

## 故障通知的准确含义

`ICommunicationSessionFaultSource.Failure` 是可选的首个会话故障通知，可以在 Ready 前已经完成；owner 可能直到 Open 完成后才取得/检查它。它只补充分类，不证明物理 Stopped。正常停止不能为了完成通知而伪造故障/取消，也不能另起脱离 session 寿命的观察任务。

对应证据：`CommunicationHostReconnectTests.ExplicitNotificationBeforeReadyIsNotReplacedByAnUnexplainedStoppedSignal`。损坏的通知 Task/非法种类按 Unknown 处理；晚到许可失败不能被早先暂时传输错误掩盖而重试，见 `BrokenNotificationTaskOrInvalidKindIsUnknownNotRetryable` 与 `LateLicenseNotificationAfterReadFailurePreventsRetryDespiteFirstTransientEvidence`。

原 XML 使用“first online-fault”容易被误读为 Ready 后才允许通知，本次改为 session-fault 并明确时序，方法/属性/类型签名不变。没有通过改测试或放宽运行行为来迁就文字。

## 写入与调用生命周期不是同一个信号

Sent 是第一次可能产生外部副作用前的不可逆围栏。按点保留部分成功/ACK/Indeterminate；ACK不是权威读回，不能映射DFUI Applied。取消/失败可让 Sent 显示为不确定，但这不代表原调用已经退出。

票据完成、permit/命令容量归还必须等 executor 原任务与取消回调真正回收；随后 owner 才能停止和销毁会话。代表用例在 `CommunicationOwnedCommandTests`：`CancelledHostStopWaitCannotStopOrDisposeSessionBeforeActualWriteReturns`、`ReturnedWriteStillRetainsScopeAndPermitUntilSdkCancellationCallbackEnds`、`RootHostAsyncDisposeRetainsScopeAndBudgetUntilTheOwnedWriteActuallyFinishes`。写围栏/部分前缀证据见 `CommunicationWriteTests`。

本地 revision 不提供设备原子 CAS；跨重连结果未知的非幂等命令不自动重放。跨进程/重启持久去重及DFUI授权/复核/审计和权威读回属于后续具体集成，不能把当前进程内缓存当作已完成。

## 配置与资源边界

- 首次有效配置快照固定；当前未实现活动热重载/连接替换。变更配置应走明确停机/新Host路径，不能在活动 endpoint 上并发改属性。
- 默认禁用连接、采集、写入和重连。开关只允许调度，不授予现场连接/写入或某个Actor的权限。
- 逐Host scope/预算/租约隔离；规范化已知资源别名不做DNS或端口探测。内存租约不是跨进程串口锁，也不证明两个不同地址不指向同一硬件。
- Message/订阅/服务器可以使用共同生命周期，但不能因为继承/角色标签就强制套入点位轮询或写队列；后续角色合同按实际能力扩展。

## 正式冻结仍需完成

以下为最终发布来源/包与兼容性的检查清单；当前独立P1软件基线已有的单测、SDK消费和资源循环证据已在综合复核中接受。最终版本或代码变更仍需对应复验，长稳/交互不因该软件基线通过而免除。

1. 本页边界对应的完整单测、真实SDK消费者、双架构来源与资源报告闭环；8h、UI和授权长稳按各自范围如实验收。
2. 为生产预览/正式包选择明确版本及依赖兼容策略；当前0.0.0-sdkpreview与SDK最低依赖边界不是正式承诺。
3. 逐接口做一次记录的接受结论，才把对应 API 移入 Shipped；接口扩展优先通过新增可选能力/类型，禁止静默修改已发布的必实现成员。
4. P0权限/SDK、完整协议、DFUI桥接、Win11与最终交付各自门禁保留。本文不解除其中任何缺口。
