// ============================================================================
// 文件名称 / File Name   : DfuiDiagnosticsRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Diagnostics
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiDiagnosticsBundleService.cs 拆分 / Extracted from IDfuiDiagnosticsBundleService.cs
// 功能说明 / Description : 为 IDfuiDiagnosticsBundleService 提供 AddDfuiDiagnosticsBundles 操作，调用范围由 DfuiDiagnosticsRegistration 限定。
//                          Provides AddDfuiDiagnosticsBundles operations for IDfuiDiagnosticsBundleService through DfuiDiagnosticsRegistration.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 在 Diagnostics 内协调调用方和 DiagnosticsBundleService 的数据边界。
//                          Coordinates data exchanged with DiagnosticsBundleService in Diagnostics.
// 关键约束 / Constraints : 诊断输出仅保留排查所需信息，避免记录凭据。
//                          Limit output to useful diagnostics and exclude credentials.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Diagnostics;

/// <summary>
/// 在 DiagnosticsBundleService 中隔离 DfuiDiagnosticsRegistration 的诊断材料与导出。
/// <para>Isolates diagnostic records and export for DfuiDiagnosticsRegistration within DiagnosticsBundleService.</para>
/// </summary>
public static class DfuiDiagnosticsRegistration
{
    /// <summary>
    /// 将 Dfui Diagnostics Bundles 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Diagnostics Bundles in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="configure">应用于当前配置的调用方委托。省略时为 <c>null</c>。 / Caller delegate applied to this configuration. Defaults to <c>null</c>.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiDiagnosticsBundles(this IServiceCollection services,
        Action<DfuiDiagnosticsBundleOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddWinUiDfui();
        services.AddOptions<DfuiDiagnosticsBundleOptions>();
        if (configure is not null) services.Configure(configure);
        services.TryAddSingleton<IDfuiDiagnosticsBundleService, DfuiDiagnosticsBundleService>();
        return services;
    }
}
