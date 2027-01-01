// ============================================================================
// 文件名称 / File Name   : CommunicationPollingLoop.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-27 Codex 每次读取独占单次计时器 / Arm one timer per read
//                          2027-01-01 Codex 区分首次到期与后续周期 / Separate first due time from recurring period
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
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 每个连接只运行一个轮询任务。读取和取消回调全部结束后才允许下一次读取。
/// <para>One worker per connection. Finish the read and its cancellation callbacks before polling again.</para>
/// </summary>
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
    private PollingReadCall? _active;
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
            // [AI-Note] 若创建后未启动就失败，仍需执行一次清理。停止状态禁止实际读取。
            // [AI-Note] Run cleanup even for a setup failure before Start. Stopping prevents a real read.
            return _worker ??= Task.Run(RunAsync);
        }
    }

    private bool Stopping { get { lock (_gate) return _stopping; } }

    private async Task RunAsync()
    {
        try
        {
            var interval = _execution.Options.Interval;
            var ticks = Channel.CreateBounded<byte>(new BoundedChannelOptions(1)
            {
                SingleReader = true, FullMode = BoundedChannelFullMode.DropWrite,
                AllowSynchronousContinuations = false
            });
            // [AI-Note] 回调只发信号。慢读期间最多保留一个节拍，驱动调用始终由同一轮询任务发起。
            // [AI-Note] Only signal from the callback. Retain one pending tick and let the sole worker call the driver.
            using var timer = _clock.CreateTimer(static state => ((ChannelWriter<byte>)state!).TryWrite(0),
                ticks.Writer, _execution.Phase.FirstTick(_clock, interval), interval);
            while (!Stopping)
            {
                await ReadOnceAsync().ConfigureAwait(false);
                if (Stopping) break;
                if (!await ticks.Reader.WaitToReadAsync(_waiting.Token).ConfigureAwait(false)) break;
                ticks.Reader.TryRead(out _);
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
        // [AI-Note] 先等待本连接的串行访问权，避免排队时占用全局额度。
        // [AI-Note] Wait for this session before taking a global permit.
        await _serial.WaitAsync(_waiting.Token).ConfigureAwait(false);
        CommunicationIoLease? lease = null;
        try
        {
            var grant = await _execution.Budget.AcquireAsync(_execution.Kind, _waiting.Token).ConfigureAwait(false);
            lease = grant.Lease;
            if (grant.Admission != CommunicationIoAdmission.Granted)
            { if (!Stopping) Fail(CommunicationSessionFailure.ReadBudgetUnavailable); return; }
            PollingReadCall call;
            lock (_gate)
            {
                if (_stopping) return;
                call = new(this); _active = call; _attempts++;
            }
            ITimer? watchdog = null;
            CommunicationSampleBatch? batch = null;
            try
            {
                // [AI-Note] 驱动可能同步阻塞，必须先设时限。成功读完直接释放计时器，不抛取消异常。
                // [AI-Note] Arm before a potentially blocking driver call. Normal completion disarms without cancellation exceptions.
                var started = _clock.GetTimestamp();
                watchdog = call.Arm(_clock, _execution.Options.ReadTimeout);
                if (Stopping || call.DeadlineFired) return;
                batch = await _reader.ReadAsync(_session, _execution.Plan, call.Token).ConfigureAwait(false);
                if (call.Finish(_clock.GetElapsedTime(started) >= _execution.Options.ReadTimeout) && !Stopping)
                    Fail(CommunicationSessionFailure.ReadTimedOut);
            }
            catch (OperationCanceledException error) when (Stopping && call.Token.IsCancellationRequested && error.CancellationToken == call.Token) { }
            // [AI-Note] 超时或停机后返回的授权及配置故障仍须保留。
            // [AI-Note] Retain late authorization and configuration faults after timeout or stop.
            catch (Exception error) { call.Finish(false); Fail(CommunicationSessionFailure.ReadFailed, CommunicationSessionFault.Classify(error)); }
            finally
            {
                await DrainReadAsync(call, watchdog).ConfigureAwait(false);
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

    private async Task DrainReadAsync(PollingReadCall call, ITimer? watchdog)
    {
        // [AI-Note] 先封闭本次读取，再等待计时器和驱动回调。即便时钟释放失败也不能跳过驱动清理。
        // [AI-Note] Seal this read before joining the timer and driver callbacks. Even a broken clock must not skip driver cleanup.
        call.Finish(false);
        try
        {
            if (watchdog != null) await watchdog.DisposeAsync().ConfigureAwait(false);
        }
        catch { Fail(CommunicationSessionFailure.ReadFailed); }
        finally
        {
            try
            {
                if (await call.CloseAsync().ConfigureAwait(false))
                    Fail(CommunicationSessionFailure.ReadCancellationCallbackFailed);
            }
            finally { lock (_gate) _active = null; }
        }
    }

    internal void OnReadTimeout()
    {
        if (!Stopping) Fail(CommunicationSessionFailure.ReadTimedOut);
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
}
