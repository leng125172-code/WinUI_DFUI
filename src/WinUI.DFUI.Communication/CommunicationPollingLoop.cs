// ============================================================================
// 文件名称 / File Name   : CommunicationPollingLoop.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationPollingLoop 中的点位轮询。
//                          Handles point polling in CommunicationPollingLoop.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationPollingLoop 的数据边界。
//                          Coordinates data exchanged with CommunicationPollingLoop in Communication.
// 关键约束 / Constraints : 同一连接的在途读取结束前，不能复用其传输资源。
//                          Do not reuse transport resources while a read is in flight.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>One fixed worker and at most one read/deadline/cancellation at a time.</summary>
internal sealed class CommunicationPollingLoop
{
    private readonly object _gate = new();
    private readonly CommunicationSessionId _session;
    private readonly ICommunicationReadExecutor _reader;
    private readonly CommunicationPollingExecution _execution;
    private readonly CommunicationSampleStream _stream;
    private readonly SemaphoreSlim _serial;
    private readonly TimeProvider _clock;
    private readonly Action<CommunicationSessionFailure, CommunicationFailureKind> _fail;
    private readonly CancellationTokenSource _waiting = new();
    private readonly Lazy<Task> _cancelWait;
    private readonly Dictionary<string, long> _sequences;
    private Task? _worker;
    private ReadCall? _active;
    private bool _stopping;
    private long _attempts, _batches, _samples;

    internal CommunicationPollingLoop(CommunicationSessionId session, ICommunicationReadExecutor reader,
        CommunicationPollingExecution execution, CommunicationSampleStream stream, SemaphoreSlim serial,
        TimeProvider clock, Action<CommunicationSessionFailure, CommunicationFailureKind> fail)
    {
        _session = session; _reader = reader; _execution = execution; _stream = stream; _serial = serial; _clock = clock; _fail = fail;
        _sequences = execution.Plan.Points.Keys.ToDictionary(p => p, _ => -1L, StringComparer.Ordinal);
        _cancelWait = new(() => _waiting.CancelAsync(), LazyThreadSafetyMode.ExecutionAndPublication);
    }

    internal CommunicationPollingSnapshot Snapshot()
    { lock (_gate) return new(_worker is not null, _stopping, _active is not null, _attempts, _batches, _samples); }

    internal void Start()
    { lock (_gate) { if (_stopping) throw new InvalidOperationException("Polling cannot restart."); _worker ??= Task.Run(RunAsync); } }

    internal Task StopAsync()
    {
        lock (_gate)
        {
            _stopping = true; _stream.Complete(); _active?.Cancel(); _ = _cancelWait.Value;
            // Setup can fail after stream/loop creation but before Start. Still run the one
            // cleanup path so its private waiting CTS is disposed; no read executes when stopping.
            return _worker ??= Task.Run(RunAsync);
        }
    }

    private bool Stopping { get { lock (_gate) return _stopping; } }

    private async Task RunAsync()
    {
        try
        {
            using var timer = new PeriodicTimer(_execution.Options.Interval, _clock);
            while (!Stopping)
            {
                await ReadOnceAsync().ConfigureAwait(false);
                if (Stopping) continue;
                // The timer keeps one cadence across reads and coalesces ticks that
                // arrived during a slow read or write. There is still one read worker.
                if (!await timer.WaitForNextTickAsync(_waiting.Token).ConfigureAwait(false)) break;
            }
        }
        catch (OperationCanceledException error) when (Stopping && _waiting.IsCancellationRequested && error.CancellationToken == _waiting.Token) { }
        catch { Fail(CommunicationSessionFailure.ReadFailed); }
        finally
        {
            await _cancelWait.Value.ConfigureAwait(false);
            _waiting.Dispose();
        }
    }

    private async Task ReadOnceAsync()
    {
        // There are only two potential waiters per owner: this fixed poll worker and its fixed
        // FIFO command worker. The global permit is acquired after the per-session serial gate.
        await _serial.WaitAsync(_waiting.Token).ConfigureAwait(false);
        CommunicationIoLease? lease = null;
        try
        {
            var grant = await _execution.Budget.AcquireAsync(_execution.Kind, _waiting.Token).ConfigureAwait(false);
            lease = grant.Lease;
            if (grant.Admission != CommunicationIoAdmission.Granted)
            { if (!Stopping) Fail(CommunicationSessionFailure.ReadBudgetUnavailable); return; }
            ReadCall call;
            lock (_gate)
            {
                if (_stopping) return;
                call = new(); _active = call; _attempts++;
            }
            using var deadlineCancellation = new CancellationTokenSource();
            var started = _clock.GetTimestamp();
            var watchdog = WatchDeadlineAsync(call, deadlineCancellation.Token);
            CommunicationSampleBatch? batch = null;
            try
            {
                // A synchronous fallback may block before returning its Task. The deadline has
                // already been armed and the owner's independent abort controller remains live.
                batch = await _reader.ReadAsync(_session, _execution.Plan, call.Token).ConfigureAwait(false);
                if (call.Finish(_clock.GetElapsedTime(started) >= _execution.Options.ReadTimeout) && !Stopping)
                    Fail(CommunicationSessionFailure.ReadTimedOut);
            }
            catch (OperationCanceledException error) when (Stopping && call.Token.IsCancellationRequested && error.CancellationToken == call.Token) { call.Finish(false); }
            // A real late failure is still evidence, even after timeout/stop. In particular a
            // delayed license/configuration error must not be hidden by an earlier timeout.
            catch (Exception error) { call.Finish(false); Fail(CommunicationSessionFailure.ReadFailed, CommunicationSessionFault.Classify(error)); }
            finally
            {
                await deadlineCancellation.CancelAsync().ConfigureAwait(false);
                await watchdog.ConfigureAwait(false);
                // Actual read Task AND arbitrary SDK cancellation callbacks must finish before
                // returning either permit, closing the transport or disposing dependencies.
                if (await call.CloseAsync().ConfigureAwait(false)) Fail(CommunicationSessionFailure.ReadCancellationCallbackFailed);
                lock (_gate) _active = null;
            }
            if (Stopping) return;
            if (!Valid(batch)) { Fail(CommunicationSessionFailure.ReadEvidenceInvalid); return; }
            var published = _stream.Publish(batch!);
            if (published.Admission != CommunicationSamplePublishAdmission.Accepted || published.AcceptedSamples != batch!.Samples.Count)
            { if (!Stopping) Fail(CommunicationSessionFailure.ReadEvidenceInvalid); return; }
            foreach (var sample in batch.Samples) _sequences[sample.PointId] = sample.Sequence;
            lock (_gate) { _batches++; _samples += batch.Samples.Count; }
        }
        finally { lease?.Dispose(); _serial.Release(); }
    }

    private async Task WatchDeadlineAsync(ReadCall call, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(_execution.Options.ReadTimeout, _clock, cancellationToken).ConfigureAwait(false);
            if (!Stopping && call.Timeout()) Fail(CommunicationSessionFailure.ReadTimedOut);
        }
        catch (OperationCanceledException error) when (cancellationToken.IsCancellationRequested && error.CancellationToken == cancellationToken) { }
        catch { Fail(CommunicationSessionFailure.ReadFailed); }
    }

    private bool Valid(CommunicationSampleBatch? batch)
    {
        var plan = _execution.Plan;
        if (batch is null || batch.Session != _session || batch.Samples.Count != plan.Points.Count ||
            batch.PayloadSizeBytes > plan.Limits.MaximumPayloadBytes) return false;
        foreach (var sample in batch.Samples)
            if (!plan.Points.TryGetValue(sample.PointId, out var point) || sample.Sequence <= _sequences[sample.PointId] ||
                (sample.Value is { } value && (value.Kind != point.Kind || value.PayloadSizeBytes > point.MaximumValueBytes))) return false;
        return true;
    }

    private void Fail(CommunicationSessionFailure reason, CommunicationFailureKind? kind = null)
        => _fail(reason, kind ?? CommunicationSessionFault.DefaultKind(reason));

    private sealed class ReadCall
    {
        private readonly object _gate = new();
        private readonly CancellationTokenSource _cancellation = new();
        private readonly Lazy<Task> _cancel;
        private bool _finished, _closed, _timedOut, _callbackFailed;
        /// <summary>
        /// 建立 ReadCall 的初始状态，供点位轮询使用。
        /// <para>Prepares the initial ReadCall state for point polling.</para>
        /// </summary>
        public ReadCall() => _cancel = new(CancelAsync, LazyThreadSafetyMode.ExecutionAndPublication);
        /// <summary>
        /// 向本次操作传播取消请求，不能替代资源释放确认。
        /// <para>Propagates cancellation for the operation without certifying resource release.</para>
        /// </summary>
        public CancellationToken Token => _cancellation.Token;
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 为 ReadCall 约定 Cancel 的调用边界，依据点位轮询的当前状态处理。
        /// <para>Defines the cancel operation for point polling within ReadCall.</para>
        /// </summary>
        public void Cancel() { lock (_gate) { if (!_closed) _ = _cancel.Value; } }
        private async Task CancelAsync()
        { try { await _cancellation.CancelAsync().ConfigureAwait(false); } catch { _callbackFailed = true; } }
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 约束调用的等待时间，超时不证明底层操作已经结束。
        /// <para>Bounds waiting time without proving that underlying work has ended.</para>
        /// </summary>
        /// <returns>满足 Timeout 判定条件时为真。 / True when the timeout condition holds.</returns>
        public bool Timeout()
        { lock (_gate) { if (_finished || _timedOut) return false; _timedOut = true; return true; } }
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 为 ReadCall 约定 Finish 的调用边界，依据点位轮询的当前状态处理。
        /// <para>Defines the finish operation for point polling within ReadCall.</para>
        /// </summary>
        /// <param name="expired">传给 Finish 的 bool 输入。 / bool input to Finish.</param>
        /// <returns>满足 Finish 判定条件时为真。 / True when the finish condition holds.</returns>
        public bool Finish(bool expired)
        { lock (_gate) { _finished = true; if (!expired || _timedOut) return false; _timedOut = true; return true; } }
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 结束当前通道的使用，保留关闭结果供所有者核对。
        /// <para>Closes the active channel and leaves completion observable by its owner.</para>
        /// </summary>
        /// <returns>异步完成后提供 CloseAsync 的处理结果。 / Await for the result of close.</returns>
        public async Task<bool> CloseAsync()
        {
            Task? cancel;
            lock (_gate) { _closed = true; cancel = _cancel.IsValueCreated ? _cancel.Value : null; }
            if (cancel is not null) await cancel.ConfigureAwait(false);
            _cancellation.Dispose(); return _callbackFailed;
        }
    }
}
