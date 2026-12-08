# WinUI.DFUI.Communication.Abstractions（预留）

设备通讯合同的首批无 UI 草案已建立 net10.0 工程并纳入解决方案，尚未打包或冻结发布 API。

目前实现连接身份（设备、世代、独立连接 ID）、不可变类型化点位值，以及带质量/序列/接收和源时间的读数。二进制输入/输出防御性复制，坏质量不伪造 0，过期判断使用接收时钟，非有限浮点值与非法 Unicode 不得冒充正常测量值。

写入首片包含有界批次请求（操作 ID、Actor、ExpectedRevision、连接身份）及逐点发送栅栏。点数与逻辑字节预算独立；UTF-8 预算包括设备名、Actor、点位键、Text/Bytes 与固定宽度值，排除固定数值元数据、协议封装和 CLR 对象开销。空 Text/Bytes 是合法类型值，非法 Unicode 明确拒绝。上下限为包含边界，单请求最多 4096 点/16 MiB；运行时仍必须约束队列总量、在途总量与读取/订阅容量，不能只靠单个请求预算。

发送前拒绝与发送栅栏在同一锁下二选一。栅栏返回至实际 IO 之间仍有间隙，跨过栅栏后只能保守记录已发送/结果未知，不能再报告确定未发送。ACK 与逐点部分结果保留，不提供 Applied 或权威读回确认。初始 PendingSend 只表示本地意图，不冒充已入队。状态快照不变，不自动重试；新建另一个 attempt 不是全局 OperationId 去重，必须由后续运行时所有者处理。

仅引用 BCL，不依赖 WinUI、Controls、Host 或厂商 SDK。配合 TestKit 的受控故障测试不代表真实协议/设备通过。后续仍需能力/读/订阅/生命周期合同、Host 注册与监管、轮询模拟器和全部相应测试；不能据此声称已实现通讯运行时或协议驱动。

参数写入需桥接已有 `IDfuiParameterAdapter` 的版本/冲突/权威读回与 Indeterminate 语义。

详见 [设备通讯设计](../../docs/architecture/device-communication.md) 与 [能力路线](../../docs/WinUI.DFUI-industrial-platform-roadmap.md)。
