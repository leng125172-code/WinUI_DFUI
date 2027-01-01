# WinUI.DFUI.Communication.Abstractions

面向 `net10.0` 的设备、会话及读写合同。可通过[本地 SDK 预览包](../../docs/communication/SDK_PREVIEW_BUILD.md)还原，API 仍按 Unshipped 跟踪。[控制台示例](../../samples/Communication.ReadConsole/Program.cs)演示了如何核对会话、序号和质量。

目前实现连接身份（设备、世代、独立连接 ID）、不可变类型化点位值，以及带质量/序列/接收和源时间的读数。二进制输入/输出防御性复制，坏质量不伪造 0，过期判断使用接收时钟，非有限浮点值与非法 Unicode 不得冒充正常测量值。

写入首片包含有界批次请求（操作 ID、Actor、ExpectedRevision、连接身份）及逐点发送栅栏。点数与逻辑字节预算独立；UTF-8 预算包括设备名、Actor、点位键、Text/Bytes 与固定宽度值，排除固定数值元数据、协议封装和 CLR 对象开销。空 Text/Bytes 是合法类型值，非法 Unicode 明确拒绝。上下限为包含边界，单请求最多 4096 点/16 MiB；运行时仍必须约束队列总量、在途总量与读取/订阅容量，不能只靠单个请求预算。

发送前拒绝与发送栅栏在同一锁下二选一。栅栏返回至实际 IO 之间仍有间隙，跨过栅栏后只能保守记录已发送/结果未知，不能再报告确定未发送。ACK 与逐点部分结果保留，不提供 Applied 或权威读回确认。初始 PendingSend 只表示本地意图，不冒充已入队。状态快照不变，不自动重试；新建另一个 attempt 不是全局 OperationId 去重，必须由后续运行时所有者处理。

另有不可变设备定义/会话能力元数据、显式规范化资源身份及未启动会话工厂/生命周期接口草案。定义参数复制并限制64项/64KiB逻辑UTF-8，不输出参数值；设备ID与显示名称独立。Runtime已有单设备所有者和Host监管的软件合同测试，具体SDK/协议的关闭可靠性仍未验收，不凭接口存在声明驱动已通过。

仅引用 BCL，不依赖 WinUI、Controls、Host 或厂商 SDK。配合 TestKit 的受控故障测试不代表真实协议/设备通过。可选 `ICommunicationWriteExecutor` 仍必须使用原逐点栅栏并等实际调用结束；它不强迫协议服务器/消息角色实现寄存器写接口。Host 已有显式启用的生命周期监管及寄存器读写、采样订阅的软件路径；消息角色仍需自己的运行时所有者、容量和停止验证，协议/SDK/设备的实际表现也须逐项验收，不能据接口存在声称完整通讯运行支持。

参数写入需桥接已有 `IDfuiParameterAdapter` 的版本/冲突/权威读回与 Indeterminate 语义。

## 消息角色合同候选

`CommunicationMessageEnvelope` 与 `CommunicationPublishRequest` 为发布订阅、消息客户端等角色提供独立于寄存器点位的消息形状：应用路由 ID 与原始 topic/endpoint 分开，载荷在输入和取出时复制，默认每条 64 KiB，可由具体路由显式提高预算，不把该默认值当作协议能力上限。收到的消息携带会话、序列及接收时间；发出消息携带操作 ID 和 Actor。零字节消息合法，非法 Unicode、越界载荷和空操作 ID 拒绝。它们目前只是自主软件合同，不代表任一 HSL MQTT、推送或 SECS 实现已适配。

`CommunicationPublishAttempt` 的并发栅栏区分本地 PendingSend、确定发送前拒绝、可能已有外部效果的 Sent、仅确认本地发送成功的 TransportAccepted、协议层 ACK 与结果未知。TransportAccepted 仅适合所选模式没有发布 ACK 的情况，例如 MQTT QoS 0；QoS 1/2 发送调用返回成功不能据此结束，必须关联协议 ACK。协议 ACK 也不证明订阅者收到或处理。发送后取消不能退回确定未发送，也不自动重放；驱动调用必须等真实 IO 结束。可选 `ICommunicationMessagePublisher` / `ICommunicationMessageReceiver` 与现有会话生命周期组合，由 Host 所有者负责实际授权、去重、有界队列、旧世代过滤和停止排空。需要在接收后发送协议 ACK 的驱动可实现独立 `ICommunicationMessageAdmissionReceiver`，调用 Host 准入回调并只对真正准入的消息确认；拒绝时不得确认且须关闭会话。接收接口要求适配器不得隐藏无界回调缓存；现有消息队列与收件箱仍属于软件合同，尚无通过验收的厂商消息驱动。

详见 [设备通讯设计](../../docs/architecture/device-communication.md) 与 [能力路线](../../docs/WinUI.DFUI-industrial-platform-roadmap.md)。
