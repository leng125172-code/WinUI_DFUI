// ============================================================================
// 文件名称 / File Name   : ControlledSessionSettings.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.TestKit
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 ControlledSessionLifetime.cs 拆分 / Extracted from ControlledSessionLifetime.cs
// 功能说明 / Description : 处理 ControlledSessionLifetime 中的指示灯与点阵。
//                          Handles indicator cells in ControlledSessionLifetime.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 TestKit 内协调调用方和 ControlledSessionLifetime 的数据边界。
//                          Coordinates data exchanged with ControlledSessionLifetime in TestKit.
// 关键约束 / Constraints : 更新显示时保留行列位置和对应状态。
//                          Preserve cell positions and states across updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Concurrent;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.TestKit;

/// <summary>
/// 处理 ControlledSessionLifetime 中的指示灯与点阵。
/// <para>Handles indicator cells in ControlledSessionLifetime.</para>
/// </summary>
public sealed record ControlledSessionSettings
{
    /// <summary>
    /// 供 ControlledSessionSettings 在处理 Hold Open 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for hold open in ControlledSessionSettings. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HoldOpen { get; init; }
    /// <summary>
    /// 供 ControlledSessionSettings 在处理 Hold Stop 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for hold stop in ControlledSessionSettings. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HoldStop { get; init; }
    /// <summary>
    /// 供 ControlledSessionSettings 在处理 Hold Stopped Signal 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for hold stopped signal in ControlledSessionSettings. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HoldStoppedSignal { get; init; }
    /// <summary>
    /// 供 ControlledSessionSettings 在处理 Hold Abort 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for hold abort in ControlledSessionSettings. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HoldAbort { get; init; }
    /// <summary>
    /// 供 ControlledSessionSettings 在处理 Hold Dispose 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for hold dispose in ControlledSessionSettings. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HoldDispose { get; init; }
    /// <summary>
    /// 供 ControlledSessionSettings 在处理 Honor Open Cancellation 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for honor open cancellation in ControlledSessionSettings. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HonorOpenCancellation { get; init; }
    /// <summary>
    /// 供 ControlledSessionSettings 在处理 Hold Cancellation Callback 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for hold cancellation callback in ControlledSessionSettings. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HoldCancellationCallback { get; init; }
    /// <summary>
    /// 供 ControlledSessionSettings 处理指示灯与点阵时使用的 Faults，按 ControlledSessionFaults 契约传递。
    /// <para>Carries faults as ControlledSessionFaults for indicator cells in ControlledSessionSettings.</para>
    /// </summary>
    public ControlledSessionFaults Faults { get; init; }
}
