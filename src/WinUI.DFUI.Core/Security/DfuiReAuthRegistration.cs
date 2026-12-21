// ============================================================================
// 文件名称 / File Name   : DfuiReAuthRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiReAuthService.cs 拆分 / Extracted from IDfuiReAuthService.cs
// 功能说明 / Description : 为 IDfuiReAuthService 提供 AddDfuiReAuth 操作，调用范围由 DfuiReAuthRegistration 限定。
//                          Provides AddDfuiReAuth operations for IDfuiReAuthService through DfuiReAuthRegistration.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Security 内协调调用方和 ReAuthService 的数据边界。
//                          Coordinates data exchanged with ReAuthService in Security.
// 关键约束 / Constraints : 身份验证与操作授权分开判定，界面可见性不能替代权限检查。
//                          Check authorization separately from sign-in and control visibility.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WinUI.DFUI.Dialogs;

namespace WinUI.DFUI.Security;

/// <summary>
/// 在 ReAuthService 中隔离 DfuiReAuthRegistration 的身份验证和会话权限。
/// <para>Isolates identity and session permissions for DfuiReAuthRegistration within ReAuthService.</para>
/// </summary>
public static class DfuiReAuthRegistration
{
    /// <summary>
    /// 将 Dfui Re Auth 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Re Auth in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiReAuth(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddDfuiDialogs();
        services.AddOptions<DfuiReAuthOptions>().Validate(options => options.MaxFailedAttempts > 0 && options.LockoutDuration > TimeSpan.Zero
            && options.AuditTimeout > TimeSpan.Zero && options.AuditTimeout.TotalMilliseconds < uint.MaxValue,
            "Reviewer authentication requires positive limits and a supported positive audit deadline.");
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IDfuiReAuthService, DfuiReAuthService>();
        return services;
    }
}
