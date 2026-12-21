// ============================================================================
// 文件名称 / File Name   : DfuiParameterWriteStatus.cs
// 项目/模块 / Module      : WinUI.DFUI.Parameters
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiParameterContract.cs 拆分 / Extracted from DfuiParameterContract.cs
// 功能说明 / Description : 区分 DfuiParameterContract 中的 Applied, Conflict, Rejected, Indeterminate 等取值，供调用方选择处理分支。
//                          Distinguishes Applied, Conflict, Rejected, Indeterminate in DfuiParameterContract for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Parameters 内协调调用方和 ParameterContract 的数据边界。
//                          Coordinates data exchanged with ParameterContract in Parameters.
// 关键约束 / Constraints : 将编辑草稿与已提交值分开，提交前重新核对约束。
//                          Keep drafts separate from committed values and validate before applying changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using Microsoft.UI.Xaml.Data;

namespace WinUI.DFUI.Parameters;

/// <summary>
/// 限定 ParameterContract 可识别的 DfuiParameterWriteStatus 分支，调用方须处理不支持的取值。
/// <para>Defines the Dfui Parameter Write Status cases recognized by ParameterContract. Callers must handle unsupported values.</para>
/// </summary>
public enum DfuiParameterWriteStatus {
    /// <summary>已有变更生效的依据。 / The change is known to have taken effect.</summary>
    Applied,
    /// <summary>原始状态已变化，提交前需要重新核对。 / State changed. Recheck before submission.</summary>
    Conflict,
    /// <summary>准入条件不满足，不继续执行。 / Admission failed. Do not proceed.</summary>
    Rejected,
    /// <summary>结果无法核实，禁止直接推定失败并重发。 / Unresolved outcome. Do not assume failure and retry.</summary>
    Indeterminate }
