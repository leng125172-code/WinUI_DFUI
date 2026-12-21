// ============================================================================
// 文件名称 / File Name   : DemoCommunicationConnectionService.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Communication 中组织 DemoCommunicationConnectionService 的界面状态和数据绑定。
//                          Coordinates view state and data binding for DemoCommunicationConnectionService in Communication.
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Communication.Simulator;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Demo.Communication;

/// <summary>
/// 在 Communication 中组织 DemoCommunicationConnectionService 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for DemoCommunicationConnectionService in Communication.</para>
/// </summary>
public sealed class DemoCommunicationConnectionService : IAsyncDisposable
{
    internal const string DeviceId = "demo-optional-simulated-line";
    internal const string TemperaturePoint = "temperature";
    internal const string CyclePoint = "cycle-count";
    internal const string TemperatureTrend = "demo.communication.temperature";

    private readonly SemaphoreSlim _transition = new(1, 1);
    private readonly DemoCommunicationState _state = new();
    private readonly ILogger<DemoCommunicationConnectionService> _logger;
    private IHost? _host;
    private int _generation;

    /// <summary>
    /// 为 DemoCommunicationConnectionService 绑定本次使用的依赖与初始条件（logger）。
    /// <para>Initializes DemoCommunicationConnectionService with the supplied logger context.</para>
    /// </summary>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    public DemoCommunicationConnectionService(ILogger<DemoCommunicationConnectionService> logger) => _logger = logger;

    internal DemoCommunicationSnapshot Snapshot => _state.Current;

    internal async Task ConnectAsync(CancellationToken cancellationToken)
    {
        await _transition.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_host is not null) return;
            await StartCoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally { _transition.Release(); }
    }

    internal async Task DisconnectAsync(CancellationToken cancellationToken)
    {
        await _transition.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { await StopCoreAsync(cancellationToken, "CommunicationStatusStopped").ConfigureAwait(false); }
        finally { _transition.Release(); }
    }

    internal async Task ReconnectAsync(CancellationToken cancellationToken)
    {
        await _transition.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await StopCoreAsync(cancellationToken, "CommunicationStatusStopped").ConfigureAwait(false);
            await StartCoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally { _transition.Release(); }
    }

    private async Task StartCoreAsync(CancellationToken cancellationToken)
    {
        int generation = checked(++_generation);
        _state.BeginTransition(generation, "CommunicationStatusStarting");
        var host = BuildHost();
        try
        {
            await host.StartAsync(cancellationToken).ConfigureAwait(false);
            await host.Services.GetRequiredService<CommunicationSupervisor>().Ready.WaitAsync(cancellationToken).ConfigureAwait(false);
            _host = host;
        }
        catch (Exception error)
        {
            _logger.LogWarning(error, "The optional managed-memory communication profile failed to start");
            try { await host.StopAsync(CancellationToken.None).ConfigureAwait(false); }
            catch (Exception stopError) { _logger.LogWarning(stopError, "The failed optional communication profile did not stop cleanly"); }
            try { host.Dispose(); }
            catch (Exception disposeError) { _logger.LogWarning(disposeError, "The failed optional communication profile reported a disposal failure"); }
            _state.SetStartFailed(generation);
            throw;
        }
    }

    private async Task StopCoreAsync(CancellationToken cancellationToken, string status)
    {
        if (_host is not { } host)
        {
            _state.SetDisconnected(_generation, status);
            return;
        }

        _state.BeginTransition(_generation, "CommunicationStatusStopping");
        Exception? failure = null;
        try { await host.StopAsync(cancellationToken).ConfigureAwait(false); }
        catch (Exception error)
        {
            failure = error;
            _logger.LogWarning(error, "The optional managed-memory communication profile reported a stop failure");
        }
        try { host.Dispose(); }
        catch (Exception error)
        {
            failure ??= error;
            _logger.LogWarning(error, "The optional managed-memory communication profile reported a disposal failure");
        }
        finally
        {
            _host = null;
            _state.SetDisconnected(_generation, failure is null ? status :
                "CommunicationStatusStopFailed");
        }
        if (failure is not null)
            throw new InvalidOperationException("The optional communication Host did not stop cleanly.");
    }

    private IHost BuildHost()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ApplicationName = "WinUI.DFUI.Demo.OptionalCommunication",
            EnvironmentName = Environments.Production
        });
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Services.AddSingleton(_state);

        var temperature = new SimulatorPoint(TemperaturePoint, CommunicationValue.FromFloat64(20.5),
            signal: SimulatorSignal.Counter, step: 1, cycleLength: 20);
        var cycles = new SimulatorPoint(CyclePoint, CommunicationValue.FromUInt64(100),
            signal: SimulatorSignal.Counter, step: 1, cycleLength: 1000);
        builder.Services.AddSingleton(new SimulatorCatalog([
            new SimulatorDevice(DeviceId, [temperature, cycles], allowWrites: false)
        ]));
        builder.Services.AddDfuiCommunicationSessionFactory<SimulatorSessionFactory>(SimulatorSessionFactory.CapabilityId,
            "explicit-demo-simulation", "managed-memory", CommunicationIoKind.Asynchronous, CommunicationIoKind.Asynchronous);
        builder.Services.AddDfuiCommunication(options =>
        {
            options.EnableConnections = true;
            options.EnablePolling = true;
            options.EnableWrites = false;
            options.Reconnect = new(true, maximumRetries: 4, initialDelay: TimeSpan.FromMilliseconds(250),
                maximumDelay: TimeSpan.FromSeconds(1), jitterFraction: 0);
            options.AddDevice(new CommunicationDeviceDefinition(DeviceId, "Demo optional simulated line",
                SimulatorSessionFactory.CapabilityId, null,
                CommunicationResourceIdentity.Named("simulator", DeviceId)));
            options.AddPolling(new CommunicationPollingDefinition(DeviceId,
                new CommunicationReadPlan([temperature.Schema, cycles.Schema]),
                new CommunicationPollingOptions(TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(2))));
        });
        builder.Services.AddDfuiCommunicationObservability(options =>
        {
            options.QualityDebounceObservations = 1;
            options.AvailabilityDebounceSnapshots = 1;
            options.NotificationQueueCapacity = 16;
            options.Points.Add(new DfuiCommunicationPointObservationBinding(DeviceId, TemperaturePoint,
                CommunicationValueKind.Float64,
                new DfuiTrendDefinition(TemperatureTrend, "Demo simulated temperature", "°C"),
                [
                    new(CommunicationQuality.Uncertain,
                        new DfuiAlarmDefinition("demo.communication.temperature.uncertain", "Demo quality uncertain", "Optional communication", DfuiAlarmSeverity.Warning)),
                    new(CommunicationQuality.Bad,
                        new DfuiAlarmDefinition("demo.communication.temperature.bad", "Demo quality bad", "Optional communication", DfuiAlarmSeverity.Error)),
                    new(CommunicationQuality.Stale,
                        new DfuiAlarmDefinition("demo.communication.temperature.stale", "Demo quality stale", "Optional communication", DfuiAlarmSeverity.Warning))
                ]));
            options.Points.Add(new DfuiCommunicationPointObservationBinding(DeviceId, CyclePoint,
                CommunicationValueKind.UInt64));
            options.Devices.Add(new DfuiCommunicationDeviceObservationBinding(DeviceId,
                new DfuiAlarmDefinition("demo.communication.device.offline", "Demo device offline", "Optional communication", DfuiAlarmSeverity.Error),
                new DfuiAlarmDefinition("demo.communication.device.timeout", "Demo device timeout", "Optional communication", DfuiAlarmSeverity.Warning)));
        });
        builder.Services.AddHostedService<DemoCommunicationPump>();
        return builder.Build();
    }

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        await _transition.WaitAsync().ConfigureAwait(false);
        try
        {
            try { await StopCoreAsync(CancellationToken.None, "Application shutdown released the optional communication session.").ConfigureAwait(false); }
            catch (Exception error) { _logger.LogWarning(error, "Application shutdown retained the optional communication cleanup failure"); }
        }
        finally { _transition.Release(); _transition.Dispose(); }
    }
}
