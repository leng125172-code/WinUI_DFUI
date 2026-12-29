// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationObservabilityBridge.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 停机时停止接收通知，等待在途回调退出 / Fence new notifications and join active callbacks on stop
//                          2026-12-29 Codex 诊断仅保留有效快照的世代、错误分类与排队计数 / Capture generation, fault categories and queue counters from accepted snapshots
// 功能说明 / Description : 处理 CommunicationObservabilityBridge 中的通讯健康状态与告警。
//                          Handles communication health and alarms in CommunicationObservabilityBridge.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-10
// 核心职责 / Core Duty   : 在 DfuiBridge 内协调调用方和 CommunicationObservabilityBridge 的数据边界。
//                          Coordinates data exchanged with CommunicationObservabilityBridge in DfuiBridge.
// 关键约束 / Constraints : 超时和坏质量分开处理，不能补造有效读数。
//                          Distinguish timeouts from bad quality without fabricating readings.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Communication.DfuiBridge;

internal sealed class DfuiCommunicationObservabilityBridge : IDfuiCommunicationObservabilityBridge, IDfuiDiagnosticsSource, IDisposable
{
    private sealed class AlarmState
    {
        /// <summary>
        /// 供 AlarmState 在处理 Candidate 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for candidate in AlarmState. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Candidate;
        /// <summary>
        /// 供 AlarmState 处理通讯健康状态与告警时使用的 Consecutive，按 int 契约传递。
        /// <para>Carries consecutive as int for communication health and alarms in AlarmState.</para>
        /// </summary>
        public int Consecutive;
        /// <summary>
        /// 供 AlarmState 处理通讯健康状态与告警时使用的 Applied，按 bool? 契约传递。
        /// <para>Carries applied as bool? for communication health and alarms in AlarmState.</para>
        /// </summary>
        public bool? Applied;
    }

    private readonly record struct DeviceObservation(DfuiCommunicationDeviceObservationBinding Binding,
        CommunicationSessionId Session, bool Online, bool TimedOut, SessionCounters Counters);

    private readonly record struct SessionCounters(int Retries, CommunicationSessionFailure? Failure,
        CommunicationFailureKind? Kind, int? CommandsQueued, long? CommandsRejected, int? PublishesQueued,
        long? PublishesRejected, int? MessagesBuffered, long? MessagesRefused);

    private DeviceObservation[] _observations = [];

    private readonly object _gate = new();
    private readonly IDfuiAlarmService _alarms;
    private readonly IDfuiTrendStore _trends;
    private readonly IDfuiNotificationService _notifications;
    private readonly IReadOnlyDictionary<(string DeviceId, string PointId), DfuiCommunicationPointObservationBinding> _points;
    private readonly IReadOnlyDictionary<string, DfuiCommunicationDeviceObservationBinding> _devices;
    private readonly IReadOnlyDictionary<string, DfuiAlarmDefinition> _alarmDefinitions;
    private readonly Dictionary<string, AlarmState> _alarmStates = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CommunicationSessionId> _deviceSessions = new(StringComparer.Ordinal);
    private readonly Dictionary<(string DeviceId, string PointId), (CommunicationSessionId Session, long Sequence, DateTimeOffset ReceivedAt)> _sampleFences = new();
    private readonly Queue<(DfuiAlarmDefinition Definition, bool Active)> _pendingNotifications = new();
    private readonly int _qualityDebounce;
    private readonly int _availabilityDebounce;
    private readonly int _notificationCapacity;
    private long _alarmRevision;
    private long _sampleBatches, _samplesObserved, _samplesIgnored, _invalidSamples;
    private long _trendAccepted, _trendGaps, _trendStale, _trendRejected;
    private long _alarmApplied, _alarmUnchanged, _alarmRejected, _notificationsAccepted, _notificationsRejected;
    private long _supervisorSnapshots, _supervisorSnapshotsRejected, _lastSupervisorRevision;
    private CommunicationSupervisorState _supervisorState = CommunicationSupervisorState.Created;
    private int _onlineDevices, _offlineDevices, _timedOutDevices;
    private bool _notificationDraining;
    private bool _notificationsClosed;
    private Task _notificationWorker = Task.CompletedTask;

    /// <summary>
    /// 为 DfuiCommunicationObservabilityBridge 绑定本次使用的依赖与初始条件（options, alarms, trends, notifications）。
    /// <para>Initializes DfuiCommunicationObservabilityBridge with the supplied options, alarms, trends, notifications context.</para>
    /// </summary>
    /// <param name="options">控制本次行为的配置选项。不可为空。 / Options governing this operation. Required.</param>
    /// <param name="alarms">接收报警状态变化的服务，用报警标识关联同一事件。不可为空。 / Alarm service that correlates changes by alarm identity. Required.</param>
    /// <param name="trends">接收按点位和时间组织的趋势数据。不可为空。 / Trend store receiving samples indexed by point and time. Required.</param>
    /// <param name="notifications">接收面向操作员的通知，送达状态与报警确认分开记录。不可为空。 / Notification destination for operators, separate from alarm acknowledgement. Required.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiCommunicationObservabilityBridge(IOptions<DfuiCommunicationObservabilityOptions> options,
        IDfuiAlarmService alarms, IDfuiTrendStore trends, IDfuiNotificationService notifications)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(alarms);
        ArgumentNullException.ThrowIfNull(trends);
        ArgumentNullException.ThrowIfNull(notifications);
        var value = options.Value;
        DfuiCommunicationObservabilityValidation.Validate(value);
        _alarms = alarms;
        _trends = trends;
        _notifications = notifications;
        _qualityDebounce = value.QualityDebounceObservations;
        _availabilityDebounce = value.AvailabilityDebounceSnapshots;
        _notificationCapacity = value.NotificationQueueCapacity;
        _points = value.Points.ToDictionary(item => (item.DeviceId, item.PointId));
        _devices = value.Devices.ToDictionary(item => item.DeviceId, StringComparer.Ordinal);
        _alarmDefinitions = value.Points.SelectMany(item => item.QualityAlarms.Select(alarm => alarm.Definition))
            .Concat(value.Devices.SelectMany(item => new[] { item.OfflineAlarm, item.TimeoutAlarm }))
            .ToDictionary(item => item.Key, StringComparer.Ordinal);
    }

    /// <summary>
    /// 供 DfuiCommunicationObservabilityBridge 处理通讯健康状态与告警时使用的 Name，按 string 契约传递。
    /// <para>Carries name as string for communication health and alarms in DfuiCommunicationObservabilityBridge.</para>
    /// </summary>
    public string Name => "communication-bridge";

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiCommunicationObservabilityBridge 处理 Apply Samples 时使用 foreach，结果受本次调用上下文约束。
    /// <para>Uses foreach in the DfuiCommunicationObservabilityBridge path for apply samples.</para>
    /// </summary>
    /// <param name="batch">本次调用的 batch 输入，按 CommunicationSampleBatch 约定处理。不可为空。 / CommunicationSampleBatch input for batch in this operation. Required.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public void ApplySamples(CommunicationSampleBatch batch)
    {
        ArgumentNullException.ThrowIfNull(batch);
        lock (_gate)
        {
            _sampleBatches++;
            foreach (var sample in batch.Samples)
            {
                _samplesObserved++;
                var pointKey = (batch.Session.DeviceId, sample.PointId);
                if (!_points.TryGetValue(pointKey, out var binding) || !TryAdvanceSampleFence(pointKey, sample))
                {
                    _samplesIgnored++;
                    continue;
                }

                var effectiveQuality = sample.Quality;
                var canObserveQuality = true;
                double? trendValue = null;
                if (sample.Quality == CommunicationQuality.Good &&
                    (sample.Value is null || sample.Value.Kind != binding.ValueKind ||
                     (binding.Trend is not null && !TryNumeric(sample.Value, out trendValue))))
                {
                    canObserveQuality = false;
                    _invalidSamples++;
                    trendValue = null;
                }

                if (binding.Trend is not null)
                {
                    if (effectiveQuality != CommunicationQuality.Good) trendValue = null;
                    var status = _trends.Write(binding.Trend.Key, sample.ReceivedAt, trendValue);
                    switch (status)
                    {
                        case DfuiTrendWriteStatus.Accepted:
                            _trendAccepted++;
                            if (trendValue is null) _trendGaps++;
                            break;
                        case DfuiTrendWriteStatus.Stale:
                            _trendStale++;
                            break;
                        default:
                            _trendRejected++;
                            break;
                    }
                }

                if (canObserveQuality)
                    foreach (var alarm in binding.QualityAlarms)
                        ObserveAlarm(alarm.Definition.Key, effectiveQuality == alarm.Quality, _qualityDebounce);
            }
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiCommunicationObservabilityBridge 处理 Apply Supervisor Snapshot 时使用 TryPrepareSupervisorEvidence，结果受本次调用上下文约束。
    /// <para>Uses TryPrepareSupervisorEvidence in the DfuiCommunicationObservabilityBridge path for apply supervisor snapshot.</para>
    /// </summary>
    /// <param name="observationRevision">传给 ApplySupervisorSnapshot 的 long 输入。 / long input to ApplySupervisorSnapshot.</param>
    /// <param name="snapshot">传给 TryPrepareSupervisorEvidence 的 CommunicationSupervisorSnapshot 输入。不可为空。 / CommunicationSupervisorSnapshot input to TryPrepareSupervisorEvidence. Required.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>observationRevision &lt;= 0</c>。 / Rejected when a guard holds, including <c>observationRevision &lt;= 0</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public void ApplySupervisorSnapshot(long observationRevision, CommunicationSupervisorSnapshot snapshot)
    {
        if (observationRevision <= 0) throw new ArgumentOutOfRangeException(nameof(observationRevision));
        ArgumentNullException.ThrowIfNull(snapshot);
        lock (_gate)
        {
            if (observationRevision <= _lastSupervisorRevision)
            {
                _supervisorSnapshotsRejected++;
                return;
            }
            _lastSupervisorRevision = observationRevision;
            if (!TryPrepareSupervisorEvidence(snapshot, out var observations))
            {
                _supervisorSnapshotsRejected++;
                return;
            }
            _supervisorSnapshots++;
            _observations = observations;
            _supervisorState = snapshot.State;
            var online = 0;
            var timedOut = 0;
            foreach (var observation in observations)
            {
                _deviceSessions[observation.Binding.DeviceId] = observation.Session;
                if (observation.Online) online++;
                if (observation.TimedOut) timedOut++;
                ObserveAlarm(observation.Binding.OfflineAlarm.Key, !observation.Online, _availabilityDebounce);
                ObserveAlarm(observation.Binding.TimeoutAlarm.Key, observation.TimedOut, _availabilityDebounce);
            }
            _onlineDevices = online;
            _offlineDevices = observations.Length - online;
            _timedOutDevices = timedOut;
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在调用时取得状态视图，后续状态变化需重新读取。
    /// <para>Captures the state visible at the call. Read again to observe later transitions.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 DfuiCommunicationObservabilitySnapshot 结果。 / DfuiCommunicationObservabilitySnapshot result for the caller of get snapshot.</returns>
    public DfuiCommunicationObservabilitySnapshot GetSnapshot()
    {
        lock (_gate) return new(_sampleBatches, _samplesObserved, _samplesIgnored, _invalidSamples,
            _trendAccepted, _trendGaps, _trendStale, _trendRejected, _alarmApplied, _alarmUnchanged,
            _alarmRejected, _notificationsAccepted, _notificationsRejected, _supervisorSnapshots,
            _supervisorSnapshotsRejected, _supervisorState, _onlineDevices, _offlineDevices, _timedOutDevices);
    }

    /// <summary>
    /// 在 DfuiCommunicationObservabilityBridge 中调度 Capture，调用方需要观察异步结果及异常。
    /// <para>Coordinates capture in DfuiCommunicationObservabilityBridge. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 CaptureAsync 的处理结果。 / Await for the result of capture.</returns>
    public Task<JsonElement> CaptureAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DfuiCommunicationObservabilitySnapshot snapshot;
        DeviceObservation[] devices;
        int queued;
        bool closed;
        lock (_gate)
        {
            snapshot = GetSnapshot();
            devices = _observations;
            queued = _pendingNotifications.Count;
            closed = _notificationsClosed;
        }

        // [AI-Note] 数组发布后不再修改。锁外只序列化有限的数值和枚举，不序列化设备配置、会话标识或报文。
        // Published arrays are immutable. Serialize only counters and enum labels outside the lock, never configuration, IDs or frames.
        return Task.FromResult(JsonSerializer.SerializeToElement(new
        {
            status = "collected",
            supervisorState = snapshot.SupervisorState.ToString(),
            sessions = devices.Select((item, index) => new
            {
                slot = index,
                generation = item.Session.Generation,
                retries = item.Counters.Retries,
                lastFailure = item.Counters.Failure?.ToString(),
                failureKind = item.Counters.Kind?.ToString(),
                commandsQueued = item.Counters.CommandsQueued,
                commandsRejected = item.Counters.CommandsRejected,
                publishesQueued = item.Counters.PublishesQueued,
                publishesRejected = item.Counters.PublishesRejected,
                messagesBuffered = item.Counters.MessagesBuffered,
                messagesRejectedCapacity = item.Counters.MessagesRefused
            }),
            devices = new { online = snapshot.OnlineDevices, offline = snapshot.OfflineDevices, timedOut = snapshot.TimedOutDevices },
            samples = new
            {
                batches = snapshot.SampleBatches,
                observed = snapshot.SamplesObserved,
                ignored = snapshot.SamplesIgnored,
                invalid = snapshot.InvalidSamples
            },
            trends = new
            {
                accepted = snapshot.TrendAccepted,
                gaps = snapshot.TrendGaps,
                stale = snapshot.TrendStale,
                rejected = snapshot.TrendRejected
            },
            alarms = new
            {
                applied = snapshot.AlarmApplied,
                unchanged = snapshot.AlarmUnchanged,
                rejected = snapshot.AlarmRejected
            },
            notifications = new { accepted = snapshot.NotificationsAccepted, rejected = snapshot.NotificationsRejected, queued, closed },
            supervisorSnapshots = new { applied = snapshot.SupervisorSnapshots, rejected = snapshot.SupervisorSnapshotsRejected }
        }));
    }

    private bool TryPrepareSupervisorEvidence(CommunicationSupervisorSnapshot snapshot,
        out DeviceObservation[] observations)
    {
        observations = [];
        if (!Enum.IsDefined(snapshot.State) || snapshot.ActiveStarts < 0 || snapshot.PeakConcurrentStarts < 0 ||
            snapshot.ActiveStarts > snapshot.PeakConcurrentStarts || snapshot.Devices is null || snapshot.Failures is null ||
            snapshot.Devices.Count > 4096 || snapshot.Failures.Count > 1024 || snapshot.Failures.Any(failure => !Enum.IsDefined(failure)))
            return false;
        var devices = new Dictionary<string, CommunicationManagedSessionSnapshot>(StringComparer.Ordinal);
        foreach (var device in snapshot.Devices)
        {
            if (device is null || string.IsNullOrWhiteSpace(device.DeviceId) || device.Session is null ||
                device.DeviceId != device.Session.DeviceId || !Enum.IsDefined(device.State) || !Enum.IsDefined(device.Requirement) ||
                device.RetriesUsed < 0 || device.RememberedOperations < 0 || device.LastFaults is null ||
                device.LastFaults.Any(fault => fault is null || !Enum.IsDefined(fault.Failure) || !Enum.IsDefined(fault.Kind)) ||
                !devices.TryAdd(device.DeviceId, device))
                return false;
        }
        var prepared = new DeviceObservation[_devices.Count];
        var index = 0;
        foreach (var binding in _devices.Values)
        {
            if (!devices.TryGetValue(binding.DeviceId, out var device) ||
                _deviceSessions.TryGetValue(binding.DeviceId, out var current) && !IsSameOrNewerSession(device.Session, current))
                return false;
            var online = device.State == CommunicationManagedSessionState.Online;
            var timedOut = device.State is CommunicationManagedSessionState.Backoff or CommunicationManagedSessionState.Faulted &&
                device.LastFaults.Any(fault => fault.Kind == CommunicationFailureKind.Timeout);
            var fault = device.LastFaults.LastOrDefault();
            prepared[index++] = new(binding, device.Session, online, timedOut,
                new(device.RetriesUsed, fault?.Failure, fault?.Kind,
                    device.Commands?.Queued, device.Commands?.Rejected,
                    device.Publishing?.Queued, device.Publishing?.Rejected,
                    device.Messages?.BufferedMessages, device.Messages?.RejectedCapacity));
        }
        // A snapshot with an unbound device is not the complete configured device set.
        // Reject the whole snapshot before any alarm, session fence, or count changes.
        if (devices.Count != _devices.Count) return false;
        observations = prepared;
        return true;
    }

    private bool TryAdvanceSampleFence((string DeviceId, string PointId) key, CommunicationSample sample)
    {
        if (_deviceSessions.TryGetValue(key.DeviceId, out var deviceSession))
        {
            if (!IsSameOrNewerSession(sample.Session, deviceSession)) return false;
            if (sample.Session.Generation > deviceSession.Generation) _deviceSessions[key.DeviceId] = sample.Session;
        }
        else
        {
            _deviceSessions.Add(key.DeviceId, sample.Session);
        }
        if (!_sampleFences.TryGetValue(key, out var current))
        {
            _sampleFences.Add(key, (sample.Session, sample.Sequence, sample.ReceivedAt));
            return true;
        }
        if (sample.ReceivedAt <= current.ReceivedAt || sample.Session.Generation < current.Session.Generation) return false;
        if (sample.Session.Generation == current.Session.Generation &&
            (sample.Session.ConnectionId != current.Session.ConnectionId || sample.Sequence <= current.Sequence)) return false;
        _sampleFences[key] = (sample.Session, sample.Sequence, sample.ReceivedAt);
        return true;
    }

    private static bool IsSameOrNewerSession(CommunicationSessionId candidate, CommunicationSessionId current) =>
        candidate.Generation > current.Generation ||
        candidate.Generation == current.Generation && candidate.ConnectionId == current.ConnectionId;

    private void ObserveAlarm(string key, bool active, int threshold)
    {
        if (!_alarmStates.TryGetValue(key, out var state))
        {
            state = new();
            _alarmStates.Add(key, state);
        }
        if (state.Consecutive == 0 || state.Candidate != active)
        {
            state.Candidate = active;
            state.Consecutive = 1;
        }
        else if (state.Consecutive < threshold)
        {
            state.Consecutive++;
        }
        if (state.Consecutive < threshold || state.Applied == active) return;
        if (state.Applied is null && !active)
        {
            state.Applied = false;
            return;
        }

        var status = _alarms.SetActive(key, active, ++_alarmRevision);
        switch (status)
        {
            case DfuiAlarmUpdateStatus.Applied:
                state.Applied = active;
                _alarmApplied++;
                QueueNotification(_alarmDefinitions[key], active);
                break;
            case DfuiAlarmUpdateStatus.Unchanged:
                state.Applied = active;
                _alarmUnchanged++;
                break;
            default:
                _alarmRejected++;
                break;
        }
    }

    private void QueueNotification(DfuiAlarmDefinition definition, bool active)
    {
        if (_notificationsClosed || _pendingNotifications.Count == _notificationCapacity)
        {
            _notificationsRejected++;
            return;
        }
        _pendingNotifications.Enqueue((definition, active));
        if (_notificationDraining) return;
        _notificationDraining = true;
        _notificationWorker = Task.Run(DrainNotifications);
    }

    /// <summary>
    /// 关闭通知入口，等待已开始的显示回调返回。
    /// <para>Close admission and join the display callback already in progress.</para>
    /// </summary>
    /// <param name="cancellationToken">仅取消这次等待。 / Cancels this wait only.</param>
    /// <returns>通知派发结束时完成的任务。 / A task that completes when dispatch ends.</returns>
    /// <exception cref="OperationCanceledException">派发结束前等待被取消。 / The wait was cancelled before dispatch ended.</exception>
    internal Task StopNotificationsAsync(CancellationToken cancellationToken)
    {
        // [AI-Note] 自定义 Show 可能阻塞。与入队共用一把锁关闭入口，在锁外等待，保留任务供下次停机核对。
        // A custom Show can block. Fence producers under their lock, then wait outside it and retain the worker for another stop.
        Task worker = CloseNotifications();
        return worker.WaitAsync(cancellationToken);
    }

    private Task CloseNotifications()
    {
        lock (_gate)
        {
            _notificationsClosed = true;
            _notificationsRejected += _pendingNotifications.Count;
            _pendingNotifications.Clear();
            return _notificationWorker;
        }
    }

    /// <summary>
    /// 直接释放服务容器时停止入队。调用方应先等待宿主停机以核对在途通知。
    /// <para>Fence notifications on direct container disposal. Await host shutdown first to join active delivery.</para>
    /// </summary>
    public void Dispose() => _ = CloseNotifications();

    private void DrainNotifications()
    {
        while (true)
        {
            (DfuiAlarmDefinition Definition, bool Active) transition;
            lock (_gate)
            {
                if (_pendingNotifications.Count == 0)
                {
                    _notificationDraining = false;
                    return;
                }
                transition = _pendingNotifications.Dequeue();
            }
            NotifyAlarmTransition(transition.Definition, transition.Active);
        }
    }

    private void NotifyAlarmTransition(DfuiAlarmDefinition definition, bool active)
    {
        var accepted = false;
        try
        {
            accepted = _notifications.Show(new DfuiNotification
            {
                Title = active ? "Communication alarm" : "Communication recovered",
                Message = active ? "A communication condition requires attention." : "A communication condition has recovered.",
                Severity = active
                    ? definition.Severity == DfuiAlarmSeverity.Warning ? DfuiNotificationSeverity.Warning : DfuiNotificationSeverity.Error
                    : DfuiNotificationSeverity.Success
            }).Status == DfuiNotificationStatus.Accepted;
        }
        catch
        {
            // Alarm/trend ingestion remains available if a custom notification service fails.
        }
        lock (_gate)
        {
            if (accepted) _notificationsAccepted++;
            else _notificationsRejected++;
        }
    }

    private static bool TryNumeric(CommunicationValue value, out double? number)
    {
        number = value.Kind switch
        {
            CommunicationValueKind.Int64 => Convert.ToDouble((long)value.ToObject()),
            CommunicationValueKind.UInt64 => Convert.ToDouble((ulong)value.ToObject()),
            CommunicationValueKind.Float64 => (double)value.ToObject(),
            CommunicationValueKind.Decimal => Convert.ToDouble((decimal)value.ToObject()),
            _ => null
        };
        return number is { } result && double.IsFinite(result);
    }
}
