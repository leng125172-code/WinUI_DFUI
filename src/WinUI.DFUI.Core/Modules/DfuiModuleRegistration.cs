// ============================================================================
// 文件名称 / File Name   : DfuiModuleRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Modules
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiModule.cs 拆分 / Extracted from IDfuiModule.cs
// 功能说明 / Description : 处理 Module 中的模块服务与调用契约。
//                          Handles module contracts and services in Module.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 在 Modules 内协调调用方和 Module 的数据边界。
//                          Coordinates data exchanged with Module in Modules.
// 关键约束 / Constraints : 保持服务生命周期和调用方作用域一致，禁止隐式启动额外宿主。
//                          Match service lifetime to its owner without implicitly starting another host.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;

namespace WinUI.DFUI.Modules;

/// <summary>
/// 处理 Module 中的模块服务与调用契约。
/// <para>Handles module contracts and services in Module.</para>
/// </summary>
public static class DfuiModuleRegistration
{
    /// <summary>
    /// 将 Dfui Module 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Applies a parameterless module once. Failed module configuration leaves the collection unchanged.</para>
    /// </summary>
    /// <typeparam name="TModule">约束 AddDfuiModule 所用的 TModule 类型。 / Type used for the TModule contract in AddDfuiModule.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>existing.Configuring</c>。 / Rejected when a guard holds, including <c>existing.Configuring</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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
        /// <summary>
        /// 供 Registration 在处理 Configuring 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for configuring in Registration. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Configuring { get; set; } = true;
    }
}
