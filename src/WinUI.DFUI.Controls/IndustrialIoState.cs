// ============================================================================
// 文件名称 / File Name   : IndustrialIoState.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialIoPoint.cs 拆分 / Extracted from IndustrialIoPoint.cs
// 功能说明 / Description : 区分 IndustrialIoPoint 中的 Normal, Warning, Fault, Offline 等取值，供调用方选择处理分支。
//                          Distinguishes Normal, Warning, Fault, Offline in IndustrialIoPoint for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 IoPoint。
//                          Map view data and interaction results to IoPoint.
// 关键约束 / Constraints : 显示状态和设备写入权限分别判断。
//                          Keep display state independent of device write permission.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.ComponentModel;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 IoPoint 的输入输出点状态。
/// <para>Coordinates I/O point status for IoPoint in Controls.</para>
/// </summary>
public enum IndustrialIoState {
    /// <summary>按正常状态呈现。 / Normal operating indication.</summary>
    Normal,
    /// <summary>提示操作员核查当前状态。 / Indicates a condition requiring attention.</summary>
    Warning,
    /// <summary>处理未成功，需保留故障信息。 / Processing failed. Preserve failure evidence.</summary>
    Fault,
    /// <summary>当前连接不可用，旧读数不能作为在线依据。 / Offline. Prior readings do not establish connectivity.</summary>
    Offline,
    /// <summary>瞬时脉冲显示，不代表持续导通。 / Momentary pulse rather than a steady on state.</summary>
    Pulse }
