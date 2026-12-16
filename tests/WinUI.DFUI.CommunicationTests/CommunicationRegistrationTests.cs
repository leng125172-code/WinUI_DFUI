using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationRegistrationTests
{
    private static HostApplicationBuilder Builder()
    {
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Logging.ClearProviders();
        return builder;
    }

    private static CommunicationDeviceDefinition Device(string id, string capability = "sim:register", string endpoint = "memory")
        => new(id, "显示 " + id, capability, new Dictionary<string, string> { ["endpoint"] = endpoint });

    [TestMethod]
    public async Task CoreRegistrationIsIdempotentAndModuleConfigurationAccumulatesExactlyOnceOnStartup()
    {
        var builder = Builder(); var probe = new FactoryProbe(); var first = 0; var second = 0;
        builder.Services.AddSingleton(probe);
        builder.Services.AddDfuiCommunicationSessionFactory<ProbeFactory>("sim:register", "RegisterClient", "Memory");
        builder.Services.AddDfuiCommunication(options => { first++; options.AddDevice(Device("A")); options.AddDevicePolicy(new("A", CommunicationDeviceRequirement.Optional)); });
        builder.Services.AddDfuiCommunication(options => { second++; options.AddDevice(Device("B")); options.AddDevicePolicy(new("B")); });
        Assert.AreEqual(1, builder.Services.Count(d => d.ServiceType == typeof(IValidateOptions<CommunicationOptions>)));
        Assert.AreEqual(1, builder.Services.Count(d => d.ServiceType == typeof(CommunicationConfiguration)));
        Assert.AreEqual(1, builder.Services.Count(d => d.ServiceType == typeof(IHostedService)));
        using var host = builder.Build();
        Assert.AreEqual(0, first); Assert.AreEqual(0, second); Assert.AreEqual(0, probe.Constructions);
        await host.StartAsync();
        var catalog = host.Services.GetRequiredService<CommunicationConfiguration>();
        Assert.AreEqual(2, catalog.Devices.Count);
        Assert.AreEqual(2, catalog.DevicePolicies.Count);
        Assert.AreEqual(CommunicationDeviceRequirement.Optional, catalog.DevicePolicies["A"].Requirement);
        Assert.AreEqual(CommunicationDeviceRequirement.Required, catalog.DevicePolicies["B"].Requirement);
        Assert.AreEqual(1, first); Assert.AreEqual(1, second);
        Assert.AreSame(catalog, host.Services.GetRequiredService<CommunicationConfiguration>());
        Assert.AreEqual(0, probe.Constructions); Assert.AreEqual(0, probe.Creations);
        await host.StopAsync();
    }

    [TestMethod]
    public async Task DuplicateDeviceAcrossModulesFailsAtHostStartWithoutConstructingAFactory()
    {
        var builder = Builder(); var probe = new FactoryProbe(); builder.Services.AddSingleton(probe);
        builder.Services.AddDfuiCommunicationSessionFactory<ProbeFactory>("sim:register", "RegisterClient", "Memory");
        builder.Services.AddDfuiCommunication(o => o.AddDevice(Device("same")));
        builder.Services.AddDfuiCommunication(o => o.AddDevice(Device("same", endpoint: "other")));
        using var host = builder.Build();
        var error = await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => host.StartAsync());
        StringAssert.Contains(error.Message, "same");
        Assert.AreEqual(0, probe.Constructions); Assert.AreEqual(0, probe.Creations);
    }

    [TestMethod]
    public async Task UnknownCapabilityFailsAtStartupWithoutEchoingParameterValues()
    {
        const string dummyValue = "fixture-value-that-must-not-appear-in-errors";
        var builder = Builder();
        builder.Services.AddDfuiCommunication(o => o.AddDevice(Device("A", "missing:capability", dummyValue)));
        using var host = builder.Build();
        var error = await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => host.StartAsync());
        StringAssert.Contains(error.Message, "A"); StringAssert.Contains(error.Message, "missing:capability");
        Assert.IsFalse(error.ToString().Contains(dummyValue, StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task IdenticalFactoryRegistrationIsDeduplicatedButItsDifferentCapabilitiesRemain()
    {
        var builder = Builder(); builder.Services.AddSingleton(new FactoryProbe());
        builder.Services.AddDfuiCommunicationSessionFactory<ProbeFactory>("sim:one", "RegisterClient", "Memory");
        builder.Services.AddDfuiCommunicationSessionFactory<ProbeFactory>("sim:one", "RegisterClient", "Memory");
        builder.Services.AddDfuiCommunicationSessionFactory<ProbeFactory>("sim:two", "MessageClient", "Memory");
        Assert.AreEqual(1, builder.Services.Count(d => d.ServiceType == typeof(ProbeFactory)));
        using var host = builder.Build(); await host.StartAsync();
        Assert.AreEqual(2, host.Services.GetRequiredService<CommunicationConfiguration>().SessionCapabilities.Count);
        await host.StopAsync();
    }

    [TestMethod]
    public async Task ConflictingCapabilityRegistrationCannotSilentlyUseTheLastFactoryOrTransport()
    {
        var builder = Builder(); builder.Services.AddSingleton(new FactoryProbe());
        builder.Services.AddDfuiCommunicationSessionFactory<ProbeFactory>("sim:same", "RegisterClient", "Memory");
        builder.Services.AddDfuiCommunicationSessionFactory<OtherFactory>("sim:same", "RegisterClient", "Other");
        using var host = builder.Build();
        var error = await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => host.StartAsync());
        StringAssert.Contains(error.Message, "sim:same");
    }

    [TestMethod]
    public async Task StartupCatalogAndNestedParametersAreFrozenAndExternalMutationsCannotAlterThem()
    {
        var parameters = new Dictionary<string, string> { ["endpoint"] = "first" };
        var definition = new CommunicationDeviceDefinition("A", "设备甲", "sim:register", parameters);
        parameters["endpoint"] = "changed";
        CommunicationOptions? configured = null;
        var builder = Builder(); builder.Services.AddSingleton(new FactoryProbe());
        builder.Services.AddDfuiCommunicationSessionFactory<ProbeFactory>("sim:register", "RegisterClient", "Memory");
        builder.Services.AddDfuiCommunication(o => { configured = o; o.AddDevice(definition); });
        using var host = builder.Build(); await host.StartAsync();
        var catalog = host.Services.GetRequiredService<CommunicationConfiguration>();
        Assert.AreEqual("first", catalog.Devices["A"].Parameters["endpoint"]);
        Assert.AreEqual("设备甲", catalog.Devices["A"].DisplayName);
        Assert.ThrowsExactly<InvalidOperationException>(() => configured!.AddDevice(Device("B")));
        Assert.ThrowsExactly<InvalidOperationException>(() => configured!.MaximumDevices = 10);
        Assert.ThrowsExactly<InvalidOperationException>(() => configured!.EnableConnections = true);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IDictionary<string, CommunicationDeviceDefinition>)catalog.Devices).Clear());
        Assert.ThrowsExactly<NotSupportedException>(() => ((IDictionary<string, string>)definition.Parameters).Clear());
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<CommunicationDeviceDefinition>)configured!.Devices).Clear());
        await host.StopAsync();
    }

    [TestMethod]
    public async Task IndependentHostsCanUseTheSameDeviceIdentityWithoutSharingTheirCatalogOrOptions()
    {
        static IHost Make(string endpoint)
        {
            var builder = Builder(); builder.Services.AddSingleton(new FactoryProbe());
            builder.Services.AddDfuiCommunicationSessionFactory<ProbeFactory>("sim:register", "RegisterClient", "Memory");
            builder.Services.AddDfuiCommunication(o => o.AddDevice(Device("A", endpoint: endpoint)));
            return builder.Build();
        }
        using var first = Make("first"); using var second = Make("second");
        await first.StartAsync(); await second.StartAsync();
        var a = first.Services.GetRequiredService<CommunicationConfiguration>();
        var b = second.Services.GetRequiredService<CommunicationConfiguration>();
        Assert.AreNotSame(a, b);
        Assert.AreEqual("first", a.Devices["A"].Parameters["endpoint"]);
        Assert.AreEqual("second", b.Devices["A"].Parameters["endpoint"]);
        Assert.AreNotSame(first.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue,
            second.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue);
        await first.StopAsync(); await second.StopAsync();
    }

    [TestMethod]
    public async Task ExplicitConnectionActivationRequiresCanonicalResourcesBeforeConstructingFactories()
    {
        var builder = Builder(); var probe = new FactoryProbe(); builder.Services.AddSingleton(probe);
        builder.Services.AddDfuiCommunicationSessionFactory<ProbeFactory>("sim:register", "RegisterClient", "Memory");
        builder.Services.AddDfuiCommunication(o => { o.AddDevice(Device("A")); o.EnableConnections = true; });
        using var host = builder.Build();
        var error = await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => host.StartAsync());
        StringAssert.Contains(error.Message, "resource identity");
        Assert.AreEqual(0, probe.Constructions); Assert.AreEqual(0, probe.Creations);
    }

    [TestMethod]
    public async Task EmptyConfigurationIsValidAndCustomTimeProviderAndLoggerAreAvailable()
    {
        var clock = new FixedClock(); var builder = Builder();
        builder.Services.AddSingleton<TimeProvider>(clock);
        builder.Services.AddDfuiCommunication(); builder.Services.AddDfuiCommunication();
        using var host = builder.Build(); await host.StartAsync();
        Assert.AreEqual(0, host.Services.GetRequiredService<CommunicationConfiguration>().Devices.Count);
        Assert.AreSame(clock, host.Services.GetRequiredService<TimeProvider>());
        Assert.IsNotNull(host.Services.GetRequiredService<ILogger<CommunicationConfiguration>>());
        await host.StopAsync();
    }

    [TestMethod]
    public async Task StrictContainerValidationChecksTheRegistrationGraphWithoutConstructingFactories()
    {
        var builder = Builder(); var probe = new FactoryProbe(); builder.Services.AddSingleton(probe);
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions
        { ValidateOnBuild = true, ValidateScopes = true }));
        builder.Services.AddDfuiCommunicationSessionFactory<ProbeFactory>("sim:register", "RegisterClient", "Memory");
        builder.Services.AddDfuiCommunication(o => o.AddDevice(Device("A")));
        using var host = builder.Build();
        Assert.AreEqual(0, probe.Constructions);
        await host.StartAsync();
        Assert.AreEqual(1, host.Services.GetRequiredService<CommunicationConfiguration>().Devices.Count);
        Assert.AreEqual(0, probe.Constructions); Assert.AreEqual(0, probe.Creations);
        await host.StopAsync();
    }

    [TestMethod]
    public void NonFactoryAbstractAndOpenGenericTypesAreRejectedWithoutConstruction()
    {
        foreach (var type in new[] { typeof(string), typeof(AbstractFactory), typeof(OpenFactory<>) })
        {
            var services = new ServiceCollection();
            Assert.ThrowsExactly<ArgumentException>(() => services.AddDfuiCommunicationSessionFactory(type, "sim:invalid", "Client", "Memory"));
            Assert.AreEqual(0, services.Count);
        }
    }

    [TestMethod]
    public async Task OrdinaryOptionsConfigureCallbacksBeforeAndAfterTheExtensionArePreservedInOrder()
    {
        var builder = Builder(); var order = new List<string>(); builder.Services.AddSingleton(new FactoryProbe());
        builder.Services.Configure<CommunicationOptions>(o => { order.Add("A"); o.AddDevice(Device("A")); });
        builder.Services.AddDfuiCommunication(o => { order.Add("B"); o.AddDevice(Device("B")); });
        builder.Services.Configure<CommunicationOptions>(o => { order.Add("C"); o.AddDevice(Device("C")); });
        builder.Services.AddDfuiCommunicationSessionFactory<ProbeFactory>("sim:register", "RegisterClient", "Memory");
        using var host = builder.Build(); await host.StartAsync();
        Assert.AreEqual(3, host.Services.GetRequiredService<CommunicationConfiguration>().Devices.Count);
        CollectionAssert.AreEqual(new[] { "A", "B", "C" }, order);
        await host.StopAsync();
    }

    [TestMethod]
    public async Task DeviceCapacityAndInvalidLimitsAreReportedAtHostStart()
    {
        foreach (var maximum in new[] { 0, 1, 4097 })
        {
            var builder = Builder(); builder.Services.AddSingleton(new FactoryProbe());
            builder.Services.AddDfuiCommunicationSessionFactory<ProbeFactory>("sim:register", "RegisterClient", "Memory");
            builder.Services.AddDfuiCommunication(o => { o.MaximumDevices = maximum; o.AddDevice(Device("A")); o.AddDevice(Device("B")); });
            using var host = builder.Build();
            await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => host.StartAsync());
        }
    }

    [TestMethod]
    public async Task InvalidConfigurationPreventsOtherHostedServicesFromStarting()
    {
        var builder = Builder(); var observer = new StartObserver();
        builder.Services.AddSingleton(observer);
        builder.Services.AddHostedService<ObservedHostedService>();
        builder.Services.AddDfuiCommunication(o => o.AddDevice(Device("A", "missing")));
        using var host = builder.Build();
        await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => host.StartAsync());
        Assert.AreEqual(0, observer.Starts);
    }

    [TestMethod]
    public async Task RepeatingTheSameDeviceConfigurationIsAnExplicitDuplicateNotAHiddenSecondOwner()
    {
        var builder = Builder(); builder.Services.AddSingleton(new FactoryProbe());
        builder.Services.AddDfuiCommunicationSessionFactory<ProbeFactory>("sim:register", "RegisterClient", "Memory");
        Action<CommunicationOptions> module = o => o.AddDevice(Device("A"));
        builder.Services.AddDfuiCommunication(module); builder.Services.AddDfuiCommunication(module);
        using var host = builder.Build();
        var error = await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => host.StartAsync());
        StringAssert.Contains(error.Message, "Duplicate device identity 'A'");
    }

    [TestMethod]
    public async Task SeparateStandardOptionsCachesMayReevaluatePureCallbacksButCannotReplaceTheFixedCatalog()
    {
        var calls = 0; var builder = Builder(); builder.Services.AddSingleton(new FactoryProbe());
        builder.Services.AddDfuiCommunicationSessionFactory<ProbeFactory>("sim:register", "RegisterClient", "Memory");
        builder.Services.AddDfuiCommunication(o => { calls++; o.AddDevice(Device("A")); });
        using var host = builder.Build(); await host.StartAsync();
        var catalog = host.Services.GetRequiredService<CommunicationConfiguration>();
        Assert.AreEqual(1, calls);
        var separate = host.Services.GetRequiredService<IOptions<CommunicationOptions>>().Value;
        Assert.AreEqual(2, calls);
        Assert.ThrowsExactly<InvalidOperationException>(() => separate.AddDevice(Device("B")));
        Assert.AreSame(catalog, host.Services.GetRequiredService<CommunicationConfiguration>());
        Assert.AreEqual(1, catalog.Devices.Count);
        await host.StopAsync();
    }

    [TestMethod]
    public async Task OptionsCacheEvictionBeforeFirstCatalogResolutionCannotOverwriteTheStartupSnapshot()
    {
        var endpoint = "startup"; var builder = Builder(); builder.Services.AddSingleton(new FactoryProbe());
        builder.Services.AddDfuiCommunicationSessionFactory<ProbeFactory>("sim:register", "RegisterClient", "Memory");
        builder.Services.AddDfuiCommunication(o => o.AddDevice(Device("A", endpoint: endpoint)));
        using var host = builder.Build(); await host.StartAsync();
        endpoint = "changed";
        Assert.IsTrue(host.Services.GetRequiredService<IOptionsMonitorCache<CommunicationOptions>>().TryRemove(Options.DefaultName));
        var replacement = host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue;
        Assert.AreEqual("changed", replacement.Devices[0].Parameters["endpoint"]);
        var catalog = host.Services.GetRequiredService<CommunicationConfiguration>();
        Assert.AreEqual("startup", catalog.Devices["A"].Parameters["endpoint"]);
        await host.StopAsync();
    }

    [TestMethod]
    public void DeviceDefinitionRejectsAmbiguousIdentifiersDuplicateParametersAndOversizedConfiguration()
    {
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationDeviceDefinition(" A", "A", "sim"));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationDeviceDefinition("A\nB", "A", "sim"));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationDeviceDefinition("A", "\ud800", "sim"));
        var duplicate = new[] { KeyValuePair.Create("x", "one"), KeyValuePair.Create("x", "two") };
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationDeviceDefinition("A", "A", "sim", duplicate));
        var boundary = new[] { KeyValuePair.Create("x", new string('a', 65_535)) };
        Assert.AreEqual(65_535, new CommunicationDeviceDefinition("A", "A", "sim", boundary).Parameters["x"].Length);
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationDeviceDefinition("A", "A", "sim", [KeyValuePair.Create("x", new string('a', 65_536))]));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationDeviceDefinition("A", "A", "sim", Enumerable.Range(0, 65).Select(i => KeyValuePair.Create("p" + i, "v"))));
    }

    [TestMethod]
    public void RuntimeAssemblyReferencesOnlyBclStandardExtensionsAndItsIndependentContracts()
    {
        var framework = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var contracts = typeof(CommunicationSample).Assembly.GetName().Name;
        var references = typeof(CommunicationServiceCollectionExtensions).Assembly.GetReferencedAssemblies();
        Assert.IsTrue(references.All(reference => reference.Name == contracts ||
            reference.Name!.StartsWith("Microsoft.Extensions.", StringComparison.Ordinal) ||
            File.Exists(Path.Combine(framework, reference.Name + ".dll"))),
            string.Join(", ", references.Select(reference => reference.Name)));
    }

    public sealed class FactoryProbe { public int Constructions; public int Creations; }
    public sealed class ProbeFactory : ICommunicationSessionFactory
    {
        private readonly FactoryProbe _probe;
        public ProbeFactory(FactoryProbe probe) { _probe = probe; Interlocked.Increment(ref probe.Constructions); }
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
        { Interlocked.Increment(ref _probe.Creations); throw new InvalidOperationException("Configuration validation must not create a session."); }
    }
    public sealed class OtherFactory : ICommunicationSessionFactory
    {
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
            => throw new InvalidOperationException("Configuration validation must not create a session.");
    }
    public abstract class AbstractFactory : ICommunicationSessionFactory
    { public abstract ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session); }
    public sealed class OpenFactory<T> : ICommunicationSessionFactory
    {
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
            => throw new InvalidOperationException("Configuration validation must not create a session.");
    }
    private sealed class FixedClock : TimeProvider
    { public override DateTimeOffset GetUtcNow() => new(2026, 12, 8, 0, 0, 0, TimeSpan.Zero); }
    public sealed class StartObserver { public int Starts; }
    public sealed class ObservedHostedService(StartObserver observer) : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        { observer.Starts++; return Task.CompletedTask; }
        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
