// ============================================================================
// 文件名称 / File Name   : ControlledWriteScenarioTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 ControlledWriteScenario 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for ControlledWriteScenario.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 通过独立用例核对指示灯与点阵。
//                          Checks indicator cells using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 ControlledWriteScenario 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for ControlledWriteScenario.</para>
/// </summary>
[TestClass]
public sealed class ControlledWriteScenarioTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static CommunicationWriteRequest Request(params string[] points) => new(
        new("simulated", 1, Guid.NewGuid()), Guid.NewGuid(), "test-actor", null,
        points.Select(p => KeyValuePair.Create(p, CommunicationValue.FromInt64(42))));

    /// <summary>
    /// 验证 ControlledWriteScenarioTests 的场景 CancelAtBeforeSendGateMakesZeroSimulatedCalls，核对触发条件和可观察结果。
    /// <para>Checks that cancel At Before Send Gate Makes Zero Simulated Calls.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 ControlledWriteScenarioTests 的场景 CancelBetweenFenceAndCallCannotBeReclassifiedAsUnsent，核对触发条件和可观察结果。
    /// <para>Checks that cancel Between Fence And Call Cannot Be Reclassified As Unsent.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 ControlledWriteScenario 场景下核对 <c>trace.SimulatedValues.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Outer Cancellation Does Not Complete An Underlying Call That Has Not Unwound by comparing <c>trace.SimulatedValues.Count</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 ControlledWriteScenario 场景下核对 <c>trace.SimulatedValues.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Protocol Ack Can Exist Without The Requested Value Being Applied by comparing <c>trace.SimulatedValues.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ProtocolAckCanExistWithoutTheRequestedValueBeingApplied()
    {
        var trace = await new ControlledWriteScenario(Request("A"), new Dictionary<string, SimulatedPointWriteBehavior>
        { ["A"] = SimulatedPointWriteBehavior.AcknowledgeWithoutApplying }).RunAsync();
        Assert.AreEqual(CommunicationWriteStage.Acknowledged, trace.Progress["A"].Stage);
        Assert.AreEqual(1, trace.SimulatedSendCount);
        Assert.AreEqual(0, trace.SimulatedValues.Count);
    }

    /// <summary>
    /// 验证 ControlledWriteScenarioTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Disconnect Retains Earlier Ack Unknown Current Point And Unsent Remainder by requiring InvalidOperationException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 ControlledWriteScenarioTests 拒绝不符合约束的输入，预期抛出 NotSupportedException。
    /// <para>Checks that Scenario Copies Its Behavior Script And Keeps Point Rejection Separate by requiring NotSupportedException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 ControlledWriteScenario 场景下核对 <c>b.SimulatedSendCount</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Independent Scenarios Do Not Share Session State Or Counters by comparing <c>b.SimulatedSendCount</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 ControlledWriteScenario 场景下核对 <c>(await first.WaitAsync(Timeout)).SimulatedSendCount</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Concurrent Run Cannot Duplicate ASend While The First Call Is Still In Flight by comparing <c>(await first.WaitAsync(Timeout)).SimulatedSendCount</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 ControlledWriteScenarioTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Scenario Requires AComplete Valid Script And Keeps Its Assembly Independent Of Desktop Or Vendor Sdk by requiring ArgumentException.</para>
    /// </summary>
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
