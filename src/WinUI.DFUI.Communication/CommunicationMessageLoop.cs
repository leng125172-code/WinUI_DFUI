// ============================================================================
// 文件名称 / File Name   : CommunicationMessageLoop.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationMessageLoop 中的消息接收和投递。
//                          Handles message reception and delivery in CommunicationMessageLoop.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationMessageLoop 的数据边界。
//                          Coordinates data exchanged with CommunicationMessageLoop in Communication.
// 关键约束 / Constraints : 队列接纳与对端处理是不同阶段。
//                          Separate local admission from remote processing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>One fixed receive worker. Stop joins the original enumerator and its cancellation callbacks.</summary>
internal sealed class CommunicationMessageLoop
{
    private readonly object _gate = new();
    private readonly CommunicationSessionId _session;
    private readonly ICommunicationMessageReceiver? _receiver;
    private readonly ICommunicationMessageAdmissionReceiver? _admissionReceiver;
    private readonly CommunicationMessageInbox _inbox;
    private readonly Action<CommunicationSessionFailure, CommunicationFailureKind> _fail;
    private readonly CancellationTokenSource _waiting = new();
    private readonly Lazy<Task> _cancel;
    private Task? _worker;
    private bool _stopping;

    internal CommunicationMessageLoop(CommunicationSessionId session, ICommunicationMessageReceiver? receiver,
        ICommunicationMessageAdmissionReceiver? admissionReceiver, CommunicationMessageInbox inbox,
        Action<CommunicationSessionFailure, CommunicationFailureKind> fail)
    {
        _session = session;
        _receiver = receiver;
        _admissionReceiver = admissionReceiver;
        _inbox = inbox;
        _fail = fail;
        _cancel = new(CancelAsync, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    internal void Start()
    {
        lock (_gate)
        {
            if (_stopping) throw new InvalidOperationException("A stopped message receiver cannot restart.");
            _worker ??= Task.Run(RunAsync);
        }
    }

    internal Task StopAsync()
    {
        Task worker;
        lock (_gate)
        {
            _stopping = true;
            _inbox.Complete();
            worker = _worker ??= Task.Run(RunAsync);
        }
        _ = _cancel.Value;
        return worker;
    }

    private bool Stopping { get { lock (_gate) return _stopping; } }

    private async Task CancelAsync()
    {
        try { await _waiting.CancelAsync().ConfigureAwait(false); }
        catch { Fail(CommunicationSessionFailure.MessageCancellationCallbackFailed); }
    }

    private async Task RunAsync()
    {
        try
        {
            if (Stopping) return;
            if (_admissionReceiver is { } admissionReceiver)
            {
                await (admissionReceiver.ReceiveWithAdmissionAsync(_session, TryAdmitForAcknowledgement, _waiting.Token)
                    ?? throw new InvalidOperationException("The admission receiver returned no task.")).ConfigureAwait(false);
            }
            else
            {
                var stream = _receiver!.ReceiveAsync(_session, _waiting.Token)
                    ?? throw new InvalidOperationException("The message receiver returned no stream.");
                await foreach (var message in stream.WithCancellation(_waiting.Token).ConfigureAwait(false))
                {
                    if (Stopping) break;
                    var admission = _inbox.TryOffer(message);
                    if (admission is CommunicationMessageAdmission.Accepted or CommunicationMessageAdmission.WrongSession
                        or CommunicationMessageAdmission.OldSequence) continue;
                    if (admission == CommunicationMessageAdmission.Closed && Stopping) break;
                    Fail(CommunicationSessionFailure.MessageBufferRejected,
                        admission == CommunicationMessageAdmission.Closed ? CommunicationFailureKind.Unknown : CommunicationFailureKind.ResourceFailure);
                    break;
                }
            }
            if (!Stopping) Fail(CommunicationSessionFailure.MessageStreamEndedUnexpectedly);
        }
        catch (OperationCanceledException error) when (Stopping && _waiting.IsCancellationRequested &&
            error.CancellationToken == _waiting.Token) { }
        catch (Exception error) { Fail(CommunicationSessionFailure.MessageReceiveFailed, CommunicationSessionFault.Classify(error)); }
        finally
        {
            await _cancel.Value.ConfigureAwait(false);
            _inbox.Complete();
            _waiting.Dispose();
        }
    }

    private bool TryAdmitForAcknowledgement(CommunicationMessageEnvelope message)
    {
        if (Stopping) return false;
        var admission = _inbox.TryOffer(message);
        if (admission == CommunicationMessageAdmission.Accepted) return true;
        if (admission != CommunicationMessageAdmission.Closed || !Stopping)
            Fail(CommunicationSessionFailure.MessageBufferRejected,
                admission == CommunicationMessageAdmission.Closed ? CommunicationFailureKind.Unknown : CommunicationFailureKind.ResourceFailure);
        return false;
    }

    private void Fail(CommunicationSessionFailure failure, CommunicationFailureKind kind = CommunicationFailureKind.Unknown)
        => _fail(failure, kind);
}
