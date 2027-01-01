<!--
============================================================================
文件名称 / File Name   : 2026-12-26-software-load-5334a4c.json
项目/模块 / Module      : Communication / 历史记录
创建人员 / Author      : Codex (AI Assisted)
创建时间 / Created     : 2027-01-02
修改记录 / History     : 2027-01-02 Codex 初始创建 / Initial creation
功能说明 / Description : 记录 12 月 26 日进行的八小时模拟负载及失败项。
                         Preserve the failed eight-hour simulation of December 26.
============================================================================
[AI-Generated]
生成工具 / AI Tool     : Codex / GPT-6
生成时间 / Generated   : 2027-01-02
核心职责 / Core Duty   : 按输入摘要分开记录同一提交的两轮运行。
                         Separate two runs of one commit by their original file hashes.
关键约束 / Constraints : 主程序结束不代表资源验收通过。
                         Normal process exit does not establish resource qualification.
审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
============================================================================
-->
# 12 月 26 日的八小时模拟负载

**资源验收未通过。** [原始摘要表](2026-12-26-software-load-5334a4c.json)对应 `5334a4c8bb10e0921e2a8ebe7c0f4316ee98e5fd` 于 2026-12-26 07:18:12 UTC 启动的进程。持续 28,800.082745 秒，收到 28,800 条模拟命令，停机 57.0007 ms。首小时预热后，首尾各十个采样的线程中位数均为 23，句柄均为 117。第 7,200 秒到第 18,000 秒之间，连续六个半小时的工作集中位数严格上升。独立审计拒绝本轮。

SHA-256 为 `dca588e4ffb9e8c828025ed242e7462e8243e45d0d280534773fa06606aab2eb`。已按表内摘要核对六份运行原件、消费 DLL、审计器和包报告。使用[趋势工具](../../../tools/Analyze-CommunicationLongLoadTrend.py)复算 960 行，14 个时窗完整，最长上升段为 6。相同提交于 12 月 21 日另有[一轮运行](../COMMUNICATION_PROGRESS.md)，最长上升段为 7，线程中位数 24。两轮摘要和时间不同，须分开记录。

The December 26 run failed the memory trend limit despite normal shutdown. Six consecutive 30-minute window medians rose from elapsed second 7,200 through 18,000, exclusive. Six source files, the consumer DLL, audit code and package report match the archived digests. The earlier run on December 21 used different bytes and had seven rising windows.
