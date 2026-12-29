// ============================================================================
// 文件名称 / File Name   : DemoStopObserver.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 控制模拟宿主的停机时刻，复现取消等待和资源释放失败。
//                          Control simulator shutdown to exercise cancelled waits and disposal failures.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 控制模拟宿主的停机时刻，复现取消等待和资源释放失败。
//                          Control simulator shutdown to exercise cancelled waits and disposal failures.
// 关键约束 / Constraints : 只注册在测试宿主内，所有等待均有超时。
//                          Register only in test Hosts and bound every wait.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Hosting;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

/// <summary>
/// 为每个测试提供独立的停机信号。
/// <para>Provides a separate shutdown barrier for each test.</para>
/// </summary>
internal sealed class DemoStopObserver(bool failDisposal = false) : IHostedService, IAsyncDisposable
{
    internal TaskCompletionSource Stopping { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal int DisposeCount { get; private set; }

    /// <inheritdoc />
    /// <remarks>
    /// 不延迟启动。
    /// <para>Do not delay startup.</para>
    /// </remarks>
    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    /// <remarks>
    /// 通知测试已进入停机，再等待放行。
    /// <para>Signal shutdown before waiting for the test to release it.</para>
    /// </remarks>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        Stopping.TrySetResult();
        await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>
    /// 记录实际释放次数。
    /// <para>Count actual disposal attempts.</para>
    /// </remarks>
    public ValueTask DisposeAsync()
    {
        DisposeCount++;
        return failDisposal ? ValueTask.FromException(new IOException("Simulated disposal failure.")) : ValueTask.CompletedTask;
    }
}
