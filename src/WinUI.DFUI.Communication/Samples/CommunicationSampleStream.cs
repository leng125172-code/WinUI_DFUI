// ============================================================================
// 文件名称 / File Name   : CommunicationSampleStream.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSampleHub.cs 拆分 / Extracted from CommunicationSampleHub.cs
// 功能说明 / Description : 为 CommunicationSampleHub 提供 GetSnapshot, TrySubscribe, Publish 操作，调用范围由 CommunicationSampleStream 限定。
//                          Provides GetSnapshot, TrySubscribe, Publish operations for CommunicationSampleHub through CommunicationSampleStream.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationSampleHub 的数据边界。
//                          Coordinates data exchanged with CommunicationSampleHub in Communication.
// 关键约束 / Constraints : 订阅方的消费速度不能决定采集循环的进度。
//                          Keep acquisition independent of subscriber processing speed.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 在 CommunicationSampleHub 中隔离 CommunicationSampleStream 的采样结果扇出。
/// <para>Isolates sample distribution for CommunicationSampleStream within CommunicationSampleHub.</para>
/// </summary>
public sealed class CommunicationSampleStream : IAsyncDisposable
{
    private readonly CommunicationSampleHub _hub;
    internal CommunicationSampleStream(CommunicationSampleHub hub, CommunicationSessionId session, Dictionary<string, long> points, long identityBytes)
    { _hub = hub; Current = session; Sequences = points; IdentityBytes = identityBytes; }
    internal CommunicationSessionId Current;
    internal Dictionary<string, long> Sequences;
    internal readonly long IdentityBytes;
    internal readonly HashSet<CommunicationSampleSubscription> Subscribers = [];
    internal bool Completed;
    internal int Reservations;
    internal Task? Retirement;
    /// <summary>
    /// 在调用时取得状态视图，后续状态变化需重新读取。
    /// <para>Captures the state visible at the call. Read again to observe later transitions.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 CommunicationSampleStreamSnapshot 结果。 / CommunicationSampleStreamSnapshot result for the caller of get snapshot.</returns>
    public CommunicationSampleStreamSnapshot GetSnapshot() => _hub.Snapshot(this);
    /// <summary>
    /// 尝试在 CommunicationSampleStream 中执行 Subscribe，调用方须检查返回结果再推进状态。
    /// <para>Attempts to subscribe in CommunicationSampleStream. Check the outcome before advancing state.</para>
    /// </summary>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    /// <returns>供调用方继续处理的 CommunicationSampleSubscriptionRegistration 结果。 / CommunicationSampleSubscriptionRegistration result for the caller of try subscribe.</returns>
    public CommunicationSampleSubscriptionRegistration TrySubscribe(CommunicationSampleSubscriptionOptions? options = null) => _hub.Subscribe(this, options ?? new());
    /// <summary>
    /// 为 CommunicationSampleStream 约定 Publish 的调用边界，依据采样结果扇出的当前状态处理。
    /// <para>Defines the publish operation for sample distribution within CommunicationSampleStream.</para>
    /// </summary>
    /// <param name="batch">传给 Publish 的 CommunicationSampleBatch 输入。不可为空。 / CommunicationSampleBatch input to Publish. Required.</param>
    /// <returns>供调用方继续处理的 CommunicationSamplePublishResult 结果。 / CommunicationSamplePublishResult result for the caller of publish.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationSamplePublishResult Publish(CommunicationSampleBatch batch) { ArgumentNullException.ThrowIfNull(batch); return _hub.Publish(this, batch); }
    /// <summary>
    /// 尝试在 CommunicationSampleStream 中执行 Replace Session，调用方须检查返回结果再推进状态。
    /// <para>Attempts to replace session in CommunicationSampleStream. Check the outcome before advancing state.</para>
    /// </summary>
    /// <param name="session">限定本次操作所属的连接或会话。不可为空。 / Session or connection owning the operation. Required.</param>
    /// <returns>供调用方继续处理的 CommunicationSampleSessionChange 结果。 / CommunicationSampleSessionChange result for the caller of try replace session.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationSampleSessionChange TryReplaceSession(CommunicationSessionId session) { ArgumentNullException.ThrowIfNull(session); return _hub.Replace(this, session); }
    /// <summary>
    /// 为 CommunicationSampleStream 约定 Complete 的调用边界，依据采样结果扇出的当前状态处理。
    /// <para>Defines the complete operation for sample distribution within CommunicationSampleStream.</para>
    /// </summary>
    public void Complete() => _hub.Complete(this);
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public ValueTask DisposeAsync() => new(_hub.Remove(this));
}
