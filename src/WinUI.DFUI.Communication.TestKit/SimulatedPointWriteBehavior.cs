// ============================================================================
// 文件名称 / File Name   : SimulatedPointWriteBehavior.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.TestKit
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 ControlledWriteScenario.cs 拆分 / Extracted from ControlledWriteScenario.cs
// 功能说明 / Description : 处理 ControlledWriteScenario 中的指示灯与点阵。
//                          Handles indicator cells in ControlledWriteScenario.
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
/// 处理 ControlledWriteScenario 中的指示灯与点阵。
/// <para>Handles indicator cells in ControlledWriteScenario.</para>
/// </summary>
public enum SimulatedPointWriteBehavior
{
    /// <summary>模拟变更生效后返回应答。 / Apply the simulated change and send an acknowledgement.</summary>
    ApplyAndAcknowledge,
        /// <summary>模拟写入后断线，调用方无法取得回执。 / Disconnect after applying the change but before acknowledgement.</summary>
        ApplyThenDisconnect,
        /// <summary>模拟只返回应答而不改变数据的情形。 / Simulate a reply without applying the change.</summary>
        AcknowledgeWithoutApplying,
        /// <summary>发送前拒绝，未产生外部写入。 / Rejected before any external write.</summary>
        RejectBeforeSend
}
