// ============================================================================
// 文件名称 / File Name   : SimulatorSessionSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Simulator
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 SimulatorSession.cs 拆分 / Extracted from SimulatorSession.cs
// 功能说明 / Description : 处理 SimulatorSession 中的模拟设备与采样。
//                          Handles simulated devices and samples in SimulatorSession.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Simulator 内协调调用方和 SimulatorSession 的数据边界。
//                          Coordinates data exchanged with SimulatorSession in Simulator.
// 关键约束 / Constraints : 模拟点位和现场数据分开标识。
//                          Keep simulated points distinct from field measurements.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.Simulator;

/// <summary>
/// 处理 SimulatorSession 中的模拟设备与采样。
/// <para>Handles simulated devices and samples in SimulatorSession.</para>
/// </summary>
/// <param name="Online">本次调用的 Online 输入，按 bool 约定处理。 / bool input for online in this operation.</param>
/// <param name="Stopping">已发出停止请求，后台工作可能仍在退出。 / A stop was requested. Background work may still be draining.</param>
/// <param name="Disposed">资源清理后的终止标志，后续调用不得复用已释放实例。 / Terminal disposal flag guarding against reuse of released resources.</param>
/// <param name="ActiveOperation">本次调用的 ActiveOperation 输入，按 bool 约定处理。 / bool input for active operation in this operation.</param>
/// <param name="AbortRequests">请求中止的累计次数，实际退出需查完成状态。 / Abort requests issued independently of final termination.</param>
public sealed record SimulatorSessionSnapshot(bool Online, bool Stopping, bool Disposed, bool ActiveOperation, int AbortRequests)
{
/// <summary>
/// 供 SimulatorSessionSnapshot 在处理 Is Simulation 条件时选择分支，状态变化后需重新判断。
/// <para>Branch condition for is simulation in SimulatorSessionSnapshot. Re-evaluate after a state change.</para>
/// </summary>
public bool IsSimulation => true; }
