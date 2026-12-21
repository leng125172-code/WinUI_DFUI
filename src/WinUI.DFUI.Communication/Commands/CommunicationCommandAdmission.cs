// ============================================================================
// 文件名称 / File Name   : CommunicationCommandAdmission.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationCommandQueue.cs 拆分 / Extracted from CommunicationCommandQueue.cs
// 功能说明 / Description : 区分 CommunicationCommandQueue 中的 Accepted, QueueFull, Stopping, WrongSession 等取值，供调用方选择处理分支。
//                          Distinguishes Accepted, QueueFull, Stopping, WrongSession in CommunicationCommandQueue for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationCommandQueue 的数据边界。
//                          Coordinates data exchanged with CommunicationCommandQueue in Communication.
// 关键约束 / Constraints : 提交成功不代表设备已执行，发送后须保留结果证据。
//                          Submission does not establish device execution. Preserve the observed outcome.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 限定 CommunicationCommandQueue 可识别的 CommunicationCommandAdmission 分支，调用方须处理不支持的取值。
/// <para>Defines the Communication Command Admission cases recognized by CommunicationCommandQueue. Callers must handle unsupported values.</para>
/// </summary>
public enum CommunicationCommandAdmission {
    /// <summary>已满足当前准入条件，后续结果另行确认。 / Admission granted, subsequent outcome tracked separately.</summary>
    Accepted,
    /// <summary>当前容量不足，拒绝本次准入。 / No capacity remains for this admission.</summary>
    QueueFull,
    /// <summary>正在结束已有工作，不应接纳新请求。 / Outstanding work is draining. Avoid new admissions.</summary>
    Stopping,
    /// <summary>连接代次不符，禁止沿用旧请求。 / The request belongs to another session generation.</summary>
    WrongSession,
    /// <summary>操作标识已登记，禁止重复下发。 / The operation ID is already registered.</summary>
    DuplicateOperation,
    /// <summary>无法再保存去重记录，拒绝新操作。 / Reject new operations when no deduplication slot remains.</summary>
    DeduplicationCapacityReached,
    /// <summary>处理被取消，不撤销已经发生的外部影响。 / Cancellation does not undo prior external effects.</summary>
    Cancelled,
    /// <summary>Writes 未启用，不能发起该操作。 / Writes is disabled. Do not start this operation.</summary>
    WritesDisabled,
    /// <summary>尚在准备或检查，不能提前视为完成。 / Preparation or validation is pending.</summary>
    NotReady,
    /// <summary>当前配置不支持此操作。 / is not supported in this configuration.</summary>
    NotSupported,
    /// <summary>Host Capacity 容量已用尽，等待释放后再提交。 / Host Capacity is full. Wait for capacity.</summary>
    HostCapacityFull }
