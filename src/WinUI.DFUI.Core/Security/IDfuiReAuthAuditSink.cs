// ============================================================================
// 文件名称 / File Name   : IDfuiReAuthAuditSink.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiReAuthService.cs 拆分 / Extracted from IDfuiReAuthService.cs
// 功能说明 / Description : 为 IDfuiReAuthService 提供 RecordAsync 操作，调用范围由 IDfuiReAuthAuditSink 限定。
//                          Provides RecordAsync operations for IDfuiReAuthService through IDfuiReAuthAuditSink.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Security 内协调调用方和 ReAuthService 的数据边界。
//                          Coordinates data exchanged with ReAuthService in Security.
// 关键约束 / Constraints : 身份验证与操作授权分开判定，界面可见性不能替代权限检查。
//                          Check authorization separately from sign-in and control visibility.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WinUI.DFUI.Dialogs;

namespace WinUI.DFUI.Security;

/// <summary>
/// 在 ReAuthService 中隔离 IDfuiReAuthAuditSink 的身份验证和会话权限。
/// <para>Every registered sink must confirm the decision before approval is returned. Do not retain credentials.</para>
/// </summary>
public interface IDfuiReAuthAuditSink
{
    /// <summary>
    /// 在 IDfuiReAuthAuditSink 中调度 Record，调用方需要观察异步结果及异常。
    /// <para>Coordinates record in IDfuiReAuthAuditSink. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="record">传给 RecordAsync 的 DfuiReAuthAuditRecord 输入。 / DfuiReAuthAuditRecord input to RecordAsync.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task RecordAsync(DfuiReAuthAuditRecord record, CancellationToken cancellationToken = default);
}
