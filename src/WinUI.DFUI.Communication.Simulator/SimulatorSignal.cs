// ============================================================================
// 文件名称 / File Name   : SimulatorSignal.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Simulator
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 SimulatorDefinition.cs 拆分 / Extracted from SimulatorDefinition.cs
// 功能说明 / Description : 区分 SimulatorDefinition 中的 Constant, Counter, Toggle 等取值，供调用方选择处理分支。
//                          Distinguishes Constant, Counter, Toggle in SimulatorDefinition for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Simulator 内协调调用方和 SimulatorDefinition 的数据边界。
//                          Coordinates data exchanged with SimulatorDefinition in Simulator.
// 关键约束 / Constraints : 模拟点位和现场数据分开标识。
//                          Keep simulated points distinct from field measurements.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.Simulator;

/// <summary>
/// 限定 SimulatorDefinition 可识别的 SimulatorSignal 分支，调用方须处理不支持的取值。
/// <para>Defines the Simulator Signal cases recognized by SimulatorDefinition. Callers must handle unsupported values.</para>
/// </summary>
public enum SimulatorSignal {
    /// <summary>每次采集返回指定固定值。 / Return the configured constant for each acquisition.</summary>
    Constant,
    /// <summary>按采样顺序递增的模拟值。 / Simulated counter advancing with samples.</summary>
    Counter,
    /// <summary>在两种状态间切换。 / Alternate between two states.</summary>
    Toggle }
