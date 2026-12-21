// ============================================================================
// 文件名称 / File Name   : ControlledWriteScenario.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.TestKit
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 ControlledWriteScenario 中的指示灯与点阵。
//                          Handles indicator cells in ControlledWriteScenario.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 TestKit 内协调调用方和 ControlledWriteScenario 的数据边界。
//                          Coordinates data exchanged with ControlledWriteScenario in TestKit.
// 关键约束 / Constraints : 更新显示时保留行列位置和对应状态。
//                          Preserve cell positions and states across updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.TestKit;

/// <summary>
/// 处理 ControlledWriteScenario 中的指示灯与点阵。
/// <para>A single-use deterministic write test, not a driver, polling simulator or Host runtime. No retries, sockets, serial ports, vendor SDK, readback confirmation or device CAS exist here.</para>
/// </summary>
public sealed class ControlledWriteScenario
{
    private readonly IReadOnlyDictionary<string, SimulatedPointWriteBehavior> _behaviors;
    private readonly CommunicationScenarioGate? _beforeSend;
    private readonly CommunicationScenarioGate? _afterSend;
    private readonly CommunicationScenarioGate? _afterFence;
    private int _started;

    /// <summary>
    /// 为 ControlledWriteScenario 绑定本次使用的依赖与初始条件（request, behaviors, beforeSend, afterSend）。
    /// <para>Initializes ControlledWriteScenario with the supplied request, behaviors, beforeSend, afterSend context.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。不可为空。 / Request data and context for this invocation. Required.</param>
    /// <param name="behaviors">本次处理使用的 behaviors 集合，调用期间保持内容稳定。不可为空。 / Input sequence for behaviors. Keep it stable during the call. Required.</param>
    /// <param name="beforeSend">本次调用的 beforeSend 输入，按 CommunicationScenarioGate? 约定处理。省略时为 <c>null</c>。 / CommunicationScenarioGate? input for before send in this operation. Defaults to <c>null</c>.</param>
    /// <param name="afterSend">本次调用的 afterSend 输入，按 CommunicationScenarioGate? 约定处理。省略时为 <c>null</c>。 / CommunicationScenarioGate? input for after send in this operation. Defaults to <c>null</c>.</param>
    /// <param name="afterFence">本次调用的 afterFence 输入，按 CommunicationScenarioGate? 约定处理。省略时为 <c>null</c>。 / CommunicationScenarioGate? input for after fence in this operation. Defaults to <c>null</c>.</param>
    /// <exception cref="ArgumentException">ControlledWriteScenario 的输入不符合范围或格式要求。 / Invalid input range or format for ControlledWriteScenario.</exception>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(pair.Value)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(pair.Value)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public ControlledWriteScenario(CommunicationWriteRequest request,
        IReadOnlyDictionary<string, SimulatedPointWriteBehavior> behaviors,
        CommunicationScenarioGate? beforeSend = null, CommunicationScenarioGate? afterSend = null,
        CommunicationScenarioGate? afterFence = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(behaviors);
        if (behaviors.Count != request.Changes.Count || behaviors.Keys.Any(key => !request.Changes.ContainsKey(key)))
            throw new ArgumentException("Every requested point needs exactly one simulated behavior.", nameof(behaviors));
        var copy = new Dictionary<string, SimulatedPointWriteBehavior>(StringComparer.Ordinal);
        foreach (var pair in behaviors)
        {
            if (!Enum.IsDefined(pair.Value)) throw new ArgumentOutOfRangeException(nameof(behaviors));
            copy.Add(pair.Key, pair.Value);
        }
        Request = request;
        _behaviors = new ReadOnlyDictionary<string, SimulatedPointWriteBehavior>(copy);
        _beforeSend = beforeSend;
        _afterSend = afterSend;
        _afterFence = afterFence;
    }

    /// <summary>
    /// 供 ControlledWriteScenario 处理指示灯与点阵时使用的 Request，按 CommunicationWriteRequest 契约传递。
    /// <para>Carries request as CommunicationWriteRequest for indicator cells in ControlledWriteScenario.</para>
    /// </summary>
    public CommunicationWriteRequest Request { get; }

    /// <summary>
    /// 在 ControlledWriteScenario 中核对 Run 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the run scenario in ControlledWriteScenario within the supplied test conditions.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 RunAsync 的处理结果。 / Await for the result of run.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>Interlocked.Exchange(ref _started, 1) != 0</c>。 / Rejected when a guard holds, including <c>Interlocked.Exchange(ref _started, 1) != 0</c>.</exception>
    public async Task<SimulatedWriteTrace> RunAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _started, 1) != 0)
            throw new InvalidOperationException("A controlled scenario cannot replay a write attempt.");
        var attempt = new CommunicationWriteAttempt(Request);
        var values = new Dictionary<string, CommunicationValue>(StringComparer.Ordinal);
        var sends = 0;
        using var registration = cancellationToken.Register(() => attempt.RejectUnsent(CommunicationWriteFailure.Cancelled));
        try
        {
            if (_beforeSend is not null)
                await _beforeSend.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            attempt.RejectUnsent(CommunicationWriteFailure.Cancelled);
            return new(attempt, sends, values);
        }
        foreach (var key in Request.Changes.Keys.Order(StringComparer.Ordinal))
        {
            var behavior = _behaviors[key];
            if (behavior == SimulatedPointWriteBehavior.RejectBeforeSend)
            {
                attempt.TryRejectBeforeSend(key, CommunicationWriteFailure.PermissionDenied);
                continue;
            }
            if (!attempt.TryBeginSend(Request.Session, [key])) continue;
            // The sending fence and the external effect are not one machine instruction. This
            // checkpoint lets a test cancel between them; it cannot turn the attempt into unsent.
            if (_afterFence is not null)
                await _afterFence.WaitAsync(CancellationToken.None).ConfigureAwait(false);
            sends++;
            if (behavior is SimulatedPointWriteBehavior.ApplyAndAcknowledge or SimulatedPointWriteBehavior.ApplyThenDisconnect)
                values[key] = Request.Changes[key];
            // Deliberately emulate an underlying call that ignores cancellation until it unwinds.
            // Cancelling the outer token must not claim that this operation has already stopped.
            if (_afterSend is not null)
                await _afterSend.WaitAsync(CancellationToken.None).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
                attempt.TryMarkIndeterminate(Request.Session, key, CommunicationWriteFailure.Cancelled);
            else if (behavior == SimulatedPointWriteBehavior.ApplyThenDisconnect)
            {
                attempt.TryMarkIndeterminate(Request.Session, key, CommunicationWriteFailure.TransportFailure);
                attempt.RejectUnsent(CommunicationWriteFailure.TransportFailure);
            }
            else
                attempt.TryAcknowledge(Request.Session, key);
        }
        return new(attempt, sends, values);
    }
}
