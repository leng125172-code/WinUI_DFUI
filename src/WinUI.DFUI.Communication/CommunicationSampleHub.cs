// ============================================================================
// 文件名称 / File Name   : CommunicationSampleHub.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-30 Codex 按订阅分发连续有效的批次 / Deliver current batches per subscription
// 功能说明 / Description : 处理 CommunicationSampleHub 中的采样结果扇出。
//                          Handles sample distribution in CommunicationSampleHub.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationSampleHub 的数据边界。
//                          Coordinates data exchanged with CommunicationSampleHub in Communication.
// 关键约束 / Constraints : 订阅方的消费速度不能决定采集循环的进度。
//                          Keep acquisition independent of subscriber processing speed.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationSampleHub 中的采样结果扇出。
/// <para>Bounded explicit telemetry primitive, not a poller/driver or a command/alarm/audit channel. Registered point identities fence sequence memory. No publisher callbacks or background tasks. Construction/registration is cold. Supervisor may explicitly configure owner-scoped polling; the Hub itself does not own SDK calls or producers.</para>
/// </summary>
public sealed class CommunicationSampleHub : IAsyncDisposable
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private readonly object _gate = new();
    private readonly CommunicationSampleHubOptions _options;
    private readonly Dictionary<string, CommunicationSampleStream> _streams = new(StringComparer.Ordinal);
    private readonly HashSet<CommunicationSampleSubscription> _subscriptions = [];
    private int _points;
    private long _identityBytes, _reservedBytes, _accepted, _wrongSession, _oldSequence, _wrongPoint, _unobserved, _rejectedRegistrations;
    private bool _closed;
    private Task? _disposal;

    /// <summary>
    /// 为 CommunicationSampleHub 绑定本次使用的依赖与初始条件（options）。
    /// <para>Initializes CommunicationSampleHub with the supplied options context.</para>
    /// </summary>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    public CommunicationSampleHub(CommunicationSampleHubOptions? options = null) => _options = options ?? new();
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在调用时取得状态视图，后续状态变化需重新读取。
    /// <para>Captures the state visible at the call. Read again to observe later transitions.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 CommunicationSampleHubSnapshot 结果。 / CommunicationSampleHubSnapshot result for the caller of get snapshot.</returns>
    public CommunicationSampleHubSnapshot GetSnapshot()
    { lock (_gate) return new(_closed, _streams.Count, _points, _identityBytes, _subscriptions.Count, _reservedBytes,
        _accepted, _wrongSession, _oldSequence, _wrongPoint, _unobserved, _rejectedRegistrations); }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 尝试在 CommunicationSampleHub 中执行 Create Stream，调用方须检查返回结果再推进状态。
    /// <para>Attempts to create stream in CommunicationSampleHub. Check the outcome before advancing state.</para>
    /// </summary>
    /// <param name="session">限定本次操作所属的连接或会话。不可为空。 / Session or connection owning the operation. Required.</param>
    /// <param name="pointIds">本次处理使用的 pointIds 集合，调用期间保持内容稳定。不可为空。 / Input sequence for point ids. Keep it stable during the call. Required.</param>
    /// <returns>供调用方继续处理的 CommunicationSampleStreamRegistration 结果。 / CommunicationSampleStreamRegistration result for the caller of try create stream.</returns>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>points.Count == 4096</c>, <c>bytes &gt; 65_536</c>, <c>!points.TryAdd(point, -1)</c>, <c>points.Count == 0</c>。 / Rejected when a guard holds, including <c>points.Count == 4096</c>, <c>bytes &gt; 65_536</c>, <c>!points.TryAdd(point, -1)</c>, <c>points.Count == 0</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationSampleStreamRegistration TryCreateStream(CommunicationSessionId session, IEnumerable<string> pointIds)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(pointIds);
        var points = new Dictionary<string, long>(StringComparer.Ordinal); long bytes = IdentityBytes(session.DeviceId);
        foreach (var point in pointIds)
        {
            if (points.Count == 4096) throw new ArgumentException("Stream point budget exceeded.", nameof(pointIds));
            bytes += IdentityBytes(point);
            if (bytes > 65_536) throw new ArgumentException("Stream identity byte budget exceeded.", nameof(pointIds));
            // [AI-Note] 重复标识会使后续查找产生歧义，不能静默覆盖。
            // [AI-Note] Reject duplicate identities instead of silently replacing an existing entry.
            if (!points.TryAdd(point, -1)) throw new ArgumentException("Stream points must be unique.", nameof(pointIds));
        }
        if (points.Count == 0) throw new ArgumentException("A stream needs registered points.", nameof(pointIds));
        lock (_gate)
        {
            if (_closed) return new(CommunicationSampleStreamAdmission.Closed, null);
            if (_streams.ContainsKey(session.DeviceId)) return new(CommunicationSampleStreamAdmission.DuplicateDevice, null);
            if (_streams.Count == _options.MaximumStreams || points.Count > _options.MaximumPoints - _points || bytes > _options.MaximumPointIdentityBytes - _identityBytes)
            { _rejectedRegistrations++; return new(CommunicationSampleStreamAdmission.CapacityFull, null); }
            var stream = new CommunicationSampleStream(this, session, points, bytes); _streams.Add(session.DeviceId, stream);
            _points += points.Count; _identityBytes += bytes; return new(CommunicationSampleStreamAdmission.Created, stream);
        }
    }

    internal CommunicationSampleStreamSnapshot Snapshot(CommunicationSampleStream stream)
    { lock (_gate) return new(stream.Current, stream.Completed, stream.Sequences.Count, stream.Reservations); }

    internal CommunicationSampleSubscriptionRegistration Subscribe(CommunicationSampleStream stream, CommunicationSampleSubscriptionOptions options)
    {
        lock (_gate)
        {
            if (_closed || stream.Completed) return new(CommunicationSampleSubscriptionAdmission.Closed, null);
            if (_subscriptions.Count == _options.MaximumSubscriptions || stream.Reservations == _options.MaximumSubscriptionsPerStream || options.MaximumPayloadBytes > _options.MaximumReservedBufferBytes - _reservedBytes)
            { _rejectedRegistrations++; return new(CommunicationSampleSubscriptionAdmission.CapacityFull, null); }
            var subscription = new CommunicationSampleSubscription(this, stream, options);
            _subscriptions.Add(subscription); stream.Subscribers.Add(subscription); stream.Reservations++; _reservedBytes += options.MaximumPayloadBytes;
            return new(CommunicationSampleSubscriptionAdmission.Created, subscription);
        }
    }

    internal CommunicationSamplePublishResult Publish(CommunicationSampleStream stream, CommunicationSampleBatch batch)
    {
        lock (_gate)
        {
            if (_closed || stream.Completed) return new(CommunicationSamplePublishAdmission.Closed, 0, 0, 0);
            if (batch.Session != stream.Current) { _wrongSession++; return new(CommunicationSamplePublishAdmission.WrongSession, 0, 0, stream.Subscribers.Count); }
            // [AI-Note] 同一批内点名唯一。先检查整个批次，未知点不推进任何点的序号。
            // [AI-Note] Point IDs are unique within a batch. Reject an unknown point before advancing any sequence.
            var samples = batch.Samples;
            var rejected = 0;
            for (int index = 0; index < samples.Count; index++)
            {
                var sample = samples[index];
                if (!stream.Sequences.TryGetValue(sample.PointId, out var previous))
                { _wrongPoint++; return new(CommunicationSamplePublishAdmission.UnknownPoint, 0, 0, stream.Subscribers.Count); }
                if (sample.Sequence <= previous) rejected++;
            }
            var accepted = samples.Count - rejected;
            if (accepted != 0)
            {
                for (int index = 0; index < samples.Count; index++)
                {
                    var sample = samples[index];
                    if (rejected != 0 && sample.Sequence <= stream.Sequences[sample.PointId]) continue;
                    stream.Sequences[sample.PointId] = sample.Sequence;
                    if (rejected != 0)
                        foreach (var subscriber in stream.Subscribers) subscriber.Offer(sample);
                }
                // [AI-Note] 混有旧序号时只逐点发送新样本。整批有效时由各订阅自行限制单次持锁的样本数。
                // [AI-Note] Filter mixed sequences individually. Each subscription splits a fresh batch into bounded slices.
                if (rejected == 0)
                    foreach (var subscriber in stream.Subscribers) subscriber.OfferBatch(batch);
            }
            _accepted += accepted; _oldSequence += rejected;
            if (stream.Subscribers.Count == 0) _unobserved += accepted;
            return new(CommunicationSamplePublishAdmission.Accepted, accepted, rejected, stream.Subscribers.Count);
        }
    }

    internal CommunicationSampleSessionChange Replace(CommunicationSampleStream stream, CommunicationSessionId session)
    {
        _ = IdentityBytes(session.DeviceId);
        lock (_gate)
        {
            if (_closed || stream.Completed) return CommunicationSampleSessionChange.Closed;
            if (session == stream.Current) return CommunicationSampleSessionChange.AlreadyCurrent;
            if (session.DeviceId != stream.Current.DeviceId || session.Generation <= stream.Current.Generation || session.ConnectionId == stream.Current.ConnectionId)
                return CommunicationSampleSessionChange.Rejected;
            stream.Current = session;
            foreach (var key in stream.Sequences.Keys) stream.Sequences[key] = -1;
            foreach (var subscriber in stream.Subscribers) subscriber.Reset(session);
            return CommunicationSampleSessionChange.Replaced;
        }
    }

    internal void Complete(CommunicationSampleStream stream)
    {
        lock (_gate)
        {
            stream.Completed = true;
            foreach (var subscriber in stream.Subscribers) subscriber.Complete();
        }
    }

    internal Task Remove(CommunicationSampleSubscription subscription)
    {
        lock (_gate)
        {
            if (subscription.Retirement is not null) return subscription.Retirement;
            subscription.Stream.Subscribers.Remove(subscription);
            var read = subscription.Close();
            return subscription.Retirement = RetireAsync(subscription, read);
        }
    }
    private async Task RetireAsync(CommunicationSampleSubscription subscription, Task read)
    {
        try { await read.ConfigureAwait(false); } catch { /* The reader's actual task ended; cancellation/errors belong to its caller. */ }
        subscription.ReleaseReaderReference(); read = Task.CompletedTask;
        lock (_gate)
        {
            if (!_subscriptions.Remove(subscription)) return;
            _reservedBytes -= subscription.Options.MaximumPayloadBytes; subscription.Stream.Reservations--;
        }
    }

    internal Task Remove(CommunicationSampleStream stream)
    {
        lock (_gate)
        {
            if (stream.Retirement is not null) return stream.Retirement;
            stream.Completed = true;
            var retirements = _subscriptions.Where(s => s.Stream == stream).ToArray().Select(Remove).ToArray();
            return stream.Retirement = RetireStreamAsync(stream, retirements);
        }
    }
    private async Task RetireStreamAsync(CommunicationSampleStream stream, Task[] retirements)
    {
        // [AI-Note] 等待所有在途任务退出，避免只观察首个完成项。
        // [AI-Note] Observe all pending tasks rather than just the first completion.
        await Task.WhenAll(retirements).ConfigureAwait(false);
        lock (_gate)
        {
            if (!_streams.TryGetValue(stream.Current.DeviceId, out var current) || current != stream) return;
            _streams.Remove(stream.Current.DeviceId); _points -= stream.Sequences.Count; _identityBytes -= stream.IdentityBytes;
            stream.Sequences = new(StringComparer.Ordinal);
        }
    }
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
            _closed = true;
            return new(_disposal ??= Task.WhenAll(_streams.Values.ToArray().Select(Remove)));
        }
    }
    private static int IdentityBytes(string identity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identity);
        if (identity.Length > 256 || identity.Trim() != identity || identity.Any(char.IsControl)) throw new ArgumentException("Invalid sample identity.", nameof(identity));
        try { return StrictUtf8.GetByteCount(identity); }
        catch (EncoderFallbackException) { throw new ArgumentException("Sample identities must contain valid Unicode.", nameof(identity)); }
    }
}
