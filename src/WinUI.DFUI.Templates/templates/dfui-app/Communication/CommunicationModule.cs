// ============================================================================
// 文件名称 / File Name   : CommunicationModule.cs
// 项目/模块 / Module      : DFUI_APP_NAMESPACE.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Communication 中组织 CommunicationModule 的界面状态和数据绑定。
//                          Coordinates view state and data binding for CommunicationModule in Communication.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-11
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 CommunicationModule。
//                          Map view data and interaction results to CommunicationModule.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.DfuiBridge;

namespace DFUI_APP_NAMESPACE.Communication;

internal static class CommunicationModule
{
    internal static IServiceCollection AddTemplateCommunication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        // Safe template default: this registers the Generic Host runtime but creates no
        // device, endpoint, polling loop or write path. Add an authorized driver/profile
        // and explicitly change these startup-only options before field deployment.
        services.AddDfuiCommunication(options =>
        {
            options.EnableConnections = false;
            options.EnablePolling = false;
            options.EnableWrites = false;
        });
        return services;
    }

    internal static IServiceCollection AddTemplateCommunicationObservability(
        this IServiceCollection services, Action<DfuiCommunicationObservabilityOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        return services.AddDfuiCommunicationObservability(configure);
    }
}
