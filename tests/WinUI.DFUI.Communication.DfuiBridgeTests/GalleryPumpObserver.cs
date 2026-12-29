// ============================================================================
// 文件名称 / File Name   : GalleryPumpObserver.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 首次创建 / Initial creation
// 功能说明 / Description : 给模拟采集服务注入监督故障并记录错误日志。
//                          Inject a supervisor failure and capture the pump's error log.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 用独立信号区分进入回调、允许返回和服务报告异常。
//                          Signal callback entry, release and error reporting independently.
// 关键约束 / Constraints : 仅阻塞测试中的监督回调，首批样本到达前不干预启动。
//                          Block only a test supervisor callback after the first sample batch arrives.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Gallery.Communication;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

internal sealed class GalleryPumpObserver : IDfuiCommunicationObservabilityBridge, ILogger<GalleryCommunicationSimulationPump>
{
    private readonly TaskCompletionSource _sampled = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal TaskCompletionSource<Exception> Logged { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal Exception? Failure { get; init; }

    /// <inheritdoc />
    public void ApplySamples(CommunicationSampleBatch batch) => _sampled.TrySetResult();

    /// <inheritdoc />
    public void ApplySupervisorSnapshot(long observationRevision, CommunicationSupervisorSnapshot snapshot)
    {
        if (!_sampled.Task.IsCompleted) return;
        Entered.TrySetResult();
        // [AI-Note] 限时阻塞同步回调，避免断言失败后测试宿主永久挂起。
        // [AI-Note] Bound the synchronous callback so a failed assertion cannot hang the test Host.
        if (!Release.Task.Wait(TimeSpan.FromSeconds(15))) throw new TimeoutException();
        if (Failure is not null) throw Failure;
    }

    /// <inheritdoc />
    public DfuiCommunicationObservabilitySnapshot GetSnapshot() => throw new NotSupportedException();

    /// <inheritdoc />
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

    /// <inheritdoc />
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (IsEnabled(logLevel) && exception is not null) Logged.TrySetResult(exception);
    }
}
