// ============================================================================
// 文件名称 / File Name   : CommunicationConfigurationState.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationConfiguration.cs 拆分 / Extracted from CommunicationConfiguration.cs
// 功能说明 / Description : 为 CommunicationConfiguration 提供 PublishOnce, InvalidOperationException 操作，调用范围由 CommunicationConfigurationState 限定。
//                          Provides PublishOnce, InvalidOperationException operations for CommunicationConfiguration through CommunicationConfigurationState.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationConfiguration 的数据边界。
//                          Coordinates data exchanged with CommunicationConfiguration in Communication.
// 关键约束 / Constraints : 验证配置后再交给使用方，避免暴露半更新的值。
//                          Validate before publication so consumers never see partial updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

internal sealed class CommunicationConfigurationState
{
    private CommunicationConfiguration? _snapshot;
    /// <summary>
    /// CommunicationConfigurationState 处理 Publish Once 时使用 CompareExchange，结果受本次调用上下文约束。
    /// <para>Uses CompareExchange in the CommunicationConfigurationState path for publish once.</para>
    /// </summary>
    /// <param name="snapshot">传给 CompareExchange 的 CommunicationConfiguration 输入。 / CommunicationConfiguration input to CompareExchange.</param>
    public void PublishOnce(CommunicationConfiguration snapshot)
        => Interlocked.CompareExchange(ref _snapshot, snapshot, null);
    /// <summary>
    /// 供使用方核对当前观测结果，不能用于推断后续变化。
    /// <para>Exposes the observed state without predicting later transitions.</para>
    /// </summary>
    /// <exception cref="InvalidOperationException">当前状态无法完成 Snapshot 所要求的操作。 / The current state prevents completion of snapshot.</exception>
    public CommunicationConfiguration Snapshot => Volatile.Read(ref _snapshot)
        ?? throw new InvalidOperationException("Communication configuration has not been validated.");
}
