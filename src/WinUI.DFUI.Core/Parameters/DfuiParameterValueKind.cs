// ============================================================================
// 文件名称 / File Name   : DfuiParameterValueKind.cs
// 项目/模块 / Module      : WinUI.DFUI.Parameters
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiParameterContract.cs 拆分 / Extracted from DfuiParameterContract.cs
// 功能说明 / Description : 区分 DfuiParameterContract 中的 Number, Boolean, Choice, Text 等取值，供调用方选择处理分支。
//                          Distinguishes Number, Boolean, Choice, Text in DfuiParameterContract for callers handling each case.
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
/// 限定 ParameterContract 可识别的 DfuiParameterValueKind 分支，调用方须处理不支持的取值。
/// <para>Defines the Dfui Parameter Value Kind cases recognized by ParameterContract. Callers must handle unsupported values.</para>
/// </summary>
public enum DfuiParameterValueKind {
    /// <summary>按数值而非文本处理。 / Interpret the value as numeric data.</summary>
    Number,
    /// <summary>仅表达开或关两种状态。 / Represents one of two discrete states.</summary>
    Boolean,
    /// <summary>仅允许从指定选项中选择。 / Restrict the value to the configured choices.</summary>
    Choice,
    /// <summary>按文本解码，保留空串与缺值的区别。 / Decode text while distinguishing empty content from a missing value.</summary>
    Text }
