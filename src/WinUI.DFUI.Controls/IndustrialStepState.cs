// ============================================================================
// 文件名称 / File Name   : IndustrialStepState.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialProcessStep.cs 拆分 / Extracted from IndustrialProcessStep.cs
// 功能说明 / Description : 区分 IndustrialProcessStep 中的 Waiting, Running, Completed, Fault 等取值，供调用方选择处理分支。
//                          Distinguishes Waiting, Running, Completed, Fault in IndustrialProcessStep for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 ProcessStep。
//                          Map view data and interaction results to ProcessStep.
// 关键约束 / Constraints : 区分当前步骤和已完成步骤。
//                          Distinguish the current step from completed ones.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 ProcessStep 的工序步骤与进度。
/// <para>Coordinates process steps for ProcessStep in Controls.</para>
/// </summary>
public enum IndustrialStepState {
    /// <summary>尚在准备或检查，不能提前视为完成。 / Preparation or validation is pending.</summary>
    Waiting,
    /// <summary>执行已开始，释放资源前仍须等待结束。 / Work has started. Await completion before release.</summary>
    Running,
    /// <summary>本阶段执行成功。 / The current stage succeeded.</summary>
    Completed,
    /// <summary>处理未成功，需保留故障信息。 / Processing failed. Preserve failure evidence.</summary>
    Fault }
