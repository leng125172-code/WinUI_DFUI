// ============================================================================
// 文件名称 / File Name   : CommunicationPublishAdmission.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationPublishQueue.cs 拆分 / Extracted from CommunicationPublishQueue.cs
// 功能说明 / Description : 处理 CommunicationPublishQueue 中的消息发布与应答。
//                          Handles publication and acknowledgement in CommunicationPublishQueue.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationPublishQueue 的数据边界。
//                          Coordinates data exchanged with CommunicationPublishQueue in Communication.
// 关键约束 / Constraints : 本地发送完成不表示下游已接收。
//                          A completed local send cannot establish downstream receipt.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationPublishQueue 中的消息发布与应答。
/// <para>Handles publication and acknowledgement in CommunicationPublishQueue.</para>
/// </summary>
public enum CommunicationPublishAdmission
{
    /// <summary>已满足当前准入条件，后续结果另行确认。 / Admission granted, subsequent outcome tracked separately.</summary>
    Accepted,
        /// <summary>当前容量不足，拒绝本次准入。 / No capacity remains for this admission.</summary>
        QueueFull,
        /// <summary>正在结束已有工作，不应接纳新请求。 / Outstanding work is draining. Avoid new admissions.</summary>
        Stopping,
        /// <summary>连接代次不符，禁止沿用旧请求。 / The request belongs to another session generation.</summary>
        WrongSession,
        /// <summary>操作标识已登记，禁止重复下发。 / The operation ID is already registered.</summary>
        DuplicateOperation,
    /// <summary>无法再保存去重记录，拒绝新操作。 / Reject new operations when no deduplication slot remains.</summary>
    DeduplicationCapacityReached,
        /// <summary>处理被取消，不撤销已经发生的外部影响。 / Cancellation does not undo prior external effects.</summary>
        Cancelled,
        /// <summary>Publishing 未启用，不能发起该操作。 / Publishing is disabled. Do not start this operation.</summary>
        PublishingDisabled,
        /// <summary>尚在准备或检查，不能提前视为完成。 / Preparation or validation is pending.</summary>
        NotReady,
        /// <summary>当前配置不支持此操作。 / is not supported in this configuration.</summary>
        NotSupported
}
