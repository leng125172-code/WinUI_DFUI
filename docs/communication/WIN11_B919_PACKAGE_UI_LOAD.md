# b919e6f 真实包 Demo：30 分钟前台模拟负载

2026-12-14，在 Windows 11 x64 虚拟机的交互会话中，使用公开提交 `b919e6f7f4e2fb14458009e63e76249bd5318825` 的 Demo 和已核对的本地 NuGet 包源运行。Demo 以 `DfuiFromPackage=true`、`DfuiDemoCommunication=true`、`DfuiDemoAcceptance=true` 发布；运行的是公开托管内存模拟器，没有 HSL 文件或现场设备。

第二轮 20 台模拟设备、每台 100 点、目标 10 Hz 的前台负载，应用报告和 29 项独立规则检查均为 `PASS`。原始[应用报告](evidence/b919e6f-win11-ui/communication-ui-load-1801.json)与[规则检查](evidence/b919e6f-win11-ui/communication-ui-load-1801-independent-review.json)保留全部读数。

| 观测项 | 实际结果 |
| --- | ---: |
| 运行时间 | 1801.0205485 秒 |
| 20 台设备的最低读取频率 | 10.00044 Hz |
| UI 合批刷新次数 / 最小间隔 | 16531 / 100.2813 ms |
| 50 ms UI 心跳延迟 p99 / 最大 | 5.6382 / 127.3053 ms |
| 操作接收 / ACK | 1801 / 1801 |
| 停止耗时 | 2.036 ms |
| 20 路订阅及资源 | 全部关闭、缓冲清空 |

在 0、4、8、12、16、20、24、28、30 分钟保存了[前台检查点](evidence/b919e6f-win11-ui/checkpoints/)。九次检查的前台窗口句柄均为目标 Demo `0x60580`；[开始窗口](evidence/b919e6f-win11-ui/checkpoints/window-minute-00.png)与[结束窗口](evidence/b919e6f-win11-ui/checkpoints/window-minute-30.png)显示模拟负载及正常停止。检查点不能证明每一毫秒都处于前台。首轮软件负载虽通过，但前 8 分钟没有前台检查记录，因此未用首轮宣称前台验收。

同一 Demo 进程离开通讯页后，[切页前](evidence/b919e6f-win11-ui/communication-lifetime-baseline.json)与[切页后](evidence/b919e6f-win11-ui/communication-lifetime-detached.json)收据显示旧页卸载、刷新计时器停止、弱引用回收，后台样本 `17144 → 17294`，连接世代保持 1。该进程也实测了浅色/深色主题往返；本轮没有重新执行真实 DPI 和高对比度切换，先前 `dfaacc8` 的系统设置实验不能转记到此提交。

这些是包消费和软件模拟结果。P0 许可与独立身份、全部协议、厂商内核运行、现场写入、Windows 10 背景降级及目标书其余停止条件仍按各自证据验收。
