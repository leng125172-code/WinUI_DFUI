// ============================================================================
// 文件名称 / File Name   : DfuiTrendRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Trends
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiTrendStore.cs 拆分 / Extracted from DfuiTrendStore.cs
// 功能说明 / Description : 为 DfuiTrendStore 提供 AddDfuiTrends 操作，调用范围由 DfuiTrendRegistration 限定。
//                          Provides AddDfuiTrends operations for DfuiTrendStore through DfuiTrendRegistration.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Trends 内协调调用方和 TrendStore 的数据边界。
//                          Coordinates data exchanged with TrendStore in Trends.
// 关键约束 / Constraints : 区分缺失样本和零值，保留采样顺序。
//                          Preserve sample order and distinguish missing readings from zero.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml.Data;
namespace WinUI.DFUI.Trends;

/// <summary>
/// 在 TrendStore 中隔离 DfuiTrendRegistration 的时间序列与趋势曲线。
/// <para>Isolates time series and trend plots for DfuiTrendRegistration within TrendStore.</para>
/// </summary>
public static class DfuiTrendRegistration
{
    /// <summary>
    /// 将 Dfui Trends 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Trends in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="configure">应用于当前配置的调用方委托。省略时为 <c>null</c>。 / Caller delegate applied to this configuration. Defaults to <c>null</c>.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiTrends(this IServiceCollection services,Action<DfuiTrendOptions>? configure=null)
    {ArgumentNullException.ThrowIfNull(services);services.AddOptions<DfuiTrendOptions>();if(configure is not null)services.Configure(configure);services.TryAddSingleton(TimeProvider.System);services.TryAddSingleton<IDfuiTrendStore,DfuiTrendStore>();return services;}
}
