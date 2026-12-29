// ============================================================================
// 文件名称 / File Name   : DemoConnectionAuditTests.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 验证连接申请的提交顺序、权限复核和结果审计。
//                          Verify admission order, renewed access checks and outcome persistence.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 验证连接申请的提交顺序、权限复核和结果审计。
//                          Verify admission order, renewed access checks and outcome persistence.
// 关键约束 / Constraints : 用可控任务模拟提交延迟，分别断言操作次数和审计状态。
//                          Delay a commit deterministically and check action counts independently of audit outcomes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Demo.Communication;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

/// <summary>
/// 控制审计写入器完成的时机，检查各阶段的权限与失败处理。
/// <para>Control commit completion to test access checks and failures at each stage.</para>
/// </summary>
[TestClass]
public sealed class DemoConnectionAuditTests
{
    /// <summary>
    /// 申请未提交时不执行操作，结果未提交时不报告已记录。
    /// <para>Neither invoke the operation before admission nor report a pending outcome as recorded.</para>
    /// </summary>
    /// <returns>两次提交均确认后完成。 / Completes when both commits have been observed.</returns>
    [TestMethod]
    public async Task AwaitsBothCommitsInOrder()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var request = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var outcome = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var trace = new List<string>();
        Task Flush(CancellationToken token)
        {
            if (trace.Count == 0)
            {
                trace.Add("admission");
                return request.Task.WaitAsync(token);
            }
            trace.Add("outcome");
            reached.SetResult();
            return outcome.Task.WaitAsync(token);
        }

        var operation = DemoConnectionAudit.ExecuteAsync(Flush,
            () => { trace.Add("authorized"); return true; },
            _ => { trace.Add("operation"); return Task.CompletedTask; },
            phase => { trace.Add(phase); return true; }, deadline.Token);
        CollectionAssert.AreEqual(new[] { "admission" }, trace);
        request.SetResult();
        await reached.Task.WaitAsync(deadline.Token);
        Assert.IsFalse(operation.IsCompleted);
        outcome.SetResult();
        Assert.AreEqual(("Completed", true), await operation);
        CollectionAssert.AreEqual(new[] { "admission", "authorized", "operation", "Completed", "outcome" }, trace);
    }

    /// <summary>
    /// 申请提交失败时，禁止进入权限复核和执行阶段。
    /// <para>Reject a failed admission before checking permission or performing the action.</para>
    /// </summary>
    /// <returns>检查三个后续回调均未执行。 / Verifies that no subsequent callback ran.</returns>
    [TestMethod]
    public async Task AdmissionFailurePreventsExecution()
    {
        int callbacks = 0;
        var result = await DemoConnectionAudit.ExecuteAsync(
            _ => Task.FromException(new IOException()),
            () => { callbacks++; return true; },
            _ => { callbacks++; return Task.CompletedTask; },
            _ => { callbacks++; return true; }, CancellationToken.None);
        Assert.AreEqual(("AuditUnavailable", false), result);
        Assert.AreEqual(0, callbacks);
    }

    /// <summary>
    /// 审计等待期间页面或身份失效时，仅记录拒绝结果。
    /// <para>Record a denial when the page or session changes during the first commit.</para>
    /// </summary>
    /// <returns>观察权限复核和拒绝记录。 / Observes the renewed access check and the denial.</returns>
    [TestMethod]
    public async Task SessionChangeDuringCommitDeniesOperation()
    {
        bool valid = true;
        int attempts = 0, commits = 0;
        string? phase = null;
        var result = await DemoConnectionAudit.ExecuteAsync(
            _ => { valid = false; commits++; return Task.CompletedTask; }, () => valid,
            _ => { attempts++; return Task.CompletedTask; },
            value => { phase = value; return true; }, CancellationToken.None);
        Assert.AreEqual(("Denied", true), result);
        Assert.AreEqual(0, attempts);
        Assert.AreEqual("Denied", phase);
        Assert.AreEqual(2, commits);
    }

    /// <summary>
    /// 在操作时限耗尽后，结果写入仍有独立的取消令牌。
    /// <para>Give the outcome its own token after the action exhausts its time budget.</para>
    /// </summary>
    /// <returns>等待超时结果写入。 / Completes after recording the timeout.</returns>
    [TestMethod]
    public async Task TimeoutUsesAFreshBoundedAuditWindow()
    {
        using var deadline = new CancellationTokenSource();
        var seen = new List<CancellationToken>();
        var result = await DemoConnectionAudit.ExecuteAsync(
            token => { seen.Add(token); return Task.CompletedTask; }, () => true,
            token => { deadline.Cancel(); return Task.FromCanceled(token); },
            phase => phase == "TimedOut", deadline.Token);
        Assert.AreEqual(("TimedOut", true), result);
        Assert.AreEqual(2, seen.Count);
        Assert.IsTrue(seen[0].IsCancellationRequested);
        Assert.IsTrue(seen[1].CanBeCanceled);
        Assert.IsFalse(seen[1].IsCancellationRequested);
    }

    /// <summary>
    /// 结果写入被拒绝，仍保留原操作的失败状态。
    /// <para>Preserve an operation failure if the audit queue rejects the outcome.</para>
    /// </summary>
    /// <returns>检查原操作只执行一次。 / Checks the action ran once.</returns>
    [TestMethod]
    public async Task OutcomeRejectionPreservesTheFailedAction()
    {
        int attempts = 0, commits = 0;
        var result = await DemoConnectionAudit.ExecuteAsync(
            _ => { commits++; return Task.CompletedTask; }, () => true,
            _ => { attempts++; return Task.FromException(new IOException()); },
            _ => false, CancellationToken.None);
        Assert.AreEqual(("Failed", false), result);
        Assert.AreEqual(1, attempts);
        Assert.AreEqual(1, commits);
    }

    /// <summary>
    /// 结果已入队但提交失败时，不重放连接动作。
    /// <para>Do not replay an action after the outcome was queued but failed to commit.</para>
    /// </summary>
    /// <returns>检查动作完成状态和审计失败状态。 / Checks both action success and audit failure.</returns>
    [TestMethod]
    public async Task OutcomeCommitFailureNeverReplaysTheOperation()
    {
        int attempts = 0, commits = 0;
        var result = await DemoConnectionAudit.ExecuteAsync(
            _ => ++commits == 1 ? Task.CompletedTask : Task.FromException(new IOException()),
            () => true, _ => { attempts++; return Task.CompletedTask; }, _ => true, CancellationToken.None);
        Assert.AreEqual(("Completed", false), result);
        Assert.AreEqual(1, attempts);
        Assert.AreEqual(2, commits);
    }
}
