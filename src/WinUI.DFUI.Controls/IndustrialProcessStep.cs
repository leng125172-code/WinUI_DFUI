// ============================================================================
// 文件名称 / File Name   : IndustrialProcessStep.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 ProcessStep 的工序步骤与进度。
//                          Coordinates process steps for ProcessStep in Controls.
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
/// <para>An immutable presentation snapshot. Creating or changing snapshots does not execute a process action.</para>
/// </summary>
[Microsoft.UI.Xaml.Data.Bindable]
public sealed class IndustrialProcessStep
{
    /// <summary>
    /// 为 IndustrialProcessStep 绑定本次使用的依赖与初始条件（id, label, state, description）。
    /// <para>Initializes IndustrialProcessStep with the supplied id, label, state, description context.</para>
    /// </summary>
    /// <param name="id">用于初始化 Id 的 string 值。不可为空。 / string value used to initialize Id. Required.</param>
    /// <param name="label">用于初始化 Label 的 string 值。不可为空。 / string value used to initialize Label. Required.</param>
    /// <param name="state">用于初始化 State 的 IndustrialStepState 值。省略时为 <c>IndustrialStepState.Waiting</c>。 / IndustrialStepState value used to initialize State. Defaults to <c>IndustrialStepState.Waiting</c>.</param>
    /// <param name="description">用于初始化 Description 的 string 值。省略时为 <c>""</c>。 / string value used to initialize Description. Defaults to <c>""</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>id.Length &gt; 128</c>, <c>label.Length &gt; 512</c>, <c>description?.Length &gt; 1024</c>。 / Rejected when a guard holds, including <c>id.Length &gt; 128</c>, <c>label.Length &gt; 512</c>, <c>description?.Length &gt; 1024</c>.</exception>
    public IndustrialProcessStep(string id, string label, IndustrialStepState state = IndustrialStepState.Waiting, string description = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id); ArgumentException.ThrowIfNullOrWhiteSpace(label);
        if (id.Length > 128) throw new ArgumentOutOfRangeException(nameof(id));
        if (label.Length > 512) throw new ArgumentOutOfRangeException(nameof(label));
        if (description?.Length > 1024) throw new ArgumentOutOfRangeException(nameof(description));
        ValidateState(state);
        Id = id; Label = label; State = state; Description = description ?? "";
    }
    /// <summary>
    /// 在所属集合内关联记录的标识，避免用界面文本匹配。
    /// <para>Identity for correlating records within the owning collection.</para>
    /// </summary>
    public string Id { get; }
    /// <summary>
    /// 供 IndustrialProcessStep 呈现 Label，不作为持久化标识。
    /// <para>Presentation text for IndustrialProcessStep label. Do not use it as a persisted key.</para>
    /// </summary>
    public string Label { get; }
    /// <summary>
    /// 补充当前项目的上下文，供界面展示。
    /// <para>Additional context for the displayed item.</para>
    /// </summary>
    public string Description { get; }
    /// <summary>
    /// 当前生命周期或显示阶段，使用前核对是否发生转换。
    /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
    /// </summary>
    public IndustrialStepState State { get; }
    /// <summary>
    /// IndustrialProcessStep 处理 With State 时使用 ValidateState，结果受本次调用上下文约束。
    /// <para>Uses ValidateState in the IndustrialProcessStep path for with state.</para>
    /// </summary>
    /// <param name="state">传给 ValidateState 的 IndustrialStepState 输入。 / IndustrialStepState input to ValidateState.</param>
    /// <returns>供调用方继续处理的 IndustrialProcessStep 结果。 / IndustrialProcessStep result for the caller of with state.</returns>
    public IndustrialProcessStep WithState(IndustrialStepState state)
    { ValidateState(state); return state == State ? this : new(Id, Label, state, Description); }
    private static void ValidateState(IndustrialStepState state)
    { if (state is < IndustrialStepState.Waiting or > IndustrialStepState.Fault) throw new ArgumentOutOfRangeException(nameof(state)); }
}
