// ============================================================================
// 文件名称 / File Name   : CommunicationMessageInbox.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationMessageInbox 中的消息接收和投递。
//                          Handles message reception and delivery in CommunicationMessageInbox.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationMessageInbox 的数据边界。
//                          Coordinates data exchanged with CommunicationMessageInbox in Communication.
// 关键约束 / Constraints : 队列接纳与对端处理是不同阶段。
//                          Separate local admission from remote processing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationMessageInbox 中的消息接收和投递。
/// <para>One-session, one-reader, bounded application-message buffer. Capacity exhaustion rejects the new message explicitly; this buffer never coalesces messages or silently drops old ones. The transport must decide whether to apply backpressure, nack, or fail before acknowledging a peer. Complete leaves accepted messages available to the reader. Dispose reports and discards any undelivered messages, wakes and joins its active reader, then releases references.</para>
/// </summary>
public sealed class CommunicationMessageInbox : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly CommunicationSessionId _session;
    private readonly CommunicationMessageInboxOptions _options;
    private readonly Queue<CommunicationMessageEnvelope> _buffer = new();
    private readonly Dictionary<string, long> _lastSequences = new(StringComparer.Ordinal);
    // Wakeups may coalesce; messages remain in the bounded queue above.
    private readonly Channel<bool> _wake = Channel.CreateBounded<bool>(new BoundedChannelOptions(1)
    { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });
    private Task _read = Task.CompletedTask;
    private Task? _disposal;
    private bool _completed, _disposed, _reading;
    private long _bytes, _accepted, _delivered, _oldSequence, _capacity, _wrongSession, _undelivered;

    /// <summary>
    /// 为 CommunicationMessageInbox 绑定本次使用的依赖与初始条件（session, options）。
    /// <para>Initializes CommunicationMessageInbox with the supplied session, options context.</para>
    /// </summary>
    /// <param name="session">限定本次操作所属的连接或会话。不可为空。 / Session or connection owning the operation. Required.</param>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationMessageInbox(CommunicationSessionId session, CommunicationMessageInboxOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        _session = session;
        _options = options ?? new();
    }

    /// <summary>
    /// 由当前实例的 <c>_session</c> 计算，读取时以 CommunicationMessageInbox 的状态为准。
    /// <para>Derived from <c>_session</c> in the current CommunicationMessageInbox context.</para>
    /// </summary>
    public CommunicationSessionId Session => _session;

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在调用时取得状态视图，后续状态变化需重新读取。
    /// <para>Captures the state visible at the call. Read again to observe later transitions.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 CommunicationMessageInboxSnapshot 结果。 / CommunicationMessageInboxSnapshot result for the caller of get snapshot.</returns>
    public CommunicationMessageInboxSnapshot GetSnapshot()
    { lock (_gate) return Snapshot(); }

    private CommunicationMessageInboxSnapshot Snapshot() => new(_session, _completed, _disposed,
        _reading || !_read.IsCompleted, _buffer.Count, _bytes, _lastSequences.Count, _accepted,
        _delivered, _oldSequence, _capacity, _wrongSession, _undelivered);

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 尝试在 CommunicationMessageInbox 中执行 Offer，调用方须检查返回结果再推进状态。
    /// <para>Attempts to offer in CommunicationMessageInbox. Check the outcome before advancing state.</para>
    /// </summary>
    /// <param name="message">本次投递或记录的消息。不可为空。 / Message to deliver or record. Required.</param>
    /// <returns>供调用方继续处理的 CommunicationMessageAdmission 结果。 / CommunicationMessageAdmission result for the caller of try offer.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationMessageAdmission TryOffer(CommunicationMessageEnvelope message)
    {
        ArgumentNullException.ThrowIfNull(message);
        lock (_gate)
        {
            if (_completed || _disposed) return CommunicationMessageAdmission.Closed;
            if (message.Session != _session)
            { _wrongSession++; return CommunicationMessageAdmission.WrongSession; }
            if (_lastSequences.TryGetValue(message.RouteId, out var last) && message.Sequence <= last)
            { _oldSequence++; return CommunicationMessageAdmission.OldSequence; }
            if (message.PayloadSizeBytes > _options.MaximumBufferedBytes)
            { _capacity++; return CommunicationMessageAdmission.MessageTooLarge; }
            if (!_lastSequences.ContainsKey(message.RouteId) && _lastSequences.Count == _options.MaximumRoutes)
            { _capacity++; return CommunicationMessageAdmission.RouteCapacityFull; }
            if (_buffer.Count == _options.MaximumMessages || message.PayloadSizeBytes > _options.MaximumBufferedBytes - _bytes)
            { _capacity++; return CommunicationMessageAdmission.BufferFull; }
            _lastSequences[message.RouteId] = message.Sequence;
            _buffer.Enqueue(message); _bytes += message.PayloadSizeBytes; _accepted++;
            _wake.Writer.TryWrite(true);
            return CommunicationMessageAdmission.Accepted;
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 CommunicationMessageInbox 中调度 Read，调用方需要观察异步结果及异常。
    /// <para>Coordinates read in CommunicationMessageInbox. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="maximumMessages">传给 ReadCoreAsync 的 int 输入。省略时为 <c>128</c>。 / int input to ReadCoreAsync. Defaults to <c>128</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 ReadAsync 的处理结果。 / Await for the result of read.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>maximumMessages is &lt; 1 or &gt; 4096</c>。 / Rejected when a guard holds, including <c>maximumMessages is &lt; 1 or &gt; 4096</c>.</exception>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_reading || !_read.IsCompleted</c>。 / Rejected when a guard holds, including <c>_reading || !_read.IsCompleted</c>.</exception>
    public Task<CommunicationMessageReadResult> ReadAsync(int maximumMessages = 128,
        CancellationToken cancellationToken = default)
    {
        if (maximumMessages is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumMessages));
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_disposed) return Task.FromResult(new CommunicationMessageReadResult(_session,
                Array.Empty<CommunicationMessageEnvelope>(), true, Snapshot()));
            if (_reading || !_read.IsCompleted) throw new InvalidOperationException("An inbox supports one active reader.");
            _reading = true;
            var read = ReadCoreAsync(maximumMessages, cancellationToken);
            _read = read;
            return read;
        }
    }

    private async Task<CommunicationMessageReadResult> ReadCoreAsync(int maximumMessages, CancellationToken token)
    {
        try
        {
            while (true)
            {
                lock (_gate)
                {
                    token.ThrowIfCancellationRequested();
                    if (_disposed) return new(_session, Array.Empty<CommunicationMessageEnvelope>(), true, Snapshot());
                    if (_buffer.Count != 0)
                    {
                        var count = Math.Min(maximumMessages, _buffer.Count);
                        var messages = new CommunicationMessageEnvelope[count];
                        for (var index = 0; index < count; index++)
                        {
                            var message = _buffer.Dequeue();
                            messages[index] = message;
                            _bytes -= message.PayloadSizeBytes;
                            _delivered++;
                        }
                        return new(_session, Array.AsReadOnly(messages), false, Snapshot());
                    }
                    if (_completed) return new(_session, Array.Empty<CommunicationMessageEnvelope>(), true, Snapshot());
                }
                await _wake.Reader.ReadAsync(token).ConfigureAwait(false);
            }
        }
        finally { lock (_gate) _reading = false; }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// CommunicationMessageInbox 处理 Complete 时使用 TryWrite，结果受本次调用上下文约束。
    /// <para>Uses TryWrite in the CommunicationMessageInbox path for complete.</para>
    /// </summary>
    public void Complete()
    { lock (_gate) { _completed = true; _wake.Writer.TryWrite(true); } }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            if (_disposal is not null) return new(_disposal);
            _disposed = true; _completed = true;
            _undelivered += _buffer.Count; _buffer.Clear(); _bytes = 0;
            _lastSequences.Clear(); _wake.Writer.TryWrite(true);
            return new(_disposal = DisposeCoreAsync(_read));
        }
    }

    private async Task DisposeCoreAsync(Task read)
    {
        try { await read.ConfigureAwait(false); }
        catch { /* The reader owns its cancellation or failure; only its actual completion matters here. */ }
        lock (_gate) _read = Task.CompletedTask;
    }
}
