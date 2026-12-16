# 独立内存点位模拟器

面向无 UI Generic Host 的自主实现，仅引用 Abstractions/BCL。没有网络、串口、厂商 SDK 或 UI 依赖；不是 HSL 实现，也不提供报文、设备或 SDK 平台验收证据。当前 `IsPackable=false`、API 未冻结。

完整配置、故障脚本、预算与验证边界见 [模拟器合同](../../docs/communication/POINT_SIMULATOR.md)。

- `SimulatorDevice` 固定点位 Schema、类型/质量/信号、显式写入权限及有界故障脚本。
- 每 Host 注册一个 `SimulatorCatalog`；状态、调用序号与模拟 Revision 跨同一目录的连接世代保留，不跨进程持久化。不同 Host 默认使用不同目录，不共享可变静态状态。
- `SimulatorSessionFactory` 冷构造，通过现有 Host 工厂注册；运行时继续拥有采集、命令序列、预算、重连和最终释放。
- 模拟器没有自己的生产循环或逐点后台任务；只响应 Host 的显式调用。`TimeProvider` 决定接收时间和脚本延迟，手动时钟用于可重复合同测试。
- 明确分离实际改值与 ACK，可表达未确认、部分写入及错误回执；ACK 不等于 DFUI 的 Applied。
