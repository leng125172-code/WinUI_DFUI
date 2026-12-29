// ============================================================================
// 文件名称 / File Name   : DemoCommunicationSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DemoCommunicationConnectionService.cs 拆分 / Extracted from DemoCommunicationConnectionService.cs
//                          2026-12-29 Codex 区分宿主存活和设备在线，按会话保留读数 / Separate Host lifetime from device availability and bind readings to their session
//                          2026-12-29 Codex 按当前会话保存可导出的计数 / Capture exportable counters for the active session
//                          2026-12-29 Codex 按模拟连接状态显示离页提示与停止结果 / Show navigation guidance and stop status for the active simulator state
// 功能说明 / Description : 将 Generation, Connected, Transitioning, SupervisorState 等关联数据传给 DemoCommunicationConnectionService，保持同一份上下文。
//                          Groups Generation, Connected, Transitioning, SupervisorState in a single DemoCommunicationSnapshot context for DemoCommunicationConnectionService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-11
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DemoCommunicationConnectionService。
//                          Map view data and interaction results to DemoCommunicationConnectionService.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Demo.Communication;

/// <summary>
/// 同一轮采集的只读视图。即使设备掉线，仍需保留关闭宿主的入口。
/// <para>Read-only view of one observation. The Host must remain stoppable when the device goes offline.</para>
/// </summary>
internal sealed record DemoCommunicationSnapshot(
    int Generation,
    bool HostActive,
    bool Transitioning,
    string SupervisorState,
    string DeviceState,
    CommunicationSessionId? OnlineSession,
    CommunicationSample? TemperatureSample,
    CommunicationSample? CycleSample,
    long SamplesObserved,
    DfuiTrendSnapshot? Trend,
    int ActiveAlarms,
    string Status,
    DateTimeOffset UpdatedAt)
{
    internal DemoCommunicationDiagnostics? Diagnostics { get; init; }
    internal bool CleanupFailed => Status == "CommunicationStatusStopFailed";
    internal bool Connected => OnlineSession is not null;
    /// <summary>
    /// 只有当前连接仍在采集时才说明离页后的行为。停止结果未知时禁止承诺采集状态。
    /// <para>Describe background polling only for a live session. A failed drain leaves the outcome unknown.</para>
    /// </summary>
    internal bool ShowPollingNotice => HostActive && Connected && !Transitioning && !CleanupFailed;
    internal int TrendPoints => Trend?.Points.Count ?? 0;
    internal double? Temperature => TemperatureSample?.Value?.ToObject() as double?;
    internal ulong? CycleCount => CycleSample?.Value?.ToObject() as ulong?;
}
