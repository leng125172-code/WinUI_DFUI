// ============================================================================
// 文件名称 / File Name   : CommunicationDeviceRequirement.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationDevicePolicy.cs 拆分 / Extracted from CommunicationDevicePolicy.cs
// 功能说明 / Description : 处理 CommunicationDevicePolicy 中的设备连接策略。
//                          Handles device connection policies in CommunicationDevicePolicy.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationDevicePolicy 的数据边界。
//                          Coordinates data exchanged with CommunicationDevicePolicy in Communication.
// 关键约束 / Constraints : 策略按设备匹配，不能沿用其他连接的失败状态。
//                          Apply policy per device without carrying failure state across unrelated connections.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationDevicePolicy 中的设备连接策略。
/// <para>Handles device connection policies in CommunicationDevicePolicy.</para>
/// </summary>
public enum CommunicationDeviceRequirement {
    /// <summary>启动策略要求此项成功。 / Startup requires this item to succeed.</summary>
    Required,
    /// <summary>按可选项处理，不自动提升为必需依赖。 / Optional dependency without an implicit startup requirement.</summary>
    Optional }
