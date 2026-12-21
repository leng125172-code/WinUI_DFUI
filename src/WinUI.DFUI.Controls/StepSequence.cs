// ============================================================================
// 文件名称 / File Name   : StepSequence.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialProcessStep.cs 拆分 / Extracted from IndustrialProcessStep.cs
// 功能说明 / Description : 为 IndustrialProcessStep 提供 Capture, ArgumentException, UseVertical 操作，调用范围由 StepSequence 限定。
//                          Provides Capture, ArgumentException, UseVertical operations for IndustrialProcessStep through StepSequence.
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

internal static class StepSequence
{
    internal const int MaximumCount = 128;
    internal static IndustrialProcessStep[] Capture(object? source)
    {
        if (source is null) return [];
        int count; Func<int, IndustrialProcessStep> get;
        if (source is IReadOnlyList<IndustrialProcessStep> readOnly) { count = readOnly.Count; get = index => readOnly[index]; }
        else if (source is IList<IndustrialProcessStep> list) { count = list.Count; get = index => list[index]; }
        else throw new ArgumentException("Use a finite indexed collection of process snapshots.", nameof(source));
        if (count < 0 || count > MaximumCount) throw new ArgumentOutOfRangeException(nameof(source));
        var result = new IndustrialProcessStep[count]; var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < count; i++)
        {
            var step = get(i);
            if (step is null || !ids.Add(step.Id)) throw new ArgumentException("Steps require non-null snapshots with unique IDs.", nameof(source));
            result[i] = step;
        }
        return result;
    }
    internal static (int Waiting, int Running, int Completed, int Fault) Count(IReadOnlyList<IndustrialProcessStep> steps)
    {
        int waiting = 0, running = 0, completed = 0, fault = 0;
        foreach (var step in steps) switch (step.State)
        { case IndustrialStepState.Waiting: waiting++; break; case IndustrialStepState.Running: running++; break; case IndustrialStepState.Completed: completed++; break; case IndustrialStepState.Fault: fault++; break; }
        return (waiting, running, completed, fault);
    }
    internal static bool UseVertical(bool explicitVertical, double width, double breakpoint) => explicitVertical || double.IsFinite(width) && width > 0 && double.IsFinite(breakpoint) && breakpoint >= 0 && width < breakpoint;
}
