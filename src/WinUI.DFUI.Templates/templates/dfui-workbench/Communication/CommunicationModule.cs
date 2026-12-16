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
