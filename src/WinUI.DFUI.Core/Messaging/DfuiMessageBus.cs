// ============================================================================
// 文件名称 / File Name   : DfuiMessageBus.cs
// 项目/模块 / Module      : WinUI.DFUI.Messaging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiMessageBus.cs 拆分 / Extracted from IDfuiMessageBus.cs
// 功能说明 / Description : 为 IDfuiMessageBus 提供 CreateScope, Scope, PublishAsync 操作，调用范围由 DfuiMessageBus 限定。
//                          Provides CreateScope, Scope, PublishAsync operations for IDfuiMessageBus through DfuiMessageBus.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 在 Messaging 内协调调用方和 MessageBus 的数据边界。
//                          Coordinates data exchanged with MessageBus in Messaging.
// 关键约束 / Constraints : 队列接纳与对端处理是不同阶段。
//                          Separate local admission from remote processing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Messaging;

internal sealed class DfuiMessageBus(IMessenger messenger, IDfuiDispatcher dispatcher,
    ILogger<DfuiMessageBus> logger) : IDfuiMessageBus, IDisposable
{
    private readonly IMessenger _messenger = messenger;
    private readonly IDfuiDispatcher _dispatcher = dispatcher;
    private readonly ILogger<DfuiMessageBus> _logger = logger;
    private int _disposed;
    private bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>
    /// 建立独立的依赖解析范围，关联服务使用完毕后由调用方释放。
    /// <para>Creates a dependency scope that the caller releases after its services are no longer needed.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 IDfuiMessageScope 结果。 / IDfuiMessageScope result for the caller of create scope.</returns>
    public IDfuiMessageScope CreateScope()
    {
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        return new Scope(this);
    }

    /// <summary>
    /// 异步提交消息，按协议区分本地接纳和对端应答。
    /// <para>Submits a message asynchronously while distinguishing local admission from remote acknowledgement.</para>
    /// </summary>
    /// <typeparam name="TMessage">约束 PublishAsync 所用的 TMessage 类型。 / Type used for the TMessage contract in PublishAsync.</typeparam>
    /// <param name="message">本次投递或记录的消息。不可为空。 / Message to deliver or record. Required.</param>
    /// <param name="channel">传给 Send 的 string? 输入。省略时为 <c>null</c>。 / string? input to Send. Defaults to <c>null</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public async Task PublishAsync<TMessage>(TMessage message, string? channel = null,
        CancellationToken cancellationToken = default) where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(message);
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var envelope = new Envelope<TMessage>(message, cancellationToken);
        _messenger.Send(envelope, channel ?? string.Empty);
        // [AI-Note] 等待所有在途任务退出，避免只观察首个完成项。
        // [AI-Note] Observe all pending tasks rather than just the first completion.
        await Task.WhenAll(envelope.Deliveries).ConfigureAwait(false);
    }

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose() => Interlocked.Exchange(ref _disposed, 1);

    private sealed record Envelope<TMessage>(TMessage Message, CancellationToken CancellationToken) where TMessage : class
    {
        /// <summary>
        /// 供 Envelope 处理消息接收和投递时使用的 Deliveries，按 List&lt;Task&gt; 契约传递。
        /// <para>Carries deliveries as List&lt;Task&gt; for message reception and delivery in Envelope.</para>
        /// </summary>
        public List<Task> Deliveries { get; } = [];
    }

    private sealed class Scope(DfuiMessageBus owner) : IDfuiMessageScope
    {
        private readonly object _gate = new();
        private List<IDisposable>? _subscriptions = [];

        /// <summary>
        /// 建立事件投递关系，调用方应在所属作用域结束时解除订阅。
        /// <para>Establishes delivery for a consumer. Release the subscription when its scope ends.</para>
        /// </summary>
        /// <typeparam name="TMessage">约束 Subscribe 所用的 TMessage 类型。 / Type used for the TMessage contract in Subscribe.</typeparam>
        /// <param name="handler">本次调用使用的 handler 委托，由调用方提供。不可为空。 / Caller-provided delegate for handler. Required.</param>
        /// <param name="channel">区分同一消息类型的订阅范围，发布端与订阅端应匹配。省略时为 <c>null</c>。 / Scopes subscriptions for a message type. Match the channel at both ends. Defaults to <c>null</c>.</param>
        /// <param name="delivery">决定消息处理程序的调用方式与调度位置。省略时为 <c>DfuiMessageDelivery.Caller</c>。 / Dispatch policy controlling handler invocation. Defaults to <c>DfuiMessageDelivery.Caller</c>.</param>
        /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
        public void Subscribe<TMessage>(Action<TMessage> handler, string? channel = null,
            DfuiMessageDelivery delivery = DfuiMessageDelivery.Caller) where TMessage : class
        {
            ArgumentNullException.ThrowIfNull(handler);
            SubscribeAsync<TMessage>((message, _) =>
            {
                handler(message);
                return Task.CompletedTask;
            }, channel, delivery);
        }

        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// Scope 处理 Subscribe 时使用 IsDefined，结果受本次调用上下文约束。
        /// <para>Uses IsDefined in the Scope path for subscribe.</para>
        /// </summary>
        /// <typeparam name="TMessage">约束 SubscribeAsync 所用的 TMessage 类型。 / Type used for the TMessage contract in SubscribeAsync.</typeparam>
        /// <param name="handler">传播取消请求，不代表底层工作已结束。不可为空。 / Requests cancellation without certifying completion. Required.</param>
        /// <param name="channel">传给 Register 的 string? 输入。省略时为 <c>null</c>。 / string? input to Register. Defaults to <c>null</c>.</param>
        /// <param name="delivery">传给 IsDefined 的 DfuiMessageDelivery 输入。省略时为 <c>DfuiMessageDelivery.Caller</c>。 / DfuiMessageDelivery input to IsDefined. Defaults to <c>DfuiMessageDelivery.Caller</c>.</param>
        /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(delivery)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(delivery)</c>.</exception>
        /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
        public void SubscribeAsync<TMessage>(Func<TMessage, CancellationToken, Task> handler, string? channel = null,
            DfuiMessageDelivery delivery = DfuiMessageDelivery.Caller) where TMessage : class
        {
            ArgumentNullException.ThrowIfNull(handler);
            if (!Enum.IsDefined(delivery))
                throw new ArgumentOutOfRangeException(nameof(delivery));
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_subscriptions is null || owner.IsDisposed, this);
                var subscription = new Subscription<TMessage>(owner, handler, delivery);
                owner.Register(subscription, channel ?? string.Empty);
                _subscriptions.Add(subscription);
            }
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
            List<IDisposable>? subscriptions;
            lock (_gate)
            {
                subscriptions = _subscriptions;
                _subscriptions = null;
            }
            if (subscriptions is not null)
                foreach (var subscription in subscriptions)
                    subscription.Dispose();
        }
    }

    private void Register<TMessage>(Subscription<TMessage> subscription, string channel) where TMessage : class =>
        _messenger.Register<Subscription<TMessage>, Envelope<TMessage>, string>(subscription, channel,
            static (recipient, envelope) => envelope.Deliveries.Add(recipient.DeliverAsync(envelope)));

    private sealed class Subscription<TMessage>(DfuiMessageBus owner, Func<TMessage, CancellationToken, Task> handler,
        DfuiMessageDelivery delivery) : IDisposable where TMessage : class
    {
        private int _disposed;

        /// <summary>
        /// 在 Subscription 中执行 Deliver，等待 EnqueueAsync 返回后再继续后续处理。
        /// <para>Coordinates deliver in Subscription, awaiting EnqueueAsync before continuing.</para>
        /// </summary>
        /// <param name="envelope">传给 DeliverAsyncCore 的 Envelope&lt;TMessage&gt; 输入。 / Envelope&lt;TMessage&gt; input to DeliverAsyncCore.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task DeliverAsync(Envelope<TMessage> envelope)
        {
            try
            {
                if (delivery == DfuiMessageDelivery.UiThread)
                    await owner._dispatcher.EnqueueAsync(() => DeliverAsyncCore(envelope)).ConfigureAwait(false);
                else
                    await DeliverAsyncCore(envelope).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception error)
            {
                owner._logger.LogError(error, "DFUI message delivery failed for {MessageType}", typeof(TMessage).FullName);
                throw;
            }
        }

        private Task DeliverAsyncCore(Envelope<TMessage> envelope)
        {
            if (Volatile.Read(ref _disposed) != 0 || owner.IsDisposed)
                return Task.CompletedTask;
            envelope.CancellationToken.ThrowIfCancellationRequested();
            return handler(envelope.Message, envelope.CancellationToken);
        }

        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose()
        {
            // [AI-Note] 并发退出只允许一个调用方执行清理。
            // [AI-Note] Allow only one caller to perform cleanup during concurrent shutdown.
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                owner._messenger.UnregisterAll(this);
        }
    }
}
