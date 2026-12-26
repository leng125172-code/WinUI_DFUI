// ============================================================================
// 文件名称 / File Name   : CommunicationQueryResult.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-27
// 修改记录 / History     : 2026-12-27 Codex 初始创建 / Initial creation
// 功能说明 / Description : 向调用方返回查询结果。
//                          Return the query outcome to the caller.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-27
// 核心职责 / Core Duty   : 向调用方返回查询结果。
//                          Return the query outcome to the caller.
// 关键约束 / Constraints : 失败时不返回驱动数据或异常文本。
//                          Omit driver data and exception text on failure.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication;

/// <summary>
/// 宿主复核会话和请求后交付的只读结果。
/// <para>Read-only result after the host checks the session and request.</para>
/// </summary>
public sealed class CommunicationQueryResult
{
    internal CommunicationQueryResult(CommunicationQueryStatus status, IReadOnlyList<byte>? payload = null)
    {
        Status = status;
        Payload = status == CommunicationQueryStatus.Completed && payload is not null ? payload : Array.Empty<byte>();
    }

    /// <summary>
    /// 先核对状态，再按驱动约定解释数据。
    /// <para>Check the status before decoding the driver payload.</para>
    /// </summary>
    public CommunicationQueryStatus Status { get; }

    /// <summary>
    /// 仅成功时包含校验过的数据，其余状态为空。
    /// <para>Validated bytes on success, empty for all other outcomes.</para>
    /// </summary>
    public IReadOnlyList<byte> Payload { get; }
}
