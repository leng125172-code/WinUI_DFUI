// ============================================================================
// 文件名称 / File Name   : DemoCommunicationConnectionService.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 共用轮询与显示时限，启动构建失败时恢复状态 / Use one timeout for polling and display and restore state on build failure
//                          2026-12-29 Codex 仅允许当前模拟会话查询已配置点数 / Allow only the active simulator session to query its point count
//                          2026-12-29 Codex 将模拟告警与通知接入工作台，按连接隔离来源修订 / Route simulator transitions to the shell and isolate revisions by connection
//                          2027-01-02 Codex 创建模拟宿主时读取工作台采集时限 / Load workbench polling timing when creating the simulation Host
// 功能说明 / Description : 按操作员指令管理只读模拟设备，确认旧宿主释放后才允许下一次连接。
//                          Start the read-only simulator on request. Verify release before opening another Host.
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
using System.Buffers.Binary;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Communication.Simulator;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Demo.Communication;

/// <summary>
/// 按操作员指令管理只读模拟设备，确认旧宿主释放后才允许下一次连接。
/// <para>Start the read-only simulator on request. Verify release before opening another Host.</para>
/// </summary>
public sealed class DemoCommunicationConnectionService : IAsyncDisposable
{
    internal const string DeviceId = "demo-optional-simulated-line";
    private const string PointCountQuery = "point-count";
    internal const string TemperaturePoint = "temperature";
    internal const string CyclePoint = "cycle-count";
    internal const string TemperatureTrend = "demo.communication.temperature";

    internal static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(2);

    private readonly SemaphoreSlim _transition = new(1, 1);
    private readonly DemoCommunicationState _state = new();
    private readonly ILogger<DemoCommunicationConnectionService> _logger;
    private IHost? _host;
    private int _generation;
    private int _closing;
    private long _alarmRevision;
    private Task _drain = Task.CompletedTask;
    private readonly Action<IServiceCollection>? _configureServices;

    /// <summary>
    /// 为 DemoCommunicationConnectionService 绑定本次使用的依赖与初始条件（logger）。
    /// <para>Initializes DemoCommunicationConnectionService with the supplied logger context.</para>
    /// </summary>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    public DemoCommunicationConnectionService(ILogger<DemoCommunicationConnectionService> logger) => _logger = logger;

    internal DemoCommunicationConnectionService(ILogger<DemoCommunicationConnectionService> logger,
        Action<IServiceCollection> configureServices) : this(logger) => _configureServices = configureServices;

    /// <summary>
    /// 工作台加载的本机偏好。只在创建新宿主时取一次快照。
    /// <para>Local workbench preferences, captured once during creation of each new Host.</para>
    /// </summary>
    internal IDfuiConfigStore? Preferences { get; init; }

    internal DemoCommunicationSnapshot Snapshot => _state.Current;

    internal DemoCommunicationAlarmCatalog AlarmCatalog { get; init; } = new();
    internal IDfuiAlarmService? WorkbenchAlarms { get; init; }
    internal IDfuiNotificationService? WorkbenchNotifications { get; init; }
    internal string TrendTitle { get; init; } = "Simulated temperature";

    internal async Task ConnectAsync(CancellationToken cancellationToken)
    {
        await _transition.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfClosing();
            if (_host is not null) return;
            await StartCoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally { _transition.Release(); }
    }

    internal async Task DisconnectAsync(CancellationToken cancellationToken)
    {
        await _transition.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfClosing();
            await StopCoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally { _transition.Release(); }
    }

    internal async Task ReconnectAsync(CancellationToken cancellationToken)
    {
        await _transition.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfClosing();
            await StopCoreAsync(cancellationToken).ConfigureAwait(false);
            await StartCoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally { _transition.Release(); }
    }

    internal async Task<int> ReadPointCountAsync(CommunicationSessionId expected, CancellationToken cancellationToken)
    {
        await _transition.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfClosing();
            if (_host is not { } host || expected.DeviceId != DeviceId || Snapshot.OnlineSession != expected)
                throw new InvalidOperationException("The selected simulator session is no longer online.");

            var supervisor = host.Services.GetRequiredService<CommunicationSupervisor>();
            var result = await supervisor.QueryAsync(expected, PointCountQuery, cancellationToken).ConfigureAwait(false);
            // [AI-Note] 手动断开由锁串行处理，自动重连仍可能换代。迟到结果不能填入新页面。
            // [AI-Note] The gate serializes manual transitions only. Reject a late reply after automatic reconnect.
            cancellationToken.ThrowIfCancellationRequested();
            ThrowIfClosing();
            if (Snapshot.OnlineSession != expected || result.Status != CommunicationQueryStatus.Completed)
                throw new InvalidOperationException("The point count query did not complete in the selected session.");
            int configured = host.Services.GetRequiredService<SimulatorCatalog>().Devices[DeviceId].Points.Count;
            return ValidatePointCount(result.Payload, configured);
        }
        finally { _transition.Release(); }
    }

    internal static int ValidatePointCount(IReadOnlyList<byte> payload, int configured)
    {
        if (payload.Count != sizeof(int))
            throw new InvalidDataException("The point count reply must contain one Int32.");
        int count = BinaryPrimitives.ReadInt32LittleEndian(payload.ToArray());
        return count > 0 && count == configured
            ? count : throw new InvalidDataException("The reply differs from the active simulator configuration.");
    }

    private void ThrowIfClosing() => ObjectDisposedException.ThrowIf(Volatile.Read(ref _closing) != 0, this);

    private async Task StartCoreAsync(CancellationToken cancellationToken)
    {
        // [AI-Note] 前次等待超时后，原停机任务仍持有资源。失败或尚未结束时禁止另起宿主。
        // [AI-Note] The original drain owns cleanup after a timeout. A failed or pending drain blocks replacement.
        await _drain.WaitAsync(cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfClosing();
        int generation = checked(++_generation);
        _state.BeginTransition(generation, "CommunicationStatusStarting");
        try
        {
            _host = await Task.Run(BuildHost, cancellationToken).ConfigureAwait(false);
            await _host.StartAsync(cancellationToken).ConfigureAwait(false);
            await _host.Services.GetRequiredService<CommunicationSupervisor>().Ready
                .WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error)
        {
            _logger.LogWarning(error, "The optional managed-memory communication profile failed to start");
            if (_host is null) _state.SetStartFailed(generation);
            else await StopCoreAsync(cancellationToken, startFailed: true).ConfigureAwait(false);
            throw;
        }
    }

    private async Task StopCoreAsync(CancellationToken cancellationToken, bool startFailed = false)
    {
        if (_host is { } host)
        {
            int generation = _generation;
            // [AI-Note] 先封住更新，再公开停止状态。后台停机任务可能尚未获得线程。
            // [AI-Note] Fence updates before announcing shutdown. The background drain may not have started yet.
            var relay = host.Services.GetService<DemoCommunicationAlarmRelay>();
            relay?.BeginStop();
            _state.BeginTransition(generation, "CommunicationStatusStopping", relay?.ActiveCount);
            _host = null;
            // [AI-Note] 调用方可以取消等待，停机和异步释放必须继续。后续操作共用同一结果。
            // [AI-Note] Cancellation only ends this wait. Continue shutdown and disposal under a shared task.
            _drain = Task.Run(() => DrainAsync(host, generation, startFailed, relay));
        }
        await _drain.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task DrainAsync(IHost host, int generation, bool startFailed, DemoCommunicationAlarmRelay? relay)
    {
        try
        {
            CommunicationSupervisor supervisor;
            try
            {
                supervisor = host.Services.GetRequiredService<CommunicationSupervisor>();
                await host.StopAsync(CancellationToken.None).ConfigureAwait(false);
            }
            finally
            {
                if (host is IAsyncDisposable asyncHost) await asyncHost.DisposeAsync().ConfigureAwait(false);
                else host.Dispose();
            }
            if (!supervisor.Completion.IsCompletedSuccessfully || !supervisor.ResourcesReleased.IsCompletedSuccessfully)
                throw new InvalidOperationException("The optional simulator did not confirm resource release.");
            // [AI-Note] 只有成功停机并释放资源后才能撤销模拟信号。沿用工作台的确认记录。
            // [AI-Note] Withdraw simulated signals only after a clean stop and release. Retain shell acknowledgements.
            relay?.EndSimulation();
            if (startFailed) _state.SetStartFailed(generation);
            else _state.SetDisconnected(generation, "CommunicationStatusStopped");
        }
        catch (Exception error)
        {
            _state.SetStopFailed(generation, relay?.ActiveCount);
            _logger.LogWarning(error, "The optional simulator cannot reopen after an unconfirmed stop");
            throw new InvalidOperationException("The optional communication Host did not stop cleanly.", error);
        }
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
        builder.Services.AddSingleton(AlarmCatalog);
        if (WorkbenchAlarms is { } alarms)
        {
            var relay = new DemoCommunicationAlarmRelay(AlarmCatalog, alarms, () => Interlocked.Increment(ref _alarmRevision));
            builder.Services.AddSingleton(relay);
            builder.Services.AddSingleton<IDfuiAlarmService>(relay);
        }
        if (WorkbenchNotifications is { } notifications)
            builder.Services.AddSingleton<IDfuiNotificationService>(notifications);

        var temperature = new SimulatorPoint(TemperaturePoint, CommunicationValue.FromFloat64(20.5),
            signal: SimulatorSignal.Counter, step: 1, cycleLength: 20);
        var cycles = new SimulatorPoint(CyclePoint, CommunicationValue.FromUInt64(100),
            signal: SimulatorSignal.Counter, step: 1, cycleLength: 1000);
        builder.Services.AddSingleton(new SimulatorCatalog([
            new SimulatorDevice(DeviceId, [temperature, cycles], allowWrites: false)
        ]));
        builder.Services.AddDfuiCommunicationSessionFactory<SimulatorSessionFactory>(SimulatorSessionFactory.CapabilityId,
            "explicit-demo-simulation", "managed-memory", CommunicationIoKind.Asynchronous, CommunicationIoKind.Asynchronous);
        // [AI-Note] 新连接只读取周期和读超时。模拟器、点表及禁写设置仍由程序明确指定。
        // [AI-Note] Read only the timing for a new connection. The app still selects the simulator, points and write denial.
        var defaults = new CommunicationPollingOptions(TimeSpan.FromMilliseconds(500), ReadTimeout);
        var polling = Preferences?.Snapshot.GetCommunicationPolling(DeviceId, defaults) ?? defaults;
        builder.Services.AddDfuiCommunication(options =>
        {
            options.EnableConnections = true;
            options.EnablePolling = true;
            options.EnableWrites = false;
            options.EnableQueries = true;
            options.AddQuery(new CommunicationQueryDefinition(DeviceId, [PointCountQuery], ReadTimeout));
            options.Reconnect = new(true, maximumRetries: 4, initialDelay: TimeSpan.FromMilliseconds(250),
                maximumDelay: TimeSpan.FromSeconds(1), jitterFraction: 0);
            options.AddDevice(new CommunicationDeviceDefinition(DeviceId, "Demo optional simulated line",
                SimulatorSessionFactory.CapabilityId, null,
                CommunicationResourceIdentity.Named("simulator", DeviceId)));
            options.AddPolling(new CommunicationPollingDefinition(DeviceId,
                new CommunicationReadPlan([temperature.Schema, cycles.Schema]), polling));
        });
        builder.Services.AddDfuiCommunicationObservability(options =>
        {
            options.QualityDebounceObservations = 1;
            options.AvailabilityDebounceSnapshots = 1;
            options.NotificationQueueCapacity = 16;
            options.Points.Add(new DfuiCommunicationPointObservationBinding(DeviceId, TemperaturePoint,
                CommunicationValueKind.Float64,
                new DfuiTrendDefinition(TemperatureTrend, TrendTitle, "°C"),
                [
                    new(CommunicationQuality.Uncertain, AlarmCatalog["temperature.uncertain"]),
                    new(CommunicationQuality.Bad, AlarmCatalog["temperature.bad"]),
                    new(CommunicationQuality.Stale, AlarmCatalog["temperature.stale"])
                ]));
            options.Points.Add(new DfuiCommunicationPointObservationBinding(DeviceId, CyclePoint,
                CommunicationValueKind.UInt64));
            options.Devices.Add(new DfuiCommunicationDeviceObservationBinding(DeviceId,
                AlarmCatalog["device.offline"],
                AlarmCatalog["device.timeout"]));
        });
        builder.Services.AddHostedService<DemoCommunicationPump>();
        _configureServices?.Invoke(builder.Services);
        return builder.Build();
    }

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        // [AI-Note] 先拒绝排队和后续请求。仍有等待方时不销毁信号量。
        // [AI-Note] Fence queued and future starts before waiting. Waiters must still be able to release the gate.
        Interlocked.Exchange(ref _closing, 1);
        await _transition.WaitAsync().ConfigureAwait(false);
        try { await StopCoreAsync(CancellationToken.None).ConfigureAwait(false); }
        finally { _transition.Release(); }
    }
}
