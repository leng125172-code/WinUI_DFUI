// ============================================================================
// 文件名称 / File Name   : DfuiParameterEditState.cs
// 项目/模块 / Module      : WinUI.DFUI.Parameters
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiParameterEditSession.cs 拆分 / Extracted from DfuiParameterEditSession.cs
// 功能说明 / Description : 处理 ParameterEditSession 中的参数编辑、校验与提交。
//                          Handles parameter editing, validation and submission in ParameterEditSession.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Parameters 内协调调用方和 ParameterEditSession 的数据边界。
//                          Coordinates data exchanged with ParameterEditSession in Parameters.
// 关键约束 / Constraints : 将编辑草稿与已提交值分开，提交前重新核对约束。
//                          Keep drafts separate from committed values and validate before applying changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XamlBindable = Microsoft.UI.Xaml.Data.BindableAttribute;

namespace WinUI.DFUI.Parameters;

/// <summary>
/// 处理 ParameterEditSession 中的参数编辑、校验与提交。
/// <para>Handles parameter editing, validation and submission in ParameterEditSession.</para>
/// </summary>
public enum DfuiParameterEditState {
    /// <summary>当前没有活动操作。 / No operation is active.</summary>
    Idle,
    /// <summary>正在读取源值，等待本次读取完成。 / Source read in progress. Wait for completion.</summary>
    Reading,
    /// <summary>已开始保存，持久化尚未确认。 / Persistence is pending.</summary>
    Saving,
    /// <summary>已有变更生效的依据。 / The change is known to have taken effect.</summary>
    Applied,
    /// <summary>处理未成功，需保留故障信息。 / Processing failed. Preserve failure evidence.</summary>
    Error,
    /// <summary>原始状态已变化，提交前需要重新核对。 / State changed. Recheck before submission.</summary>
    Conflict,
    /// <summary>当前信息不足以确认最终结果。 / Available evidence cannot establish the final outcome.</summary>
    Unconfirmed }
