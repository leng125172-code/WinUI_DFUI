// ============================================================================
// 文件名称 / File Name   : SimulatorDeviceSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Simulator
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 SimulatorCatalog.cs 拆分 / Extracted from SimulatorCatalog.cs
// 功能说明 / Description : 处理 SimulatorCatalog 中的模拟设备与采样。
//                          Handles simulated devices and samples in SimulatorCatalog.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Simulator 内协调调用方和 SimulatorCatalog 的数据边界。
//                          Coordinates data exchanged with SimulatorCatalog in Simulator.
// 关键约束 / Constraints : 模拟点位和现场数据分开标识。
//                          Keep simulated points distinct from field measurements.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.Simulator;

/// <summary>
/// 处理 SimulatorCatalog 中的模拟设备与采样。
/// <para>Handles simulated devices and samples in SimulatorCatalog.</para>
/// </summary>
/// <param name="DeviceId">用于关联配置和会话的设备标识。 / Device key linking configuration and session.</param>
/// <param name="ActiveSession">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
/// <param name="OpenCalls">该入口被调用的累计次数，包含未成功完成的尝试。 / Invocation count for this entry point, including unsuccessful attempts.</param>
/// <param name="ReadCalls">该入口被调用的累计次数，包含未成功完成的尝试。 / Invocation count for this entry point, including unsuccessful attempts.</param>
/// <param name="WriteCalls">该入口被调用的累计次数，包含未成功完成的尝试。 / Invocation count for this entry point, including unsuccessful attempts.</param>
/// <param name="SuccessfulReads">已成功返回数据的读取次数。 / Read attempts that returned data successfully.</param>
/// <param name="AppliedWrites">已实际应用到模拟状态的写入次数。 / Writes applied to simulated state.</param>
/// <param name="Revision">用于区分先后两次更新的版本，不能用显示时间替代。 / Revision distinguishing successive updates independently of display time.</param>
/// <param name="StateBytes">当前模拟状态占用的字节额度。 / Byte quota charged to the current simulator state.</param>
public sealed record SimulatorDeviceSnapshot(string DeviceId, CommunicationSessionId? ActiveSession,
    long OpenCalls, long ReadCalls, long WriteCalls, long SuccessfulReads, long AppliedWrites, long Revision, long StateBytes)
{
/// <summary>
/// 供 SimulatorDeviceSnapshot 在处理 Is Simulation 条件时选择分支，状态变化后需重新判断。
/// <para>Branch condition for is simulation in SimulatorDeviceSnapshot. Re-evaluate after a state change.</para>
/// </summary>
public bool IsSimulation => true; }
