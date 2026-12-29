// ============================================================================
// 文件名称 / File Name   : DemoNotificationCounts.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo / Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 记录本次连接的通知接纳与拒绝数。
//                          Count accepted and rejected notifications for this connection.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 记录本次连接的通知接纳与拒绝数。
//                          Count accepted and rejected notifications for this connection.
// 关键约束 / Constraints : 仅导出计数和时长，不保留设备数据。
//                          Keep counters and durations only, without device data.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Demo.Communication;

internal sealed record DemoNotificationCounts(long Accepted, long Rejected);
