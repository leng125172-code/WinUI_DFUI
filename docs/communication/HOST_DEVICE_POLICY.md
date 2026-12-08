# 必需 / 可选设备启动与故障策略

当前为自主、无UI的P1原型，通讯工程仍不可打包、API未冻结。这是配置设备的运行策略，不删减上游协议，也不代表HSL、SDK、现场或长稳验收已经完成。

## 默认兼容与配置

没有策略声明时一律Required，保留此前全部必需设备就绪、终态失败回滚整组的默认行为。显式Optional才允许该设备安全收尾后离线降级。

```csharp
builder.Services.AddDfuiCommunication(options =>
{
    // Register devices/factories as usual; policy alone enables no IO.
    options.AddDevicePolicy(new CommunicationDevicePolicy(
        "auxiliary-meter", CommunicationDeviceRequirement.Optional));
});
```

AddDevicePolicy跨模块累积；不可变条目只有DeviceId和Required/Optional，不含endpoint或设备值。Required枚举值为0。最多4096条；未知设备、重复条目（包括相同声明）、冲突和非法输入在工厂构造前失败。不放宽原有重复设备、能力、资源冲突或配置容量校验。

CommunicationConfiguration.DevicePolicies只含显式声明，缺省就是Required。首份有效快照固定，Options缓存重建不能改变活动Host策略；成功验证后不能再添加。修改设备/策略需重建Host，没有热切换。

## 首次启动与Ready

首次Required优先、同组保持配置顺序稳定排队。MaximumConcurrentStarts=1时，先配置的Optional也不能占住唯一握手名额挡住必需设备首次启动；默认全Required时顺序不变。

Root Ready只要求**当前全部Required owner在线**，包含Ready成功、未观察故障且生命周期未结束，不拿历史Ready冒充当前在线。Optional仍后台启动，不要求应用等其握手。0Required时Ready立即成功，即使Optional仍启动或以后失败；这不表示Optional可用。

Ready首次成功后不复位，启动令牌解除关联。以后停止（包括仍在启动的Optional）使用Host/Supervisor.StopAsync，根Host异步Dispose同样等待所有配置设备真实收尾。

启动、IO、命令和样本仍共用原Host预算。首次Required优先不等于永久独占或实时隔离：以后Required重连可能等待Optional尚未结束的Open所占共享启动名额，不能绕过容量或提前归还不合作调用。

## 状态与入口

首次Required未就绪是Starting；首次就绪后：

| Root状态 | 含义 |
| --- | --- |
| Running | 全部配置设备当前在线 |
| Degraded | Required全部在线，至少一个Optional启动/收尾/退避/故障离线 |
| Reconnecting | Required暂时未在线，仍按原重连/释放策略处理 |
| Faulted | 存在全局终态错误；资源释放结果仍需独立检查 |

每设备快照新增Requirement，沿用State、LastFaults、LastReconnectPlan、RetriesUsed、Owner和scope/租约标记。安全Optional故障不写入全局Failures，但逐设备证据保留；恢复后Root可以Running，LastFaults仍是上一尝试的历史诊断。正常Host Stop后设备可为Stopped，历史故障仍保留。

新增写入/订阅同时检查：Root Ready历史成功、所有Required当前在线、**目标当前在线**、精确Session和原有写/采集开关及容量。Optional离线不关闭健康Required入口；目标Optional在Starting/Draining/Backoff/Faulted时NotReady。反过来，Required重连期间在线Optional新增工作仍被根门禁挡住。健康设备已有采集按原合同可继续。

## 降级与全局错误

交给单会话owner的工厂Create/Open/Read/在线故障通知、超时、未知或永久授权/许可错误，可以在完整、安全收尾后仅使Optional离线。永久/未知错误不能重试，更不能借Optional跳过授权继续读写。

Reconnect显式启用后，仍需暂时错误/超时、全部原IO/回调/owner/scope/租约实际释放，才退避重建该设备的新世代。次数不因短暂在线重置；禁用、永久错误或耗尽后Optional保持Faulted、Root Degraded，不无限后台尝试。

以下仍全局失败：配置无效、DI工厂解析/构造失败、资源租约冲突和监管控制错误；owner Stop/Stopped/Dispose/Abort、取消回调、命令/读取drain等不安全收尾证据；scope清理失败或物理释放无法证明。包括最终资源已释放但控制过程报错的情况，仍不能假成功。未知owner/scope/租约继续保留，不重复部分清理、不重建。

晚到许可/未知证据仍参与完整最终Faults判定；安全Optional仅离线，不安全收尾升级全局失败。首次故障通知不是原调用结束；最终证据在真实收尾中核对。所有Required和Optional都参与Host Stop/Dispose，外层等待取消/超时不等于底层结束，不丢弃仍在执行的读、写或回调。

Optional重连沿用发送栅栏、逐点ACK/未知、旧会话拒绝及Host内跨世代有界OperationId历史。旧队列不转移，未知写不重放，改指向新Session的旧ID仍DuplicateOperation；不额外放宽Actor/点位权限或读回条件，ACK仍不能成为DFUI Applied。

## 验证与剩余门槛

新增38项（含原基础设施测试的Optional参数化变体），累计408/408、零失败/跳过。覆盖配置冻结/模块累积/上限/冲突、Required优先与0Required、启动/在线/晚到永久错误、Optional重连/耗尽、健康Required继续采集写入和双向门禁、实际Stop各阶段/read/回调保留、未知写不重放/去重、不安全收尾全局失败。

扩展定向测试首轮75项中1项夹具同步失败：只等设备Draining就放行阻塞executor，ACK可能合法地先于队列取消栅栏到达。改为先观察ticket已进入Indeterminate再放行，保留未知/不重放断言；同类旧夹具也补同步。不把先到ACK强改成未知，没有改生产合同、删除用例或降低最终门槛。

严格构建、ARM64交叉构建、依赖图/原PublicAPI与公私边界另留证；本批远端x64/原生ARM64 CI独立核对，交叉构建不是原生执行。P1综合、真实NuGet/持续运行资源报告、P0 SDK/分发及P2～P5仍待完成。内存/手动时钟不是现场、30分钟交互压力、8h/26h长稳。
