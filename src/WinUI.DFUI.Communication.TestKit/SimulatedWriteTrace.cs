// ============================================================================
// 文件名称 / File Name   : SimulatedWriteTrace.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.TestKit
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 ControlledWriteScenario.cs 拆分 / Extracted from ControlledWriteScenario.cs
// 功能说明 / Description : 将 Request, Progress, SimulatedSendCount, SimulatedValues 等关联数据传给 ControlledWriteScenario，保持同一份上下文。
//                          Groups Request, Progress, SimulatedSendCount, SimulatedValues in a single SimulatedWriteTrace context for ControlledWriteScenario.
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
/// 在 ControlledWriteScenario 中隔离 SimulatedWriteTrace 的指示灯与点阵。
/// <para>Test evidence only: simulated values are not authoritative device readback.</para>
/// </summary>
public sealed class SimulatedWriteTrace
{
    internal SimulatedWriteTrace(CommunicationWriteAttempt attempt, int sends,
        Dictionary<string, CommunicationValue> values)
    {
        Request = attempt.Request;
        Progress = attempt.GetSnapshot();
        SimulatedSendCount = sends;
        SimulatedValues = new ReadOnlyDictionary<string, CommunicationValue>(values);
    }

    /// <summary>
    /// 供 SimulatedWriteTrace 处理指示灯与点阵时使用的 Request，按 CommunicationWriteRequest 契约传递。
    /// <para>Carries request as CommunicationWriteRequest for indicator cells in SimulatedWriteTrace.</para>
    /// </summary>
    public CommunicationWriteRequest Request { get; }
    /// <summary>
    /// 当前执行进度，完成状态以最终结果为准。
    /// <para>Execution progress independent of the final outcome.</para>
    /// </summary>
    public IReadOnlyDictionary<string, CommunicationPointWriteProgress> Progress { get; }
    /// <summary>
    /// 供 SimulatedWriteTrace 核对 Simulated Send Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed simulated send count in SimulatedWriteTrace. Read again after concurrent updates.</para>
    /// </summary>
    public int SimulatedSendCount { get; }
    /// <summary>
    /// 供 SimulatedWriteTrace 处理指示灯与点阵时使用的 SimulatedValues，按 IReadOnlyDictionary&lt;string, CommunicationValue&gt; 契约传递。
    /// <para>Carries simulated values as IReadOnlyDictionary&lt;string, CommunicationValue&gt; for indicator cells in SimulatedWriteTrace.</para>
    /// </summary>
    public IReadOnlyDictionary<string, CommunicationValue> SimulatedValues { get; }
}
