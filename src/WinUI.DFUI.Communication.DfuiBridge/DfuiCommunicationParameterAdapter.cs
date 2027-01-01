// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationParameterAdapter.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-28 Codex 核实设备、提交边界和原始回读 / Verify device, handoff and raw readback
//                          2027-01-01 Codex 将当前请求的授权复核交给宿主队列 / Bind the current request to the Host execution check
//                          2027-01-02 Codex 说明驱动不支持的写入操作 / Surface unsupported writes before dispatch
// 功能说明 / Description : 处理 CommunicationParameterAdapter 中的参数编辑、校验与提交。
//                          Handles parameter editing, validation and submission in CommunicationParameterAdapter.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-10
// 核心职责 / Core Duty   : 在 DfuiBridge 内协调调用方和 CommunicationParameterAdapter 的数据边界。
//                          Coordinates data exchanged with CommunicationParameterAdapter in DfuiBridge.
// 关键约束 / Constraints : 将编辑草稿与已提交值分开，提交前重新核对约束。
//                          Keep drafts separate from committed values and validate before applying changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.Communication.DfuiBridge;

/// <summary>
/// 处理 CommunicationParameterAdapter 中的参数编辑、校验与提交。
/// <para>Bridges DFUI parameter editing to the owned communication command queue. Acknowledgement is only transport evidence: Applied is returned solely after a newer authoritative fenced readback matches every submitted value. Partial or otherwise uncertain point evidence remains Indeterminate.</para>
/// </summary>
public sealed class DfuiCommunicationParameterAdapter : IDfuiParameterAdapter, IDisposable
{
    private readonly IDfuiCommunicationParameterCommandGateway _commands;
    private readonly IDfuiCommunicationParameterReadbackSource _source;
    private readonly IDfuiCommunicationParameterWriteAuthorization _authorization;
    private readonly IDfuiCommunicationParameterAuditSink _audit;
    private readonly TimeProvider _clock;
    private readonly SemaphoreSlim _ordering = new(1, 1);
    private bool _disposed;

    /// <summary>
    /// 为 DfuiCommunicationParameterAdapter 绑定本次使用的依赖与初始条件（commands, source, authorization, audit）。
    /// <para>Initializes DfuiCommunicationParameterAdapter with the supplied commands, source, authorization, audit context.</para>
    /// </summary>
    /// <param name="commands">提交操作请求并跟踪执行结果的入口。不可为空。 / Submission interface used to track command outcomes. Required.</param>
    /// <param name="source">本次调用的 source 输入，按 IDfuiCommunicationParameterReadbackSource 约定处理。不可为空。 / IDfuiCommunicationParameterReadbackSource input for source in this operation. Required.</param>
    /// <param name="authorization">决定当前身份是否获准执行操作，不能从按钮可见性推断。不可为空。 / Determines whether the current identity may act independently of UI visibility. Required.</param>
    /// <param name="audit">保存可追溯的操作记录，敏感输入不得随记录落盘。不可为空。 / Persists operation history without including sensitive input. Required.</param>
    /// <param name="clock">提供时间基准，测试时可替换为受控时钟。省略时为 <c>null</c>。 / Time source that tests can replace with a controlled clock. Defaults to <c>null</c>.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiCommunicationParameterAdapter(IDfuiCommunicationParameterCommandGateway commands,
        IDfuiCommunicationParameterReadbackSource source,
        IDfuiCommunicationParameterWriteAuthorization authorization,
        IDfuiCommunicationParameterAuditSink audit,
        TimeProvider? clock = null)
    {
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(authorization);
        ArgumentNullException.ThrowIfNull(audit);
        _commands = commands;
        _source = source;
        _authorization = authorization;
        _audit = audit;
        _clock = clock ?? TimeProvider.System;
    }

    /// <inheritdoc />
    /// <remarks>
    /// 在 DfuiCommunicationParameterAdapter 中执行 Read，等待 WaitAsync 返回后再继续后续处理。
    /// <para>Coordinates read in DfuiCommunicationParameterAdapter, awaiting WaitAsync before continuing.</para>
    /// </remarks>
    public async Task<DfuiParameterSnapshot> ReadAsync(string deviceId, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await _ordering.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return ToSnapshot(await _source.ReadFencedAsync(deviceId, cancellationToken).ConfigureAwait(false), deviceId);
        }
        finally { _ordering.Release(); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// 在 DfuiCommunicationParameterAdapter 中执行 Write，等待 WaitAsync 返回后再继续后续处理。
    /// <para>Coordinates write in DfuiCommunicationParameterAdapter, awaiting WaitAsync before continuing.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public async Task<DfuiParameterWriteResult> WriteAsync(DfuiParameterWriteRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ObjectDisposedException.ThrowIf(_disposed, this);
        await _ordering.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            DfuiCommunicationParameterReadback baseline;
            CommunicationWriteRequest command;
            try
            {
                baseline = await _source.ReadFencedAsync(request.DeviceId, cancellationToken).ConfigureAwait(false);
                _ = ToSnapshot(baseline, request.DeviceId);
                if (baseline.Revision != request.ExpectedRevision)
                    return await FinishBeforeHandoffAsync(request, DfuiParameterWriteStatus.Conflict, "The authoritative revision changed.", cancellationToken).ConfigureAwait(false);
                // [AI-Note] 构造失败时尚未移交命令，必须按未发送处理。
                // [AI-Note] Construction failures occur before handoff and cannot indicate a possible send.
                command = new CommunicationWriteRequest(baseline.Session, request.OperationId, request.Actor,
                    request.ExpectedRevision, MapChanges(request, baseline));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch
            {
                return await FinishBeforeHandoffAsync(request, DfuiParameterWriteStatus.Rejected, "The write request could not be validated.", cancellationToken).ConfigureAwait(false);
            }

            if (!await IsAuthorizedAsync(request, cancellationToken).ConfigureAwait(false))
                return await FinishBeforeHandoffAsync(request, DfuiParameterWriteStatus.Rejected, "Write authorization was denied.", cancellationToken).ConfigureAwait(false);
            if (!await TryAuditAsync(request, DfuiCommunicationParameterAuditOutcome.Authorized, cancellationToken).ConfigureAwait(false))
                return new(DfuiParameterWriteStatus.Rejected, message: "The mandatory write audit was unavailable.");
            // [AI-Note] 授权意图已持久化。网关接手前的取消仍需记录确定的未提交结果。
            // [AI-Note] Close the recorded intent with a definite rejection on cancellation before handoff.
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!await IsAuthorizedAsync(request, cancellationToken).ConfigureAwait(false))
                    return await FinishBeforeHandoffAsync(request, DfuiParameterWriteStatus.Rejected,
                        "Write authorization was revoked before command admission.", CancellationToken.None).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return await FinishBeforeHandoffAsync(request, DfuiParameterWriteStatus.Rejected,
                    "The write was cancelled before command admission.", CancellationToken.None).ConfigureAwait(false);
            }

            DfuiParameterWriteResult mapped;
            try
            {
                // [AI-Note] 复用原参数请求检查操作者和变更范围。自定义网关自行负责在其队列中复核权限。
                // [AI-Note] Check the actor and changes on the original request. Custom gateways enforce permission in their own queues.
                var result = _commands is DfuiCommunicationSupervisorCommandGateway gateway
                    ? await gateway.SubmitAsync(command, token => IsAuthorizedAsync(request, token), cancellationToken).ConfigureAwait(false)
                    : await _commands.SubmitAsync(command, cancellationToken).ConfigureAwait(false);
                mapped = await MapCompletionAsync(request, baseline, command.Changes, result).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                mapped = new(DfuiParameterWriteStatus.Indeterminate,
                    message: "Command admission or execution was interrupted after ownership was transferred.");
            }
            catch
            {
                mapped = new(DfuiParameterWriteStatus.Indeterminate,
                    message: "The gateway did not return a reliable command outcome.");
            }
            // [AI-Note] 移交后无法证明未发送。终态审计失败时禁止提示操作员重新下发。
            // [AI-Note] An audit outage after handoff cannot prove non-delivery or justify a retry.
            if (!await TryAuditAsync(request, ToAuditOutcome(mapped.Status), CancellationToken.None).ConfigureAwait(false))
                return new(DfuiParameterWriteStatus.Indeterminate, message: "The write completed without durable audit confirmation.");
            return mapped;
        }
        finally { _ordering.Release(); }
    }

    private async Task<DfuiParameterWriteResult> MapCompletionAsync(DfuiParameterWriteRequest request,
        DfuiCommunicationParameterReadback baseline, IReadOnlyDictionary<string, CommunicationValue> submitted, CommunicationCommandResult result)
    {
        if (result?.Progress is null || result.OperationId != request.OperationId || result.Session != baseline.Session ||
            result.Progress.Count != submitted.Count || submitted.Count == 0 || submitted.Count != request.Changes.Count)
            return new(DfuiParameterWriteStatus.Indeterminate, message: "The command returned incomplete or unrelated evidence.");

        // [AI-Note] 按键值对一次快照，避免分开读取可变网关字典的键和值。
        // [AI-Note] Capture keys together with their evidence in one pass over the gateway result.
        var evidence = new Dictionary<string, CommunicationPointWriteProgress>(submitted.Count, StringComparer.Ordinal);
        foreach (var pair in result.Progress)
        {
            if (pair.Value is null || !submitted.ContainsKey(pair.Key) || !evidence.TryAdd(pair.Key, pair.Value))
                return new(DfuiParameterWriteStatus.Indeterminate, message: "The command returned inconsistent point evidence.");
        }
        if (evidence.Count != submitted.Count)
            return new(DfuiParameterWriteStatus.Indeterminate, message: "The command returned incomplete point evidence.");
        var progress = evidence.Values;
        if (progress.All(point => point.Stage == CommunicationWriteStage.RejectedBeforeSend))
        {
            if (progress.Any(point => point.Failure == CommunicationWriteFailure.None || !Enum.IsDefined(point.Failure)))
                return new(DfuiParameterWriteStatus.Indeterminate, message: "A pre-send rejection has no valid reason.");
            // [AI-Note] 同一批参数共用版本号，任一点发生冲突都必须重新读取。
            // [AI-Note] All points share a revision. A conflict on any point requires a fresh read.
            if (progress.Any(point => point.Failure == CommunicationWriteFailure.RevisionConflict))
                return new(DfuiParameterWriteStatus.Conflict, message: "The device rejected the source revision.");
            // [AI-Note] 驱动未说明具体限制，不能推断设备缺少原子比较能力，也不能去掉修订号重试。
            // [AI-Note] The driver gave no specific limitation. Do not infer missing CAS or retry without the revision.
            if (progress.Any(point => point.Failure == CommunicationWriteFailure.UnsupportedOperation))
                return new(DfuiParameterWriteStatus.Rejected,
                    message: "The requested write is not supported for one or more points. No values were sent.");
            return new(DfuiParameterWriteStatus.Rejected, message: "The command was rejected before send.");
        }
        if (result.Failure != CommunicationCommandFailure.None ||
            !progress.All(point => point.Stage == CommunicationWriteStage.Acknowledged && point.Failure == CommunicationWriteFailure.None))
            return new(DfuiParameterWriteStatus.Indeterminate, message: "The command has partial or uncertain point outcomes.");

        try
        {
            var readback = await _source.ReadFencedAsync(request.DeviceId, CancellationToken.None).ConfigureAwait(false);
            var snapshot = ToSnapshot(readback, request.DeviceId);
            if (readback.Session != baseline.Session || snapshot.Revision <= request.ExpectedRevision)
                return new(DfuiParameterWriteStatus.Indeterminate, message: "Acknowledgement was not confirmed by a newer fenced readback.");
            foreach (var change in request.Changes)
            {
                if (!baseline.Bindings.TryGetValue(change.Key, out var submittedBinding) ||
                    !readback.Bindings.TryGetValue(change.Key, out var confirmedBinding) ||
                    !BindingsMatch(submittedBinding, confirmedBinding))
                    return new(DfuiParameterWriteStatus.Indeterminate, snapshot,
                        "The authoritative parameter binding changed after command admission.");
                // [AI-Note] 相邻浮点值可转换成相同的十进制值，先比较点位原值。
                // [AI-Note] Adjacent doubles can map to the same decimal. Compare the raw point value first.
                var point = submittedBinding.PointId;
                if (!submitted[point].ToObject().Equals(readback.Samples[point].Value!.ToObject()) ||
                    !snapshot.Values.TryGetValue(change.Key, out var value) || !value.Equals(change.Value))
                    return new(DfuiParameterWriteStatus.Indeterminate, snapshot,
                        "A newer authoritative value differs after an acknowledged write.");
            }
            return new(DfuiParameterWriteStatus.Applied, snapshot);
        }
        catch
        {
            return new(DfuiParameterWriteStatus.Indeterminate, message: "Acknowledgement could not be reconciled by authoritative readback.");
        }
    }

    private static IReadOnlyDictionary<string, CommunicationValue> MapChanges(DfuiParameterWriteRequest request,
        DfuiCommunicationParameterReadback baseline)
    {
        var result = new Dictionary<string, CommunicationValue>(StringComparer.Ordinal);
        foreach (var change in request.Changes)
        {
            if (!baseline.Bindings.TryGetValue(change.Key, out var binding) || binding.Definition.IsReadOnly ||
                binding.Definition.Validate(change.Value).Length != 0)
                throw new InvalidDataException("Unknown, read-only, or invalid parameter value.");
            result.Add(binding.PointId, ToCommunicationValue(change.Value, binding));
        }
        return result;
    }

    private static CommunicationValue ToCommunicationValue(DfuiParameterValue value, DfuiCommunicationParameterBinding binding)
    {
        try
        {
            return binding.ValueKind switch
            {
                CommunicationValueKind.Boolean when value.Kind == DfuiParameterValueKind.Boolean => CommunicationValue.FromBoolean(value.BooleanValue!.Value),
                CommunicationValueKind.Int64 when value.Kind == DfuiParameterValueKind.Number && decimal.Truncate(value.NumericValue!.Value) == value.NumericValue =>
                    CommunicationValue.FromInt64(checked((long)value.NumericValue.Value)),
                CommunicationValueKind.UInt64 when value.Kind == DfuiParameterValueKind.Number && decimal.Truncate(value.NumericValue!.Value) == value.NumericValue =>
                    CommunicationValue.FromUInt64(checked((ulong)value.NumericValue.Value)),
                CommunicationValueKind.Decimal when value.Kind == DfuiParameterValueKind.Number => CommunicationValue.FromDecimal(value.NumericValue!.Value),
                CommunicationValueKind.Float64 when value.NumericValue is decimal number &&
                    checked((decimal)(double)number) == number => CommunicationValue.FromFloat64((double)number),
                CommunicationValueKind.Text when value.Kind is DfuiParameterValueKind.Text or DfuiParameterValueKind.Choice => CommunicationValue.FromText(value.TextValue!),
                _ => throw new InvalidDataException("The parameter value cannot be represented by the communication point.")
            };
        }
        catch (OverflowException error) { throw new InvalidDataException("The parameter value exceeds the communication point range.", error); }
    }

    private static DfuiParameterSnapshot ToSnapshot(DfuiCommunicationParameterReadback readback, string deviceId)
    {
        if (readback.Session.DeviceId != deviceId) throw new InvalidDataException("Readback device identity mismatch.");
        var definitions = readback.Bindings.Values.Select(binding => binding.Definition).ToArray();
        var values = new Dictionary<string, DfuiParameterValue>(StringComparer.Ordinal);
        foreach (var binding in readback.Bindings.Values)
        {
            var sample = readback.Samples[binding.PointId];
            if (sample.Quality != CommunicationQuality.Good || sample.Value is null || sample.Value.Kind == CommunicationValueKind.Bytes ||
                sample.Value.Kind != binding.ValueKind)
                throw new InvalidDataException("Parameter readback quality or type is not acceptable.");
            var value = FromCommunicationValue(sample.Value, binding.Definition.Kind);
            if (binding.Definition.Validate(value).Length != 0) throw new InvalidDataException("Parameter readback violates its definition.");
            values.Add(binding.Definition.Key, value);
        }
        return new(readback.Session.DeviceId, readback.Revision, definitions, values);
    }

    private static DfuiParameterValue FromCommunicationValue(CommunicationValue value, DfuiParameterKind kind)
    {
        var raw = value.ToObject();
        return (value.Kind, kind) switch
        {
            (CommunicationValueKind.Boolean, DfuiParameterKind.Boolean) => DfuiParameterValue.Boolean((bool)raw),
            (CommunicationValueKind.Int64, DfuiParameterKind.Integer or DfuiParameterKind.Decimal) => DfuiParameterValue.Number((long)raw),
            (CommunicationValueKind.UInt64, DfuiParameterKind.Integer or DfuiParameterKind.Decimal) => DfuiParameterValue.Number((ulong)raw),
            (CommunicationValueKind.Decimal, DfuiParameterKind.Integer or DfuiParameterKind.Decimal) => DfuiParameterValue.Number((decimal)raw),
            (CommunicationValueKind.Float64, DfuiParameterKind.Integer or DfuiParameterKind.Decimal) =>
                DfuiParameterValue.Number(checked((decimal)(double)raw)),
            (CommunicationValueKind.Text, DfuiParameterKind.Text) => DfuiParameterValue.Text((string)raw),
            (CommunicationValueKind.Text, DfuiParameterKind.Choice) => DfuiParameterValue.Choice((string)raw),
            _ => throw new InvalidDataException("The communication point type does not match the parameter definition.")
        };
    }

    private static bool BindingsMatch(DfuiCommunicationParameterBinding left, DfuiCommunicationParameterBinding right)
    {
        var a = left.Definition;
        var b = right.Definition;
        return left.PointId == right.PointId && left.ValueKind == right.ValueKind &&
            a.Key == b.Key && a.Label == b.Label && a.Kind == b.Kind && a.Unit == b.Unit &&
            a.Minimum == b.Minimum && a.Maximum == b.Maximum && a.Step == b.Step &&
            a.IsReadOnly == b.IsReadOnly && a.ReadOnlyReason == b.ReadOnlyReason &&
            a.Options.Count == b.Options.Count && a.Options.Zip(b.Options).All(pair =>
                pair.First.Key == pair.Second.Key && pair.First.Label == pair.Second.Label);
    }

    private async Task<bool> IsAuthorizedAsync(DfuiParameterWriteRequest request, CancellationToken cancellationToken)
    {
        try { return await _authorization.IsAuthorizedAsync(request, cancellationToken).ConfigureAwait(false); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch { return false; }
    }

    private async Task<DfuiParameterWriteResult> FinishBeforeHandoffAsync(DfuiParameterWriteRequest request,
        DfuiParameterWriteStatus status, string message, CancellationToken cancellationToken)
    {
        var audited = await TryAuditAsync(request, ToAuditOutcome(status), cancellationToken).ConfigureAwait(false);
        return new(status, message: audited ? message : message + " The write was not sent and its audit was unavailable.");
    }

    private async Task<bool> TryAuditAsync(DfuiParameterWriteRequest request,
        DfuiCommunicationParameterAuditOutcome outcome, CancellationToken cancellationToken)
    {
        try
        {
            var record = new DfuiCommunicationParameterAuditRecord(request.OperationId, request.DeviceId, request.Actor,
                request.ExpectedRevision, request.Changes.Keys.Order(StringComparer.Ordinal), _clock.GetUtcNow(), outcome);
            await _audit.RecordAsync(record, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch { return false; }
    }

    private static DfuiCommunicationParameterAuditOutcome ToAuditOutcome(DfuiParameterWriteStatus status) => status switch
    {
        DfuiParameterWriteStatus.Applied => DfuiCommunicationParameterAuditOutcome.Applied,
        DfuiParameterWriteStatus.Conflict => DfuiCommunicationParameterAuditOutcome.Conflict,
        DfuiParameterWriteStatus.Rejected => DfuiCommunicationParameterAuditOutcome.Rejected,
        _ => DfuiCommunicationParameterAuditOutcome.Indeterminate
    };

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
    }
}
