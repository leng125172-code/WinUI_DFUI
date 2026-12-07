# WinUI.DFUI.Communication.Abstractions（预留）

设备通讯合同的预留位置，目前仅设计说明，无 csproj、已发布 API 或驱动。

计划提供设备/点位身份、能力、连接世代、值/质量/时间戳、读/订阅/写结果及生命周期。仅依赖 BCL，不依赖 WinUI、Controls 或厂商 SDK；实现前先通过模拟器合同测试。

参数写入需桥接已有 `IDfuiParameterAdapter` 的版本/冲突/权威读回与 Indeterminate 语义。

详见 [设备通讯设计](../../docs/architecture/device-communication.md) 与 [能力路线](../../docs/WinUI.DFUI-industrial-platform-roadmap.md)。
