// ============================================================================
// 文件名称 / File Name   : CommunicationOwnedPollingTests.TimeoutNotification.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-27
// 修改记录 / History     : 2026-12-27 Codex 初始创建 / Initial creation
// 功能说明 / Description : 验证超时通知尚未退出时，迟到的读取结果不会发布或提前归还读配额。
//                          Check that a late read cannot publish or return its permit during timeout notification.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-27
// 核心职责 / Core Duty   : 用手动时钟和受控日志回调复现读取结束与超时停机之间的竞态。
//                          Reproduce read completion racing timeout shutdown with a manual clock and a gated logger.
// 关键约束 / Constraints : 仅通过公开会话接口核验，所有等待有界，失败时也必须解除阻塞并清理会话。
//                          Use public session APIs, bound all waits and unblock and clean up the session even on failure.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 覆盖超时通知已经开始但停机请求尚未送达的轮询状态。
/// <para>Exercise polling after timeout notification begins and before the stop request reaches the worker.</para>
/// </summary>
public sealed partial class CommunicationOwnedPollingTests
{
    /// <summary>
    /// 日志回调被阻塞时让驱动返回有效读数，核对该批次被丢弃、配额未转交且超时只记录一次。
    /// <para>Return valid samples while logging is blocked and verify no publication, no permit handoff and one timeout.</para>
    /// </summary>
    /// <returns>超时回调退出并完成会话清理后结束。 / Completes after the callback exits and the session drains.</returns>
    [TestMethod]
    public async Task LateReadRetainsPermitUntilTimeoutNotificationReturns()
    {
        var clock = new ManualCommunicationTimeProvider();
        var logger = new BlockingReadTimeoutLogger();
        var driver = new Fixture(false, false, false, false);
        var factory = new ControlledSessionFactory((_, _) => driver);
        await using var budget = new CommunicationIoBudget(new(1, 1, 1));
        await using var hub = new CommunicationSampleHub();
        var owner = new CommunicationSessionOwner(factory, new("D", "Fixture", "fixture:read"),
            new CommunicationSessionId("D", 1, Guid.NewGuid()), new(TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(1)),
            clock, logger, null, new(Plan(), budget, hub, new(Interval, ReadTimeout)));
        Task dispatch = Task.CompletedTask;
        Task? handoff = null;

        // [AI-Note] 只有一个读配额。先排入另一名等待者，避免归还后立即重取导致活动计数看似不变。
        // [AI-Note] Queue a competing waiter for the sole permit so a release and immediate reacquisition cannot hide in the count.
        async Task ObserveHandoffAsync()
        {
            using var limit = new CancellationTokenSource(Deadline);
            var grant = await budget.AcquireAsync(CommunicationIoKind.SynchronousFallback, limit.Token);
            using var lease = grant.Lease;
            Assert.AreEqual(CommunicationIoAdmission.Granted, grant.Admission);
            Assert.IsNotNull(lease);
        }

        try
        {
            await owner.StartAsync().WaitAsync(Deadline);
            await owner.Ready.WaitAsync(Deadline);
            await driver.ReadGate.Reached.WaitAsync(Deadline);
            await clock.WaitForTimerScheduledAsync(ReadTimeout).WaitAsync(Deadline);
            var subscription = owner.TrySubscribe();
            Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Created, subscription.Admission);
            await using var reader = subscription.Subscription!;
            handoff = ObserveHandoffAsync();
            Assert.AreEqual(1, budget.GetSnapshot().Waiting);

            // [AI-Note] Advance 同步调用计时器。单独推进时钟，让日志在记录故障与请求停机之间停住。
            // [AI-Note] Advance dispatches timers synchronously. Advance separately to hold logging between fault recording and stop.
            dispatch = Task.Run(() => clock.Advance(ReadTimeout));
            await logger.Entered.Task.WaitAsync(Deadline);
            Assert.AreEqual(CommunicationSessionFailure.ReadTimedOut, await owner.FailureObserved.WaitAsync(Deadline));
            driver.ReadGate.Release();
            await driver.ReadReturned.Task.WaitAsync(Deadline);

            // [AI-Note] 仅用实时时限观察错误的配额转交，协议时钟仍停在读取截止点，不取消排队请求。
            // [AI-Note] A wall-clock window detects early handoff without cancelling the waiter or advancing the read deadline.
            await Assert.ThrowsExactlyAsync<TimeoutException>(() => handoff.WaitAsync(TimeSpan.FromMilliseconds(150)));
            Assert.IsFalse(dispatch.IsCompleted);
            Assert.IsFalse(owner.GetSnapshot().StopRequested);
            Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            Assert.AreEqual(CommunicationSessionFailure.ReadTimedOut, owner.GetSnapshot().Failures.Single());
            Assert.AreEqual(1, logger.Notifications);
            Assert.AreEqual(1, budget.GetSnapshot().SynchronousActive);
            Assert.AreEqual(1, budget.GetSnapshot().Waiting);
            Assert.AreEqual(1L, owner.GetPollingSnapshot()!.Attempts);
            Assert.AreEqual(0L, owner.GetPollingSnapshot()!.PublishedBatches);
            Assert.AreEqual(0, driver.Lifetime.StopCalls);
            Assert.AreEqual(0, driver.Lifetime.DisposeCalls);

            logger.Release.TrySetResult();
            await dispatch.WaitAsync(Deadline);
            await handoff.WaitAsync(Deadline);
            var failure = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(
                () => owner.Completion.WaitAsync(Deadline));
            Assert.AreEqual(CommunicationSessionFailure.ReadTimedOut, failure.Failure);
            Assert.AreEqual(CommunicationSessionFailure.ReadTimedOut, owner.GetSnapshot().Failures.Single());
            Assert.AreEqual(1, logger.Notifications);
            Assert.AreEqual(0, owner.GetSnapshot().DiagnosticFailures);
            Assert.AreEqual(1, driver.Reads);
            Assert.AreEqual(0L, owner.GetPollingSnapshot()!.PublishedSamples);
            Assert.IsTrue((await reader.ReadAsync().WaitAsync(Deadline)).Completed);
            Assert.AreEqual(0, budget.GetSnapshot().Active);
            Assert.AreEqual(0, budget.GetSnapshot().Waiting);
            Assert.AreEqual(1, driver.Lifetime.StopCalls);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally
        {
            logger.Release.TrySetResult();
            driver.ReadGate.Release();
            try { await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
            catch (CommunicationSessionLifecycleException) { /* 已在主断言核验超时。 / Timeout checked above. */ }
            await dispatch.WaitAsync(Deadline);
            if (handoff != null) await handoff.WaitAsync(Deadline);
        }
    }

    private sealed class BlockingReadTimeoutLogger : ILogger<CommunicationSessionOwner>
    {
        private int _notifications;
        internal int Notifications => Volatile.Read(ref _notifications);
        internal TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Warning;

        /// <inheritdoc />
        /// <remarks>
        /// 依赖结构化故障值，避免把无关警告或本地化文本误认作读取超时。
        /// <para>Match the structured failure value to exclude unrelated warnings and localized text.</para>
        /// </remarks>
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel != LogLevel.Warning || state is not IEnumerable<KeyValuePair<string, object?>> fields ||
                !fields.Any(field => field.Key == "Failure" && field.Value is CommunicationSessionFailure.ReadTimedOut))
                return;
            Interlocked.Increment(ref _notifications);
            Entered.TrySetResult();
            Release.Task.WaitAsync(Deadline).GetAwaiter().GetResult();
        }
    }
}
