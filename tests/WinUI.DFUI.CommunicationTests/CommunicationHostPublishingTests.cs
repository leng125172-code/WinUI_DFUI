using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationHostPublishingTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static CommunicationPublishRequest Request(CommunicationSessionId session, Guid? operation = null)
        => new(session, operation ?? Guid.NewGuid(), "fixture-actor", "events", [42]);

    [TestMethod]
    public async Task PublisherConfigurationRemainsColdUntilExplicitlyEnabled()
    {
        await using (var h = new Harness(new(), publishing: false, connections: false))
        {
            await h.StartHost();
            Assert.AreEqual(CommunicationSupervisorState.Disabled, h.Runtime.GetSnapshot().State);
            Assert.AreEqual(0, h.Probe.Constructions);
            Assert.AreEqual(CommunicationPublishAdmission.PublishingDisabled,
                h.Runtime.TryPublish(Request(h.Session)).Admission);
        }
        await using (var h = new Harness(new(), publishing: false))
        {
            await h.Start();
            Assert.AreEqual(1, h.Probe.Constructions);
            Assert.IsNull(h.Runtime.GetSnapshot().Devices[0].Publishing);
            Assert.AreEqual(CommunicationPublishAdmission.PublishingDisabled,
                h.Runtime.TryPublish(Request(h.Session)).Admission);
            Assert.AreEqual(0, h.Driver.Calls);
        }
    }

    [TestMethod]
    public async Task InvalidPublisherCatalogueAndAggregateCapacityFailBeforeFactoryConstruction()
    {
        foreach (var mode in new[] { "connections", "empty", "unknown", "duplicate", "budget" })
        {
            await using var h = new Harness(new(), connections: mode != "connections", addDefinition: mode != "empty",
                extra: options =>
                {
                    if (mode == "unknown") options.AddPublisher(new("unknown"));
                    if (mode == "duplicate") options.AddPublisher(new("D0"));
                    if (mode == "budget") options.MaximumPublishReservedBytes = 1;
                });
            await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync());
            Assert.AreEqual(0, h.Probe.Constructions);
        }
    }

    [TestMethod]
    public void PublisherConfigurationEnforcesFiniteCountIdentityAndIoKind()
    {
        var options = new CommunicationOptions();
        for (var index = 0; index < 4096; index++) options.AddPublisher(new("D" + index));
        Assert.ThrowsExactly<ArgumentException>(() => options.AddPublisher(new("overflow")));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationPublishDefinition(" D0"));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationPublishDefinition("D\n0"));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationPublishDefinition("\ud800"));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationPublishDefinition("D0", ioKind: (CommunicationIoKind)99));
    }

    [TestMethod]
    public async Task SupervisorPublishesOnlyCurrentReadySessionAndRemembersAcceptedOperation()
    {
        await using var h = new Harness(new());
        Assert.AreEqual(CommunicationPublishAdmission.NotReady, h.Runtime.TryPublish(Request(h.Session)).Admission);
        await h.Start();
        var session = h.Session;
        var old = Request(new(session.DeviceId, session.Generation + 1, Guid.NewGuid()));
        Assert.AreEqual(CommunicationPublishAdmission.WrongSession, h.Runtime.TryPublish(old).Admission);
        var request = Request(session);
        var submission = h.Runtime.TryPublish(request);
        Assert.AreEqual(CommunicationPublishAdmission.Accepted, submission.Admission);
        await h.Driver.Entered.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Budget.GetSnapshot().Active);
        Assert.AreEqual(1, h.Budget.GetSnapshot().SynchronousActive); // Conservative default publisher IO kind.
        h.Driver.Release();
        var result = await submission.Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationPublishStage.ProtocolAcknowledged, result.Stage);
        Assert.AreEqual(CommunicationPublishAdmission.DuplicateOperation,
            h.Runtime.TryPublish(Request(session, request.OperationId)).Admission);
        Assert.AreEqual(1, h.Runtime.GetSnapshot().Devices[0].RememberedPublishedOperations);
        Assert.AreEqual(1L, h.Runtime.GetSnapshot().Devices[0].Publishing!.Completed);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Active);
        var configuration = h.Host.Services.GetRequiredService<CommunicationConfiguration>();
        Assert.IsTrue(configuration.EnablePublishing);
        Assert.AreEqual(67_108_864L, configuration.MaximumPublishReservedBytes);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IDictionary<string, CommunicationPublishDefinition>)configuration.Publishers).Clear());
    }

    [TestMethod]
    public async Task HostStopKeepsScopeLeaseAndIoPermitUntilOriginalPublishReturns()
    {
        await using var h = new Harness(new()); await h.Start();
        var session = h.Session;
        var submission = h.Runtime.TryPublish(Request(session));
        await h.Driver.Entered.WaitAsync(Deadline);
        var stop = h.Host.StopAsync();
        await h.Driver.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
        Assert.IsFalse(stop.IsCompleted);
        Assert.AreEqual(0, h.Probe.ScopeDisposals);
        Assert.AreEqual(1, h.Leases.Count);
        Assert.AreEqual(1, h.Budget.GetSnapshot().Active);
        Assert.AreEqual(0, h.Driver.Lifetime.StopCalls);
        Assert.AreEqual(0, h.Driver.Lifetime.DisposeCalls);
        Assert.AreEqual(CommunicationPublishAdmission.Stopping, h.Runtime.TryPublish(Request(session)).Admission);
        Assert.AreEqual(CommunicationPublishStage.Indeterminate, submission.Ticket.Attempt.GetSnapshot().Stage);
        h.Driver.Release(); await stop.WaitAsync(Deadline);
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
        Assert.AreEqual(0, h.Leases.Count);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Active);
        Assert.AreEqual(1, h.Probe.ScopeDisposals);
        Assert.AreEqual(1, h.Driver.Lifetime.StopCalls);
        Assert.AreEqual(1, h.Driver.Lifetime.DisposeCalls);
        Assert.IsTrue(h.Probe.FactoryDisposedSafely);
    }

    [TestMethod]
    public async Task ExplicitPublisherOptInRejectsSessionWithoutPublisherAndReleasesItsScope()
    {
        await using var h = new Harness(new(), supportsPublisher: false);
        await h.StartHost();
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Ready.WaitAsync(Deadline));
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Completion.WaitAsync(Deadline));
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
        Assert.AreEqual(0, h.Leases.Count);
        Assert.AreEqual(1, h.Probe.ScopeDisposals);
        Assert.IsTrue(h.Runtime.GetSnapshot().Devices[0].LastFaults.Any(f => f.Failure == CommunicationSessionFailure.PublisherNotSupported));
    }

    [TestMethod]
    public async Task RegisterWriteAndPublishShareOneDeviceSerialIoGate()
    {
        await using var h = new Harness(new(), extra: options => options.EnableWrites = true);
        await h.Start(); var session = h.Session;
        var publishRequest = Request(session);
        var publish = h.Runtime.TryPublish(publishRequest);
        await h.Driver.Entered.WaitAsync(Deadline);
        var write = new CommunicationWriteRequest(session, Guid.NewGuid(), "fixture-actor", null,
            [KeyValuePair.Create("P", CommunicationValue.FromInt64(42))]);
        Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation,
            h.Runtime.TryEnqueue(new CommunicationWriteRequest(session, publishRequest.OperationId,
                "fixture-actor", null, [KeyValuePair.Create("P", CommunicationValue.FromInt64(42))])).Admission);
        var command = h.Runtime.TryEnqueue(write);
        Assert.AreEqual(CommunicationCommandAdmission.Accepted, command.Admission);
        Assert.AreEqual(CommunicationPublishAdmission.DuplicateOperation,
            h.Runtime.TryPublish(Request(session, write.OperationId)).Admission);
        Assert.IsFalse(h.Driver.WriteEntered.IsCompleted);
        h.Driver.Release();
        await publish.Ticket.Completion.WaitAsync(Deadline);
        await h.Driver.WriteEntered.WaitAsync(Deadline);
        Assert.IsFalse(h.Driver.ReadWriteOverlap);
        h.Driver.ReleaseWrite();
        await command.Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Active);
    }

    [TestMethod]
    public async Task OneOpenedSessionCanReceiveAndPublishWithIndependentBoundedRoles()
    {
        await using var h = new Harness(new(), extra: options =>
        {
            options.EnableMessages = true;
            options.AddMessageReceiver(new("D0"));
        });
        await h.Start(); var session = h.Session;
        h.Driver.Send(new(session, "events", 0, [7], DateTimeOffset.UnixEpoch));
        var received = await h.Runtime.ReadMessagesAsync(session).WaitAsync(Deadline);
        Assert.AreEqual(1, received.Messages.Count);
        Assert.AreEqual(session, received.Messages[0].Session);
        var publish = h.Runtime.TryPublish(Request(session));
        await h.Driver.Entered.WaitAsync(Deadline);
        h.Driver.Release();
        Assert.AreEqual(CommunicationPublishStage.ProtocolAcknowledged,
            (await publish.Ticket.Completion.WaitAsync(Deadline)).Stage);
        var snapshot = h.Runtime.GetSnapshot().Devices[0];
        Assert.IsNotNull(snapshot.Messages);
        Assert.IsNotNull(snapshot.Publishing);
        Assert.AreEqual(1L, snapshot.Messages.Delivered);
        Assert.AreEqual(1L, snapshot.Publishing.Completed);
    }

    private sealed class Harness : IAsyncDisposable
    {
        private bool _started;
        public Harness(PublisherDriver driver, bool publishing = true, bool connections = true,
            bool addDefinition = true, bool supportsPublisher = true, Action<CommunicationOptions>? extra = null)
        {
            Driver = driver; Probe = new(driver, supportsPublisher);
            var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
            builder.Logging.ClearProviders();
            builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
            builder.Services.AddSingleton(Probe);
            builder.Services.AddScoped<Sentinel>();
            builder.Services.AddDfuiCommunicationSessionFactory<Factory>("fixture:publisher", "Client", "Memory");
            builder.Services.AddDfuiCommunication(options =>
            {
                options.EnableConnections = connections;
                options.EnablePublishing = publishing;
                options.SessionOptions = new(stopGracePeriod: TimeSpan.Zero);
                options.AddDevice(new("D0", "publisher fixture", "fixture:publisher", null,
                    CommunicationResourceIdentity.Named("memory", "publisher-D0")));
                if (addDefinition) options.AddPublisher(new("D0"));
                extra?.Invoke(options);
            });
            Host = builder.Build();
        }
        public IHost Host { get; }
        public Probe Probe { get; }
        public PublisherDriver Driver { get; }
        public CommunicationSupervisor Runtime => Host.Services.GetRequiredService<CommunicationSupervisor>();
        public CommunicationResourceLeases Leases => Host.Services.GetRequiredService<CommunicationResourceLeases>();
        public CommunicationIoBudget Budget => Host.Services.GetRequiredService<CommunicationIoBudget>();
        public CommunicationSessionId Session => Runtime.GetSnapshot().Devices[0].Session;
        public async Task StartHost() { await Host.StartAsync(); _started = true; }
        public async Task Start() { await StartHost(); await Runtime.Ready.WaitAsync(Deadline); }
        public async ValueTask DisposeAsync()
        {
            Driver.Release();
            if (_started || Probe.Constructions != 0)
                try { await Host.StopAsync().WaitAsync(Deadline); } catch (CommunicationSupervisorException) { }
            try { await ((IAsyncDisposable)Host).DisposeAsync().AsTask().WaitAsync(Deadline); }
            catch (CommunicationSupervisorException) { }
        }
    }

    public sealed class Probe(PublisherDriver driver, bool supportsPublisher)
    {
        public PublisherDriver Driver { get; } = driver;
        public bool SupportsPublisher { get; } = supportsPublisher;
        public int Constructions, ScopeDisposals;
        public bool FactoryDisposedSafely = true;
    }
    public sealed class Sentinel(Probe probe) : IDisposable
    { public void Dispose() => Interlocked.Increment(ref probe.ScopeDisposals); }
    public sealed class Factory : ICommunicationSessionFactory, IDisposable
    {
        private readonly Probe _probe;
        public Factory(Probe probe, Sentinel sentinel)
        { _probe = probe; _ = sentinel; Interlocked.Increment(ref probe.Constructions); }
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
            => _probe.SupportsPublisher ? _probe.Driver : _probe.Driver.Lifetime;
        public void Dispose()
        {
            if (_probe.Driver.Lifetime.DisposeCalls != 1) _probe.FactoryDisposedSafely = false;
        }
    }
    public sealed class PublisherDriver : ICommunicationSessionLifetime, ICommunicationMessagePublisher,
        ICommunicationWriteExecutor, ICommunicationMessageReceiver
    {
        private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _writeEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _writeGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly Channel<CommunicationMessageEnvelope> _incoming = Channel.CreateBounded<CommunicationMessageEnvelope>(8);
        private int _calls;
        private int _activePublishes, _activeWrites;
        public ControlledSessionLifetime Lifetime { get; } = new();
        public int Calls => Volatile.Read(ref _calls);
        public Task Entered => _entered.Task;
        public Task WriteEntered => _writeEntered.Task;
        public bool ReadWriteOverlap { get; private set; }
        public Task Stopped => Lifetime.Stopped;
        public void Release() => _gate.TrySetResult();
        public void ReleaseWrite() => _writeGate.TrySetResult();
        public void Send(CommunicationMessageEnvelope message) => Assert.IsTrue(_incoming.Writer.TryWrite(message));
        public Task OpenAsync(CancellationToken token) => Lifetime.OpenAsync(token);
        public void RequestAbort() => Lifetime.RequestAbort();
        public Task StopAsync(CancellationToken token) => Lifetime.StopAsync(token);
        public ValueTask DisposeAsync() => Lifetime.DisposeAsync();
        public async Task PublishAsync(CommunicationPublishAttempt attempt, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _activePublishes);
            Interlocked.Increment(ref _calls); _entered.TrySetResult();
            try
            {
                ReadWriteOverlap |= Volatile.Read(ref _activeWrites) != 0;
                await _gate.Task.ConfigureAwait(false); // Simulate a transport that ignores cancellation.
                attempt.TryAcknowledgeProtocol(attempt.Request.Session);
            }
            finally { Interlocked.Decrement(ref _activePublishes); }
        }
        public async Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken cancellationToken)
        {
            if (!attempt.TryBeginSend(attempt.Request.Session, attempt.Request.Changes.Keys)) return;
            Interlocked.Increment(ref _activeWrites);
            try
            {
                ReadWriteOverlap |= Volatile.Read(ref _activePublishes) != 0;
                _writeEntered.TrySetResult();
                await _writeGate.Task.ConfigureAwait(false);
                foreach (var point in attempt.Request.Changes.Keys)
                    attempt.TryAcknowledge(attempt.Request.Session, point);
            }
            finally { Interlocked.Decrement(ref _activeWrites); }
        }
        public async IAsyncEnumerable<CommunicationMessageEnvelope> ReceiveAsync(CommunicationSessionId session,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (var message in _incoming.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
                yield return message;
        }
    }
}
