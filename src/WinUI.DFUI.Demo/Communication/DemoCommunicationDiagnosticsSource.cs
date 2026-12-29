// ============================================================================
// 文件名称 / File Name   : DemoCommunicationDiagnosticsSource.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo / Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 给工作台诊断包提供当前模拟连接的运行信息。
//                          Expose current simulator health to the workbench diagnostics bundle.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 给工作台诊断包提供当前模拟连接的运行信息。
//                          Expose current simulator health to the workbench diagnostics bundle.
// 关键约束 / Constraints : 不启动采集，不导出地址、原始读数、账号或授权内容。
//                          Do not initiate collection or export endpoints, readings, accounts or authorization values.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Text.Json;
using WinUI.DFUI.Communication.Simulator;
using WinUI.DFUI.Diagnostics;

namespace WinUI.DFUI.Demo.Communication;

internal sealed class DemoCommunicationDiagnosticsSource(DemoCommunicationConnectionService connection) : IDfuiDiagnosticsSource
{
    /// <inheritdoc />
    public string Name => "demo-communication";

    /// <inheritdoc />
    /// <remarks>
    /// 只读一次不可变快照。没有会话时不创建子宿主，缺失记录保持为空。
    /// <para>Read one immutable snapshot without creating the child Host. Missing observations remain null.</para>
    /// </remarks>
    public Task<JsonElement> CaptureAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var view = connection.Snapshot;
        var counters = view.Diagnostics;
        return Task.FromResult(JsonSerializer.SerializeToElement(new
        {
            status = view.CleanupFailed ? "unavailable" : view.Transitioning ? "partial"
                : !view.HostActive ? "disabled" : counters is null ? "partial" : "collected",
            driver = "managed-memory-simulator",
            assemblyVersion = typeof(SimulatorSessionFactory).Assembly.GetName().Version?.ToString(),
            license = "not-applicable",
            fieldConnection = false,
            writesEnabled = false,
            hostGeneration = view.Generation,
            hostActive = view.HostActive,
            supervisor = view.SupervisorState,
            state = view.DeviceState,
            transitioning = view.Transitioning,
            stopUnconfirmed = view.CleanupFailed,
            samplesObserved = view.SamplesObserved,
            activeAlarms = view.ActiveAlarms,
            sessionGeneration = counters?.SessionGeneration,
            lastFailure = counters?.Failure?.ToString(),
            failureKind = counters?.FailureKind?.ToString(),
            retries = counters?.Retries,
            commandsQueued = counters?.CommandsQueued,
            commandsRejected = counters?.CommandsRejected,
            subscription = counters?.Subscription,
            notifications = counters?.Notifications
        }));
    }
}
