// ============================================================================
// 文件名称 / File Name   : ParameterBridgeTests.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-28 Codex 核对设备、浮点读回与冲突证据 / Check device, float and contradictory evidence
//                          2027-01-02 Codex 区分操作不支持与修订冲突 / Distinguish unsupported operations from revision conflicts
// 功能说明 / Description : 验证 ParameterBridge 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for ParameterBridge.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-10
// 核心职责 / Core Duty   : 通过独立用例核对参数编辑、校验与提交。
//                          Checks parameter editing, validation and submission using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

/// <summary>
/// 验证 ParameterBridge 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for ParameterBridge.</para>
/// </summary>
[TestClass]
public sealed class ParameterBridgeTests
{
    /// <summary>
    /// 在 ParameterBridge 场景下核对 <c>fixture.Audit.Outcomes.ToArray()</c>，期望结果为 <c>new[] { DfuiCommunicationParameterAuditOutcome.Rejected }</c>。
    /// <para>Checks that Unauthorized Write Is Audited And Never Submitted by comparing <c>fixture.Audit.Outcomes.ToArray()</c> with <c>new[] { DfuiCommunicationParameterAuditOutcome.Rejected }</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task UnauthorizedWriteIsAuditedAndNeverSubmitted()
    {
        var fixture = new Fixture(authorized: false);
        var result = await fixture.Adapter.WriteAsync(fixture.Request(1, 25m), CancellationToken.None);

        Assert.AreEqual(DfuiParameterWriteStatus.Rejected, result.Status);
        Assert.AreEqual(0, fixture.Commands.Requests.Count);
        CollectionAssert.AreEqual(new[] { DfuiCommunicationParameterAuditOutcome.Rejected }, fixture.Audit.Outcomes.ToArray());
    }

    /// <summary>
    /// 验证 ParameterBridgeTests 的场景 AcknowledgementRequiresNewerMatchingFencedReadback，核对触发条件和可观察结果。
    /// <para>Checks that acknowledgement Requires Newer Matching Fenced Readback.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task AcknowledgementRequiresNewerMatchingFencedReadback()
    {
        var fixture = new Fixture();
        fixture.Source.Enqueue(fixture.Readback(2, 25m));
        fixture.Commands.ResultFactory = request => Result(request, CommunicationWriteStage.Acknowledged, CommunicationWriteFailure.None);

        var operation = Guid.NewGuid();
        var result = await fixture.Adapter.WriteAsync(fixture.Request(1, 25m, operation, "engineer-a"), CancellationToken.None);

        Assert.AreEqual(DfuiParameterWriteStatus.Applied, result.Status);
        Assert.IsNotNull(result.Snapshot);
        Assert.AreEqual(2L, result.Snapshot.Revision);
        var submitted = fixture.Commands.Requests.Single();
        Assert.AreEqual(operation, submitted.OperationId);
        Assert.AreEqual("engineer-a", submitted.Actor);
        Assert.AreEqual(1L, submitted.ExpectedRevision);
        Assert.AreEqual(25m, (decimal)submitted.Changes["temperature.raw"].ToObject());
        CollectionAssert.AreEqual(
            new[] { DfuiCommunicationParameterAuditOutcome.Authorized, DfuiCommunicationParameterAuditOutcome.Applied },
            fixture.Audit.Outcomes.ToArray());
    }

    /// <summary>
    /// 在 ParameterBridge 场景下核对 <c>fixture.Commands.Requests.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Stale Expected Revision Conflicts Before Admission by comparing <c>fixture.Commands.Requests.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StaleExpectedRevisionConflictsBeforeAdmission()
    {
        var fixture = new Fixture(initialRevision: 2);
        var result = await fixture.Adapter.WriteAsync(fixture.Request(1, 25m), CancellationToken.None);

        Assert.AreEqual(DfuiParameterWriteStatus.Conflict, result.Status);
        Assert.AreEqual(0, fixture.Commands.Requests.Count);
    }

    /// <summary>
    /// 在 ParameterBridge 场景下核对 <c>result.Status</c>，期望结果为 <c>DfuiParameterWriteStatus.Indeterminate</c>。
    /// <para>Checks that Partial Point Evidence Is Indeterminate by comparing <c>result.Status</c> with <c>DfuiParameterWriteStatus.Indeterminate</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task PartialPointEvidenceIsIndeterminate()
    {
        var fixture = new Fixture(twoPoints: true);
        fixture.Commands.ResultFactory = request => new(request.OperationId, request.Session, CommunicationCommandFailure.None,
            new Dictionary<string, CommunicationPointWriteProgress>(StringComparer.Ordinal)
            {
                ["temperature.raw"] = new(CommunicationWriteStage.Acknowledged, CommunicationWriteFailure.None),
                ["enabled.raw"] = new(CommunicationWriteStage.RejectedBeforeSend, CommunicationWriteFailure.PermissionDenied)
            });

        var result = await fixture.Adapter.WriteAsync(fixture.RequestTwo(1, 25m, true), CancellationToken.None);

        Assert.AreEqual(DfuiParameterWriteStatus.Indeterminate, result.Status);
        CollectionAssert.AreEqual(
            new[] { DfuiCommunicationParameterAuditOutcome.Authorized, DfuiCommunicationParameterAuditOutcome.Indeterminate },
            fixture.Audit.Outcomes.ToArray());
    }

    /// <summary>
    /// 验证 ParameterBridgeTests 的场景 AcknowledgedDifferentAuthoritativeValueIsIndeterminate，核对触发条件和可观察结果。
    /// <para>Checks that acknowledged Different Authoritative Value Is Indeterminate.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task AcknowledgedDifferentAuthoritativeValueIsIndeterminate()
    {
        var fixture = new Fixture();
        fixture.Source.Enqueue(fixture.Readback(2, 30m));
        fixture.Commands.ResultFactory = request => Result(request, CommunicationWriteStage.Acknowledged, CommunicationWriteFailure.None);

        var result = await fixture.Adapter.WriteAsync(fixture.Request(1, 25m), CancellationToken.None);

        Assert.AreEqual(DfuiParameterWriteStatus.Indeterminate, result.Status);
        Assert.AreEqual(30m, result.Snapshot!.Values["temperature"].NumericValue);
    }

    /// <summary>
    /// 在 ParameterBridge 场景下核对 <c>fixture.Commands.Requests.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Authorization Revoked Immediately Before Admission Does Not Submit by comparing <c>fixture.Commands.Requests.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task AuthorizationRevokedImmediatelyBeforeAdmissionDoesNotSubmit()
    {
        var fixture = new Fixture();
        fixture.Authorization.Enqueue(false);

        var result = await fixture.Adapter.WriteAsync(fixture.Request(1, 25m), CancellationToken.None);

        Assert.AreEqual(DfuiParameterWriteStatus.Rejected, result.Status);
        Assert.AreEqual(0, fixture.Commands.Requests.Count);
        CollectionAssert.AreEqual(
            new[] { DfuiCommunicationParameterAuditOutcome.Authorized, DfuiCommunicationParameterAuditOutcome.Rejected },
            fixture.Audit.Outcomes.ToArray());
    }

    /// <summary>
    /// 在 ParameterBridge 场景下核对 <c>result.Status</c>，期望结果为 <c>DfuiParameterWriteStatus.Indeterminate</c>。
    /// <para>Checks that Remapped Point Cannot Confirm Acknowledged Write by comparing <c>result.Status</c> with <c>DfuiParameterWriteStatus.Indeterminate</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RemappedPointCannotConfirmAcknowledgedWrite()
    {
        var fixture = new Fixture();
        fixture.Source.Enqueue(fixture.RemappedReadback(2, 25m));
        fixture.Commands.ResultFactory = request => Result(request, CommunicationWriteStage.Acknowledged, CommunicationWriteFailure.None);

        var result = await fixture.Adapter.WriteAsync(fixture.Request(1, 25m), CancellationToken.None);

        Assert.AreEqual(DfuiParameterWriteStatus.Indeterminate, result.Status);
    }

    /// <summary>
    /// 在 ParameterBridge 场景下核对 <c>result.Status</c>，期望结果为 <c>DfuiParameterWriteStatus.Indeterminate</c>。
    /// <para>Checks that Gateway Failure After Ownership Transfer Is Indeterminate by comparing <c>result.Status</c> with <c>DfuiParameterWriteStatus.Indeterminate</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task GatewayFailureAfterOwnershipTransferIsIndeterminate()
    {
        var fixture = new Fixture();
        fixture.Commands.ThrowOnSubmit = true;

        var result = await fixture.Adapter.WriteAsync(fixture.Request(1, 25m), CancellationToken.None);

        Assert.AreEqual(DfuiParameterWriteStatus.Indeterminate, result.Status);
        CollectionAssert.AreEqual(
            new[] { DfuiCommunicationParameterAuditOutcome.Authorized, DfuiCommunicationParameterAuditOutcome.Indeterminate },
            fixture.Audit.Outcomes.ToArray());
    }

    /// <summary>
    /// 在 ParameterBridge 场景下核对 <c>result.Status</c>，期望结果为 <c>DfuiParameterWriteStatus.Indeterminate</c>。
    /// <para>Checks that Wrong Operation Evidence Is Indeterminate by comparing <c>result.Status</c> with <c>DfuiParameterWriteStatus.Indeterminate</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WrongOperationEvidenceIsIndeterminate()
    {
        var fixture = new Fixture();
        fixture.Commands.ResultFactory = request => new(Guid.NewGuid(), request.Session, CommunicationCommandFailure.None,
            new Dictionary<string, CommunicationPointWriteProgress>
            {
                ["temperature.raw"] = new(CommunicationWriteStage.Acknowledged, CommunicationWriteFailure.None)
            });

        var result = await fixture.Adapter.WriteAsync(fixture.Request(1, 25m), CancellationToken.None);

        Assert.AreEqual(DfuiParameterWriteStatus.Indeterminate, result.Status);
    }

    /// <summary>
    /// 验证 ParameterBridgeTests 的场景 ReadMapsBooleanNumericTextAndChoiceValues，核对触发条件和可观察结果。
    /// <para>Checks that read Maps Boolean Numeric Text And Choice Values.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ReadMapsBooleanNumericTextAndChoiceValues()
    {
        var session = new CommunicationSessionId("device-types", 1, Guid.NewGuid());
        DfuiCommunicationParameterBinding[] bindings =
        [
            new(new DfuiParameterDefinition("count", "Count", DfuiParameterKind.Integer, minimum: 0, maximum: 100, step: 1), "count.raw", CommunicationValueKind.UInt64),
            new(new DfuiParameterDefinition("ratio", "Ratio", DfuiParameterKind.Decimal, minimum: 0, maximum: 10, step: 0.25m), "ratio.raw", CommunicationValueKind.Float64),
            new(new DfuiParameterDefinition("enabled", "Enabled", DfuiParameterKind.Boolean), "enabled.raw", CommunicationValueKind.Boolean),
            new(new DfuiParameterDefinition("label", "Label", DfuiParameterKind.Text), "label.raw", CommunicationValueKind.Text),
            new(new DfuiParameterDefinition("mode", "Mode", DfuiParameterKind.Choice, options: [new("auto", "Auto")]), "mode.raw", CommunicationValueKind.Text)
        ];
        CommunicationSample[] samples =
        [
            new(session, "count.raw", 3, CommunicationQuality.Good, CommunicationValue.FromUInt64(42), DateTimeOffset.UtcNow),
            new(session, "ratio.raw", 3, CommunicationQuality.Good, CommunicationValue.FromFloat64(1.25), DateTimeOffset.UtcNow),
            new(session, "enabled.raw", 3, CommunicationQuality.Good, CommunicationValue.FromBoolean(true), DateTimeOffset.UtcNow),
            new(session, "label.raw", 3, CommunicationQuality.Good, CommunicationValue.FromText("Line A"), DateTimeOffset.UtcNow),
            new(session, "mode.raw", 3, CommunicationQuality.Good, CommunicationValue.FromText("auto"), DateTimeOffset.UtcNow)
        ];
        var source = new FakeReadbackSource(bindings, new(session, 3, bindings, samples));
        using var adapter = new DfuiCommunicationParameterAdapter(new FakeCommands(), source, new FakeAuthorization(true), new FakeAudit());

        var snapshot = await adapter.ReadAsync("device-types", CancellationToken.None);

        Assert.AreEqual(42m, snapshot.Values["count"].NumericValue);
        Assert.AreEqual(1.25m, snapshot.Values["ratio"].NumericValue);
        Assert.AreEqual(true, snapshot.Values["enabled"].BooleanValue);
        Assert.AreEqual("Line A", snapshot.Values["label"].TextValue);
        Assert.AreEqual("auto", snapshot.Values["mode"].TextValue);
    }

    /// <summary>
    /// 验证 ParameterBridgeTests 的场景 BinaryPointCannotBeBoundToDfuiParameter，核对触发条件和可观察结果。
    /// <para>Checks that binary Point Cannot Be Bound To Dfui Parameter.</para>
    /// </summary>
    [TestMethod]
    public void BinaryPointCannotBeBoundToDfuiParameter()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new DfuiCommunicationParameterBinding(
            NumericDefinition(), "temperature.raw", CommunicationValueKind.Bytes));
    }

    /// <summary>
    /// 读取指定设备时，禁止把另一台设备的参数显示在当前页面。
    /// <para>Never display another device's parameters under the requested device ID.</para>
    /// </summary>
    /// <returns>等待错误设备的回读被拒绝。 / Await rejection of a mismatched device.</returns>
    [TestMethod]
    public async Task ReadRejectsAnotherDevice()
    {
        var fixture = new Fixture();
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => fixture.Adapter.ReadAsync("device-b", CancellationToken.None));
    }

    /// <summary>
    /// 另一设备的版本号不能触发当前设备的版本冲突。
    /// <para>A foreign revision cannot establish a conflict on the requested device.</para>
    /// </summary>
    /// <returns>核实网关未接收命令。 / Verify no command reached the gateway.</returns>
    [TestMethod]
    public async Task ForeignBaselineIsRejectedBeforeRevisionComparison()
    {
        var fixture = new Fixture(initialRevision: 2);
        var write = new DfuiParameterWriteRequest("device-b", 1, Guid.NewGuid(), "engineer", fixture.Request(1, 25m).Changes);
        var result = await fixture.Adapter.WriteAsync(write, CancellationToken.None);
        Assert.AreEqual(DfuiParameterWriteStatus.Rejected, result.Status);
        Assert.AreEqual(0, fixture.Commands.Requests.Count);
        Assert.AreEqual(DfuiCommunicationParameterAuditOutcome.Rejected, fixture.Audit.Outcomes.Single());
    }

    /// <summary>
    /// 比较点位原始浮点值，防止相邻读数转换为相同十进制值后误报成功。
    /// <para>Distinguish adjacent point values that round to the same decimal display value.</para>
    /// </summary>
    /// <param name="adjacent">回读是否偏离目标一个浮点间隔。 / Whether the readback differs by one representable step.</param>
    /// <returns>核对写入结果和最终审计。 / Check the outcome and final audit.</returns>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task FloatReadbackRequiresSubmittedPointValue(bool adjacent)
    {
        var session = new CommunicationSessionId("device-a", 1, Guid.NewGuid());
        var binding = new DfuiCommunicationParameterBinding(NumericDefinition(), "temperature.raw", CommunicationValueKind.Float64);
        DfuiCommunicationParameterReadback Read(long revision, double value) => new(session, revision, [binding],
            [new(session, binding.PointId, revision, CommunicationQuality.Good, CommunicationValue.FromFloat64(value), DateTimeOffset.UtcNow)]);
        var source = new FakeReadbackSource([binding], Read(1, 20));
        var actual = adjacent ? Math.BitIncrement(25.0) : 25.0;
        Assert.AreEqual(25m, (decimal)actual);
        source.Enqueue(Read(2, actual));
        var commands = new FakeCommands { ResultFactory = request => Result(request, CommunicationWriteStage.Acknowledged, CommunicationWriteFailure.None) };
        var audit = new FakeAudit();
        using var adapter = new DfuiCommunicationParameterAdapter(commands, source, new FakeAuthorization(true), audit);
        var request = new DfuiParameterWriteRequest("device-a", 1, Guid.NewGuid(), "engineer",
            new Dictionary<string, DfuiParameterValue> { ["temperature"] = DfuiParameterValue.Number(25m) });
        var result = await adapter.WriteAsync(request, CancellationToken.None);
        Assert.AreEqual(adjacent ? DfuiParameterWriteStatus.Indeterminate : DfuiParameterWriteStatus.Applied, result.Status);
        Assert.AreEqual(adjacent ? DfuiCommunicationParameterAuditOutcome.Indeterminate : DfuiCommunicationParameterAuditOutcome.Applied,
            audit.Outcomes.Last());
        Assert.AreEqual(1, commands.Requests.Count);
    }

    /// <summary>
    /// 网关返回互相矛盾的失败与确认，或未提供逐点证据时，保留未知终态。
    /// <para>Keep the outcome uncertain when the gateway contradicts its acknowledgements or omits point evidence.</para>
    /// </summary>
    /// <param name="fault">模拟的确认缺陷。 / Inconsistency in the simulated result.</param>
    /// <returns>核对终态审计且不重试。 / Check the terminal audit and absence of retries.</returns>
    [TestMethod]
    [DataRow("command")]
    [DataRow("point")]
    [DataRow("missing")]
    [DataRow("nullPoint")]
    public async Task InvalidAcknowledgementIsAuditedAsIndeterminate(string fault)
    {
        var fixture = new Fixture();
        fixture.Source.Enqueue(fixture.Readback(2, 25m));
        fixture.Commands.ResultFactory = request => new(request.OperationId, request.Session,
            fault == "command" ? CommunicationCommandFailure.ExecutorFailed : CommunicationCommandFailure.None,
            fault == "missing" ? null! : new Dictionary<string, CommunicationPointWriteProgress>
            {
                ["temperature.raw"] = fault == "nullPoint" ? null! : new(CommunicationWriteStage.Acknowledged,
                    fault == "point" ? CommunicationWriteFailure.TransportFailure : CommunicationWriteFailure.None)
            });
        var result = await fixture.Adapter.WriteAsync(fixture.Request(1, 25m), CancellationToken.None);
        Assert.AreEqual(DfuiParameterWriteStatus.Indeterminate, result.Status);
        Assert.AreEqual(1, fixture.Commands.Requests.Count);
        CollectionAssert.AreEqual(new[] { DfuiCommunicationParameterAuditOutcome.Authorized,
            DfuiCommunicationParameterAuditOutcome.Indeterminate }, fixture.Audit.Outcomes.ToArray());
    }

    /// <summary>
    /// 拒绝在传输前已损失有效位的写值，防止下发被舍入的设定值。
    /// <para>Reject a setpoint whose decimal digits would be lost before transmission.</para>
    /// </summary>
    /// <returns>核实拒绝发生在命令提交前。 / Verify rejection before command submission.</returns>
    [TestMethod]
    public async Task LossyFloatSetpointNeverReachesTheGateway()
    {
        var session = new CommunicationSessionId("device-a", 1, Guid.NewGuid());
        var definition = new DfuiParameterDefinition("temperature", "Temperature", DfuiParameterKind.Decimal,
            "°C", 0m, 200m, 0.0000000000000001m);
        var binding = new DfuiCommunicationParameterBinding(definition, "temperature.raw", CommunicationValueKind.Float64);
        var source = new FakeReadbackSource([binding], new(session, 1, [binding],
            [new(session, binding.PointId, 1, CommunicationQuality.Good, CommunicationValue.FromFloat64(20), DateTimeOffset.UtcNow)]));
        var commands = new FakeCommands();
        var audit = new FakeAudit();
        using var adapter = new DfuiCommunicationParameterAdapter(commands, source, new FakeAuthorization(true), audit);
        var request = new DfuiParameterWriteRequest("device-a", 1, Guid.NewGuid(), "engineer",
            new Dictionary<string, DfuiParameterValue> { ["temperature"] = DfuiParameterValue.Number(25.0000000000000001m) });
        var result = await adapter.WriteAsync(request, CancellationToken.None);
        Assert.AreEqual(DfuiParameterWriteStatus.Rejected, result.Status);
        Assert.AreEqual(0, commands.Requests.Count);
        Assert.AreEqual(DfuiCommunicationParameterAuditOutcome.Rejected, audit.Outcomes.Single());
    }

    /// <summary>
    /// 已记录授权但网关尚未接手时取消，必须记录未提交的结果。
    /// <para>Cancellation after the intent audit but before handoff must leave a terminal rejection.</para>
    /// </summary>
    /// <returns>检查最终审计与网关调用次数。 / Check final audit and gateway call count.</returns>
    [TestMethod]
    public async Task CancellationAfterIntentAuditIsNotAnUncertainSend()
    {
        using var cancellation = new CancellationTokenSource();
        var fixture = new Fixture();
        fixture.Audit.AfterIntent = cancellation.Cancel;
        var result = await fixture.Adapter.WriteAsync(fixture.Request(1, 25m), cancellation.Token);
        Assert.AreEqual(DfuiParameterWriteStatus.Rejected, result.Status);
        Assert.AreEqual(0, fixture.Commands.Requests.Count);
        CollectionAssert.AreEqual(new[] { DfuiCommunicationParameterAuditOutcome.Authorized,
            DfuiCommunicationParameterAuditOutcome.Rejected }, fixture.Audit.Outcomes.ToArray());
    }

    /// <summary>
    /// 网关接手后即使最终审计不可用，也不能把可能已经发送的请求改报为未发送。
    /// <para>A terminal audit outage after handoff must not imply that a command was never sent.</para>
    /// </summary>
    /// <param name="failure">接手后模拟异常、取消或成功确认。 / Simulate failure, cancellation or acknowledgement after handoff.</param>
    /// <returns>确认仅尝试一次提交及一次终态审计。 / Check one submission and one terminal audit attempt.</returns>
    [TestMethod]
    [DataRow("exception")]
    [DataRow("cancel")]
    [DataRow("ack")]
    public async Task TerminalAuditFailurePreservesUncertaintyAfterHandoff(string failure)
    {
        using var cancellation = new CancellationTokenSource();
        var fixture = new Fixture();
        fixture.Source.Enqueue(fixture.Readback(2, 25m));
        fixture.Audit.FailTerminal = true;
        fixture.Commands.ThrowOnSubmit = failure == "exception";
        fixture.Commands.ResultFactory = request =>
        {
            if (failure == "cancel")
            {
                cancellation.Cancel();
                cancellation.Token.ThrowIfCancellationRequested();
            }
            return Result(request, CommunicationWriteStage.Acknowledged, CommunicationWriteFailure.None);
        };
        var result = await fixture.Adapter.WriteAsync(fixture.Request(1, 25m), cancellation.Token);
        Assert.AreEqual(DfuiParameterWriteStatus.Indeterminate, result.Status);
        Assert.AreEqual(1, fixture.Commands.Requests.Count);
        Assert.AreEqual(2, fixture.Audit.Outcomes.Count);
        Assert.AreEqual(DfuiCommunicationParameterAuditOutcome.Authorized, fixture.Audit.Outcomes[0]);
        Assert.AreEqual(failure == "ack" ? DfuiCommunicationParameterAuditOutcome.Applied :
            DfuiCommunicationParameterAuditOutcome.Indeterminate, fixture.Audit.Outcomes[1]);
    }

    /// <summary>
    /// 权威版本已变化时，审计故障不能解除编辑器的重新读取要求。
    /// <para>An audit outage cannot remove the need to refresh a stale revision.</para>
    /// </summary>
    /// <returns>确认设备未收到提交，冲突状态仍保留。 / Confirm no submission and a preserved conflict.</returns>
    [TestMethod]
    public async Task AuditFailureCannotDowngradeKnownConflict()
    {
        var fixture = new Fixture(initialRevision: 2);
        fixture.Audit.FailTerminal = true;
        var result = await fixture.Adapter.WriteAsync(fixture.Request(1, 25m), CancellationToken.None);
        Assert.AreEqual(DfuiParameterWriteStatus.Conflict, result.Status);
        Assert.AreEqual(0, fixture.Commands.Requests.Count);
        Assert.AreEqual(DfuiCommunicationParameterAuditOutcome.Conflict, fixture.Audit.Outcomes.Single());
    }

    /// <summary>
    /// 逐点拒绝必须提供有效原因。任一点版本冲突都需重新读取整组参数。
    /// <para>Require valid rejection reasons and refresh all parameters on any revision conflict.</para>
    /// </summary>
    /// <param name="reason">第一个点的拒绝原因。 / Rejection reason of the first point.</param>
    /// <param name="expected">参数编辑器应收到的终态。 / Outcome expected by the editor.</param>
    /// <returns>核实拒绝原因与终态。 / Verify the rejection mapping.</returns>
    [TestMethod]
    [DataRow(CommunicationWriteFailure.RevisionConflict, DfuiParameterWriteStatus.Conflict)]
    [DataRow(CommunicationWriteFailure.None, DfuiParameterWriteStatus.Indeterminate)]
    [DataRow((CommunicationWriteFailure)999, DfuiParameterWriteStatus.Indeterminate)]
    [DataRow(CommunicationWriteFailure.NotReady, DfuiParameterWriteStatus.Rejected)]
    public async Task CheckEveryPreSendReason(CommunicationWriteFailure reason, DfuiParameterWriteStatus expected)
    {
        var fixture = new Fixture(twoPoints: true);
        fixture.Commands.ResultFactory = request => new(request.OperationId, request.Session, CommunicationCommandFailure.AdmissionRejected,
            new Dictionary<string, CommunicationPointWriteProgress>
            {
                ["temperature.raw"] = new(CommunicationWriteStage.RejectedBeforeSend, reason),
                ["enabled.raw"] = new(CommunicationWriteStage.RejectedBeforeSend, CommunicationWriteFailure.PermissionDenied)
            });
        var result = await fixture.Adapter.WriteAsync(fixture.RequestTwo(1, 25m, true), CancellationToken.None);
        Assert.AreEqual(expected, result.Status);
        Assert.AreEqual(1, fixture.Commands.Requests.Count);
        Assert.AreEqual(2, fixture.Audit.Outcomes.Count);
    }

    /// <summary>
    /// 任一点不支持本次写入时，保留操作标识和要求的修订号，禁止降级重试。
    /// <para>Retain the operation and expected revision. Never retry an unsupported write without its condition.</para>
    /// </summary>
    /// <param name="other">同批次另一个点的发送前拒绝原因。 / Pre-send rejection on the other point.</param>
    /// <param name="conflict">同批是否需要先解决版本冲突。 / Whether a revision conflict takes precedence.</param>
    /// <returns>验证操作结果、提交次数和审计记录的任务。 / A task verifying the result, submission count and audit.</returns>
    [TestMethod]
    [DataRow(CommunicationWriteFailure.UnsupportedOperation, false)]
    [DataRow(CommunicationWriteFailure.PermissionDenied, false)]
    [DataRow(CommunicationWriteFailure.RevisionConflict, true)]
    public async Task UnsupportedWriteKeepsItsRevisionAndIsNeverRetried(CommunicationWriteFailure other, bool conflict)
    {
        var fixture = new Fixture(twoPoints: true);
        var write = fixture.RequestTwo(1, 25m, true);
        fixture.Commands.ResultFactory = request => new(request.OperationId, request.Session, CommunicationCommandFailure.AdmissionRejected,
            new Dictionary<string, CommunicationPointWriteProgress>
            {
                ["temperature.raw"] = new(CommunicationWriteStage.RejectedBeforeSend, CommunicationWriteFailure.UnsupportedOperation),
                ["enabled.raw"] = new(CommunicationWriteStage.RejectedBeforeSend, other)
            });

        var result = await fixture.Adapter.WriteAsync(write, CancellationToken.None);

        Assert.AreEqual(conflict ? DfuiParameterWriteStatus.Conflict : DfuiParameterWriteStatus.Rejected, result.Status);
        Assert.AreEqual(conflict ? "The device rejected the source revision."
            : "The requested write is not supported for one or more points. No values were sent.", result.Message);
        Assert.IsNull(result.Snapshot);
        var submitted = fixture.Commands.Requests.Single();
        Assert.AreEqual(write.ExpectedRevision, submitted.ExpectedRevision);
        Assert.AreEqual(write.OperationId, submitted.OperationId);
        Assert.AreEqual(write.Actor, submitted.Actor);
        CollectionAssert.AreEqual(new[] { DfuiCommunicationParameterAuditOutcome.Authorized,
            conflict ? DfuiCommunicationParameterAuditOutcome.Conflict : DfuiCommunicationParameterAuditOutcome.Rejected },
            fixture.Audit.Outcomes.ToArray());
    }

    private static CommunicationCommandResult Result(CommunicationWriteRequest request,
        CommunicationWriteStage stage, CommunicationWriteFailure failure) => new(request.OperationId, request.Session,
            CommunicationCommandFailure.None, request.Changes.Keys.ToDictionary(key => key,
                _ => new CommunicationPointWriteProgress(stage, failure), StringComparer.Ordinal));

    private static DfuiParameterDefinition NumericDefinition() =>
        new("temperature", "Temperature", DfuiParameterKind.Decimal, "°C", -100m, 200m, 0.1m);

    private sealed class Fixture
    {
        private readonly CommunicationSessionId _session = new("device-a", 1, Guid.NewGuid());
        private readonly DfuiCommunicationParameterBinding[] _bindings;

        /// <summary>
        /// 为 Fixture 绑定本次使用的依赖与初始条件（authorized, initialRevision, twoPoints）。
        /// <para>Initializes Fixture with the supplied authorized, initialRevision, twoPoints context.</para>
        /// </summary>
        /// <param name="authorized">传给 Fixture 的 bool 输入。省略时为 <c>true</c>。 / bool input to Fixture. Defaults to <c>true</c>.</param>
        /// <param name="initialRevision">传给 Readback 的 long 输入。省略时为 <c>1</c>。 / long input to Readback. Defaults to <c>1</c>.</param>
        /// <param name="twoPoints">传给 Fixture 的 bool 输入。省略时为 <c>false</c>。 / bool input to Fixture. Defaults to <c>false</c>.</param>
        public Fixture(bool authorized = true, long initialRevision = 1, bool twoPoints = false)
        {
            var bindings = new List<DfuiCommunicationParameterBinding>
            {
                new(NumericDefinition(), "temperature.raw", CommunicationValueKind.Decimal)
            };
            if (twoPoints)
                bindings.Add(new(new DfuiParameterDefinition("enabled", "Enabled", DfuiParameterKind.Boolean),
                    "enabled.raw", CommunicationValueKind.Boolean));
            _bindings = bindings.ToArray();
            Source = new(_bindings, Readback(initialRevision, 20m, false));
            Commands = new();
            Authorization = new(authorized);
            Audit = new();
            Adapter = new(Commands, Source, Authorization, Audit);
        }

        /// <summary>
        /// 记录 Fixture 场景中的 Source，用于核对预期和实际行为。
        /// <para>Captures source for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public FakeReadbackSource Source { get; }
        /// <summary>
        /// 记录 Fixture 场景中的 Commands，用于核对预期和实际行为。
        /// <para>Captures commands for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public FakeCommands Commands { get; }
        /// <summary>
        /// 记录 Fixture 场景中的 Authorization，用于核对预期和实际行为。
        /// <para>Captures authorization for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public FakeAuthorization Authorization { get; }
        /// <summary>
        /// 记录 Fixture 场景中的 Audit，用于核对预期和实际行为。
        /// <para>Captures audit for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public FakeAudit Audit { get; }
        /// <summary>
        /// 记录 Fixture 场景中的 Adapter，用于核对预期和实际行为。
        /// <para>Captures adapter for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public DfuiCommunicationParameterAdapter Adapter { get; }

        /// <summary>
        /// 按点位地址和读写方向构造请求，发送由会话统一控制。
        /// <para>Encodes a point request in the selected direction. The session controls transmission.</para>
        /// </summary>
        /// <param name="revision">传给 Request 的 long 输入。 / long input to Request.</param>
        /// <param name="value">传给 Number 的 decimal 输入。 / decimal input to Number.</param>
        /// <param name="operation">传给 Request 的 Guid? 输入。省略时为 <c>null</c>。 / Guid? input to Request. Defaults to <c>null</c>.</param>
        /// <param name="actor">传给 Request 的 string 输入。省略时为 <c>"engineer"</c>。 / string input to Request. Defaults to <c>"engineer"</c>.</param>
        /// <returns>供调用方继续处理的 DfuiParameterWriteRequest 结果。 / DfuiParameterWriteRequest result for the caller of request.</returns>
        public DfuiParameterWriteRequest Request(long revision, decimal value, Guid? operation = null, string actor = "engineer") =>
            new("device-a", revision, operation ?? Guid.NewGuid(), actor,
                new Dictionary<string, DfuiParameterValue> { ["temperature"] = DfuiParameterValue.Number(value) });

        /// <summary>
        /// 在 Fixture 中核对 Request Two 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the request two scenario in Fixture within the supplied test conditions.</para>
        /// </summary>
        /// <param name="revision">传给 RequestTwo 的 long 输入。 / long input to RequestTwo.</param>
        /// <param name="value">传给 Number 的 decimal 输入。 / decimal input to Number.</param>
        /// <param name="enabled">传给 Boolean 的 bool 输入。 / bool input to Boolean.</param>
        /// <returns>供调用方继续处理的 DfuiParameterWriteRequest 结果。 / DfuiParameterWriteRequest result for the caller of request two.</returns>
        public DfuiParameterWriteRequest RequestTwo(long revision, decimal value, bool enabled) =>
            new("device-a", revision, Guid.NewGuid(), "engineer",
                new Dictionary<string, DfuiParameterValue>
                {
                    ["temperature"] = DfuiParameterValue.Number(value),
                    ["enabled"] = DfuiParameterValue.Boolean(enabled)
                });

        /// <summary>
        /// 在 Fixture 中核对 Remapped Readback 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the remapped readback scenario in Fixture within the supplied test conditions.</para>
        /// </summary>
        /// <param name="revision">传给 RemappedReadback 的 long 输入。 / long input to RemappedReadback.</param>
        /// <param name="value">传给 FromDecimal 的 decimal 输入。 / decimal input to FromDecimal.</param>
        /// <returns>供调用方继续处理的 DfuiCommunicationParameterReadback 结果。 / DfuiCommunicationParameterReadback result for the caller of remapped readback.</returns>
        public DfuiCommunicationParameterReadback RemappedReadback(long revision, decimal value)
        {
            DfuiCommunicationParameterBinding[] bindings =
            [
                new(NumericDefinition(), "temperature.other", CommunicationValueKind.Decimal)
            ];
            CommunicationSample[] samples =
            [
                new(_session, "temperature.other", revision, CommunicationQuality.Good,
                    CommunicationValue.FromDecimal(value), DateTimeOffset.UtcNow)
            ];
            return new(_session, revision, bindings, samples);
        }

        /// <summary>
        /// 在 Fixture 中核对 Readback 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the readback scenario in Fixture within the supplied test conditions.</para>
        /// </summary>
        /// <param name="revision">传给 Readback 的 long 输入。 / long input to Readback.</param>
        /// <param name="value">传给 FromDecimal 的 decimal 输入。 / decimal input to FromDecimal.</param>
        /// <param name="enabled">传给 FromBoolean 的 bool 输入。省略时为 <c>false</c>。 / bool input to FromBoolean. Defaults to <c>false</c>.</param>
        /// <returns>供调用方继续处理的 DfuiCommunicationParameterReadback 结果。 / DfuiCommunicationParameterReadback result for the caller of readback.</returns>
        public DfuiCommunicationParameterReadback Readback(long revision, decimal value, bool enabled = false)
        {
            var samples = new List<CommunicationSample>
            {
                new(_session, "temperature.raw", revision, CommunicationQuality.Good,
                    CommunicationValue.FromDecimal(value), DateTimeOffset.UtcNow)
            };
            if (_bindings.Length == 2)
                samples.Add(new(_session, "enabled.raw", revision, CommunicationQuality.Good,
                    CommunicationValue.FromBoolean(enabled), DateTimeOffset.UtcNow));
            return new(_session, revision, _bindings, samples);
        }
    }

    private sealed class FakeReadbackSource : IDfuiCommunicationParameterReadbackSource
    {
        private readonly Queue<DfuiCommunicationParameterReadback> _values = new();
        private DfuiCommunicationParameterReadback _last;

        /// <summary>
        /// 为 FakeReadbackSource 绑定本次使用的依赖与初始条件（bindings, initial）。
        /// <para>Initializes FakeReadbackSource with the supplied bindings, initial context.</para>
        /// </summary>
        /// <param name="bindings">本次处理使用的 bindings 集合，调用期间保持内容稳定。 / Input sequence for bindings. Keep it stable during the call.</param>
        /// <param name="initial">传给 Enqueue 的 DfuiCommunicationParameterReadback 输入。 / DfuiCommunicationParameterReadback input to Enqueue.</param>
        public FakeReadbackSource(IEnumerable<DfuiCommunicationParameterBinding> bindings,
            DfuiCommunicationParameterReadback initial)
        {
            _ = bindings;
            _last = initial;
            _values.Enqueue(initial);
        }

        /// <summary>
        /// 在 FakeReadbackSource 中核对 Enqueue 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the enqueue scenario in FakeReadbackSource within the supplied test conditions.</para>
        /// </summary>
        /// <param name="value">传给 Enqueue 的 DfuiCommunicationParameterReadback 输入。 / DfuiCommunicationParameterReadback input to Enqueue.</param>
        public void Enqueue(DfuiCommunicationParameterReadback value) => _values.Enqueue(value);

        /// <summary>
        /// 在 FakeReadbackSource 中核对 Read Fenced 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the read fenced scenario in FakeReadbackSource within the supplied test conditions.</para>
        /// </summary>
        /// <param name="deviceId">用于关联配置和会话的设备标识。 / Device key linking configuration and session.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 ReadFencedAsync 的处理结果。 / Await for the result of read fenced.</returns>
        public Task<DfuiCommunicationParameterReadback> ReadFencedAsync(string deviceId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_values.TryDequeue(out var value)) _last = value;
            return Task.FromResult(_last);
        }
    }

    private sealed class FakeCommands : IDfuiCommunicationParameterCommandGateway
    {
        /// <summary>
        /// 记录 FakeCommands 场景中的 Requests，用于核对预期和实际行为。
        /// <para>Captures requests for comparing expected and observed behavior in FakeCommands.</para>
        /// </summary>
        public List<CommunicationWriteRequest> Requests { get; } = [];
        /// <summary>
        /// 由当前实例的 <c>Result(request, CommunicationWriteStage.RejectedBeforeSend, CommunicationWriteFailure.NotReady)</c> 计算，读取时以 FakeCommands 的状态为准。
        /// <para>Derived from <c>Result(request, CommunicationWriteStage.RejectedBeforeSend, CommunicationWriteFailure.NotReady)</c> in the current FakeCommands context.</para>
        /// </summary>
        public Func<CommunicationWriteRequest, CommunicationCommandResult> ResultFactory { get; set; } =
            request => Result(request, CommunicationWriteStage.RejectedBeforeSend, CommunicationWriteFailure.NotReady);
        /// <summary>
        /// 供 FakeCommands 在处理 Throw On Submit 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for throw on submit in FakeCommands. Re-evaluate after a state change.</para>
        /// </summary>
        public bool ThrowOnSubmit { get; set; }

        /// <summary>
        /// 在 FakeCommands 中核对 Submit 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the submit scenario in FakeCommands within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 SubmitAsync 的处理结果。 / Await for the result of submit.</returns>
        /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>ThrowOnSubmit</c>。 / Rejected when a guard holds, including <c>ThrowOnSubmit</c>.</exception>
        public Task<CommunicationCommandResult> SubmitAsync(CommunicationWriteRequest request, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests.Add(request);
            if (ThrowOnSubmit) throw new InvalidOperationException("Controlled gateway failure after ownership transfer.");
            return Task.FromResult(ResultFactory(request));
        }
    }

    private sealed class FakeAuthorization : IDfuiCommunicationParameterWriteAuthorization
    {
        private readonly Queue<bool> _values = new();
        private bool _last;

        /// <summary>
        /// 为 FakeAuthorization 绑定本次使用的依赖与初始条件（authorized）。
        /// <para>Initializes FakeAuthorization with the supplied authorized context.</para>
        /// </summary>
        /// <param name="authorized">传给 Enqueue 的 bool 输入。 / bool input to Enqueue.</param>
        public FakeAuthorization(bool authorized)
        {
            _last = authorized;
            _values.Enqueue(authorized);
        }

        /// <summary>
        /// 在 FakeAuthorization 中核对 Enqueue 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the enqueue scenario in FakeAuthorization within the supplied test conditions.</para>
        /// </summary>
        /// <param name="authorized">传给 Enqueue 的 bool 输入。 / bool input to Enqueue.</param>
        public void Enqueue(bool authorized) => _values.Enqueue(authorized);

        /// <summary>
        /// 在 FakeAuthorization 中核对 Is Authorized 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the is authorized scenario in FakeAuthorization within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 IsAuthorizedAsync 的处理结果。 / Await for the result of is authorized.</returns>
        public Task<bool> IsAuthorizedAsync(DfuiParameterWriteRequest request, CancellationToken cancellationToken = default)
        {
            if (_values.TryDequeue(out var value)) _last = value;
            return Task.FromResult(_last);
        }
    }

    private sealed class FakeAudit : IDfuiCommunicationParameterAuditSink
    {
        internal bool FailTerminal { get; set; }
        internal Action? AfterIntent { get; set; }

        /// <summary>
        /// 记录 FakeAudit 场景中的 Outcomes，用于核对预期和实际行为。
        /// <para>Captures outcomes for comparing expected and observed behavior in FakeAudit.</para>
        /// </summary>
        public List<DfuiCommunicationParameterAuditOutcome> Outcomes { get; } = [];
        /// <summary>
        /// 在 FakeAudit 中核对 Record 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the record scenario in FakeAudit within the supplied test conditions.</para>
        /// </summary>
        /// <param name="record">传给 Add 的 DfuiCommunicationParameterAuditRecord 输入。 / DfuiCommunicationParameterAuditRecord input to Add.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task RecordAsync(DfuiCommunicationParameterAuditRecord record, CancellationToken cancellationToken = default)
        {
            Outcomes.Add(record.Outcome);
            if (record.Outcome == DfuiCommunicationParameterAuditOutcome.Authorized) AfterIntent?.Invoke();
            else if (FailTerminal) throw new IOException("Controlled audit outage.");
            return Task.CompletedTask;
        }
    }
}
