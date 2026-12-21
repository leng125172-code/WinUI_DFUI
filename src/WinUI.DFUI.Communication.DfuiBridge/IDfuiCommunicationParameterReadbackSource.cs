// ============================================================================
// 文件名称 / File Name   : IDfuiCommunicationParameterReadbackSource.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationParameterContracts.cs 拆分 / Extracted from DfuiCommunicationParameterContracts.cs
// 功能说明 / Description : 为 DfuiCommunicationParameterContracts 提供 ReadFencedAsync 操作，调用范围由 IDfuiCommunicationParameterReadbackSource 限定。
//                          Provides ReadFencedAsync operations for DfuiCommunicationParameterContracts through IDfuiCommunicationParameterReadbackSource.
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
/// 在 CommunicationParameterContracts 中隔离 IDfuiCommunicationParameterReadbackSource 的参数编辑、校验与提交。
/// <para>Supplies authoritative readback. Every call must fence all previously admitted writes for the device; if final ordering is unknown it must throw instead of returning a synchronized revision.</para>
/// </summary>
public interface IDfuiCommunicationParameterReadbackSource
{
    /// <summary>
    /// 在 IDfuiCommunicationParameterReadbackSource 中调度 Read Fenced，调用方需要观察异步结果及异常。
    /// <para>Coordinates read fenced in IDfuiCommunicationParameterReadbackSource. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="deviceId">用于关联配置和会话的设备标识。 / Device key linking configuration and session.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 ReadFencedAsync 的处理结果。 / Await for the result of read fenced.</returns>
    Task<DfuiCommunicationParameterReadback> ReadFencedAsync(string deviceId, CancellationToken cancellationToken = default);
}
