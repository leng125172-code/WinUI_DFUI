// ============================================================================
// 文件名称 / File Name   : CommunicationSampleSubscription.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-26 Codex 复用合并或淘汰时摘下的节点 / Reuse nodes detached during coalescing or eviction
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
using System.Threading.Channels;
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
    private Dictionary<string, LinkedListNode<CommunicationSample>> _latest = new(StringComparer.Ordinal);
    private readonly Channel<bool> _wake = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });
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
            _offered++;
            var bytes = sample.PayloadSizeBytes;
            // An oversized new sample must not flush an otherwise useful bounded buffer.
            if (bytes > Options.MaximumPayloadBytes) { _dropped++; return; }
            // [AI-Note] 仅复用本次加锁期间已摘下的节点。先扣除旧载荷，再把新样本放到队尾。
            // [AI-Note] Only reuse a node detached under this lock. Debit the old payload before appending the new sample.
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
            if (node is null) node = _buffer.AddLast(sample);
            else
            {
                node.Value = sample;
                _buffer.AddLast(node);
            }
            _bytes += bytes;
            if (Options.Overflow == CommunicationSampleOverflow.LatestPerPoint) _latest.Add(sample.PointId, node);
            _peakBytes = Math.Max(_peakBytes, _bytes); _peakCount = Math.Max(_peakCount, _buffer.Count);
            _wake.Writer.TryWrite(true);
        }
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
            var read = ReadCoreAsync(maximumSamples, cancellationToken); _read = read; return read;
        }
    }
    private async Task<CommunicationSampleReadResult> ReadCoreAsync(int maximumSamples, CancellationToken token)
    {
        try
        {
            while (true)
            {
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
                            _delivered++;
                        }
                        return new(_session, Array.AsReadOnly(result), false, Snapshot());
                    }
                }
                await _wake.Reader.ReadAsync(token).ConfigureAwait(false);
            }
        }
        finally { lock (_gate) _reading = false; }
    }
    internal void Reset(CommunicationSessionId session)
    {
        lock (_gate)
        {
            _dropped += _buffer.Count; _buffer.Clear(); _latest.Clear(); _bytes = 0; _session = session;
            _wake.Writer.TryWrite(true);
        }
    }
    internal void Complete()
    { lock (_gate) { _completed = true; _wake.Writer.TryWrite(true); } }
    internal Task Close()
    {
        lock (_gate)
        {
            _disposed = true; _completed = true; _dropped += _buffer.Count;
            _buffer.Clear(); _latest = new(StringComparer.Ordinal); _bytes = 0; _wake.Writer.TryWrite(true);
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
