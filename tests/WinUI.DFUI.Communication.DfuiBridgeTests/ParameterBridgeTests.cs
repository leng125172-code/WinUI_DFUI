// ============================================================================
// 文件名称 / File Name   : ParameterBridgeTests.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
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
            return Task.CompletedTask;
        }
    }
}
