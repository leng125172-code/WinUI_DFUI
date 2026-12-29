// ============================================================================
// 文件名称 / File Name   : DemoConnectionAudit.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 连接操作前确认审计提交，操作后单独核对结果记录。
//                          Confirm the audit commit before a connection action and persist its outcome separately.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 连接操作前确认审计提交，操作后单独核对结果记录。
//                          Confirm the audit commit before a connection action and persist its outcome separately.
// 关键约束 / Constraints : 审计等待期间若操作员、页面或权限变化，拒绝继续。
//                          Recheck the operator, page and permission after awaiting the audit barrier.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Demo.Communication;

/// <summary>
/// 将操作申请、权限复核、执行和结果写入按顺序串联。
/// <para>Order the request, permission recheck, operation and outcome record.</para>
/// </summary>
internal static class DemoConnectionAudit
{
    internal static async Task<(string Phase, bool Recorded)> ExecuteAsync(
        Func<CancellationToken, Task> flush,
        Func<bool> stillAuthorized,
        Func<CancellationToken, Task> operation,
        Func<string, bool> record,
        CancellationToken token)
    {
        try
        {
            // [AI-Note] 入队只表示接收。等待同一个 SQLite 写入器提交后才能操作，续体需回到界面线程。
            // [AI-Note] A queued request can still fail. Await the same SQLite writer and resume on the UI thread.
            await flush(token);
        }
        catch (Exception)
        {
            return ("AuditUnavailable", false);
        }

        string phase;
        try
        {
            token.ThrowIfCancellationRequested();
            if (!stillAuthorized())
            {
                phase = "Denied";
            }
            else
            {
                await operation(token);
                phase = "Completed";
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // 只报告这次等待超时。宿主释放情况仍由连接服务给出。
            // Only this wait timed out. Host cleanup remains observable through the connection service.
            phase = "TimedOut";
        }
        catch (Exception)
        {
            phase = "Failed";
        }

        try
        {
            // [AI-Note] 超时也要留下结果。使用独立时限，记录失败不会重放已执行的操作。
            // [AI-Note] Give a timeout its own bounded audit window. A recording failure never replays the action.
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            if (!record(phase)) return (phase, false);
            await flush(deadline.Token);
            return (phase, true);
        }
        catch (Exception)
        {
            return (phase, false);
        }
    }
}
