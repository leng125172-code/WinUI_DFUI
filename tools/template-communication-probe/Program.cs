// ============================================================================
// 文件名称 / File Name   : Program.cs
// 项目/模块 / Module      : tools/template-communication-probe
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 在独立控制台中执行两个生成项目的通讯注册代码。
//                          Run the generated communication registrations in an isolated console.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 核对默认停用、子宿主释放及实际加载的包程序集。
//                          Check disabled startup, host cleanup and loaded package assemblies.
// 关键约束 / Constraints : 不启动 WinUI，不注册设备。检查失败时退出且不生成成功回执。
//                          Start no WinUI app or device. A failed check leaves no success receipt.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using Starter = Template_app_communication.Communication.CommunicationModule;
using Workbench = Template_workbench_communication.Communication.CommunicationModule;

if (args.Length != 1) throw new ArgumentException("Supply a fresh receipt path.");
var modules = new[]
{
    await CheckAsync("app-communication", Starter.AddTemplateCommunication, Starter.AddTemplateCommunicationObservability),
    await CheckAsync("workbench-communication", Workbench.AddTemplateCommunication, Workbench.AddTemplateCommunicationObservability)
};
var loaded = new[] { typeof(CommunicationSessionId), typeof(CommunicationSupervisor), typeof(IDfuiCommunicationObservabilityBridge) }
    .ToDictionary(type => type.Assembly.GetName().Name!,
        type => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(type.Assembly.Location))));
await using var output = new FileStream(args[0], FileMode.CreateNew, FileAccess.Write);
await JsonSerializer.SerializeAsync(output, new
{
    windows = OperatingSystem.IsWindows(),
    os = RuntimeInformation.OSArchitecture.ToString(),
    process = RuntimeInformation.ProcessArchitecture.ToString(),
    modules,
    loaded
});

// 两个模块各自创建宿主，避免前一项的注册掩盖后一项缺失的服务。
// Use separate hosts so one module cannot supply a service missing from the other.
static async Task<object> CheckAsync(string variant, Func<IServiceCollection, IServiceCollection> register,
    Func<IServiceCollection, Action<DfuiCommunicationObservabilityOptions>, IServiceCollection> observe)
{
    var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
    register(builder.Services);
    observe(builder.Services, _ => { });
    using var host = builder.Build();
    var options = host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue;
    // [AI-Note] 在宿主启动前拒绝任何设备和启用的 I/O，防止模板回归触发连接。
    // [AI-Note] Reject devices and enabled I/O before startup so a template regression cannot initiate a connection.
    if (options.EnableConnections || options.EnablePolling || options.EnableWrites || options.Devices.Count != 0)
        throw new InvalidOperationException($"{variant} enabled communication at startup.");
    _ = host.Services.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
    var supervisor = host.Services.GetRequiredService<CommunicationSupervisor>();
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
    await host.StartAsync(deadline.Token);
    await supervisor.Ready.WaitAsync(deadline.Token);
    var snapshot = supervisor.GetSnapshot();
    await host.StopAsync(deadline.Token);
    await Task.WhenAll(supervisor.Completion, supervisor.ResourcesReleased).WaitAsync(deadline.Token);
    return new { variant, state = snapshot.State.ToString(), devices = snapshot.Devices.Count,
        options.EnableConnections, options.EnablePolling, options.EnableWrites, released = supervisor.ResourcesReleased.IsCompletedSuccessfully };
}
