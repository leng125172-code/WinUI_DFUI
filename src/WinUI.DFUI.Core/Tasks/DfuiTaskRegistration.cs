// ============================================================================
// 文件名称 / File Name   : DfuiTaskRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Tasks
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiTaskService.cs 拆分 / Extracted from IDfuiTaskService.cs
// 功能说明 / Description : 为 IDfuiTaskService 提供 AddDfuiTasks, AddDfuiTask, InvalidOperationException 操作，调用范围由 DfuiTaskRegistration 限定。
//                          Provides AddDfuiTasks, AddDfuiTask, InvalidOperationException operations for IDfuiTaskService through DfuiTaskRegistration.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 在 Tasks 内协调调用方和 TaskService 的数据边界。
//                          Coordinates data exchanged with TaskService in Tasks.
// 关键约束 / Constraints : 取消请求与执行结束分别记录，释放资源前等待在途工作。
//                          Distinguish cancellation requests from completion and drain work before release.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Threading.Channels;
using WinUI.DFUI.Messaging;

namespace WinUI.DFUI.Tasks;

/// <summary>
/// 在 TaskService 中隔离 DfuiTaskRegistration 的后台任务与进度。
/// <para>Isolates background tasks and progress for DfuiTaskRegistration within TaskService.</para>
/// </summary>
public static class DfuiTaskRegistration
{
    /// <summary>
    /// 将 Dfui Tasks 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Tasks in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="configure">应用于当前配置的调用方委托。省略时为 <c>null</c>。 / Caller delegate applied to this configuration. Defaults to <c>null</c>.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiTasks(this IServiceCollection services, Action<DfuiTaskOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddDfuiMessaging();
        services.AddOptions<DfuiTaskOptions>();
        if (configure is not null) services.Configure(configure);
        services.TryAddSingleton<DfuiTaskService>();
        services.TryAddSingleton<IDfuiTaskService>(provider => provider.GetRequiredService<DfuiTaskService>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, DfuiTaskHostedService>());
        return services;
    }

    /// <summary>
    /// 将 Dfui Task 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Task in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <typeparam name="TTask">约束 AddDfuiTask 所用的 TTask 类型。 / Type used for the TTask contract in AddDfuiTask.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="definitionId">传给 TaskDefinition 的 string 输入。不可为空。 / string input to TaskDefinition. Required.</param>
    /// <param name="maxConcurrency">传给 ThrowIfLessThan 的 int 输入。省略时为 <c>1</c>。 / int input to ThrowIfLessThan. Defaults to <c>1</c>.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>previous.TaskType != typeof(TTask) || previous.MaxConcurrency != maxConcurrency</c>。 / Rejected when a guard holds, including <c>previous.TaskType != typeof(TTask) || previous.MaxConcurrency != maxConcurrency</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiTask<TTask>(this IServiceCollection services, string definitionId,
        int maxConcurrency = 1) where TTask : class, IDfuiTask
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(definitionId);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxConcurrency, 1);
        var previous = services.Select(item => item.ImplementationInstance).OfType<TaskDefinition>()
            .FirstOrDefault(item => item.Id == definitionId);
        if (previous is not null)
        {
            if (previous.TaskType != typeof(TTask) || previous.MaxConcurrency != maxConcurrency)
                throw new InvalidOperationException($"Conflicting runtime task definition: {definitionId}.");
            return services;
        }
        services.AddDfuiTasks();
        services.TryAddTransient<TTask>();
        services.AddSingleton(new TaskDefinition(definitionId, typeof(TTask), maxConcurrency));
        return services;
    }
}
