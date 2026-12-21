// ============================================================================
// 文件名称 / File Name   : ControlledWriteSessionSettings.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.TestKit
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 ControlledWriteSession.cs 拆分 / Extracted from ControlledWriteSession.cs
// 功能说明 / Description : 处理 ControlledWriteSession 中的指示灯与点阵。
//                          Handles indicator cells in ControlledWriteSession.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 TestKit 内协调调用方和 ControlledWriteSession 的数据边界。
//                          Coordinates data exchanged with ControlledWriteSession in TestKit.
// 关键约束 / Constraints : 更新显示时保留行列位置和对应状态。
//                          Preserve cell positions and states across updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Concurrent;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.TestKit;

/// <summary>
/// 处理 ControlledWriteSession 中的指示灯与点阵。
/// <para>Handles indicator cells in ControlledWriteSession.</para>
/// </summary>
public sealed record ControlledWriteSessionSettings
{
    /// <summary>
    /// 供 ControlledWriteSessionSettings 处理指示灯与点阵时使用的 Lifetime，按 ControlledSessionSettings? 契约传递。
    /// <para>Carries lifetime as ControlledSessionSettings? for indicator cells in ControlledWriteSessionSettings.</para>
    /// </summary>
    public ControlledSessionSettings? Lifetime { get; init; }
    /// <summary>
    /// 供 ControlledWriteSessionSettings 在处理 Hold Write 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for hold write in ControlledWriteSessionSettings. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HoldWrite { get; init; }
    /// <summary>
    /// 供 ControlledWriteSessionSettings 在处理 Hold Write Cancellation Callback 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for hold write cancellation callback in ControlledWriteSessionSettings. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HoldWriteCancellationCallback { get; init; }
    /// <summary>
    /// 供 ControlledWriteSessionSettings 在处理 Release Write On Abort 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for release write on abort in ControlledWriteSessionSettings. Re-evaluate after a state change.</para>
    /// </summary>
    public bool ReleaseWriteOnAbort { get; init; }
    /// <summary>
    /// 供 ControlledWriteSessionSettings 在处理 Release Callback On Abort 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for release callback on abort in ControlledWriteSessionSettings. Re-evaluate after a state change.</para>
    /// </summary>
    public bool ReleaseCallbackOnAbort { get; init; }
    /// <summary>
    /// 供 ControlledWriteSessionSettings 在处理 Fail Write 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for fail write in ControlledWriteSessionSettings. Re-evaluate after a state change.</para>
    /// </summary>
    public bool FailWrite { get; init; }
    /// <summary>
    /// 供 ControlledWriteSessionSettings 在处理 Fail Write Cancellation Callback 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for fail write cancellation callback in ControlledWriteSessionSettings. Re-evaluate after a state change.</para>
    /// </summary>
    public bool FailWriteCancellationCallback { get; init; }
}
