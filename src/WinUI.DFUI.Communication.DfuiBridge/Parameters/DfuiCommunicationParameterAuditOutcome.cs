// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationParameterAuditOutcome.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationParameterContracts.cs 拆分 / Extracted from DfuiCommunicationParameterContracts.cs
// 功能说明 / Description : 处理 CommunicationParameterContracts 中的参数编辑、校验与提交。
//                          Handles parameter editing, validation and submission in CommunicationParameterContracts.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-10
// 核心职责 / Core Duty   : 在 DfuiBridge 内协调调用方和 CommunicationParameterContracts 的数据边界。
//                          Coordinates data exchanged with CommunicationParameterContracts in DfuiBridge.
// 关键约束 / Constraints : 将编辑草稿与已提交值分开，提交前重新核对约束。
//                          Keep drafts separate from committed values and validate before applying changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.Communication.DfuiBridge;

/// <summary>
/// 处理 CommunicationParameterContracts 中的参数编辑、校验与提交。
/// <para>Handles parameter editing, validation and submission in CommunicationParameterContracts.</para>
/// </summary>
public enum DfuiCommunicationParameterAuditOutcome {
    /// <summary>已满足当前准入条件，后续结果另行确认。 / Admission granted, subsequent outcome tracked separately.</summary>
    Authorized,
    /// <summary>已有变更生效的依据。 / The change is known to have taken effect.</summary>
    Applied,
    /// <summary>原始状态已变化，提交前需要重新核对。 / State changed. Recheck before submission.</summary>
    Conflict,
    /// <summary>准入条件不满足，不继续执行。 / Admission failed. Do not proceed.</summary>
    Rejected,
    /// <summary>结果无法核实，禁止直接推定失败并重发。 / Unresolved outcome. Do not assume failure and retry.</summary>
    Indeterminate }
