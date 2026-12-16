// ============================================================================
// 文件名称 / File Name   : ICommunicationSessionFaultSource.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
// 功能说明 / Description : 向会话所有者报告首次明确故障。
//                          Reports the first confirmed fault to the session owner.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 分开记录故障发生与传输资源释放两个时刻。
//                          Distinguishes fault notification from transport release.
// 关键约束 / Constraints : 正常停机不触发故障任务，监视器和回调随会话停止。
//                          Normal shutdown leaves the fault task unsignalled. The session drains monitors and callbacks.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 可选的首次故障通知。会话就绪前也可能发生故障，所有者可能在打开完成后才观察到它。
/// <para>Optional first-fault notification. A fault can precede readiness and may only be observed after opening completes.</para>
/// </summary>
/// <remarks>
/// SDK 监视器及事件订阅由会话负责注销并等待回调结束，不得启动脱离会话管理的轮询。
/// <para>The session unregisters SDK monitors and subscriptions and drains callbacks. Detached polling is prohibited.</para>
/// </remarks>
public interface ICommunicationSessionFaultSource
{
    /// <summary>
    /// 仅在有明确证据时返回脱敏的首个故障类别。正常停机不得将任务置为失败或取消，任务完成也不能证明读写已停止。
    /// <para>Reports only the first confirmed, sanitized failure. Normal shutdown must neither fault nor cancel this task. Completion does not prove I/O has stopped.</para>
    /// </summary>
    Task<CommunicationFailureKind> Failure { get; }
}
