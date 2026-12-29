# 负载数值旁注 / Load summary notes

[ui-load-summary.json](ui-load-summary.json) 是从英文 Demo 的 1,800 秒原件提取的数值。原件与外部复核记录保留在测试环境。按原始进程号 12108 和命令 `communication-ui-load-1800` 对原件运行 [校验器](../../../../tools/Verify-Win11CommunicationUiLoad.py)，复算结果与存档逐字节一致。`review` 保存输入、工具、复核记录的 SHA-256 以及全部 52 个布尔判定。公开副本移除了主机、连接标识、原始工作负载说明等字段，不能替代原件交给校验器。

This derived summary retains numeric measurements, all 52 verdicts and the digests of the original input, verifier and review. Rechecking the original for process 12108 produced a byte-identical review. The public extract omits machine and connection identifiers and free-form workload details. The verifier requires the original input.

每个设备的接收数等于交付数、合并数、丢弃数与结束时缓冲数之和。设备索引取自模拟器编号。心跳观测数等于投递数与等待时跳过数之和。所有时间均为 UTC，名称带 `Milliseconds` 的字段以毫秒计。`loadTreeTotals` 来自负载期间 20 个自动化树，每次都核对了 20 台设备之和。树的文件时间来自归档目录，不能用于估算调度延迟。

Each device accounts for offered samples as delivered, coalesced, dropped or still buffered. Observed ticks include posts and skipped ticks while an earlier callback was pending. The 20 tree totals were individually checked against their device rows. Archive times are UTC and are unsuitable for measuring callback latency.
