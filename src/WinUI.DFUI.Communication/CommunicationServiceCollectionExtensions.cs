using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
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
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<CommunicationOptions>, CommunicationOptionsValidator>());
            // ValidateOnStart uses IOptionsMonitor. Use the same cache rather than evaluating
            // every module again through the separate IOptions<T> cache.
            services.TryAddSingleton(provider =>
            {
                _ = provider.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue;
                return provider.GetRequiredService<CommunicationConfigurationState>().Snapshot;
            });
        }
        // Core registration is idempotent; module configuration is deliberately cumulative.
        if (configure is not null) services.Configure(configure);
        return services;
    }

    public static IServiceCollection AddDfuiCommunicationSessionFactory<TFactory>(this IServiceCollection services,
        string capabilityId, string role, string transport) where TFactory : class, ICommunicationSessionFactory
        => AddDfuiCommunicationSessionFactory(services, typeof(TFactory), capabilityId, role, transport);

    public static IServiceCollection AddDfuiCommunicationSessionFactory(this IServiceCollection services, Type factoryType,
        string capabilityId, string role, string transport)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(factoryType);
        if (!factoryType.IsClass || factoryType.IsAbstract || factoryType.ContainsGenericParameters ||
            !typeof(ICommunicationSessionFactory).IsAssignableFrom(factoryType))
            throw new ArgumentException("A closed concrete session factory type is required.", nameof(factoryType));
        var capability = new CommunicationSessionCapability(capabilityId, role, transport);
        services.AddDfuiCommunication();
        var existing = services.Where(d => d.ServiceType == typeof(CommunicationSessionRegistration))
            .Select(d => d.ImplementationInstance).OfType<CommunicationSessionRegistration>();
        if (existing.Any(r => r.FactoryType == factoryType && r.Capability.Id == capabilityId &&
                             r.Capability.Role == role && r.Capability.Transport == transport)) return services;
        services.TryAdd(ServiceDescriptor.Singleton(factoryType, factoryType));
        services.AddSingleton(new CommunicationSessionRegistration(factoryType, capability));
        return services;
    }

    private sealed class CommunicationCoreRegistration { }
}

internal sealed record CommunicationSessionRegistration(Type FactoryType, CommunicationSessionCapability Capability);

internal sealed class CommunicationOptionsValidator(IEnumerable<CommunicationSessionRegistration> registrations,
    CommunicationConfigurationState state)
    : IValidateOptions<CommunicationOptions>
{
    private readonly CommunicationSessionRegistration[] _registrations = registrations.ToArray();

    public ValidateOptionsResult Validate(string? name, CommunicationOptions options)
    {
        if (name is not null && name != Options.DefaultName) return ValidateOptionsResult.Skip;
        var result = options.Compile(_registrations);
        if (result.Succeeded) state.PublishOnce(options.Snapshot);
        return result;
    }
}
