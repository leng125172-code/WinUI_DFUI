// ============================================================================
// 文件名称 / File Name   : SimulatorDeviceState.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Simulator
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 SimulatorCatalog.cs 拆分 / Extracted from SimulatorCatalog.cs
//                          2026-12-28 Codex 复用小批次临时列表 / Reuse staging storage for small batches
// 功能说明 / Description : 为 SimulatorCatalog 提供 Snapshot, StoredValue, Active 操作，调用范围由 SimulatorDeviceState 限定。
//                          Provides Snapshot, StoredValue, Active operations for SimulatorCatalog through SimulatorDeviceState.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Simulator 内协调调用方和 SimulatorCatalog 的数据边界。
//                          Coordinates data exchanged with SimulatorCatalog in Simulator.
// 关键约束 / Constraints : 模拟点位和现场数据分开标识。
//                          Keep simulated points distinct from field measurements.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.Simulator;

internal sealed class SimulatorDeviceState
{
    // [AI-Note] 与采样批次的小表上限一致。设备空闲时只保留列表容量，不保留采样引用。
    // [AI-Note] Match the small-batch index limit. Idle devices retain capacity only, never sample references.
    private const int ReuseLimit = 128;
    private List<CommunicationSample>? _readBuffer;
    private readonly object _gate = new();
    private readonly Dictionary<string, CommunicationValue> _values;
    private readonly HashSet<string> _overrides = new(StringComparer.Ordinal);
    private readonly long[] _calls = new long[3];
    private SimulatorSession? _active;
    private long _reads, _writes, _revision, _bytes;
    internal SimulatorDeviceState(SimulatorDevice definition)
    {
        Definition = definition; _values = definition.Points.ToDictionary(p => p.Key, p => p.Value.InitialValue, StringComparer.Ordinal);
        _bytes = definition.Points.Sum(p => (long)System.Text.Encoding.UTF8.GetByteCount(definition.Id) + System.Text.Encoding.UTF8.GetByteCount(p.Key) + p.Value.InitialValue.PayloadSizeBytes);
    }
    internal SimulatorDevice Definition { get; }
    internal SimulatorDeviceSnapshot Snapshot()
    { lock (_gate) return new(Definition.Id, _active?.Session, _calls[0], _calls[1], _calls[2], _reads, _writes, _revision, _bytes); }
    internal CommunicationValue StoredValue(string pointId)
    { lock (_gate) return _values.TryGetValue(pointId, out var value) ? value : throw new ArgumentException("Unknown simulated point.", nameof(pointId)); }
    internal SimulatorSession? Active() { lock (_gate) return _active; }
    internal void Claim(SimulatorSession session)
    { lock (_gate) { if (_active is not null) throw new CommunicationTransportException(CommunicationFailureKind.ResourceFailure); _active = session; } }
    internal void Release(SimulatorSession session) { lock (_gate) { if (ReferenceEquals(_active, session)) _active = null; } }
    internal SimulatorFault? BeginCall(SimulatorOperation operation)
    {
        lock (_gate)
        {
            var index = (int)operation;
            if (_calls[index] == long.MaxValue) throw new CommunicationTransportException(CommunicationFailureKind.ResourceFailure);
            _calls[index]++;
            return Definition.Script.TryGetValue((operation, _calls[index]), out var step) ? step : null;
        }
    }
    internal CommunicationSampleBatch Read(CommunicationSessionId session, CommunicationReadPlan plan, long sequence,
        DateTimeOffset receivedAt, CommunicationQuality? quality)
    {
        lock (_gate)
        {
            if (_reads == long.MaxValue) throw new CommunicationTransportException(CommunicationFailureKind.ResourceFailure);
            // [AI-Note] 设备锁保护填充和清空。批次构造器会复制普通列表，返回后可立即释放临时引用。
            // [AI-Note] The device lock spans fill and cleanup. The batch copies plain lists before returning.
            var samples = plan.Points.Count <= ReuseLimit
                ? _readBuffer ??= new List<CommunicationSample>(Math.Min(Definition.Points.Count, ReuseLimit))
                : new List<CommunicationSample>(plan.Points.Count);
            try
            {
                foreach (var requested in plan.Points.Values)
                {
                    if (!Definition.Points.TryGetValue(requested.PointId, out var point) || requested.Address != point.Schema.Address || requested.Kind != point.Schema.Kind)
                        throw new CommunicationTransportException(CommunicationFailureKind.InvalidConfiguration);
                    var q = quality ?? point.Quality;
                    var position = (long)(((ulong)(_reads % point.CycleLength) + Definition.Seed % (ulong)point.CycleLength) % (ulong)point.CycleLength);
                    var value = q is CommunicationQuality.Bad or CommunicationQuality.Stale ? null :
                        _overrides.Contains(requested.PointId) ? _values[requested.PointId] : point.Generate(position);
                    if (value?.PayloadSizeBytes > requested.MaximumValueBytes) throw new CommunicationTransportException(CommunicationFailureKind.InvalidConfiguration);
                    samples.Add(new(session, requested.PointId, sequence, q, value, receivedAt));
                }
                var batch = new CommunicationSampleBatch(session, samples, plan.Limits); _reads++; return batch;
            }
            finally
            {
                if (ReferenceEquals(samples, _readBuffer)) samples.Clear();
            }
        }
    }
    internal bool ValidateAndFence(CommunicationWriteAttempt attempt, string[] points, SimulatorFault? fault)
    {
        lock (_gate)
        {
            if (!Definition.AllowWrites) return Reject(attempt, CommunicationWriteFailure.PermissionDenied);
            if (attempt.Request.ExpectedRevision is { } revision)
            {
                if (!Definition.SupportsCompareAndSwap) return Reject(attempt, CommunicationWriteFailure.UnsupportedOperation);
                if (revision != _revision) return Reject(attempt, CommunicationWriteFailure.RevisionConflict);
            }
            if (fault?.RejectWrite is { } rejected) return Reject(attempt, rejected);
            long projected = _bytes;
            for (var i = 0; i < points.Length; i++)
            {
                var key = points[i]; var value = attempt.Request.Changes[key];
                if (!Definition.Points.TryGetValue(key, out var point) || !point.Writable) return Reject(attempt, CommunicationWriteFailure.PermissionDenied);
                if (value.Kind != point.Schema.Kind || value.PayloadSizeBytes > point.Schema.MaximumValueBytes) return Reject(attempt, CommunicationWriteFailure.UnsupportedOperation);
                if (i < (fault?.ApplyPoints ?? points.Length)) projected += value.PayloadSizeBytes - _values[key].PayloadSizeBytes;
            }
            if (projected > Definition.Limits.MaximumPayloadBytes || _revision == long.MaxValue || _writes == long.MaxValue)
                return Reject(attempt, CommunicationWriteFailure.QueueFull);
            return attempt.TryBeginSend(attempt.Request.Session, points);
        }
    }
    internal void Apply(CommunicationWriteRequest request, string[] points, int count)
    {
        lock (_gate)
        {
            var applied = Math.Min(count, points.Length);
            for (var i = 0; i < applied; i++)
            {
                var key = points[i]; var value = request.Changes[key]; _bytes += value.PayloadSizeBytes - _values[key].PayloadSizeBytes;
                _values[key] = value; _overrides.Add(key);
            }
            if (applied > 0) { _revision++; _writes++; }
        }
    }
    private static bool Reject(CommunicationWriteAttempt attempt, CommunicationWriteFailure reason) { attempt.RejectUnsent(reason); return false; }
}
