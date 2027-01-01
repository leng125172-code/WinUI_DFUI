<!--
============================================================================
文件名称 / File Name   : 2026-12-26-sample-allocations-3b0c628.json
项目/模块 / Module      : Communication / 历史记录
创建人员 / Author      : Codex (AI Assisted)
创建时间 / Created     : 2027-01-02
修改记录 / History     : 2027-01-02 Codex 初始创建 / Initial creation
功能说明 / Description : 记录同一程序测量的每点分配。
                         Record allocation per point measured by the same executable.
============================================================================
[AI-Generated]
生成工具 / AI Tool     : Codex / GPT-6
生成时间 / Generated   : 2027-01-02
核心职责 / Core Duty   : 把两组各三次测量与程序集和测量源文件关联。
                         Link two sets of three measurements to their assemblies and measurement source.
关键约束 / Constraints : 仅限单线程计数，不能换算为驻留内存或长稳结果。
                         Single-thread counts only. No inference of RSS or endurance.
审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
============================================================================
-->
# 单线程订阅分配测量

[原表](2026-12-26-sample-allocations-3b0c628.json) SHA-256 为 `c9229209c31be285187a1f0657c127ec531ffec945b6f038b8472683b057d709`。核对相同测量程序及源码摘要、两套程序集和各三份原始计数。每批 100 点，三个订阅，预热 500 批，正式测量 5,000 批。每点分配的中位数由 471.981472 字节降到 216.743664 字节，降幅约 54.08%。仅反映这次订阅路径的分配，不能据此判定内存增长、吞吐、线程数或设备性能。

[Original table](2026-12-26-sample-allocations-3b0c628.json) uses 100 points, three subscriptions, 500 warm-up batches and 5,000 measured batches. With the same executable, the median of three runs dropped from 471.981472 to 216.743664 allocated bytes per point. This observation covers allocation only.
