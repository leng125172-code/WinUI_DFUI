// ============================================================================
// 文件名称 / File Name   : ControlledSessionFaults.cs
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
[Flags]
public enum ControlledSessionFaults {
    /// <summary>未指定额外状态或原因。 / No additional state or reason is specified.</summary>
    None = 0,
    /// <summary>建立模拟会话时的操作。 / Operation during simulated connection startup.</summary>
    Open = 1,
    /// <summary>在停止调用中模拟故障。 / Inject a failure during the stop call.</summary>
    Stop = 2,
    /// <summary>正在请求中断，仍要等待实际退出。 / Interruption requested. Termination is pending.</summary>
    Abort = 4,
    /// <summary>在释放资源时模拟故障。 / Inject a failure during disposal.</summary>
    Dispose = 8,
    /// <summary>测试停止完成信号的失败处理。 / Exercise failure of the shutdown completion signal.</summary>
    StoppedSignal = 16,
    /// <summary>在取消回调中模拟故障。 / Inject a failure in the cancellation callback.</summary>
    CancellationCallback = 32 }
