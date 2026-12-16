# Host 重连运行器与世代边界

当前为自主无厂商依赖的 P1 原型，不可打包、API 未冻结。这里的“运行器”指已经执行的 Host 软件路径，测试仍全部使用受控内存会话，不代表 HSL 协议、SDK、设备或现场验收。

## 显式启用与固定配置

`CommunicationOptions.Reconnect` 接受既有不可变 `CommunicationReconnectOptions`，默认 Enabled=false。显式启用必须同时 EnableConnections=true；不自动启用采集或写入，也不授予设备/点位/Actor 权限。配置继续固定在当前 Host 首个有效快照中，Options 缓存重建不能重配正在运行的循环。

默认最多重试 3 次（不含首次）、500 ms 起、30 s 封顶、0.2 抖动；具体界限见[纯策略](RECONNECT_POLICY.md)。抖动值在锁外使用 Random.Shared 获取，等待使用 TimeProvider 与当前 Host 停止令牌。次数在进入退避时预留，不因短暂握手成功清零；停止可能取消已经预留但未真正建连的一次重试。没有自动周期性计数重置或无限后台恢复。

禁用时保留原有必需设备失败即停止同批的行为。启用后，只有明确暂时故障/超时且安全收尾的尝试才重试；未知、授权、许可、配置、协议错误、不安全释放和次数耗尽仍停止必需设备批次。工厂解析失败、租约冲突和作用域清理失败是本地基础设施故障，不做网络式重试。

## 每设备唯一循环与启动预算

每台配置设备只有一个固定异步循环，串行拥有当前尝试和重试；移除了会与新尝试竞争清理的独立旧 pump。循环数受 MaximumDevices 限制，重试不额外 Task.Run。共享 MaximumConcurrentStarts 启动名额约束作用域/工厂构造与握手；初次Required优先、同组按配置顺序排队，默认全Required时保持原顺序。可选设备故障与就绪门禁见[设备策略](HOST_DEVICE_POLICY.md)。

握手成功后归还启动名额。握手失败或超时时，要等原 Open/工厂、取消回调、会话与工厂作用域实际清理完，才归还名额；Ready 超时或 Abort 返回不是释放。进入退避后不占启动名额，其他设备仍可启动。重试再次获取同一预算，停止在排队、退避到期及创建前均有检查。

## 真实释放之后才能重建

顺序是：关闭本次入口，等待原读/写/取消回调与 owner.Completion，确认 ResourcesReleased 成功，完成 owner.DisposeAsync，完成原工厂作用域清理，归还全部旧租约，检查完整最终 Faults，执行可取消退避，再创建新作用域、工厂和 owner。

任一释放未知、部分作用域 Dispose 失败时，保留该 scope/租约，不重复部分清理、不重试、不把失败覆盖成成功。实际工厂创建失败而没有返回 session 时，仍需完成工厂作用域清理，不凭 session==null 跳过它。新的 scope/租约不可能由另一个旧 pump 清理，因为当前设备循环是唯一清理者。

初次可重试错误只延缓最终判定，不是提前创建的许可。最后仍检查完整 Faults：例如早期读取暂时故障之后，关闭期间出现许可通知，会阻止重试。永久的首次错误会及时停止同批；早期暂时错误之后才出现的永久证据，会在实际收尾后作最终拒绝。候选期间所有必需设备的新增写入口保持关闭，健康设备已有采集可继续。

## 连接身份、Ready 和订阅

退避结束并确认没有停止，才分配更大的 Generation 和新的 ConnectionId，替换 identity/owner 在同一锁中完成。原 owner 不重新 Start。等待退避时快照保留已释放的上一会话及其诊断，State=Backoff；这不是在线状态。新尝试等待启动名额时，已有新 identity 但没有 owner，仍不接单。

Root Ready 首次完成必须是**当时所有必需 owner 都在线**；不能使用某个已经失败 owner 的历史 Ready。首次完成之后该 Task 是历史启动结果，不会重置；恢复状态由 Supervisor.State（Running/Reconnecting/Degraded）和每设备 State 表示。新增写/订阅除了精确 Session，还要求所有必需设备及目标当前在线、无已观察故障。owner 自身也在首次故障信号出现后拒绝新入口，覆盖故障信号与 Stop 标记间的短窗口。

旧样本流完成并释放，订阅会结束；新 owner 按新 Session 注册新流。旧请求/订阅身份在新世代返回 WrongSession，页面或未来桥接须取得新身份重新订阅。不会把旧数据改标成新连接的读数。

Supervisor.StartAsync(token) 的令牌只控制首次 Ready 前的启动，之后解除关联；退避/运行中停止使用 Supervisor.StopAsync。Generic Host 管理其传入 HostedService 的启动令牌寿命，不能把 Host.StartAsync 返回后的原令牌当作后台监管句柄；需要终止后台启动或重连时显式调用停止。停止令牌只取消调用者自己的等待，实际收尾仍继续。

## 在线故障通知不等于 Stopped

新增可选 `ICommunicationSessionFaultSource.Failure`，只提供当前 session 的首个结构化在线故障通知。通知可在写/读仍在途时到达，让 owner 关入口并请求停止；它不是 Stopped，也不是 IO/回调已结束的证明。适配器的监视任务、SDK 事件/回调仍必须由同一 session 通过 Stop/Stopped/Dispose 实际停止和注销，不能另起失去归属的轮询任务。

普通健康关闭不需要产生故障通知，owner 不会等待永不完成的健康任务。已完成的晚到通知会在实际关闭/Dispose 后再检查，防止漏掉永久错误；坏通知任务、取消或非法种类为 Unknown。通知在握手返回前已完成时，先保留明确种类，不让同时完成的 Stopped 把它改为不明原因。旧通知只属于旧 owner，不会投递到替代 owner。

## 不转移写队列与有界跨世代去重

旧队列只做真实结算：已发送而取消/结果未知仍为 Indeterminate，未发送项拒绝；新 owner 建立空执行队列，不从旧队列复制请求。恢复采集不会自动调用写 executor。

Supervisor 每设备保留已接受的 OperationId，沿用 CommandQueue.MaximumRememberedOperations 上限（默认 4096、硬上限 65536），含排队后取消或未发送而停止的已接受项，不淘汰旧记录。只有 Accepted 才占记录，容量/会话/就绪等拒绝不占；记录满返回 DeduplicationCapacityReached，不以清空历史换继续写。即使调用方把旧 ID 重新构造成新 Session 请求，也明确 DuplicateOperation；正常新操作需新 ID。

此历史跨当前 Host 的所有世代，只有 ID，不保存工艺值。它不是跨进程/重启的持久去重或持久审计；标准队列的独立构造路径仍由调用方自行管理。桥接授权/审计/权威读回及重启后幂等仍待完成，ACK 不变成 Applied。

## 软件验证与剩余工作

新增 33 项，累计本地 330/330、零失败/跳过：初始恢复、在线 Stop/Stopped/Dispose/scope 各阶段保留、读/取消回调真实退出、无返回 session 的工厂失败、准确通知/坏通知/晚到许可、旧订阅和新世代、旧写不转移/改指向仍拒绝、跨世代去重满、永久错误同批回滚、耗尽、退避停止/根 Dispose/取消等待、全体当前 Ready、共享握手预算、Open 超时原调用仍占名额、配置快照和停止/到期竞争。

重构首轮原回归发现初始启动排队顺序改变，已加显式排队链恢复配置顺序，保留原断言。新测试首轮把 Host.StartAsync 返回后的原令牌误当持久后台令牌，已改为验证 Supervisor 的显式启动合同，并保留 Host Stop/根 Dispose 退避取消测试；未改生产代码去扩张 Generic Host 的令牌寿命。首次运行只枚举到新增 29 项时没有计通过，随后补上当前 Ready、退避到期/停止竞争、启用重连的 Open 超时和无返回 session 工厂失败用例，最终最低门槛增加至 330。

全部是内存/手动时钟验证；不是 HSL 适配、报文、现场或实时压力/8h/26h长稳。完整模拟器、P1综合与真实包验收、P0 SDK/分发核实、P2～P5仍待完成，不将此批重连运行器当成整个通讯目标完成。
