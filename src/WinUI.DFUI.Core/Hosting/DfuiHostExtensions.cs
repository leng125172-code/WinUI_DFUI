using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Reflection;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Localization;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Security;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Shortcuts;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// Entry point for creating a Microsoft-recommended <see cref="IHost"/> builder configured for WinUI.DFUI.
/// </summary>
public static class DfuiHost
{
    public static HostApplicationBuilder CreateApplicationBuilder(
        string[]? args = null,
        Action<DfuiHostOptions>? configure = null)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory
        });
        builder.AddWinUiDfui(configure);
        return builder;
    }
}

/// <summary>
/// Dependency injection and host builder extensions for WinUI.DFUI applications.
/// </summary>
public static class DfuiHostExtensions
{
    /// <summary>
    /// Registers the languages found in an application's embedded RESW catalogs.
    /// Call before loading XAML so x:Uid uses the selected language.
    /// </summary>
    public static IServiceCollection AddDfuiLanguageResources(
        this IServiceCollection services, Assembly assembly, string resourcePrefix,
        string preferenceFile, string? startupOverride = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (!services.Any(descriptor => descriptor.ServiceType == typeof(IDfuiLanguageService)))
            services.AddSingleton<IDfuiLanguageService>(new DfuiLanguageService(
                assembly, resourcePrefix, preferenceFile, startupOverride));
        return services;
    }

    public static IHostApplicationBuilder AddWinUiDfui(
        this IHostApplicationBuilder builder,
        Action<DfuiHostOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        if (!builder.Services.Any(descriptor => descriptor.ServiceType == typeof(DfuiConfigurationRegistration)))
        {
            builder.Services.AddSingleton(new DfuiConfigurationRegistration());
            var persistedPreferences = new DfuiPreferencesConfiguration();
            builder.Configuration.Sources.Add(persistedPreferences);
            builder.Services.AddSingleton(persistedPreferences);
            builder.Services.Configure<DfuiHostOptions>(builder.Configuration.GetSection("Dfui"));
            builder.Services.Configure<DfuiStorageOptions>(builder.Configuration.GetSection("DfuiStorage"));
            builder.Services.Configure<DfuiAuthOptions>(builder.Configuration.GetSection("DfuiAuth"));
            builder.Services.Configure<DfuiFileLoggingOptions>(builder.Configuration.GetSection("DfuiLogging"));
        }
        builder.Services.AddWinUiDfui(configure);
        return builder;
    }

    public static IServiceCollection AddWinUiDfui(
        this IServiceCollection services,
        Action<DfuiHostOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (configure is not null)
            services.Configure(configure);
        else
            services.AddOptions<DfuiHostOptions>();

        services.AddOptions<DfuiStorageOptions>();
        services.AddOptions<DfuiWindowPlacementOptions>();
        if (services.Any(descriptor => descriptor.ServiceType == typeof(DfuiServicesRegistration)))
            return services;
        services.AddSingleton(new DfuiServicesRegistration());

        services.AddOptions<DfuiAuthOptions>()
            .Validate(options => options.MaxFailedAttempts >= 0
                && (options.MaxFailedAttempts == 0 || options.LockoutDuration > TimeSpan.Zero)
                && IsSessionTimeoutValid(options.IdleLockTimeout)
                && IsSessionTimeoutValid(options.SessionLifetime),
                "DFUI authentication limits require nonnegative attempt counts, a positive enabled lockout, and positive or infinite session timeouts.");

        services.TryAddSingleton(TimeProvider.System);
        services.AddLogging();
        services.AddOptions<DfuiFileLoggingOptions>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ILoggerProvider, DfuiFileLoggerProvider>());
        services.TryAddSingleton<IDfuiDispatcher, DfuiDispatcher>();
        services.AddDfuiMessaging();
        services.AddDfuiDialogs();
        services.AddDfuiShortcuts();
        services.AddDfuiReAuth();
        services.TryAddSingleton<IDfuiStartupRunner, DfuiStartupRunner>();
        services.TryAddSingleton<IDfuiThemeService, DfuiThemeService>();
        services.TryAddSingleton<DfuiWindowManager>();
        services.TryAddSingleton<DfuiWindowPlacementStore>();
        services.TryAddSingleton<IDfuiWindowManager>(provider => provider.GetRequiredService<DfuiWindowManager>());
        services.TryAddSingleton<IDfuiAuthenticator, DefaultDfuiAuthenticator>();
        services.TryAddSingleton<IDfuiAuthService, DfuiAuthService>();
        services.AddOptions<DfuiAuthorizationOptions>();
        services.TryAddSingleton<IDfuiAuthorizationPolicy, DfuiRoleAuthorizationPolicy>();
        services.TryAddSingleton<IDfuiAuthorizationService, DfuiAuthorizationService>();
        services.TryAddSingleton<IDfuiConfigStore, DfuiJsonConfigStore>();
        services.AddDfuiStartupTask<DfuiStorageStartupTask>();
        services.AddHostedService(provider => provider.GetRequiredService<DfuiStorageStartupTask>());
        services.TryAddSingleton<IDfuiPageRegistry>(sp =>
        {
            var registry = new DfuiPageRegistry();
            foreach (var reg in sp.GetServices<DfuiPageRegistration>())
                registry.Register(reg.Key, reg.PageType);
            return registry;
        });
        services.TryAddSingleton<IDfuiPageFactory, DfuiPageFactory>();
        services.TryAddSingleton<IDfuiNavigationServiceFactory, DfuiNavigationServiceFactory>();
        return services;
    }

    public static IServiceCollection AddDfuiWindow<TWindow>(this IServiceCollection services) where TWindow : Window =>
        services.AddDfuiWindow<TWindow>(ServiceLifetime.Singleton);

    public static IServiceCollection AddDfuiWindow<TWindow>(this IServiceCollection services, ServiceLifetime lifetime)
        where TWindow : Window
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAdd(ServiceDescriptor.Describe(typeof(TWindow), typeof(TWindow), lifetime));
        return services;
    }

    /// <summary>
    /// Registers a WinUI page/view in DI and maps it in <see cref="IDfuiPageRegistry"/> so
    /// <see cref="IDfuiPageFactory"/> can instantiate it with its registered view model.
    /// </summary>
    public static IServiceCollection AddDfuiPage<TPage>(
        this IServiceCollection services,
        string? key = null,
        ServiceLifetime lifetime = ServiceLifetime.Transient)
        where TPage : FrameworkElement
    {
        ArgumentNullException.ThrowIfNull(services);
        string pageKey = string.IsNullOrWhiteSpace(key) ? typeof(TPage).Name : key;
        services.TryAdd(new ServiceDescriptor(typeof(TPage), typeof(TPage), lifetime));
        services.AddSingleton(new DfuiPageRegistration(pageKey, typeof(TPage)));
        return services;
    }

    public static IServiceCollection AddDfuiPage<TPage, TViewModel>(
        this IServiceCollection services,
        string? key = null,
        ServiceLifetime lifetime = ServiceLifetime.Transient)
        where TPage : FrameworkElement
        where TViewModel : class
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAdd(new ServiceDescriptor(typeof(TViewModel), typeof(TViewModel), lifetime));
        services.TryAdd(new ServiceDescriptor(typeof(TPage), typeof(TPage), lifetime));
        string pageKey = string.IsNullOrWhiteSpace(key) ? typeof(TPage).Name : key;
        services.AddSingleton(new DfuiPageRegistration(pageKey, typeof(TPage), typeof(TViewModel)));
        return services;
    }

    public static IServiceCollection AddDfuiStartupTask<TTask>(this IServiceCollection services)
        where TTask : class, IDfuiStartupTask
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddSingleton<TTask>();
        if (!services.Any(descriptor => descriptor.ServiceType == typeof(DfuiStartupTaskRegistration<TTask>)))
        {
            services.AddSingleton(new DfuiStartupTaskRegistration<TTask>());
            services.AddSingleton<IDfuiStartupTask>(sp => sp.GetRequiredService<TTask>());
        }
        return services;
    }

    /// <summary>
    /// Registers a custom credential validator for <see cref="IDfuiAuthService"/>.
    /// </summary>
    public static IServiceCollection AddDfuiAuthenticator<TAuthenticator>(this IServiceCollection services)
        where TAuthenticator : class, IDfuiAuthenticator
    {
        ArgumentNullException.ThrowIfNull(services);
        services.Replace(ServiceDescriptor.Singleton<IDfuiAuthenticator, TAuthenticator>());
        return services;
    }

    /// <summary>Replaces the host's named-permission policy.</summary>
    public static IServiceCollection AddDfuiAuthorizationPolicy<TPolicy>(this IServiceCollection services)
        where TPolicy : class, IDfuiAuthorizationPolicy
    {
        ArgumentNullException.ThrowIfNull(services);
        services.Replace(ServiceDescriptor.Singleton<IDfuiAuthorizationPolicy, TPolicy>());
        return services;
    }

    /// <summary>
    /// Configures the local data directory and JSON preferences.
    /// </summary>
    public static IServiceCollection ConfigureDfuiStorage(
        this IServiceCollection services,
        Action<DfuiStorageOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        services.Configure(configure);
        return services;
    }

    /// <summary>Binds a consumer options section and exposes its local writable preferences.</summary>
    public static IHostApplicationBuilder AddDfuiWritableOptions<T>(this IHostApplicationBuilder builder, string section)
        where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(builder);
        if (!DfuiPreferencesConfiguration.IsApplicationSection(section))
            throw new ArgumentException("Use a nonempty top-level application settings section.", nameof(section));
        builder.AddWinUiDfui();

        var source = builder.Configuration.Sources.OfType<DfuiPreferencesConfiguration>().Single();
        if (!ReferenceEquals(source, builder.Configuration.Sources.Last()))
        {
            builder.Configuration.Sources.Remove(source);
            builder.Configuration.Sources.Add(source);
        }

        if (builder.Services.FirstOrDefault(descriptor => descriptor.ServiceType == typeof(DfuiWritableOptionsRegistration<T>))
            ?.ImplementationInstance is DfuiWritableOptionsRegistration<T> existing)
        {
            if (!string.Equals(existing.Section, section, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Writable options {typeof(T).Name} are already bound to {existing.Section}.");
            return builder;
        }

        builder.Services.AddSingleton(new DfuiWritableOptionsRegistration<T>(section));
        builder.Services.AddOptions<T>().Bind(builder.Configuration.GetSection(section));
        builder.Services.TryAddSingleton<IDfuiWritableOptions<T>>(services => new DfuiWritableOptions<T>(
            services.GetRequiredService<IConfiguration>(), services.GetRequiredService<IDfuiConfigStore>(), section));
        return builder;
    }

    /// <summary>Registers a consumer's versioned JSON settings migration.</summary>
    public static IServiceCollection AddDfuiConfigMigration<TMigration>(this IServiceCollection services)
        where TMigration : class, IDfuiConfigMigration
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiConfigMigration, TMigration>());
        return services;
    }

    private static bool IsSessionTimeoutValid(TimeSpan value) => value > TimeSpan.Zero || value == Timeout.InfiniteTimeSpan;

    private sealed class DfuiServicesRegistration;
    private sealed class DfuiConfigurationRegistration;
    private sealed record DfuiWritableOptionsRegistration<T>(string Section);
    private sealed class DfuiStartupTaskRegistration<TTask> where TTask : IDfuiStartupTask;
}

internal sealed record DfuiPageRegistration(string Key, Type PageType, Type? ViewModelType = null);
