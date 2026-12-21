// ============================================================================
// 文件名称 / File Name   : DfuiLogRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Logging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiLogBuffer.cs 拆分 / Extracted from DfuiLogBuffer.cs
// 功能说明 / Description : 为 DfuiLogBuffer 提供 AddDfuiLogBuffer 操作，调用范围由 DfuiLogRegistration 限定。
//                          Provides AddDfuiLogBuffer operations for DfuiLogBuffer through DfuiLogRegistration.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Logging 内协调调用方和 LogBuffer 的数据边界。
//                          Coordinates data exchanged with LogBuffer in Logging.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml.Data;

namespace WinUI.DFUI.Logging;

/// <summary>
/// 在 LogBuffer 中隔离 DfuiLogRegistration 的日志记录与显示。
/// <para>Isolates log capture and display for DfuiLogRegistration within LogBuffer.</para>
/// </summary>
public static class DfuiLogRegistration
{
    /// <summary>
    /// 将 Dfui Log Buffer 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Add once per host. Configuration delegates compose; duplicate calls share one buffer/provider.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="configure">应用于当前配置的调用方委托。省略时为 <c>null</c>。 / Caller delegate applied to this configuration. Defaults to <c>null</c>.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiLogBuffer(this IServiceCollection services, Action<DfuiLogBufferOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddLogging(); services.AddOptions<DfuiLogBufferOptions>();
        if (configure is not null) services.Configure(configure);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IDfuiLogBuffer, DfuiLogBuffer>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ILoggerProvider, DfuiBufferLoggerProvider>());
        return services;
    }
}
