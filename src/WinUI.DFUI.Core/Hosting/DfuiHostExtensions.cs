// ============================================================================
// 文件名称 / File Name   : DfuiHostExtensions.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 HostExtensions 中的界面文本与格式化。
//                          Handles UI text and formatting in HostExtensions.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 HostExtensions 的数据边界。
//                          Coordinates data exchanged with HostExtensions in Hosting.
// 关键约束 / Constraints : 显示文本随区域变化，不用作持久化键。
//                          Do not persist localized labels as keys.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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
/// 处理 HostExtensions 中的界面文本与格式化。
/// <para>Dependency injection and host builder extensions for WinUI.DFUI applications.</para>
/// </summary>
public static class DfuiHostExtensions
{
    /// <summary>
    /// 将 Dfui Language Resources 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers the languages found in an application's embedded RESW catalogs. Call before loading XAML so x:Uid uses the selected language.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="assembly">查找嵌入资源或类型的程序集范围。 / Assembly that scopes resource or type lookup.</param>
    /// <param name="resourcePrefix">限定要枚举的语言资源名称前缀。 / Name prefix restricting which localization resources are discovered.</param>
    /// <param name="preferenceFile">记录语言偏好的文件位置，随启动过程重新读取。 / Location of the language preference read during startup.</param>
    /// <param name="startupOverride">仅对启动选择生效的显式设置，优先级高于默认值。省略时为 <c>null</c>。 / Explicit startup choice overriding the default selection. Defaults to <c>null</c>.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    /// <summary>
    /// DfuiHostExtensions 处理 Add Win Ui Dfui 时使用 Any，结果受本次调用上下文约束。
    /// <para>Uses Any in the DfuiHostExtensions path for add win ui dfui.</para>
    /// </summary>
    /// <param name="builder">本次调用的 builder 输入，按 IHostApplicationBuilder 约定处理。不可为空。 / IHostApplicationBuilder input for builder in this operation. Required.</param>
    /// <param name="configure">应用于当前配置的调用方委托。省略时为 <c>null</c>。 / Caller delegate applied to this configuration. Defaults to <c>null</c>.</param>
    /// <returns>供调用方继续处理的 IHostApplicationBuilder 结果。 / IHostApplicationBuilder result for the caller of add win ui dfui.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    /// <summary>
    /// 将 Win Ui Dfui 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Win Ui Dfui in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="configure">应用于当前配置的调用方委托。省略时为 <c>null</c>。 / Caller delegate applied to this configuration. Defaults to <c>null</c>.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    /// <summary>
    /// 将 Dfui Window 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Window in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <typeparam name="TWindow">约束 AddDfuiWindow 所用的 TWindow 类型。 / Type used for the TWindow contract in AddDfuiWindow.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    public static IServiceCollection AddDfuiWindow<TWindow>(this IServiceCollection services) where TWindow : Window =>
        services.AddDfuiWindow<TWindow>(ServiceLifetime.Singleton);

    /// <summary>
    /// 将 Dfui Window 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Window in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <typeparam name="TWindow">约束 AddDfuiWindow 所用的 TWindow 类型。 / Type used for the TWindow contract in AddDfuiWindow.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="lifetime">本次调用的 lifetime 输入，按 ServiceLifetime 约定处理。 / ServiceLifetime input for lifetime in this operation.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiWindow<TWindow>(this IServiceCollection services, ServiceLifetime lifetime)
        where TWindow : Window
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAdd(ServiceDescriptor.Describe(typeof(TWindow), typeof(TWindow), lifetime));
        return services;
    }

    /// <summary>
    /// 将 Dfui Page 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers a WinUI page/view in DI and maps it in <see cref="IDfuiPageRegistry"/> so <see cref="IDfuiPageFactory"/> can instantiate it with its registered view model.</para>
    /// </summary>
    /// <typeparam name="TPage">约束 AddDfuiPage 所用的 TPage 类型。 / Type used for the TPage contract in AddDfuiPage.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="key">传给 IsNullOrWhiteSpace 的 string? 输入。省略时为 <c>null</c>。 / string? input to IsNullOrWhiteSpace. Defaults to <c>null</c>.</param>
    /// <param name="lifetime">本次调用的 lifetime 输入，按 ServiceLifetime 约定处理。省略时为 <c>ServiceLifetime.Transient</c>。 / ServiceLifetime input for lifetime in this operation. Defaults to <c>ServiceLifetime.Transient</c>.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    /// <summary>
    /// 将 Dfui Page 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Page in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <typeparam name="TPage">约束 AddDfuiPage 所用的 TPage 类型。 / Type used for the TPage contract in AddDfuiPage.</typeparam>
    /// <typeparam name="TViewModel">约束 AddDfuiPage 所用的 TViewModel 类型。 / Type used for the TViewModel contract in AddDfuiPage.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="key">传给 IsNullOrWhiteSpace 的 string? 输入。省略时为 <c>null</c>。 / string? input to IsNullOrWhiteSpace. Defaults to <c>null</c>.</param>
    /// <param name="lifetime">本次调用的 lifetime 输入，按 ServiceLifetime 约定处理。省略时为 <c>ServiceLifetime.Transient</c>。 / ServiceLifetime input for lifetime in this operation. Defaults to <c>ServiceLifetime.Transient</c>.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    /// <summary>
    /// 将 Dfui Startup Task 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Startup Task in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <typeparam name="TTask">约束 AddDfuiStartupTask 所用的 TTask 类型。 / Type used for the TTask contract in AddDfuiStartupTask.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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
    /// 将 Dfui Authenticator 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers a custom credential validator for <see cref="IDfuiAuthService"/>.</para>
    /// </summary>
    /// <typeparam name="TAuthenticator">约束 AddDfuiAuthenticator 所用的 TAuthenticator 类型。 / Type used for the TAuthenticator contract in AddDfuiAuthenticator.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiAuthenticator<TAuthenticator>(this IServiceCollection services)
        where TAuthenticator : class, IDfuiAuthenticator
    {
        ArgumentNullException.ThrowIfNull(services);
        services.Replace(ServiceDescriptor.Singleton<IDfuiAuthenticator, TAuthenticator>());
        return services;
    }

    /// <summary>
    /// 将 Dfui Authorization Policy 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Replaces the host's named-permission policy.</para>
    /// </summary>
    /// <typeparam name="TPolicy">约束 AddDfuiAuthorizationPolicy 所用的 TPolicy 类型。 / Type used for the TPolicy contract in AddDfuiAuthorizationPolicy.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiAuthorizationPolicy<TPolicy>(this IServiceCollection services)
        where TPolicy : class, IDfuiAuthorizationPolicy
    {
        ArgumentNullException.ThrowIfNull(services);
        services.Replace(ServiceDescriptor.Singleton<IDfuiAuthorizationPolicy, TPolicy>());
        return services;
    }

    /// <summary>
    /// DfuiHostExtensions 处理 Configure Dfui Storage 时使用 Configure，结果受本次调用上下文约束。
    /// <para>Configures the local data directory and JSON preferences.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="configure">应用于当前配置的调用方委托。不可为空。 / Caller delegate applied to this configuration. Required.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection ConfigureDfuiStorage(
        this IServiceCollection services,
        Action<DfuiStorageOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        services.Configure(configure);
        return services;
    }

    /// <summary>
    /// DfuiHostExtensions 处理 Add Dfui Writable Options 时使用 IsApplicationSection，结果受本次调用上下文约束。
    /// <para>Binds a consumer options section and exposes its local writable preferences.</para>
    /// </summary>
    /// <typeparam name="T">约束 AddDfuiWritableOptions 所用的 T 类型。 / Type used for the T contract in AddDfuiWritableOptions.</typeparam>
    /// <param name="builder">传给 Bind 的 IHostApplicationBuilder 输入。不可为空。 / IHostApplicationBuilder input to Bind. Required.</param>
    /// <param name="section">传给 GetSection 的 string 输入。 / string input to GetSection.</param>
    /// <returns>供调用方继续处理的 IHostApplicationBuilder 结果。 / IHostApplicationBuilder result for the caller of add dfui writable options.</returns>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>!DfuiPreferencesConfiguration.IsApplicationSection(section)</c>。 / Rejected when a guard holds, including <c>!DfuiPreferencesConfiguration.IsApplicationSection(section)</c>.</exception>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>!string.Equals(existing.Section, section, StringComparison.OrdinalIgnoreCase)</c>。 / Rejected when a guard holds, including <c>!string.Equals(existing.Section, section, StringComparison.OrdinalIgnoreCase)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    /// <summary>
    /// 将 Dfui Config Migration 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers a consumer's versioned JSON settings migration.</para>
    /// </summary>
    /// <typeparam name="TMigration">约束 AddDfuiConfigMigration 所用的 TMigration 类型。 / Type used for the TMigration contract in AddDfuiConfigMigration.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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
