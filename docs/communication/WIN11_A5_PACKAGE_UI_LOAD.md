# a5f5a7f Win11 包消费与通讯页负载

2026-12-14，在 Windows 11 x64 虚拟机的交互桌面运行公开提交 `a5f5a7f12bb9c10609adc031355d651e8892393f`。Demo 从 CI run [49255195721](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/49255195721) 的实际包源还原，在独立 NuGet 缓存中发布。九个 DFUI 包的归档字节与输入包源一致；运行进程中八个 DFUI 模块与已还原包的 DLL 摘要一致。详见[发布收据](evidence/a5f5a7f-win11-ui/publish-evidence.json)、[包摘要](evidence/a5f5a7f-win11-ui/package-identity.json)和[通过轮次的模块摘要](evidence/a5f5a7f-win11-ui/loaded-modules-second.json)。发布目录没有 HSL 文件。

第一次启动的[报告](evidence/a5f5a7f-win11-ui/communication-ui-load-1800-first-locked.json)为 `FAIL`：运行 1343.209 秒后，登录锁定层已盖住通讯页，见[桌面截图](evidence/a5f5a7f-win11-ui/checkpoints/desktop-first-locked.png)。旧探针仍把被遮住的页面记录为 `PageStayedLoaded=true`，所以这轮不算前台 UI 验收。[独立复算](evidence/a5f5a7f-win11-ui/communication-ui-load-1800-first-locked-review.json)同样拒绝该报告。

第二次在同一包发布目录启动新进程，PID 7568。10:56:34 UTC 发出 `communication-ui-load-1800` 请求；交互桌面定期检查前台窗口，并在通讯页内发送真实鼠标输入，避免 15 分钟闲置锁定。九次[检查点和原始截图](evidence/a5f5a7f-win11-ui/checkpoint-ledger.json)覆盖请求后 4 分 30 秒至结束后 30 分 37 秒；每次 `bring_to_front` 返回的当前前台句柄与目标窗口句柄相同。截图显示通讯页未被锁定层遮住、样本持续增加、结束后显示正常停止。这些离散检查点不能证明每一毫秒的前台状态。

[应用原始报告](evidence/a5f5a7f-win11-ui/communication-ui-load-1800.json)和[49 项独立复算](evidence/a5f5a7f-win11-ui/communication-ui-load-1800-independent-review.json)均为 `PASS`。这一版报告尚无 `LockObserved` 字段，独立复算不计锁屏规则；锁屏状态由桌面检查点单独核对。

| 观测项 | 第二轮结果 |
| --- | ---: |
| 实际运行时间 | 1800.083 秒 |
| 20 台模拟设备、每台 100 点的最低读取频率 | 10.00065 Hz |
| UI 合批刷新次数、最小间隔 | 16116 次、100.481 ms |
| 50 ms UI 心跳延迟 p99、最大 | 6.6008 ms、67.5029 ms |
| 命令接收、ACK | 1800、1800 |
| 停止耗时 | 28.1889 ms |
| 订阅、缓冲与资源 | 全部关闭、清空、释放 |

本轮应用还是 `a5f5a7f`：锁屏层检测补丁和侧栏品牌区自适应调整属于后续提交，不能倒记为本轮已运行。负载使用自研托管内存模拟器；没有执行 HSL、连接 PLC 或实施现场写入。P0 分发门禁、全部协议、厂商内核运行及目标书其余停止条件继续开放。
