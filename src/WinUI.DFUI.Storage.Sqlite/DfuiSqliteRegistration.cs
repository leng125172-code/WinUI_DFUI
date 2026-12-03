using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Diagnostics;

namespace WinUI.DFUI.Storage;

public static class DfuiSqliteRegistration
{
    public static IHostApplicationBuilder AddDfuiSqlite(this IHostApplicationBuilder builder,
        Action<DfuiSqliteOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddWinUiDfui();
        if (!builder.Services.Any(descriptor => descriptor.ServiceType == typeof(SqliteConfigurationRegistration)))
        {
            builder.Services.AddSingleton(new SqliteConfigurationRegistration());
            builder.Services.Configure<DfuiSqliteOptions>(builder.Configuration.GetSection("DfuiStorage"));
            builder.Services.Configure<DfuiSqliteOptions>(builder.Configuration.GetSection("DfuiSqlite"));
        }
        builder.Services.AddDfuiSqlite(configure);
        return builder;
    }

    public static IServiceCollection AddDfuiSqlite(this IServiceCollection services, Action<DfuiSqliteOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddWinUiDfui();
        if (configure is not null)
            services.Configure(configure);
        if (services.Any(descriptor => descriptor.ServiceType == typeof(SqliteServicesRegistration)))
            return services;
        services.AddSingleton(new SqliteServicesRegistration());
        services.AddOptions<DfuiSqliteOptions>()
            .Validate(options => options.TelemetryRetention is null ||
                (options.TelemetryRetention > TimeSpan.Zero && options.TelemetryMaintenanceInterval > TimeSpan.Zero
                 && options.TelemetryMaintenanceInterval.TotalMilliseconds < uint.MaxValue),
                "Enabled telemetry retention requires positive durations and a supported timer interval.");
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiSqliteMigration, CoreDfuiSqliteMigration>());
        services.TryAddSingleton<DfuiSqliteStore>();
        services.TryAddSingleton<IDfuiSqliteStore>(provider => provider.GetRequiredService<DfuiSqliteStore>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiDiagnosticsSource, DfuiSqliteDiagnosticsSource>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, DfuiSqliteWriterService>());
        services.AddDfuiStartupTask<DfuiSqliteStartupTask>();
        return services;
    }

    public static IServiceCollection ConfigureDfuiSqlite(this IServiceCollection services, Action<DfuiSqliteOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        return services.Configure(configure);
    }

    /// <summary>Supplies the database password from the host's secret provider at storage initialization.</summary>
    public static IServiceCollection AddDfuiSqliteEncryption(this IServiceCollection services, Func<IServiceProvider, string> getPassword)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(getPassword);
        services.AddDfuiSqlite();
        services.TryAddSingleton(new SqliteEncryptionRegistration(getPassword));
        return services;
    }

    public static IServiceCollection AddDfuiSqliteTelemetry(this IServiceCollection services)
    {
        services.AddDfuiSqlite();
        services.TryAddSingleton(new SqliteTelemetryModule());
        services.TryAddSingleton<IDfuiTelemetryStore>(provider => provider.GetRequiredService<DfuiSqliteStore>());
        return services;
    }

    public static IServiceCollection AddDfuiSqliteAudit(this IServiceCollection services)
    {
        services.AddDfuiSqlite();
        services.TryAddSingleton(new SqliteAuditModule());
        services.TryAddSingleton<IDfuiAuditStore>(provider => provider.GetRequiredService<DfuiSqliteStore>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiReAuthAuditSink, DfuiSqliteReAuthAuditSink>());
        services.AddDfuiStartupTask<DfuiAuditSessionTask>();
        return services;
    }

    public static IServiceCollection AddDfuiSqliteBatchWriter<TRecord, TWriter>(this IServiceCollection services)
        where TWriter : class, IDfuiBatchWriter<TRecord>
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddDfuiSqlite();
        services.TryAddSingleton<IDfuiBatchWriter<TRecord>, TWriter>();
        return services;
    }

    public static IServiceCollection AddDfuiSqliteMigration<TMigration>(this IServiceCollection services)
        where TMigration : class, IDfuiSqliteMigration
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiSqliteMigration, TMigration>());
        return services;
    }

    private sealed class SqliteConfigurationRegistration;
    private sealed class SqliteServicesRegistration;
}

internal sealed class SqliteTelemetryModule;
internal sealed class SqliteAuditModule;
internal sealed record SqliteEncryptionRegistration(Func<IServiceProvider, string> GetPassword);
