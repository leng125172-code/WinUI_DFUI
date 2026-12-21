// ============================================================================
// 文件名称 / File Name   : FormSaveState.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Forms
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DeviceFormViewModel.cs 拆分 / Extracted from DeviceFormViewModel.cs
// 功能说明 / Description : 区分 DeviceFormViewModel 中的 Idle, Validating, Saving, Saved 等取值，供调用方选择处理分支。
//                          Distinguishes Idle, Validating, Saving, Saved in DeviceFormViewModel for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DeviceFormViewModel。
//                          Map view data and interaction results to DeviceFormViewModel.
// 关键约束 / Constraints : 草稿不能覆盖尚未确认的业务值。
//                          Keep draft input distinct from accepted values.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Forms;

/// <summary>
/// 在 Forms 中组织 DeviceFormViewModel 的表单输入与校验。
/// <para>Coordinates form input and validation for DeviceFormViewModel in Forms.</para>
/// </summary>
public enum FormSaveState {
    /// <summary>当前没有活动操作。 / No operation is active.</summary>
    Idle,
    /// <summary>尚在准备或检查，不能提前视为完成。 / Preparation or validation is pending.</summary>
    Validating,
    /// <summary>已开始保存，持久化尚未确认。 / Persistence is pending.</summary>
    Saving,
    /// <summary>保存操作已完成。 / The save operation finished.</summary>
    Saved,
    /// <summary>处理未成功，需保留故障信息。 / Processing failed. Preserve failure evidence.</summary>
    Error,
    /// <summary>处理被取消，不撤销已经发生的外部影响。 / Cancellation does not undo prior external effects.</summary>
    Canceled }
