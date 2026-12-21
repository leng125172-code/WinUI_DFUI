// ============================================================================
// 文件名称 / File Name   : SimulatorSessionFactory.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Simulator
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 SimulatorSession.cs 拆分 / Extracted from SimulatorSession.cs
// 功能说明 / Description : 将设备配置映射到 Simulator 会话，连接由宿主启动。
//                          Builds the Simulator session for the host to open.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Simulator 内协调调用方和 SimulatorSession 的数据边界。
//                          Coordinates data exchanged with SimulatorSession in Simulator.
// 关键约束 / Constraints : 模拟点位和现场数据分开标识。
//                          Keep simulated points distinct from field measurements.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.Simulator;

/// <summary>
/// 在 SimulatorSession 中隔离 SimulatorSessionFactory 的模拟设备与采样。
/// <para>Cold factory for explicitly simulated point clients; no ports, vendor SDK or UI.</para>
/// </summary>
public sealed class SimulatorSessionFactory : ICommunicationSessionFactory
{
    private readonly SimulatorCatalog _catalog;
    private readonly TimeProvider _clock;
    /// <summary>
    /// 为 SimulatorSessionFactory 绑定本次使用的依赖与初始条件（catalog, timeProvider）。
    /// <para>Initializes SimulatorSessionFactory with the supplied catalog, timeProvider context.</para>
    /// </summary>
    /// <param name="catalog">解析标识时使用的定义集合，引用项须在该集合中登记。不可为空。 / Definitions against which referenced identifiers are resolved. Required.</param>
    /// <param name="timeProvider">提供时间基准，测试时可替换为受控时钟。省略时为 <c>null</c>。 / Time source that tests can replace with a controlled clock. Defaults to <c>null</c>.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public SimulatorSessionFactory(SimulatorCatalog catalog, TimeProvider? timeProvider = null)
    { ArgumentNullException.ThrowIfNull(catalog); _catalog = catalog; _clock = timeProvider ?? TimeProvider.System; }
    /// <summary>
    /// 用于匹配设备定义和已注册工厂，不能凭此标识认定现场可用。
    /// <para>Matches a device definition to a registered factory without certifying field operation.</para>
    /// </summary>
    public const string CapabilityId = "simulator:points";
    /// <inheritdoc />
    /// <remarks>
    /// 校验配置并返回独立会话，创建时不得提前占用设备通道。
    /// <para>Validates configuration and returns an independent session without opening the device channel.</para>
    /// </remarks>
    /// <exception cref="CommunicationTransportException">通讯配置或传输状态不满足执行条件。 / Invalid communication settings or transport state.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
    {
        ArgumentNullException.ThrowIfNull(definition); ArgumentNullException.ThrowIfNull(session);
        if (definition.DeviceId != session.DeviceId || definition.CapabilityId != CapabilityId || definition.Parameters.Count != 0)
            throw new CommunicationTransportException(CommunicationFailureKind.InvalidConfiguration);
        return new SimulatorSession(_catalog.State(definition.DeviceId), session, _clock);
    }
}
