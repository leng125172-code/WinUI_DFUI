// ============================================================================
// 文件名称 / File Name   : DfuiSqliteRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 SqliteRegistration 中的SQLite 读写与事务。
//                          Handles SQLite access and transactions in SqliteRegistration.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 SqliteRegistration 的数据边界。
//                          Coordinates data exchanged with SqliteRegistration in Storage.
// 关键约束 / Constraints : 以事务提交作为持久化边界，释放连接前结束读写。
//                          Use commit as the durability boundary and finish outstanding work before closing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Diagnostics;

namespace WinUI.DFUI.Storage;

/// <summary>
/// 处理 SqliteRegistration 中的SQLite 读写与事务。
/// <para>Handles SQLite access and transactions in SqliteRegistration.</para>
/// </summary>
public static class DfuiSqliteRegistration
{
    /// <summary>
    /// DfuiSqliteRegistration 处理 Add Dfui Sqlite 时使用 AddWinUiDfui，结果受本次调用上下文约束。
    /// <para>Uses AddWinUiDfui in the DfuiSqliteRegistration path for add dfui sqlite.</para>
    /// </summary>
    /// <param name="builder">本次调用的 builder 输入，按 IHostApplicationBuilder 约定处理。不可为空。 / IHostApplicationBuilder input for builder in this operation. Required.</param>
    /// <param name="configure">应用于当前配置的调用方委托。省略时为 <c>null</c>。 / Caller delegate applied to this configuration. Defaults to <c>null</c>.</param>
    /// <returns>供调用方继续处理的 IHostApplicationBuilder 结果。 / IHostApplicationBuilder result for the caller of add dfui sqlite.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    /// <summary>
    /// 将 Dfui Sqlite 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Sqlite in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="configure">应用于当前配置的调用方委托。省略时为 <c>null</c>。 / Caller delegate applied to this configuration. Defaults to <c>null</c>.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    /// <summary>
    /// DfuiSqliteRegistration 处理 Configure Dfui Sqlite 时使用 Configure，结果受本次调用上下文约束。
    /// <para>Uses Configure in the DfuiSqliteRegistration path for configure dfui sqlite.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="configure">应用于当前配置的调用方委托。不可为空。 / Caller delegate applied to this configuration. Required.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection ConfigureDfuiSqlite(this IServiceCollection services, Action<DfuiSqliteOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        return services.Configure(configure);
    }

    /// <summary>
    /// 将 Dfui Sqlite Encryption 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Supplies the database password from the host's secret provider at storage initialization.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="getPassword">本次调用使用的 getPassword 委托，由调用方提供。不可为空。 / Caller-provided delegate for get password. Required.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiSqliteEncryption(this IServiceCollection services, Func<IServiceProvider, string> getPassword)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(getPassword);
        services.AddDfuiSqlite();
        services.TryAddSingleton(new SqliteEncryptionRegistration(getPassword));
        return services;
    }

    /// <summary>
    /// 将 Dfui Sqlite Telemetry 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Sqlite Telemetry in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    public static IServiceCollection AddDfuiSqliteTelemetry(this IServiceCollection services)
    {
        services.AddDfuiSqlite();
        services.TryAddSingleton(new SqliteTelemetryModule());
        services.TryAddSingleton<IDfuiTelemetryStore>(provider => provider.GetRequiredService<DfuiSqliteStore>());
        return services;
    }

    /// <summary>
    /// 将 Dfui Sqlite Audit 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Sqlite Audit in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    public static IServiceCollection AddDfuiSqliteAudit(this IServiceCollection services)
    {
        services.AddDfuiSqlite();
        services.TryAddSingleton(new SqliteAuditModule());
        services.TryAddSingleton<IDfuiAuditStore>(provider => provider.GetRequiredService<DfuiSqliteStore>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiReAuthAuditSink, DfuiSqliteReAuthAuditSink>());
        services.AddDfuiStartupTask<DfuiAuditSessionTask>();
        return services;
    }

    /// <summary>
    /// 将 Dfui Sqlite Batch Writer 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Sqlite Batch Writer in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <typeparam name="TRecord">约束 AddDfuiSqliteBatchWriter 所用的 TRecord 类型。 / Type used for the TRecord contract in AddDfuiSqliteBatchWriter.</typeparam>
    /// <typeparam name="TWriter">约束 AddDfuiSqliteBatchWriter 所用的 TWriter 类型。 / Type used for the TWriter contract in AddDfuiSqliteBatchWriter.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiSqliteBatchWriter<TRecord, TWriter>(this IServiceCollection services)
        where TWriter : class, IDfuiBatchWriter<TRecord>
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddDfuiSqlite();
        services.TryAddSingleton<IDfuiBatchWriter<TRecord>, TWriter>();
        return services;
    }

    /// <summary>
    /// 将 Dfui Sqlite Migration 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Sqlite Migration in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <typeparam name="TMigration">约束 AddDfuiSqliteMigration 所用的 TMigration 类型。 / Type used for the TMigration contract in AddDfuiSqliteMigration.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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
