// ============================================================================
// 文件名称 / File Name   : CommunicationMessageAdmission.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationMessageInbox.cs 拆分 / Extracted from CommunicationMessageInbox.cs
// 功能说明 / Description : 处理 CommunicationMessageInbox 中的消息接收和投递。
//                          Handles message reception and delivery in CommunicationMessageInbox.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationMessageInbox 的数据边界。
//                          Coordinates data exchanged with CommunicationMessageInbox in Communication.
// 关键约束 / Constraints : 队列接纳与对端处理是不同阶段。
//                          Separate local admission from remote processing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationMessageInbox 中的消息接收和投递。
/// <para>Handles message reception and delivery in CommunicationMessageInbox.</para>
/// </summary>
public enum CommunicationMessageAdmission
{
    /// <summary>已满足当前准入条件，后续结果另行确认。 / Admission granted, subsequent outcome tracked separately.</summary>
    Accepted,
    /// <summary>连接代次不符，禁止沿用旧请求。 / The request belongs to another session generation.</summary>
    WrongSession,
    /// <summary>序号已过期，不能覆盖更新的数据。 / An older sequence cannot replace newer data.</summary>
    OldSequence,
    /// <summary>Route Capacity 容量已用尽，等待释放后再提交。 / Route Capacity is full. Wait for capacity.</summary>
    RouteCapacityFull,
    /// <summary>当前容量不足，拒绝本次准入。 / No capacity remains for this admission.</summary>
    BufferFull,
    /// <summary>单条消息超过允许字节数。 / A message exceeds its byte budget.</summary>
    MessageTooLarge,
    /// <summary>已结束本次生命周期。 / The current lifetime has ended.</summary>
    Closed
}
