// ============================================================================
// 文件名称 / File Name   : CommunicationQueryStatus.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-27
// 修改记录 / History     : 2026-12-27 Codex 初始创建 / Initial creation
// 功能说明 / Description : 区分查询未接纳、执行失败和有效应答。
//                          Distinguish rejected queries, failures and valid replies.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-27
// 核心职责 / Core Duty   : 区分查询未接纳、执行失败和有效应答。
//                          Distinguish rejected queries, failures and valid replies.
// 关键约束 / Constraints : 只有 Completed 可携带数据。
//                          Only Completed can carry data.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication;

/// <summary>
/// 一次只读查询的最终结果。
/// <para>Terminal outcome of one read-only query.</para>
/// </summary>
public enum CommunicationQueryStatus
{
    /// <summary>驱动调用失败或应答不匹配。 / Driver failure or mismatched response.</summary>
    Failed,
    /// <summary>当前连接已返回有效应答。 / Valid reply from the current connection.</summary>
    Completed,
    /// <summary>宿主未启用按需查询。 / On-demand queries are disabled.</summary>
    Disabled,
    /// <summary>必需设备或目标连接未就绪。 / A required device or the target connection is offline.</summary>
    NotReady,
    /// <summary>设备或连接代次不匹配。 / Device or connection generation mismatch.</summary>
    WrongSession,
    /// <summary>设备未配置该操作。 / Operation absent from the device allowlist.</summary>
    NotAllowed,
    /// <summary>已有查询在途或共享预算已满。 / Query already active or shared capacity exhausted.</summary>
    Busy,
    /// <summary>调用方取消，丢弃迟到应答。 / Caller canceled and any late response was discarded.</summary>
    Canceled,
    /// <summary>会话或宿主正在停止。 / Session or host is stopping.</summary>
    Stopping,
    /// <summary>超过期限，未重发。 / Deadline exceeded without retry.</summary>
    TimedOut
}
