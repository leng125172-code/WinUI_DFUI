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
        public Task WaitForStartAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
