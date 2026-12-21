// ============================================================================
// 文件名称 / File Name   : CommunicationSampleStreamAdmission.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSampleHub.cs 拆分 / Extracted from CommunicationSampleHub.cs
// 功能说明 / Description : 区分 CommunicationSampleHub 中的 Created, DuplicateDevice, CapacityFull, Closed 等取值，供调用方选择处理分支。
//                          Distinguishes Created, DuplicateDevice, CapacityFull, Closed in CommunicationSampleHub for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationSampleHub 的数据边界。
//                          Coordinates data exchanged with CommunicationSampleHub in Communication.
// 关键约束 / Constraints : 订阅方的消费速度不能决定采集循环的进度。
//                          Keep acquisition independent of subscriber processing speed.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 限定 CommunicationSampleHub 可识别的 CommunicationSampleStreamAdmission 分支，调用方须处理不支持的取值。
/// <para>Defines the Communication Sample Stream Admission cases recognized by CommunicationSampleHub. Callers must handle unsupported values.</para>
/// </summary>
public enum CommunicationSampleStreamAdmission {
    /// <summary>已完成构造，尚不能据此认定就绪。 / Constructed without a readiness guarantee.</summary>
    Created,
    /// <summary>同一设备标识已登记。 / The device identity is already registered.</summary>
    DuplicateDevice,
    /// <summary>当前容量不足，拒绝本次准入。 / No capacity remains for this admission.</summary>
    CapacityFull,
    /// <summary>已结束本次生命周期。 / The current lifetime has ended.</summary>
    Closed }
