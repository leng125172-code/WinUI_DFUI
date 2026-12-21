// ============================================================================
// 文件名称 / File Name   : MessagingTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 Messaging 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for Messaging.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将 HostingTests 的实际输出与场景预期比对。
//                          Compare the observed HostingTests output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 Messaging 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Messaging.</para>
/// </summary>
[TestClass]
public sealed class MessagingTests
{
    private sealed record Reading(int Value);
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"dfui-messaging-{Guid.NewGuid():N}");

    private HostApplicationBuilder CreateBuilder()
    {
        var builder = DfuiHost.CreateApplicationBuilder();
        builder.Services.ConfigureDfuiStorage(options => options.DataDirectory = Path.Combine(_directory, Guid.NewGuid().ToString("N")));
        return builder;
    }

    /// <summary>
    /// 在 MessagingTests 中核对 Clean Up 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the clean up scenario in MessagingTests within the supplied test conditions.</para>
    /// </summary>
    [TestCleanup]
    public void CleanUp()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    /// <summary>
    /// 在 Messaging 场景下核对 <c>foreign</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Host Messaging Is Idempotent And Scopes Stop Receiving by comparing <c>foreign</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task HostMessagingIsIdempotentAndScopesStopReceiving()
    {
        var builder = CreateBuilder();
        builder.Services.AddDfuiMessaging().AddDfuiMessaging();
        using var host = builder.Build();
        using var other = CreateBuilder().Build();
        Assert.AreEqual(1, host.Services.GetServices<IDfuiMessageBus>().Count());
        Assert.AreEqual(1, host.Services.GetServices<IMessenger>().Count());
        Assert.AreNotSame(host.Services.GetRequiredService<IMessenger>(), other.Services.GetRequiredService<IMessenger>());
        var bus = host.Services.GetRequiredService<IDfuiMessageBus>();
        int named = 0, ordinary = 0, foreign = 0, activated = 0;
        using var first = bus.CreateScope();
        first.Subscribe<Reading>(_ => ordinary++);
        first.Subscribe<Reading>(_ => named++, "line-a");
        using var second = other.Services.GetRequiredService<IDfuiMessageBus>().CreateScope();
        second.Subscribe<Reading>(_ => foreign++);
        await bus.PublishAsync(new Reading(1), "line-a");
        for (int index = 0; index < 12; index++)
        {
            using var activation = bus.CreateScope();
            activation.Subscribe<Reading>(_ => activated++);
            await bus.PublishAsync(new Reading(index));
        }
        await bus.PublishAsync(new Reading(99));
        Assert.AreEqual(1, named);
        Assert.AreEqual(13, ordinary);
        Assert.AreEqual(12, activated);
        Assert.AreEqual(0, foreign);
    }

    /// <summary>
    /// 验证 MessagingTests 拒绝不符合约束的输入，预期抛出 ObjectDisposedException。
    /// <para>Checks that Message Failures Reach Publisher And Other Listeners Still Run by requiring ObjectDisposedException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 MessageFailuresReachPublisherAndOtherListenersStillRun 所要求的操作。 / The current state prevents completion of message failures reach publisher and other listeners still run.</exception>
    [TestMethod]
    public async Task MessageFailuresReachPublisherAndOtherListenersStillRun()
    {
        using var host = CreateBuilder().Build();
        var bus = host.Services.GetRequiredService<IDfuiMessageBus>();
        using var scope = bus.CreateScope();
        int delivered = 0;
        scope.Subscribe<Reading>(_ => throw new InvalidOperationException("message fixture failure"));
        scope.Subscribe<Reading>(_ => delivered++);
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => bus.PublishAsync(new Reading(1)));
        Assert.AreEqual(1, delivered);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => bus.PublishAsync(new Reading(2), cancellationToken: cancellation.Token));
        Assert.AreEqual(1, delivered);
        host.Dispose();
        await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => bus.PublishAsync(new Reading(3)));
    }

    /// <summary>
    /// 在 Messaging 场景下核对 <c>stale</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Ui Messages Use Dispatcher And Disposed Pages Skip Queued Callbacks by comparing <c>stale</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="TimeoutException">不满足调用要求，触发条件包括 <c>!release.Wait(TimeSpan.FromSeconds(5))</c>。 / Rejected when a guard holds, including <c>!release.Wait(TimeSpan.FromSeconds(5))</c>.</exception>
    [TestMethod]
    public async Task UiMessagesUseDispatcherAndDisposedPagesSkipQueuedCallbacks()
    {
        using var host = CreateBuilder().Build();
        var dispatcher = host.Services.GetRequiredService<IDfuiDispatcher>();
        var controller = DispatcherQueueController.CreateOnDedicatedThread();
        dispatcher.Attach(controller.DispatcherQueue);
        try
        {
            var bus = host.Services.GetRequiredService<IDfuiMessageBus>();
            int expectedThread = await dispatcher.EnqueueAsync(() => Environment.CurrentManagedThreadId);
            int actualThread = 0;
            using var active = bus.CreateScope();
            active.Subscribe<Reading>(_ => actualThread = Environment.CurrentManagedThreadId, delivery: DfuiMessageDelivery.UiThread);
            await Task.Run(() => bus.PublishAsync(new Reading(1))).WaitAsync(TimeSpan.FromSeconds(5));
            Assert.AreEqual(expectedThread, actualThread);

            using var release = new ManualResetEventSlim();
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Task blocked = dispatcher.EnqueueAsync(() =>
            {
                entered.SetResult();
                if (!release.Wait(TimeSpan.FromSeconds(5)))
                    throw new TimeoutException("Fixture release did not arrive.");
            });
            try
            {
                await entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
                int stale = 0;
                using var leaving = bus.CreateScope();
                leaving.Subscribe<Reading>(_ => stale++, delivery: DfuiMessageDelivery.UiThread);
                Task delivery = bus.PublishAsync(new Reading(2));
                Assert.IsFalse(delivery.IsCompleted);
                leaving.Dispose();
                release.Set();
                await delivery.WaitAsync(TimeSpan.FromSeconds(5));
                Assert.AreEqual(0, stale);
            }
            finally
            {
                release.Set();
                await blocked;
            }
        }
        finally { await controller.ShutdownQueueAsync(); }
    }
}
