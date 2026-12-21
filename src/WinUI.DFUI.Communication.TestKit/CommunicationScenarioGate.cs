// ============================================================================
// 文件名称 / File Name   : CommunicationScenarioGate.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.TestKit
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 ControlledWriteScenario.cs 拆分 / Extracted from ControlledWriteScenario.cs
// 功能说明 / Description : 为 ControlledWriteScenario 提供 Release, WaitAsync 操作，调用范围由 CommunicationScenarioGate 限定。
//                          Provides Release, WaitAsync operations for ControlledWriteScenario through CommunicationScenarioGate.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 TestKit 内协调调用方和 ControlledWriteScenario 的数据边界。
//                          Coordinates data exchanged with ControlledWriteScenario in TestKit.
// 关键约束 / Constraints : 更新显示时保留行列位置和对应状态。
//                          Preserve cell positions and states across updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.TestKit;

/// <summary>
/// 在 ControlledWriteScenario 中隔离 CommunicationScenarioGate 的指示灯与点阵。
/// <para>A manually released test checkpoint. It does not open a port or use a real device.</para>
/// </summary>
public sealed class CommunicationScenarioGate
{
    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// 供等待方观察 CommunicationScenarioGate 的 Reached 时点，避免依赖固定延时。
    /// <para>Lets callers observe the Reached milestone in CommunicationScenarioGate without relying on fixed delays.</para>
    /// </summary>
    public Task Reached => _reached.Task;
    /// <summary>
    /// 在 CommunicationScenarioGate 中核对 Release 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the release scenario in CommunicationScenarioGate within the supplied test conditions.</para>
    /// </summary>
    public void Release() => _release.TrySetResult();

    internal async Task WaitAsync(CancellationToken cancellationToken)
    {
        _reached.TrySetResult();
        await _release.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }
}
