// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationObservabilityDiagnosticsSource.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationObservabilityBridge.cs 拆分 / Extracted from DfuiCommunicationObservabilityBridge.cs
// 功能说明 / Description : 为 DfuiCommunicationObservabilityBridge 提供 CaptureAsync 操作，调用范围由 DfuiCommunicationObservabilityDiagnosticsSource 限定。
//                          Provides CaptureAsync operations for DfuiCommunicationObservabilityBridge through DfuiCommunicationObservabilityDiagnosticsSource.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-10
// 核心职责 / Core Duty   : 在 DfuiBridge 内协调调用方和 CommunicationObservabilityBridge 的数据边界。
//                          Coordinates data exchanged with CommunicationObservabilityBridge in DfuiBridge.
// 关键约束 / Constraints : 超时和坏质量分开处理，不能补造有效读数。
//                          Distinguish timeouts from bad quality without fabricating readings.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Communication.DfuiBridge;

internal sealed class DfuiCommunicationObservabilityDiagnosticsSource(DfuiCommunicationObservabilityBridge bridge)
    : IDfuiDiagnosticsSource
{
    /// <summary>
    /// 由当前实例的 <c>bridge.Name</c> 计算，读取时以 DfuiCommunicationObservabilityDiagnosticsSource 的状态为准。
    /// <para>Derived from <c>bridge.Name</c> in the current DfuiCommunicationObservabilityDiagnosticsSource context.</para>
    /// </summary>
    public string Name => bridge.Name;

    /// <summary>
    /// 在 DfuiCommunicationObservabilityDiagnosticsSource 中调度 Capture，调用方需要观察异步结果及异常。
    /// <para>Coordinates capture in DfuiCommunicationObservabilityDiagnosticsSource. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 CaptureAsync 的处理结果。 / Await for the result of capture.</returns>
    public Task<JsonElement> CaptureAsync(CancellationToken cancellationToken = default) =>
        bridge.CaptureAsync(cancellationToken);
}
