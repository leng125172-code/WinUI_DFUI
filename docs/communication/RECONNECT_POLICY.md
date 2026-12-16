# 故障分类与有界重连决策原语

这是 P1 的自主、无厂商依赖原型，API 未冻结且不可打包。本文件说明纯决策部分；Host现已在[重连运行器](HOST_RECONNECT.md)中显式应用它。默认仍禁用，不改变现场连接/写入权限，纯Evaluate本身不建立连接。

## 为什么不能直接重试 OpenFailed

原有 FactoryFailed/OpenFailed/ReadFailed 只描述失败位置，不能证明是网络瞬断。授权失败、配置错误、未知 SDK 错误都可能落入相同位置；读取超时之后还可能迟到一个许可错误。因此保留原生命周期枚举/唤醒任务，同时增加独立的、结构化的故障种类。

`CommunicationTransportException(kind)` 供适配器在已经确认原因的边界明确翻译错误；它不接受原始消息、InnerException、地址、凭据或工艺值。不能从厂商异常文本或任意 BCL 异常类型推断暂时故障，不能把授权失败改标为可重试。普通异常、包裹在 AggregateException 中但没有在适配边界明确翻译的错误，均保持 Unknown。

| Kind | 默认重试资格 |
| --- | --- |
| TransientTransport、Timeout | 仅在允许的传输/工厂/打开/读取阶段可候选；不是释放证明 |
| Unknown | 不重试，等待明确原因或人工处理 |
| AuthenticationDenied、AuthorizationDenied、LicenseDenied | 不重试，不触碰或绕过授权机制 |
| InvalidConfiguration、UnsupportedOperation、ProtocolViolation | 不重试，先修复配置/能力/合同 |
| ResourceFailure | 不做网络式重试风暴；先处理本地资源/容量 |

运行时自己观察到的工厂/打开/读取截止点映射 Timeout；读值合同错误映射 ProtocolViolation，不支持读取映射 UnsupportedOperation，流/预算不可用映射 ResourceFailure。无明确原因的 Stopped 信号仍是 Unknown，不擅自称为网络故障。

## 首次错误与最终证据

owner 快照新增只读 `Faults`，每条包含原 Failure 位置和 Kind。每次快照拷贝集合，之后的故障不会修改旧快照。生命周期异常新增 Kind，保留原 Failure 和单参数构造；原日志不复制 SDK 消息，增加固定种类字段。

`FailureObserved` 仍只唤醒首次生命周期错误，**不是最终证据，也不是物理释放**。Ready/Completion 异常的 Failure/Kind 同样表示最早错误：例如 ReadTimedOut/Timeout 后迟到 LicenseDenied，Completion 可仍表示 Timeout，但最终 Faults 会包含两项，后者阻止重试。运行器必须在实际收尾后检查完整最终 Faults，不能只看首次异常或第一项种类。

本批修正了停止后读取异常被静默忽略的分支。预期取消仅在异常携带**本次准确操作令牌，且该令牌已请求取消**时忽略；默认令牌或另一任务的取消异常仍记录 Unknown。打开、读取、轮询等待和截止观察均按自己的令牌区分。适配器须准确保留预期取消的关联，不以错误文本猜测；其他真实晚到异常即使在停止中也保留。正常外层 Stop 等待取消仍不取消或释放实际收尾。

## 纯策略：只计算资格和等待时间

`CommunicationReconnectPolicy.Evaluate(faults, retriesUsed, jitterUnit)` 是无 IO、无任务/计时器、无可变全局状态的决策计算。构造单独策略的 `Enabled=true` 只启用计算；通过Host Options.Reconnect显式应用时才启用受监管运行器。

- 默认 Disabled；最多重试默认 3 次、硬上限 32 次，**不含首次尝试**。retriesUsed 是未来运行器维护的累计值；策略不会因握手成功而自动清零，也不自己维护计数。最大重试数可为 0。
- 基础等待默认 500 ms，按重试序号翻倍，默认封顶 30 s；初始至少 10 ms，配置上限最多 5 min，最大等待必须不小于初始值。指数饱和计算不溢出。
- 抖动比例默认 0.2，范围 0～1。明确传入 0～1 的 jitterUnit，使用 `base × (1 - fraction + 2 × fraction × unit)`；最终仍夹在 10 ms～最大等待之间，不产生零延迟风暴。策略本身不抽随机数或等待，测试完全可重复；运行器要在锁外取随机值、用 TimeProvider 作可取消等待。
- 证据为空不重试。最多检查 128 项，超出明确拒绝，不对无限输入无限枚举；检查全部有界证据，晚到的永久/未知错误能阻止早先暂时错误。异常枚举器不是 SDK 隔离边界，调用方仍须提供最终只读快照。
- Stop/Stopped/Dispose/Abort、控制或取消回调、读写排空失败均为 UnsafeLifecycle，即使被错误标作暂时故障也不重试。已知非传输阶段（错误读值、不支持读取、流/预算不可用）也不能借暂时标签获得资格。
- RetryEligible 仅返回候选重试序号和延迟，其他决定延迟为零且没有可执行动作。它不包含或携带任何写请求，不能作为命令重放入口。

## 运行器必须持续满足的门槛

1. 当前失败 owner 的原始读/写/取消回调及全部实际任务完成，ResourcesReleased 成功，owner Dispose 完成，原工厂作用域清理及资源租约释放成功；任一步未知或失败就隔离，不创建替代连接。Eligibility 不是这些门槛的替代。
2. 替换当前 Supervisor 的失败处理分支，不能在它已经停止整批 Host 的同时另起后台重试。首次就绪和运行中重连的状态/入口分别定义，计数/任务/退避有界；停止能取消退避且不残留定时器或下一次工厂调用。
3. 新建独立作用域和 owner，Generation 递增、ConnectionId 更新；原 owner 不重新 Start。旧读取/订阅结果不能污染新会话。按实际支持策略恢复采集，页面获取新会话或由桥接明确重新订阅。
4. 不转移/重放旧队列：已发送且不确定的结果保持不确定，未发送项拒绝。当前Host已保留有界跨世代OperationId记录；跨进程/重启的持久去重仍须后续完成，不能只靠新的空队列冒充全局去重。
5. 通过实际 owner/scope/租约门槛、后台等待、取消、失败耗尽、旧世代、写入不重放等回归，再做真实包/桌面/压力长稳。暂时错误分类与私有 HSL 适配映射还需按协议逐项验证。

## 本批验证

新增 64 项，累计本地 297/297、零失败/零跳过。覆盖种类与隐私、Factory/Open/Read 的显式和未知错误、快照不变、超时后迟到许可/未知/无关取消、准确令牌的预期取消、未知 Stopped、释放失败不能重试，以及默认禁用、次数边界、指数封顶、确定抖动/上下界、非法输入、无限证据和阶段优先规则。所有测试使用内存夹具和手动时钟；没有厂商实现、报文、现场、实时压力或 8/26 小时长稳证据。

原 8 份 PublicAPI 文件保持基线一致；无 UI/厂商依赖与公私隔离独立检查，严格构建和双架构 CI 按对应提交留证。自动重连已接入并在330项批次本地验证；完整模拟器、P1综合与真实包、P0 SDK/分发依据及P2～P5仍待完成。
