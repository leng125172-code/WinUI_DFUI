// ============================================================================
// 文件名称 / File Name   : CommunicationServiceCollectionExtensions.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationServiceCollectionExtensions 中的依赖注入与服务注册。
//                          Handles service composition in CommunicationServiceCollectionExtensions.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationServiceCollectionExtensions 的数据边界。
//                          Coordinates data exchanged with CommunicationServiceCollectionExtensions in Communication.
// 关键约束 / Constraints : 注册阶段不启动后台采集，服务由所属宿主管理。
//                          Do not start acquisition during registration. Let the host own services.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationServiceCollectionExtensions 中的依赖注入与服务注册。
/// <para>Handles service composition in CommunicationServiceCollectionExtensions.</para>
/// </summary>
public static class CommunicationServiceCollectionExtensions
{
    /// <summary>
    /// 将 Dfui Communication 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Communication in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="configure">应用于当前配置的调用方委托。省略时为 <c>null</c>。 / Caller delegate applied to this configuration. Defaults to <c>null</c>.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiCommunication(this IServiceCollection services,
        Action<CommunicationOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (!services.Any(d => d.ServiceType == typeof(CommunicationCoreRegistration)))
        {
            services.AddSingleton(new CommunicationCoreRegistration());
            services.AddLogging();
            services.TryAddSingleton<TimeProvider>(TimeProvider.System);
            services.AddOptions<CommunicationOptions>().ValidateOnStart();
            services.TryAddSingleton(_ => new CommunicationConfigurationState());
            // Capture the final registration graph at first validation, including registrations
            // appended by later modules. Inspect descriptors only; never construct a factory.
            services.AddSingleton(_ => new CommunicationFactoryOwnership(services.ToArray()));
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<CommunicationOptions>, CommunicationOptionsValidator>());
            // ValidateOnStart uses IOptionsMonitor. Use the same cache rather than evaluating
            // every module again through the separate IOptions<T> cache.
            services.TryAddSingleton(provider =>
            {
                _ = provider.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue;
                return provider.GetRequiredService<CommunicationConfigurationState>().Snapshot;
            });
            services.TryAddSingleton<CommunicationResourceLeases>();
            services.TryAddSingleton(provider => new CommunicationIoBudget(provider.GetRequiredService<CommunicationConfiguration>().IoBudget));
            services.TryAddSingleton(provider => new CommunicationCommandCapacity(provider.GetRequiredService<CommunicationConfiguration>().CommandCapacity));
            services.TryAddSingleton(provider => new CommunicationSampleHub(provider.GetRequiredService<CommunicationConfiguration>().SampleHub));
            services.TryAddSingleton(provider => new CommunicationSupervisor(
                provider.GetRequiredService<CommunicationConfiguration>(), provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<CommunicationResourceLeases>(), provider.GetRequiredService<TimeProvider>(),
                provider.GetRequiredService<ILoggerFactory>(), provider.GetServices<CommunicationSessionRegistration>(),
                provider.GetRequiredService<CommunicationIoBudget>(), provider.GetRequiredService<CommunicationCommandCapacity>(),
                // Resolve before capturing the supervisor so root async disposal drains owners
                // before disposing the borrowed Hub, regardless of first external resolution.
                provider.GetRequiredService<CommunicationSampleHub>()));
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, CommunicationHostedService>());
        }
        // Core registration is idempotent; module configuration is deliberately cumulative.
        if (configure is not null) services.Configure(configure);
        return services;
    }

    /// <summary>
    /// 将 Dfui Communication Session Factory 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Communication Session Factory in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <typeparam name="TFactory">约束 AddDfuiCommunicationSessionFactory 所用的 TFactory 类型。 / Type used for the TFactory contract in AddDfuiCommunicationSessionFactory.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
    /// <param name="capabilityId">设备定义与已注册工厂之间的匹配键。 / Lookup key joining a device definition to its registered factory.</param>
    /// <param name="role">本次调用的 role 输入，按 string 约定处理。 / string input for role in this operation.</param>
    /// <param name="transport">选择会话使用的传输方式，须与工厂声明的能力匹配。 / Session transport that must match the capabilities of the selected factory.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    public static IServiceCollection AddDfuiCommunicationSessionFactory<TFactory>(this IServiceCollection services,
        string capabilityId, string role, string transport) where TFactory : class, ICommunicationSessionFactory
        => AddDfuiCommunicationSessionFactory(services, typeof(TFactory), capabilityId, role, transport);

    /// <summary>
    /// 将 Dfui Communication Session Factory 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Communication Session Factory in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <typeparam name="TFactory">约束 AddDfuiCommunicationSessionFactory 所用的 TFactory 类型。 / Type used for the TFactory contract in AddDfuiCommunicationSessionFactory.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
    /// <param name="capabilityId">设备定义与已注册工厂之间的匹配键。 / Lookup key joining a device definition to its registered factory.</param>
    /// <param name="role">本次调用的 role 输入，按 string 约定处理。 / string input for role in this operation.</param>
    /// <param name="transport">选择会话使用的传输方式，须与工厂声明的能力匹配。 / Session transport that must match the capabilities of the selected factory.</param>
    /// <param name="commandIoKind">决定调用是否还需占用同步 I/O 名额。 / Determines whether the operation also consumes a synchronous I/O slot.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    public static IServiceCollection AddDfuiCommunicationSessionFactory<TFactory>(this IServiceCollection services,
        string capabilityId, string role, string transport, CommunicationIoKind commandIoKind) where TFactory : class, ICommunicationSessionFactory
        => AddDfuiCommunicationSessionFactory(services, typeof(TFactory), capabilityId, role, transport, commandIoKind);

    /// <summary>
    /// 将 Dfui Communication Session Factory 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Communication Session Factory in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <typeparam name="TFactory">约束 AddDfuiCommunicationSessionFactory 所用的 TFactory 类型。 / Type used for the TFactory contract in AddDfuiCommunicationSessionFactory.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
    /// <param name="capabilityId">设备定义与已注册工厂之间的匹配键。 / Lookup key joining a device definition to its registered factory.</param>
    /// <param name="role">本次调用的 role 输入，按 string 约定处理。 / string input for role in this operation.</param>
    /// <param name="transport">选择会话使用的传输方式，须与工厂声明的能力匹配。 / Session transport that must match the capabilities of the selected factory.</param>
    /// <param name="commandIoKind">决定调用是否还需占用同步 I/O 名额。 / Determines whether the operation also consumes a synchronous I/O slot.</param>
    /// <param name="readIoKind">决定调用是否还需占用同步 I/O 名额。 / Determines whether the operation also consumes a synchronous I/O slot.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    public static IServiceCollection AddDfuiCommunicationSessionFactory<TFactory>(this IServiceCollection services,
        string capabilityId, string role, string transport, CommunicationIoKind commandIoKind, CommunicationIoKind readIoKind)
        where TFactory : class, ICommunicationSessionFactory
        => AddDfuiCommunicationSessionFactory(services, typeof(TFactory), capabilityId, role, transport, commandIoKind, readIoKind);

    /// <summary>
    /// 将 Dfui Communication Session Factory 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Communication Session Factory in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
    /// <param name="factoryType">传给 AddDfuiCommunicationSessionFactory 的 Type 输入。 / Type input to AddDfuiCommunicationSessionFactory.</param>
    /// <param name="capabilityId">设备定义与已注册工厂之间的匹配键。 / Lookup key joining a device definition to its registered factory.</param>
    /// <param name="role">传给 AddDfuiCommunicationSessionFactory 的 string 输入。 / string input to AddDfuiCommunicationSessionFactory.</param>
    /// <param name="transport">选择会话使用的传输方式，须与工厂声明的能力匹配。 / Session transport that must match the capabilities of the selected factory.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    public static IServiceCollection AddDfuiCommunicationSessionFactory(this IServiceCollection services, Type factoryType,
        string capabilityId, string role, string transport)
        => AddDfuiCommunicationSessionFactory(services, factoryType, capabilityId, role, transport, CommunicationIoKind.SynchronousFallback);

    /// <summary>
    /// 将 Dfui Communication Session Factory 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Communication Session Factory in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
    /// <param name="factoryType">传给 AddDfuiCommunicationSessionFactory 的 Type 输入。 / Type input to AddDfuiCommunicationSessionFactory.</param>
    /// <param name="capabilityId">设备定义与已注册工厂之间的匹配键。 / Lookup key joining a device definition to its registered factory.</param>
    /// <param name="role">传给 AddDfuiCommunicationSessionFactory 的 string 输入。 / string input to AddDfuiCommunicationSessionFactory.</param>
    /// <param name="transport">选择会话使用的传输方式，须与工厂声明的能力匹配。 / Session transport that must match the capabilities of the selected factory.</param>
    /// <param name="commandIoKind">传给 AddDfuiCommunicationSessionFactory 的 CommunicationIoKind 输入。 / CommunicationIoKind input to AddDfuiCommunicationSessionFactory.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    public static IServiceCollection AddDfuiCommunicationSessionFactory(this IServiceCollection services, Type factoryType,
        string capabilityId, string role, string transport, CommunicationIoKind commandIoKind)
        => AddDfuiCommunicationSessionFactory(services, factoryType, capabilityId, role, transport, commandIoKind, CommunicationIoKind.SynchronousFallback);

    /// <summary>
    /// 将 Dfui Communication Session Factory 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Communication Session Factory in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="factoryType">传给 CommunicationSessionRegistration 的 Type 输入。不可为空。 / Type input to CommunicationSessionRegistration. Required.</param>
    /// <param name="capabilityId">设备定义与已注册工厂之间的匹配键。 / Lookup key joining a device definition to its registered factory.</param>
    /// <param name="role">传给 CommunicationSessionCapability 的 string 输入。 / string input to CommunicationSessionCapability.</param>
    /// <param name="transport">选择会话使用的传输方式，须与工厂声明的能力匹配。 / Session transport that must match the capabilities of the selected factory.</param>
    /// <param name="commandIoKind">传给 CommunicationSessionRegistration 的 CommunicationIoKind 输入。 / CommunicationIoKind input to CommunicationSessionRegistration.</param>
    /// <param name="readIoKind">传给 CommunicationSessionRegistration 的 CommunicationIoKind 输入。 / CommunicationIoKind input to CommunicationSessionRegistration.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(commandIoKind)</c>, <c>!Enum.IsDefined(readIoKind)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(commandIoKind)</c>, <c>!Enum.IsDefined(readIoKind)</c>.</exception>
    /// <exception cref="ArgumentException">AddDfuiCommunicationSessionFactory 的输入不符合范围或格式要求。 / Invalid input range or format for AddDfuiCommunicationSessionFactory.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiCommunicationSessionFactory(this IServiceCollection services, Type factoryType,
        string capabilityId, string role, string transport, CommunicationIoKind commandIoKind, CommunicationIoKind readIoKind)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(factoryType);
        if (!Enum.IsDefined(commandIoKind)) throw new ArgumentOutOfRangeException(nameof(commandIoKind));
        if (!Enum.IsDefined(readIoKind)) throw new ArgumentOutOfRangeException(nameof(readIoKind));
        if (!factoryType.IsClass || factoryType.IsAbstract || factoryType.ContainsGenericParameters ||
            !typeof(ICommunicationSessionFactory).IsAssignableFrom(factoryType))
            throw new ArgumentException("A closed concrete session factory type is required.", nameof(factoryType));
        var capability = new CommunicationSessionCapability(capabilityId, role, transport);
        if (services.LastOrDefault(d => d.ServiceType == factoryType && !d.IsKeyedService) is { Lifetime: ServiceLifetime.Singleton })
            throw new ArgumentException("Active session factories must use scoped or transient ownership, not root singleton registration.", nameof(factoryType));
        services.AddDfuiCommunication();
        var existing = services.Where(d => d.ServiceType == typeof(CommunicationSessionRegistration))
            .Select(d => d.ImplementationInstance).OfType<CommunicationSessionRegistration>();
        if (existing.Any(r => r.FactoryType == factoryType && r.Capability.Id == capabilityId &&
                             r.Capability.Role == role && r.Capability.Transport == transport && r.CommandIoKind == commandIoKind && r.ReadIoKind == readIoKind)) return services;
        services.TryAdd(ServiceDescriptor.Scoped(factoryType, factoryType));
        services.AddSingleton(new CommunicationSessionRegistration(factoryType, capability, commandIoKind, readIoKind));
        return services;
    }

    private sealed class CommunicationCoreRegistration { }
}
