using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

public static class CommunicationServiceCollectionExtensions
{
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

    public static IServiceCollection AddDfuiCommunicationSessionFactory<TFactory>(this IServiceCollection services,
        string capabilityId, string role, string transport) where TFactory : class, ICommunicationSessionFactory
        => AddDfuiCommunicationSessionFactory(services, typeof(TFactory), capabilityId, role, transport);

    public static IServiceCollection AddDfuiCommunicationSessionFactory<TFactory>(this IServiceCollection services,
        string capabilityId, string role, string transport, CommunicationIoKind commandIoKind) where TFactory : class, ICommunicationSessionFactory
        => AddDfuiCommunicationSessionFactory(services, typeof(TFactory), capabilityId, role, transport, commandIoKind);

    public static IServiceCollection AddDfuiCommunicationSessionFactory<TFactory>(this IServiceCollection services,
        string capabilityId, string role, string transport, CommunicationIoKind commandIoKind, CommunicationIoKind readIoKind)
        where TFactory : class, ICommunicationSessionFactory
        => AddDfuiCommunicationSessionFactory(services, typeof(TFactory), capabilityId, role, transport, commandIoKind, readIoKind);

    public static IServiceCollection AddDfuiCommunicationSessionFactory(this IServiceCollection services, Type factoryType,
        string capabilityId, string role, string transport)
        => AddDfuiCommunicationSessionFactory(services, factoryType, capabilityId, role, transport, CommunicationIoKind.SynchronousFallback);

    public static IServiceCollection AddDfuiCommunicationSessionFactory(this IServiceCollection services, Type factoryType,
        string capabilityId, string role, string transport, CommunicationIoKind commandIoKind)
        => AddDfuiCommunicationSessionFactory(services, factoryType, capabilityId, role, transport, commandIoKind, CommunicationIoKind.SynchronousFallback);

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

internal sealed record CommunicationSessionRegistration(Type FactoryType, CommunicationSessionCapability Capability,
    CommunicationIoKind CommandIoKind, CommunicationIoKind ReadIoKind);

internal sealed class CommunicationFactoryOwnership(ServiceDescriptor[] descriptors)
{
    public bool HasRootFactory(Type factory) =>
        descriptors.LastOrDefault(d => d.ServiceType == factory && !d.IsKeyedService)?.Lifetime == ServiceLifetime.Singleton;
}

internal sealed class CommunicationOptionsValidator(IEnumerable<CommunicationSessionRegistration> registrations,
    CommunicationConfigurationState state, CommunicationFactoryOwnership ownership)
    : IValidateOptions<CommunicationOptions>
{
    private readonly CommunicationSessionRegistration[] _registrations = registrations.ToArray();

    public ValidateOptionsResult Validate(string? name, CommunicationOptions options)
    {
        if (name is not null && name != Options.DefaultName) return ValidateOptionsResult.Skip;
        if (options.EnableConnections && _registrations.Any(r => ownership.HasRootFactory(r.FactoryType)))
            return ValidateOptionsResult.Fail("Active session factories must use scoped or transient ownership; a later module registered a root singleton factory.");
        var result = options.Compile(_registrations);
        if (result.Succeeded) state.PublishOnce(options.Snapshot);
        return result;
    }
}
