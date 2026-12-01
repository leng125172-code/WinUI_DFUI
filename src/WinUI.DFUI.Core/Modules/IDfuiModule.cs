using Microsoft.Extensions.DependencyInjection;

namespace WinUI.DFUI.Modules;

/// <summary>Composes service, page, message-handler and task registrations before building the host.</summary>
public interface IDfuiModule
{
    void ConfigureServices(IServiceCollection services);
}

public static class DfuiModuleRegistration
{
    /// <summary>Applies a parameterless module once. Failed module configuration leaves the collection unchanged.</summary>
    public static IServiceCollection AddDfuiModule<TModule>(this IServiceCollection services)
        where TModule : class, IDfuiModule, new()
    {
        ArgumentNullException.ThrowIfNull(services);
        var existing = services.Select(item => item.ImplementationInstance).OfType<Registration<TModule>>().FirstOrDefault();
        if (existing is not null)
        {
            if (existing.Configuring)
                throw new InvalidOperationException($"Circular DFUI module configuration: {typeof(TModule).FullName}.");
            return services;
        }

        IServiceCollection staged = new ServiceCollection();
        foreach (var descriptor in services)
            staged.Add(descriptor);
        var registration = new Registration<TModule>();
        staged.AddSingleton(registration);
        new TModule().ConfigureServices(staged);
        registration.Configuring = false;
        services.Clear();
        foreach (var descriptor in staged)
            services.Add(descriptor);
        return services;
    }

    private sealed class Registration<TModule>
    {
        public bool Configuring { get; set; } = true;
    }
}
