// ============================================================================
// 文件名称 / File Name   : Program.cs
// 项目/模块 / Module      : communication-sdk-smoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 执行 communication-sdk-smoke 对应的工程核验。
//                          Runs the project checks defined by communication-sdk-smoke.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 按指定输入核对执行结果，并向调用方报告差异。
//                          Evaluate results against the supplied inputs and report discrepancies.
// 关键约束 / Constraints : 仅对当前输入与运行环境作结论，错误不得被当作成功。
//                          Scope results to the supplied inputs and environment. Propagate failures.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.IO.Ports;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

return await SdkSmoke.Run(args);

internal static class SdkSmoke
{
    private const int Iterations = 32;
    internal static async Task<int> Run(string[] args)
    {
        try
        {
            Check(args.Length == 2 && args[0] is "x64" or "arm64", "expected architecture and report path required");
            Check(OperatingSystem.IsWindows(), "Windows execution required; no port objects created");
            Architecture expected = args[0] == "x64" ? Architecture.X64 : Architecture.Arm64;
            Check(RuntimeInformation.ProcessArchitecture == expected && RuntimeInformation.OSArchitecture == expected,
                "Native OS and process architecture must both match; emulation is not accepted");
            return await RunWindows(args[1]);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine("FAIL_SDK_UNOPENED_SMOKE: " + error.GetType().Name + ": " + error.Message);
            return 1;
        }
    }

    private static async Task<int> RunWindows(string output)
    {
        string fingerprint = typeof(SdkSmoke).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "DfuiSmokeSourceFingerprint").Value ?? "";
        Check(fingerprint.Length == 64 && fingerprint.All(c => char.IsAsciiHexDigit(c)), "Missing source binding");
        int created = 0, disposed = 0, unexpectedEvents = 0, unopenedChecks = 0;
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings
        {
            DisableDefaults = true, ApplicationName = "Dfui.SdkUnopenedSmoke", EnvironmentName = "Smoke"
        });
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<IHostLifetime>(new ProbeLifetime());
        builder.Services.AddSingleton<Func<SerialPort>>(() =>
        {
            created++;
            return new SerialPort();
        });
        using var host = builder.Build();
        Check(created == 0, "Registration/Build constructed a serial object");
        await host.StartAsync();
        Check(created == 0, "Host start invoked the lazy port factory");
        try
        {
            var factory = host.Services.GetRequiredService<Func<SerialPort>>();
            for (int i = 0; i < Iterations; i++)
            {
                using var port = factory();
                port.Disposed += (_, _) => disposed++;
                Check(!port.IsOpen, "Unexpected open port"); unopenedChecks++;
                port.PortName = "DFUI_UNOPENED_ONLY";
                port.BaudRate = 9600;
                port.DataBits = 8;
                port.Parity = Parity.None;
                port.StopBits = StopBits.One;
                port.Handshake = Handshake.None;
                port.RtsEnable = false;
                port.DtrEnable = false;
                port.ReadTimeout = 250;
                port.WriteTimeout = 250;
                port.ReadBufferSize = 4096;
                port.WriteBufferSize = 2048;
                port.ReceivedBytesThreshold = 1;
                Check(port.BaudRate == 9600 && port.DataBits == 8 && port.ReadTimeout == 250 && !port.IsOpen,
                    "Unopened configuration roundtrip failed"); unopenedChecks++;
                SerialDataReceivedEventHandler data = (_, _) => unexpectedEvents++;
                SerialErrorReceivedEventHandler error = (_, _) => unexpectedEvents++;
                SerialPinChangedEventHandler pin = (_, _) => unexpectedEvents++;
                port.DataReceived += data; port.ErrorReceived += error; port.PinChanged += pin;
                port.DataReceived -= data; port.ErrorReceived -= error; port.PinChanged -= pin;
                // Dispose is owned by this scope exactly once. No Open/Read/Write/BaseStream/enumeration call exists here.
                Check(!port.IsOpen, "Event setup changed an unopened object's state"); unopenedChecks++;
            }
            Check(created == Iterations && disposed == Iterations && unexpectedEvents == 0, "Port ownership counters differ");
        }
        finally
        {
            using var stopBudget = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await host.StopAsync(stopBudget.Token);
        }

        int jsonChecks = 0;
        foreach (string culture in new[] { "en-US", "de-DE" })
        {
            var old = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                var sample = new SyntheticSample(7, 12.5m, "合成数据");
                var settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.None, MissingMemberHandling = MissingMemberHandling.Error };
                string text = JsonConvert.SerializeObject(sample, settings);
                Check(JsonConvert.DeserializeObject<SyntheticSample>(text, settings) == sample, "Synthetic JSON roundtrip failed");
                var token = JObject.Parse(text);
                Check(token.ToObject<SyntheticSample>() == sample && token[nameof(SyntheticSample.Value)]!.Value<decimal>() == sample.Value,
                    "Synthetic JSON token conversion failed");
                jsonChecks += 2;
            }
            finally { CultureInfo.CurrentCulture = old; }
        }
        bool malformedRejected = false;
        try { JObject.Parse("{broken"); } catch (JsonReaderException) { malformedRejected = true; }
        Check(malformedRejected, "Malformed JSON accepted");

        string[] names = ["CreateFileW", "GetCommState", "SetCommState", "SetCommTimeouts", "CancelIoEx", "CloseHandle"];
        nint module = NativeLibrary.Load(Path.Combine(Environment.SystemDirectory, "kernel32.dll"));
        try { foreach (string name in names) Check(NativeLibrary.GetExport(module, name) != 0, "Missing system export: " + name); }
        finally { NativeLibrary.Free(module); }
        var assemblies = new[] { typeof(SerialPort).Assembly, typeof(JsonConvert).Assembly, typeof(HostApplicationBuilder).Assembly }
            .Select(a => new { Name = a.GetName().Name, Version = a.GetName().Version!.ToString(), File = Path.GetFileName(a.Location), Sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(a.Location))) }).ToArray();
        var result = new
        {
            Status = "PASS_WINDOWS_SDK_UNOPENED_SMOKE_NOT_SERIAL_IO_OR_DRIVER_ACCEPTANCE",
            SourceFingerprint = fingerprint, OS = RuntimeInformation.OSDescription,
            OSArchitecture = RuntimeInformation.OSArchitecture.ToString(), ProcessArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
            Iterations, Created = created, DisposedEvents = disposed, UnopenedChecks = unopenedChecks,
            UnexpectedEvents = unexpectedEvents, RegistrationAndStartConstructedPorts = 0,
            DevicePortsOpened = false, PortIoPerformed = false, SerialCloseWakeupOrDrainAccepted = false,
            JsonChecks = jsonChecks, MalformedJsonRejected = malformedRejected,
            Kernel32ExportsResolved = names, ResolvedExportsInvoked = false,
            Assemblies = assemblies, VendorCodeReferencedOrExecuted = false, CompleteProtocolOrNativeAbiAccepted = false
        };
        string path = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, System.Text.Json.JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }) + "\n");
        Console.WriteLine($"PASS_WINDOWS_SDK_UNOPENED_SMOKE: {RuntimeInformation.ProcessArchitecture}; {created}/{disposed} objects; zero opened ports");
        return 0;
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    private sealed record SyntheticSample(int Sequence, decimal Value, string Label);
    private sealed class ProbeLifetime : IHostLifetime
    {
        /// <summary>
        /// 在 ProbeLifetime 中调度 Wait For Start，调用方需要观察异步结果及异常。
        /// <para>Coordinates wait for start in ProbeLifetime. Observe completion and failures through the returned operation.</para>
        /// </summary>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task WaitForStartAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        /// <inheritdoc />
        /// <remarks>
        /// 发起有序停机，取消等待不表示后台工作已经结束。
        /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
        /// </remarks>
        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
