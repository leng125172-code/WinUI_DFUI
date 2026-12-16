using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

[TestClass]
public sealed class ParameterBridgeTests
{
    [TestMethod]
    public async Task UnauthorizedWriteIsAuditedAndNeverSubmitted()
    {
        var fixture = new Fixture(authorized: false);
        var result = await fixture.Adapter.WriteAsync(fixture.Request(1, 25m), CancellationToken.None);

        Assert.AreEqual(DfuiParameterWriteStatus.Rejected, result.Status);
        Assert.AreEqual(0, fixture.Commands.Requests.Count);
        CollectionAssert.AreEqual(new[] { DfuiCommunicationParameterAuditOutcome.Rejected }, fixture.Audit.Outcomes.ToArray());
    }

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

    [TestMethod]
    public async Task StaleExpectedRevisionConflictsBeforeAdmission()
    {
        var fixture = new Fixture(initialRevision: 2);
        var result = await fixture.Adapter.WriteAsync(fixture.Request(1, 25m), CancellationToken.None);

        Assert.AreEqual(DfuiParameterWriteStatus.Conflict, result.Status);
        Assert.AreEqual(0, fixture.Commands.Requests.Count);
    }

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

    [TestMethod]
    public async Task RemappedPointCannotConfirmAcknowledgedWrite()
    {
        var fixture = new Fixture();
        fixture.Source.Enqueue(fixture.RemappedReadback(2, 25m));
        fixture.Commands.ResultFactory = request => Result(request, CommunicationWriteStage.Acknowledged, CommunicationWriteFailure.None);

        var result = await fixture.Adapter.WriteAsync(fixture.Request(1, 25m), CancellationToken.None);

        Assert.AreEqual(DfuiParameterWriteStatus.Indeterminate, result.Status);
    }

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

        public FakeReadbackSource Source { get; }
        public FakeCommands Commands { get; }
        public FakeAuthorization Authorization { get; }
        public FakeAudit Audit { get; }
        public DfuiCommunicationParameterAdapter Adapter { get; }

        public DfuiParameterWriteRequest Request(long revision, decimal value, Guid? operation = null, string actor = "engineer") =>
            new("device-a", revision, operation ?? Guid.NewGuid(), actor,
                new Dictionary<string, DfuiParameterValue> { ["temperature"] = DfuiParameterValue.Number(value) });

        public DfuiParameterWriteRequest RequestTwo(long revision, decimal value, bool enabled) =>
            new("device-a", revision, Guid.NewGuid(), "engineer",
                new Dictionary<string, DfuiParameterValue>
                {
                    ["temperature"] = DfuiParameterValue.Number(value),
                    ["enabled"] = DfuiParameterValue.Boolean(enabled)
                });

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

        public FakeReadbackSource(IEnumerable<DfuiCommunicationParameterBinding> bindings,
            DfuiCommunicationParameterReadback initial)
        {
            _ = bindings;
            _last = initial;
            _values.Enqueue(initial);
        }

        public void Enqueue(DfuiCommunicationParameterReadback value) => _values.Enqueue(value);

        public Task<DfuiCommunicationParameterReadback> ReadFencedAsync(string deviceId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_values.TryDequeue(out var value)) _last = value;
            return Task.FromResult(_last);
        }
    }

    private sealed class FakeCommands : IDfuiCommunicationParameterCommandGateway
    {
        public List<CommunicationWriteRequest> Requests { get; } = [];
        public Func<CommunicationWriteRequest, CommunicationCommandResult> ResultFactory { get; set; } =
            request => Result(request, CommunicationWriteStage.RejectedBeforeSend, CommunicationWriteFailure.NotReady);
        public bool ThrowOnSubmit { get; set; }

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

        public FakeAuthorization(bool authorized)
        {
            _last = authorized;
            _values.Enqueue(authorized);
        }

        public void Enqueue(bool authorized) => _values.Enqueue(authorized);

        public Task<bool> IsAuthorizedAsync(DfuiParameterWriteRequest request, CancellationToken cancellationToken = default)
        {
            if (_values.TryDequeue(out var value)) _last = value;
            return Task.FromResult(_last);
        }
    }

    private sealed class FakeAudit : IDfuiCommunicationParameterAuditSink
    {
        public List<DfuiCommunicationParameterAuditOutcome> Outcomes { get; } = [];
        public Task RecordAsync(DfuiCommunicationParameterAuditRecord record, CancellationToken cancellationToken = default)
        {
            Outcomes.Add(record.Outcome);
            return Task.CompletedTask;
        }
    }
}
