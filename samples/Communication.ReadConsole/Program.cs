// ============================================================================
// 文件名称 / File Name   : Program.cs
// 项目/模块 / Module      : Communication.ReadConsole
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2027-01-02
// 修改记录 / History     : 2027-01-02 Codex 初始创建 / Initial creation
//                          2027-01-02 Codex 接受首个零序号并核对后续顺序 / Accept an initial zero and check subsequent ordering
//                          2027-01-02 Codex 统一实际进程架构名称的大小写 / Normalize the actual process architecture label
// 功能说明 / Description : 订阅一个模拟计数点，显示五条读数
//                          Subscribe to a simulated counter and display five readings
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2027-01-02
// 核心职责 / Core Duty   : 演示注册、就绪、订阅、质量判断及停机
//                          Demonstrate registration, readiness, subscriptions, quality and shutdown
// 关键约束 / Constraints : 只读取内存模拟器，不接入设备或启用写入
//                          In-memory simulator only. No field connections or writes
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.Simulator;

namespace Communication.ReadConsole;

/// <summary>
/// 由独立的 Generic Host 轮询内存点位。示例只在控制台消费读数。
/// <para>A standalone Generic Host polls an in-memory point. The console consumes its readings.</para>
/// </summary>
internal static class Program
{
    /// <summary>
    /// 打开模拟会话，接收五条有效读数，在退出前等待资源释放。
    /// <para>Open a simulated session, receive five valid samples and await cleanup before exit.</para>
    /// </summary>
    /// <returns>全部读数和释放结果均符合预期时正常退出。 / Exits normally after valid readings and cleanup.</returns>
    private static async Task Main()
    {
        var counter = new SimulatorPoint("count", CommunicationValue.FromInt64(0), signal: SimulatorSignal.Counter);
        var device = new SimulatorDevice("sample", [counter]);
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton(new SimulatorCatalog([device]));
        builder.Services.AddDfuiCommunicationSessionFactory<SimulatorSessionFactory>(
            SimulatorSessionFactory.CapabilityId, "PointClient", "SimulatedMemory",
            CommunicationIoKind.Asynchronous, CommunicationIoKind.Asynchronous);
        builder.Services.AddDfuiCommunication(options =>
        {
            options.EnableConnections = true;
            options.EnablePolling = true;
            options.AddDevice(new(device.Id, "Counter", SimulatorSessionFactory.CapabilityId, null,
                CommunicationResourceIdentity.Named("simulation", device.Id)));
            options.AddPolling(new(device.Id, device.ReadPlan, new(TimeSpan.FromMilliseconds(250))));
        });

        using var host = builder.Build();
        var supervisor = host.Services.GetRequiredService<CommunicationSupervisor>();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        try
        {
            await host.StartAsync(deadline.Token);
            await supervisor.Ready.WaitAsync(deadline.Token);
            var session = supervisor.GetSnapshot().Devices.Single().Session;
            await using var subscription = supervisor.TrySubscribe(session).Subscription
                ?? throw new InvalidOperationException("The simulated session is unavailable.");
            // [AI-Note] 枚举名为 X64、Arm64。输出统一大写，架构仍取自正在执行的进程。
            // [AI-Note] The enum names are X64 and Arm64. Normalize case without substituting a build target.
            Console.WriteLine($"Simulator {RuntimeInformation.ProcessArchitecture.ToString().ToUpperInvariant()}");
            // [AI-Note] 首条序号可以是 0。订阅较晚也可能从更大的序号开始。
            // [AI-Note] The first sequence may be zero or higher for a late subscriber.
            long previous = -1;
            for (int received = 0; received < 5; received++)
            {
                var batch = await subscription.ReadAsync(maximumSamples: 1, cancellationToken: deadline.Token);
                if (batch.Completed) throw new InvalidOperationException("The session ended before five readings.");
                var sample = batch.Samples.Single();
                if (sample.Session != session || sample.Sequence <= previous || sample.PointId != "count" ||
                    sample.Quality != CommunicationQuality.Good || sample.Value is null)
                    throw new InvalidDataException($"Invalid simulated sample. Sequence {sample.Sequence}, previous {previous}, quality {sample.Quality}.");
                previous = sample.Sequence;
                Console.WriteLine($"{sample.ReceivedAt:O} {sample.PointId} {sample.Quality} {sample.Value.ToObject()} seq={sample.Sequence}");
            }
        }
        finally
        {
            // [AI-Note] 采集超时后仍要给停机留出独立时限。
            // [AI-Note] Give shutdown its own budget even if collection has timed out.
            using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await host.StopAsync(stop.Token);
            await supervisor.ResourcesReleased.WaitAsync(stop.Token);
        }
        Console.WriteLine("Released");
    }
}
