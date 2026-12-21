// ============================================================================
// 文件名称 / File Name   : DfuiMessageHandlerService.cs
// 项目/模块 / Module      : WinUI.DFUI.Messaging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiMessageHandler.cs 拆分 / Extracted from IDfuiMessageHandler.cs
// 功能说明 / Description : 为 IDfuiMessageHandler 提供 StartAsync, InvalidOperationException, DeliverAsync 操作，调用范围由 DfuiMessageHandlerService 限定。
//                          Provides StartAsync, InvalidOperationException, DeliverAsync operations for IDfuiMessageHandler through DfuiMessageHandlerService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 在 Messaging 内协调调用方和 MessageHandler 的数据边界。
//                          Coordinates data exchanged with MessageHandler in Messaging.
// 关键约束 / Constraints : 队列接纳与对端处理是不同阶段。
//                          Separate local admission from remote processing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace WinUI.DFUI.Messaging;

internal sealed class DfuiMessageHandlerService(IDfuiMessageBus messages, IServiceScopeFactory services,
    IEnumerable<IMessageHandlerRegistration> registrations) : IHostedService, IDisposable
{
    private readonly object _gate = new();
    private readonly HashSet<Task> _running = [];
    private readonly CancellationTokenSource _stopping = new();
    private IDfuiMessageScope? _scope;
    private bool _accepting;

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <inheritdoc />
    /// <remarks>
    /// 进入宿主启动流程，调用方应等待初始化结果后再使用服务。
    /// <para>Starts the hosted operation. Await initialization before consuming the service.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_stopping.IsCancellationRequested</c>。 / Rejected when a guard holds, including <c>_stopping.IsCancellationRequested</c>.</exception>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_scope is not null)
                return Task.CompletedTask;
            if (_stopping.IsCancellationRequested)
                throw new InvalidOperationException("A stopped handler service cannot be restarted.");
            var scope = messages.CreateScope();
            try
            {
                foreach (var registration in registrations)
                    registration.Attach(scope, services, this);
                _scope = scope;
                _accepting = true;
            }
            catch
            {
                scope.Dispose();
                throw;
            }
        }
        return Task.CompletedTask;
    }

    internal async Task DeliverAsync(Func<CancellationToken, Task> handle, CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            if (!_accepting)
                return;
            _running.Add(completion.Task);
        }
        try
        {
            // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
            // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _stopping.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            await handle(cancellation.Token).ConfigureAwait(false);
        }
        finally
        {
            lock (_gate)
            {
                _running.Remove(completion.Task);
                completion.TrySetResult();
            }
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <inheritdoc />
    /// <remarks>
    /// 发起有序停机，取消等待不表示后台工作已经结束。
    /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
    /// </remarks>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        Task[] running;
        lock (_gate)
        {
            _accepting = false;
            _scope?.Dispose();
            _scope = null;
            running = [.. _running];
        }
        try { _stopping.Cancel(); }
        finally { await Task.WhenAll(running).WaitAsync(cancellationToken).ConfigureAwait(false); }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose()
    {
        lock (_gate)
        {
            _accepting = false;
            _scope?.Dispose();
            _scope = null;
        }
        _stopping.Cancel();
        // Deliveries can still finish after a host's shutdown deadline expires.
        // Keep the source available to their linked tokens until it is collected.
    }
}
