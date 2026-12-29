// ============================================================================
// 文件名称 / File Name   : CommunicationSampleSubscription.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-26 Codex 复用合并或淘汰时摘下的节点 / Reuse nodes detached during coalescing or eviction
//                          2026-12-27 Codex 释放已交付样本并复用空节点 / Release delivered samples and reuse empty nodes
//                          2026-12-30 Codex 有界分批入队并合并通知 / Queue bounded slices with one wake-up each
// 功能说明 / Description : 处理 CommunicationSampleSubscription 中的订阅与数据分发。
//                          Handles subscriptions and delivery in CommunicationSampleSubscription.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationSampleSubscription 的数据边界。
//                          Coordinates data exchanged with CommunicationSampleSubscription in Communication.
// 关键约束 / Constraints : 订阅释放后不得继续将回调派发给原使用者。
//                          Stop delivery to a subscriber after it is released.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationSampleSubscription 中的订阅与数据分发。
/// <para>Single-reader bounded telemetry buffer. Latest-per-point merging and drop-oldest are explicit; this is not suitable for command, alarm or audit delivery. Async disposal waits the real reader task before returning the Hub's subscription/buffer reservation. No producer callbacks exist.</para>
/// </summary>
public sealed class CommunicationSampleSubscription : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly CommunicationSampleHub _hub;
    private readonly LinkedList<CommunicationSample> _buffer = [];
    // [AI-Note] 空闲链表只保存已摘除且清空值的节点，按订阅隔离，最多缓存默认一次读取的 128 个节点。
    // [AI-Note] Cache only detached, cleared nodes within one subscription, up to one default read of 128 items.
    private readonly LinkedList<CommunicationSample> _spares = [];
    private Dictionary<string, LinkedListNode<CommunicationSample>> _latest = new(StringComparer.Ordinal);
    // [AI-Note] 仅在空队列上等待时建立一次性通知，避免缓存的通道读取对象持有上次交付结果。
    // [AI-Note] A one-shot signal for an empty buffer keeps a cached channel reader from rooting the last delivery.
    private TaskCompletionSource? _wake;
    private CommunicationSessionId _session;
    private Task _read = Task.CompletedTask;
    private bool _completed, _disposed, _reading;
    private long _bytes, _peakBytes, _offered, _delivered, _coalesced, _dropped;
    private int _peakCount;

    internal CommunicationSampleSubscription(CommunicationSampleHub hub, CommunicationSampleStream stream, CommunicationSampleSubscriptionOptions options)
    { _hub = hub; Stream = stream; Options = options; _session = stream.Current; }
    internal CommunicationSampleStream Stream { get; }
    internal CommunicationSampleSubscriptionOptions Options { get; }
    internal Task? Retirement;

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在调用时取得状态视图，后续状态变化需重新读取。
    /// <para>Captures the state visible at the call. Read again to observe later transitions.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 CommunicationSampleSubscriptionSnapshot 结果。 / CommunicationSampleSubscriptionSnapshot result for the caller of get snapshot.</returns>
    public CommunicationSampleSubscriptionSnapshot GetSnapshot()
    { lock (_gate) return Snapshot(); }
    private CommunicationSampleSubscriptionSnapshot Snapshot() => new(_session, _completed, _disposed, _reading || !_read.IsCompleted,
        _buffer.Count, _bytes, _peakCount, _peakBytes, _offered, _delivered, _coalesced, _dropped,
        _buffer.Count == 0 ? null : _buffer.Min(v => v.ReceivedAt));

    internal void Offer(CommunicationSample sample)
    {
        lock (_gate)
        {
            if (_completed || _disposed) return;
            Enqueue(sample);
            if (_wake is not null && _buffer.Count != 0) SignalReader();
        }
    }

    /// <summary>
    /// 按原始顺序接收已通过整批序号检查的采样。每次持锁处理的样本数不超过默认读取上限。
    /// <para>Enqueue a validated batch in order, releasing the gate after each default read-sized slice.</para>
    /// </summary>
    /// <param name="batch">已检查连接、点名和递增序号的快照。 / Snapshot checked for session, point IDs and increasing sequences.</param>
    internal void OfferBatch(CommunicationSampleBatch batch)
    {
        // [AI-Note] 逐点执行字节预算、合并和淘汰。缓冲区较小时分段释放锁，读者有机会取走一整段。
        // [AI-Note] Preserve per-point byte, coalescing and eviction rules. Allow readers between bounded slices.
        var samples = batch.Samples;
        int slice = Math.Min(128, Options.MaximumSamples);
        for (int offset = 0; offset < samples.Count; offset += slice)
        {
            int end = Math.Min(offset + slice, samples.Count);
            lock (_gate)
            {
                if (_completed || _disposed) return;
                for (int index = offset; index < end; index++) Enqueue(samples[index]);
                if (_wake is not null && _buffer.Count != 0) SignalReader();
            }
        }
    }

    /// <summary>
    /// 在订阅锁内执行字节和条数限制，由调用方在本段入队后通知读者。
    /// <para>Apply both queue limits under the subscription lock. The caller signals the reader after this slice.</para>
    /// </summary>
    /// <param name="sample">已通过点名及序号检查的样本。 / Sample with a validated point ID and sequence.</param>
    private void Enqueue(CommunicationSample sample)
    {
        _offered++;
        var bytes = sample.PayloadSizeBytes;
        // [AI-Note] 超出单个缓冲区预算的新样本不能挤掉已接收的数据。
        // [AI-Note] An oversized new sample must not flush an otherwise useful bounded buffer.
        if (bytes > Options.MaximumPayloadBytes) { _dropped++; return; }
        // [AI-Note] 优先复用合并或淘汰时摘下的节点，其次取已清空的空闲节点。
        // [AI-Note] Prefer a node detached by coalescing or eviction, then a cleared spare.
        LinkedListNode<CommunicationSample>? node = null;
        if (Options.Overflow == CommunicationSampleOverflow.LatestPerPoint && _latest.TryGetValue(sample.PointId, out node))
        {
            Remove(node);
            _coalesced++;
        }
        while (_buffer.Count == Options.MaximumSamples || bytes > Options.MaximumPayloadBytes - _bytes)
        {
            var oldest = _buffer.First!;
            Remove(oldest);
            node ??= oldest;
            _dropped++;
        }
        if (node is null && _spares.First is { } spare)
        {
            _spares.RemoveFirst();
            node = spare;
        }
        if (node is null) node = _buffer.AddLast(sample);
        else
        {
            node.Value = sample;
            _buffer.AddLast(node);
        }
        _bytes += bytes;
        if (Options.Overflow == CommunicationSampleOverflow.LatestPerPoint) _latest.Add(sample.PointId, node);
        _peakBytes = Math.Max(_peakBytes, _bytes); _peakCount = Math.Max(_peakCount, _buffer.Count);
    }

    /// <summary>
    /// 持有订阅锁时取下等待信号，读者异步恢复后会重新检查缓冲区和会话状态。
    /// <para>Detach the signal under the subscription lock. The reader rechecks the buffer and session asynchronously.</para>
    /// </summary>
    private void SignalReader()
    {
        var wake = _wake;
        _wake = null;
        wake?.TrySetResult();
    }

    private void Remove(LinkedListNode<CommunicationSample> node)
    {
        _bytes -= node.Value.PayloadSizeBytes; _buffer.Remove(node);
        if (Options.Overflow == CommunicationSampleOverflow.LatestPerPoint) _latest.Remove(node.Value.PointId);
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 CommunicationSampleSubscription 中调度 Read，调用方需要观察异步结果及异常。
    /// <para>Coordinates read in CommunicationSampleSubscription. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="maximumSamples">传给 ReadCoreAsync 的 int 输入。省略时为 <c>128</c>。 / int input to ReadCoreAsync. Defaults to <c>128</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 ReadAsync 的处理结果。 / Await for the result of read.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>maximumSamples is &lt; 1 or &gt; 4096</c>。 / Rejected when a guard holds, including <c>maximumSamples is &lt; 1 or &gt; 4096</c>.</exception>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_reading || !_read.IsCompleted</c>。 / Rejected when a guard holds, including <c>_reading || !_read.IsCompleted</c>.</exception>
    public Task<CommunicationSampleReadResult> ReadAsync(int maximumSamples = 128, CancellationToken cancellationToken = default)
    {
        if (maximumSamples is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumSamples));
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_reading || !_read.IsCompleted) throw new InvalidOperationException("A subscription supports only one active reader.");
            if (_disposed) return Task.FromResult(new CommunicationSampleReadResult(_session, Array.Empty<CommunicationSample>(), true, Snapshot()));
            _reading = true;
            var read = ReadCoreAsync(maximumSamples, cancellationToken);
            // [AI-Note] 释放订阅要等待在途任务。完成后仅调用方持有结果，空闲订阅不再保留整批样本。
            // [AI-Note] Disposal must await pending work. Once complete, only the caller should retain the batch.
            if (read.IsCompleted)
                _read = Task.CompletedTask;
            else
            {
                _read = read;
                _ = read.ContinueWith(static (finished, state) =>
                    ((CommunicationSampleSubscription)state!).ForgetCompletedRead(finished), this,
                    CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            }
            return read;
        }
    }
    /// <summary>
    /// 清除已完成的读取。上次读取的回调可能迟于下一次读取到达，不能清除仍在等待的任务。
    /// <para>Release a completed read. A late callback must leave a newer pending reader intact.</para>
    /// </summary>
    /// <param name="finished">已结束的读取任务。 / The completed read task.</param>
    private void ForgetCompletedRead(Task finished)
    {
        lock (_gate)
        {
            if (ReferenceEquals(_read, finished)) _read = Task.CompletedTask;
        }
    }

    private async Task<CommunicationSampleReadResult> ReadCoreAsync(int maximumSamples, CancellationToken token)
    {
        try
        {
            while (true)
            {
                Task wait;
                lock (_gate)
                {
                    token.ThrowIfCancellationRequested();
                    if (_disposed || (_completed && _buffer.Count == 0))
                        return new(_session, Array.Empty<CommunicationSample>(), true, Snapshot());
                    if (_buffer.Count != 0)
                    {
                        var count = Math.Min(maximumSamples, _buffer.Count);
                        var result = new CommunicationSample[count];
                        for (var index = 0; index < count; index++)
                        {
                            var first = _buffer.First!;
                            result[index] = first.Value;
                            Remove(first);
                            if (_spares.Count < 128)
                            {
                                // [AI-Note] 结果数组仍持有样本。清空空闲节点，重新入队前必须赋新值。
                                // [AI-Note] The result owns the sample. Clear the spare and refill it before enqueueing.
                                first.Value = null!;
                                _spares.AddLast(first);
                            }
                            _delivered++;
                        }
                        return new(_session, Array.AsReadOnly(result), false, Snapshot());
                    }
                    // [AI-Note] 判空和登记等待使用同一把锁，避免在这两步之间错过发布或停机信号。
                    // [AI-Note] Check and register under one lock so publication or shutdown cannot slip between them.
                    _wake = new(TaskCreationOptions.RunContinuationsAsynchronously);
                    wait = _wake.Task;
                }
                await wait.WaitAsync(token).ConfigureAwait(false);
            }
        }
        finally
        {
            lock (_gate)
            {
                _wake = null;
                _reading = false;
            }
        }
    }
    internal void Reset(CommunicationSessionId session)
    {
        lock (_gate)
        {
            _dropped += _buffer.Count; _buffer.Clear(); _spares.Clear(); _latest.Clear(); _bytes = 0; _session = session;
            SignalReader();
        }
    }
    internal void Complete()
    { lock (_gate) { _completed = true; SignalReader(); } }
    internal Task Close()
    {
        lock (_gate)
        {
            _disposed = true; _completed = true; _dropped += _buffer.Count;
            _buffer.Clear(); _spares.Clear(); _latest = new(StringComparer.Ordinal); _bytes = 0; SignalReader();
            return _read;
        }
    }
    internal void ReleaseReaderReference()
    { lock (_gate) _read = Task.CompletedTask; }
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public ValueTask DisposeAsync() => new(_hub.Remove(this));
}
