# WinUI.DFUI.Communication.Abstractions（预留）

设备通讯合同的首批无 UI 草案已建立 net10.0 工程并纳入解决方案，尚未打包或冻结发布 API。

目前实现连接身份（设备、世代、独立连接 ID）、不可变类型化点位值，以及带质量/序列/接收和源时间的读数。二进制输入/输出防御性复制，坏质量不伪造 0，过期判断使用接收时钟，非有限浮点值不得冒充正常测量值。对象允许变量长度值，运行时必须另行执行容量预算；本工程不提供采集循环或队列。

严格构建 0 警告/错误，首批 12 项合同测试通过；仅引用 BCL，不依赖 WinUI、Controls、Host 或厂商 SDK。后续仍需能力/读写/订阅/生命周期合同、Host 注册与监管、模拟器和全部相应测试；不能据此声称已实现通讯运行时或协议驱动。

参数写入需桥接已有 `IDfuiParameterAdapter` 的版本/冲突/权威读回与 Indeterminate 语义。

详见 [设备通讯设计](../../docs/architecture/device-communication.md) 与 [能力路线](../../docs/WinUI.DFUI-industrial-platform-roadmap.md)。
