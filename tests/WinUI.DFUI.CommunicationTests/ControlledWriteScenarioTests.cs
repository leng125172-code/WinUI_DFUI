using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class ControlledWriteScenarioTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static CommunicationWriteRequest Request(params string[] points) => new(
        new("simulated", 1, Guid.NewGuid()), Guid.NewGuid(), "test-actor", null,
        points.Select(p => KeyValuePair.Create(p, CommunicationValue.FromInt64(42))));

    [TestMethod]
    public async Task CancelAtBeforeSendGateMakesZeroSimulatedCalls()
    {
        var gate = new CommunicationScenarioGate();
        var scenario = new ControlledWriteScenario(Request("A"), new Dictionary<string, SimulatedPointWriteBehavior>
        { ["A"] = SimulatedPointWriteBehavior.ApplyAndAcknowledge }, beforeSend: gate);
        using var cancel = new CancellationTokenSource();
        var run = scenario.RunAsync(cancel.Token);
        await gate.Reached.WaitAsync(Timeout);
        cancel.Cancel();
        var trace = await run.WaitAsync(Timeout);
        Assert.AreEqual(0, trace.SimulatedSendCount);
        Assert.AreEqual(0, trace.SimulatedValues.Count);
        Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, trace.Progress["A"].Stage);
        Assert.AreEqual(CommunicationWriteFailure.Cancelled, trace.Progress["A"].Failure);
    }

    [TestMethod]
    public async Task CancelBetweenFenceAndCallCannotBeReclassifiedAsUnsent()
    {
        var gate = new CommunicationScenarioGate();
        var scenario = new ControlledWriteScenario(Request("A"), new Dictionary<string, SimulatedPointWriteBehavior>
        { ["A"] = SimulatedPointWriteBehavior.ApplyAndAcknowledge }, afterFence: gate);
        using var cancel = new CancellationTokenSource();
        var run = scenario.RunAsync(cancel.Token);
        try
        {
            await gate.Reached.WaitAsync(Timeout);
            cancel.Cancel();
            Assert.IsFalse(run.IsCompleted);
        }
        finally { gate.Release(); }
        var trace = await run.WaitAsync(Timeout);
        Assert.AreEqual(1, trace.SimulatedSendCount);
        Assert.AreEqual(42L, trace.SimulatedValues["A"].ToObject());
        Assert.AreEqual(CommunicationWriteStage.Indeterminate, trace.Progress["A"].Stage);
    }

    [TestMethod]
    public async Task OuterCancellationDoesNotCompleteAnUnderlyingCallThatHasNotUnwound()
    {
        var gate = new CommunicationScenarioGate();
        var scenario = new ControlledWriteScenario(Request("A", "B"), new Dictionary<string, SimulatedPointWriteBehavior>
        { ["A"] = SimulatedPointWriteBehavior.ApplyAndAcknowledge, ["B"] = SimulatedPointWriteBehavior.ApplyAndAcknowledge }, afterSend: gate);
        using var cancel = new CancellationTokenSource();
        var run = scenario.RunAsync(cancel.Token);
        try
        {
            await gate.Reached.WaitAsync(Timeout);
            cancel.Cancel();
            Assert.IsFalse(run.IsCompleted);
        }
        finally { gate.Release(); }
        var trace = await run.WaitAsync(Timeout);
        Assert.AreEqual(1, trace.SimulatedSendCount);
        Assert.AreEqual(CommunicationWriteStage.Indeterminate, trace.Progress["A"].Stage);
        Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, trace.Progress["B"].Stage);
        Assert.AreEqual(1, trace.SimulatedValues.Count);
    }

    [TestMethod]
    public async Task ProtocolAckCanExistWithoutTheRequestedValueBeingApplied()
    {
        var trace = await new ControlledWriteScenario(Request("A"), new Dictionary<string, SimulatedPointWriteBehavior>
        { ["A"] = SimulatedPointWriteBehavior.AcknowledgeWithoutApplying }).RunAsync();
        Assert.AreEqual(CommunicationWriteStage.Acknowledged, trace.Progress["A"].Stage);
        Assert.AreEqual(1, trace.SimulatedSendCount);
        Assert.AreEqual(0, trace.SimulatedValues.Count);
    }

    [TestMethod]
    public async Task DisconnectRetainsEarlierAckUnknownCurrentPointAndUnsentRemainder()
    {
        var scenario = new ControlledWriteScenario(Request("A", "B", "C"), new Dictionary<string, SimulatedPointWriteBehavior>
        { ["A"] = SimulatedPointWriteBehavior.ApplyAndAcknowledge, ["B"] = SimulatedPointWriteBehavior.ApplyThenDisconnect,
          ["C"] = SimulatedPointWriteBehavior.ApplyAndAcknowledge });
        var trace = await scenario.RunAsync();
        Assert.AreEqual(2, trace.SimulatedSendCount);
        Assert.AreEqual(2, trace.SimulatedValues.Count);
        Assert.AreEqual(CommunicationWriteStage.Acknowledged, trace.Progress["A"].Stage);
        Assert.AreEqual(CommunicationWriteStage.Indeterminate, trace.Progress["B"].Stage);
        Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, trace.Progress["C"].Stage);
        Assert.IsFalse(trace.SimulatedValues.ContainsKey("C"));
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () => await scenario.RunAsync());
    }

    [TestMethod]
    public async Task ScenarioCopiesItsBehaviorScriptAndKeepsPointRejectionSeparate()
    {
        var script = new Dictionary<string, SimulatedPointWriteBehavior>
        { ["A"] = SimulatedPointWriteBehavior.RejectBeforeSend, ["B"] = SimulatedPointWriteBehavior.ApplyAndAcknowledge };
        var scenario = new ControlledWriteScenario(Request("A", "B"), script);
        script.Clear();
        var trace = await scenario.RunAsync();
        Assert.AreEqual(1, trace.SimulatedSendCount);
        Assert.AreEqual(CommunicationWriteFailure.PermissionDenied, trace.Progress["A"].Failure);
        Assert.AreEqual(CommunicationWriteStage.Acknowledged, trace.Progress["B"].Stage);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IDictionary<string, CommunicationValue>)trace.SimulatedValues).Clear());
    }

    [TestMethod]
    public async Task IndependentScenariosDoNotShareSessionStateOrCounters()
    {
        var behaviors = new Dictionary<string, SimulatedPointWriteBehavior> { ["A"] = SimulatedPointWriteBehavior.ApplyAndAcknowledge };
        var first = new ControlledWriteScenario(Request("A"), behaviors);
        var second = new ControlledWriteScenario(Request("A"), behaviors);
        using var cancel = new CancellationTokenSource(); cancel.Cancel();
        var a = await first.RunAsync(cancel.Token); var b = await second.RunAsync();
        Assert.AreNotEqual(a.Request.Session, b.Request.Session);
        Assert.AreEqual(0, a.SimulatedSendCount); Assert.AreEqual(1, b.SimulatedSendCount);
    }

    [TestMethod]
    public async Task ConcurrentRunCannotDuplicateASendWhileTheFirstCallIsStillInFlight()
    {
        var gate = new CommunicationScenarioGate();
        var scenario = new ControlledWriteScenario(Request("A"), new Dictionary<string, SimulatedPointWriteBehavior>
        { ["A"] = SimulatedPointWriteBehavior.ApplyAndAcknowledge }, afterSend: gate);
        var first = scenario.RunAsync();
        try
        {
            await gate.Reached.WaitAsync(Timeout);
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () => await scenario.RunAsync());
            Assert.IsFalse(first.IsCompleted);
        }
        finally { gate.Release(); }
        Assert.AreEqual(1, (await first.WaitAsync(Timeout)).SimulatedSendCount);
    }

    [TestMethod]
    public void ScenarioRequiresACompleteValidScriptAndKeepsItsAssemblyIndependentOfDesktopOrVendorSdk()
    {
        Assert.ThrowsExactly<ArgumentException>(() => new ControlledWriteScenario(Request("A"), new Dictionary<string, SimulatedPointWriteBehavior>()));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new ControlledWriteScenario(Request("A"), new Dictionary<string, SimulatedPointWriteBehavior> { ["A"] = (SimulatedPointWriteBehavior)999 }));
        var framework = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        Assert.IsTrue(typeof(ControlledWriteScenario).Assembly.GetReferencedAssemblies().All(name =>
            name.Name == typeof(CommunicationSample).Assembly.GetName().Name || File.Exists(Path.Combine(framework, name.Name + ".dll"))));
    }
}
