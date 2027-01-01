<!--
============================================================================
文件名称 / File Name   : liveness.json
项目/模块 / Module      : WinUI.DFUI.Communication
创建人员 / Author      : Codex (AI Assisted)
创建时间 / Created     : 2027-01-02
修改记录 / History     : 2027-01-02 Codex 初始创建 / Initial creation
功能说明 / Description : 逐设备检查采集进度。
                         Per-device sampling progress.
============================================================================
[AI-Generated]
生成工具 / AI Tool     : Codex / GPT-6
生成时间 / Generated   : 2027-01-02
核心职责 / Core Duty   : 比较相邻运行样本，排除启动和停机排空。
                         Compare adjacent samples outside startup and drain.
关键约束 / Constraints : 仅作软件回放记录，不证明设备性能。
                         Software run only. No physical device rating.
审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
============================================================================
-->

[liveness.json](liveness.json) · [复核方法 / Verification](README.md)

逐设备检查采集进度。比较相邻运行样本，排除启动和停机排空。

Per-device sampling progress. Compare adjacent samples outside startup and drain.
