<!--
============================================================================
文件名称 / File Name   : launches.json
项目/模块 / Module      : WinUI.DFUI
创建人员 / Author      : Codex (AI Assisted)
创建时间 / Created     : 2027-01-01
修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
功能说明 / Description : 记录 Win11 桌面版 Demo 与 Gallery 的启动。
                         Record the Win11 desktop launches of Demo and Gallery.
============================================================================
[AI-Generated]
生成工具 / AI Tool     : Codex / GPT-6
生成时间 / Generated   : 2027-01-01
核心职责 / Core Duty   : 关联快捷方式、发布清单和实窗观测。
                         Link shortcuts, published files and window captures.
关键约束 / Constraints : 仅含本机模拟记录摘要，未做实机验收。
                         Local simulation digests only. Hardware remains untested.
审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
============================================================================
-->
# 桌面入口核对 / Desktop launches

[摘要 / Digests](launches.json) · [范围与回退 / Scope and rollback](README.md)

每个应用的两行启动数据分别来自换入前的候选入口和换入后的桌面快捷方式。`loaded` 只统计采样时已加载并核过摘要的应用与 DFUI 模块。图像和窗口树由进程号关联。

The first launch used a staged shortcut and the second used the desktop shortcut. `loaded` counts only the app and DFUI modules observed and hash-checked at sampling time. Each screenshot and window tree is paired with its process ID.
