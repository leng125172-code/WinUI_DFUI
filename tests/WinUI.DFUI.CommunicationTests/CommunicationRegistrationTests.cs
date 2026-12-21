// ============================================================================
// 文件名称 / File Name   : CommunicationRegistrationTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationRegistration 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationRegistration.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 将 CommunicationTests 的实际输出与场景预期比对。
//                          Compare the observed CommunicationTests output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationRegistration 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationRegistration.</para>
/// </summary>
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

    /// <summary>
    /// 在 CommunicationRegistration 场景下核对 <c>probe.Creations</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Core Registration Is Idempotent And Module Configuration Accumulates Exactly Once On Startup by comparing <c>probe.Creations</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationRegistration 场景下核对 <c>probe.Creations</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Duplicate Device Across Modules Fails At Host Start Without Constructing AFactory by comparing <c>probe.Creations</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 CommunicationRegistration 场景结束时 <c>error.ToString().Contains(dummyValue, StringComparison.Ordinal)</c> 为假。
    /// <para>Checks that Unknown Capability Fails At Startup Without Echoing Parameter Values. The final condition <c>error.ToString().Contains(dummyValue, StringComparison.Ordinal)</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationRegistrationTests 的场景 IdenticalFactoryRegistrationIsDeduplicatedButItsDifferentCapabilitiesRemain，核对触发条件和可观察结果。
    /// <para>Checks that identical Factory Registration Is Deduplicated But Its Different Capabilities Remain.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationRegistrationTests 的场景 ConflictingCapabilityRegistrationCannotSilentlyUseTheLastFactoryOrTransport，核对触发条件和可观察结果。
    /// <para>Checks that conflicting Capability Registration Cannot Silently Use The Last Factory Or Transport.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationRegistrationTests 拒绝不符合约束的输入，预期抛出 NotSupportedException。
    /// <para>Checks that Startup Catalog And Nested Parameters Are Frozen And External Mutations Cannot Alter Them by requiring NotSupportedException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationRegistrationTests 的场景 IndependentHostsCanUseTheSameDeviceIdentityWithoutSharingTheirCatalogOrOptions，核对触发条件和可观察结果。
    /// <para>Checks that independent Hosts Can Use The Same Device Identity Without Sharing Their Catalog Or Options.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationRegistration 场景下核对 <c>probe.Creations</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Explicit Connection Activation Requires Canonical Resources Before Constructing Factories by comparing <c>probe.Creations</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationRegistrationTests 的场景 EmptyConfigurationIsValidAndCustomTimeProviderAndLoggerAreAvailable，核对触发条件和可观察结果。
    /// <para>Checks that empty Configuration Is Valid And Custom Time Provider And Logger Are Available.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationRegistration 场景下核对 <c>probe.Creations</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Strict Container Validation Checks The Registration Graph Without Constructing Factories by comparing <c>probe.Creations</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationRegistration 场景下核对 <c>services.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Non Factory Abstract And Open Generic Types Are Rejected Without Construction by comparing <c>services.Count</c> with <c>0</c>.</para>
    /// </summary>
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

    /// <summary>
    /// 验证 CommunicationRegistrationTests 的场景 OrdinaryOptionsConfigureCallbacksBeforeAndAfterTheExtensionArePreservedInOrder，核对触发条件和可观察结果。
    /// <para>Checks that ordinary Options Configure Callbacks Before And After The Extension Are Preserved In Order.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationRegistrationTests 拒绝不符合约束的输入，预期抛出 OptionsValidationException。
    /// <para>Checks that Device Capacity And Invalid Limits Are Reported At Host Start by requiring OptionsValidationException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationRegistration 场景下核对 <c>observer.Starts</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Invalid Configuration Prevents Other Hosted Services From Starting by comparing <c>observer.Starts</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationRegistrationTests 的场景 RepeatingTheSameDeviceConfigurationIsAnExplicitDuplicateNotAHiddenSecondOwner，核对触发条件和可观察结果。
    /// <para>Checks that repeating The Same Device Configuration Is An Explicit Duplicate Not AHidden Second Owner.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationRegistration 场景下核对 <c>catalog.Devices.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Separate Standard Options Caches May Reevaluate Pure Callbacks But Cannot Replace The Fixed Catalog by comparing <c>catalog.Devices.Count</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationRegistrationTests 的场景 OptionsCacheEvictionBeforeFirstCatalogResolutionCannotOverwriteTheStartupSnapshot，核对触发条件和可观察结果。
    /// <para>Checks that options Cache Eviction Before First Catalog Resolution Cannot Overwrite The Startup Snapshot.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationRegistrationTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Device Definition Rejects Ambiguous Identifiers Duplicate Parameters And Oversized Configuration by requiring ArgumentException.</para>
    /// </summary>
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

    /// <summary>
    /// 验证 CommunicationRegistrationTests 的场景 RuntimeAssemblyReferencesOnlyBclStandardExtensionsAndItsIndependentContracts，核对触发条件和可观察结果。
    /// <para>Checks that runtime Assembly References Only Bcl Standard Extensions And Its Independent Contracts.</para>
    /// </summary>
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

    /// <summary>
    /// 在 CommunicationRegistrationTests 中隔离 FactoryProbe 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for FactoryProbe within CommunicationRegistrationTests.</para>
    /// </summary>
    public sealed class FactoryProbe {
    /// <summary>
    /// 记录 FactoryProbe 场景中的 Constructions，用于核对预期和实际行为。
    /// <para>Captures constructions for comparing expected and observed behavior in FactoryProbe.</para>
    /// </summary>
    public int Constructions;
    /// <summary>
    /// 记录 FactoryProbe 场景中的 Creations，用于核对预期和实际行为。
    /// <para>Captures creations for comparing expected and observed behavior in FactoryProbe.</para>
    /// </summary>
    public int Creations; }
    /// <summary>
    /// 在 CommunicationRegistrationTests 中隔离 ProbeFactory 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for ProbeFactory within CommunicationRegistrationTests.</para>
    /// </summary>
    public sealed class ProbeFactory : ICommunicationSessionFactory
    {
        private readonly FactoryProbe _probe;
        /// <summary>
        /// 为 ProbeFactory 绑定本次使用的依赖与初始条件（probe）。
        /// <para>Initializes ProbeFactory with the supplied probe context.</para>
        /// </summary>
        /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
        public ProbeFactory(FactoryProbe probe) { _probe = probe; Interlocked.Increment(ref probe.Constructions); }
        /// <inheritdoc />
        /// <remarks>
        /// 校验配置并返回独立会话，创建时不得提前占用设备通道。
        /// <para>Validates configuration and returns an independent session without opening the device channel.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">当前状态无法完成 Create 所要求的操作。 / The current state prevents completion of create.</exception>
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
        { Interlocked.Increment(ref _probe.Creations); throw new InvalidOperationException("Configuration validation must not create a session."); }
    }
    /// <summary>
    /// 在 CommunicationRegistrationTests 中隔离 OtherFactory 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for OtherFactory within CommunicationRegistrationTests.</para>
    /// </summary>
    public sealed class OtherFactory : ICommunicationSessionFactory
    {
        /// <inheritdoc />
        /// <remarks>
        /// 校验配置并返回独立会话，创建时不得提前占用设备通道。
        /// <para>Validates configuration and returns an independent session without opening the device channel.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">当前状态无法完成 Create 所要求的操作。 / The current state prevents completion of create.</exception>
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
            => throw new InvalidOperationException("Configuration validation must not create a session.");
    }
    /// <summary>
    /// 在 CommunicationRegistrationTests 中隔离 AbstractFactory 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for AbstractFactory within CommunicationRegistrationTests.</para>
    /// </summary>
    public abstract class AbstractFactory : ICommunicationSessionFactory
    {
    /// <inheritdoc />
    /// <remarks>
    /// 校验配置并返回独立会话，创建时不得提前占用设备通道。
    /// <para>Validates configuration and returns an independent session without opening the device channel.</para>
    /// </remarks>
    public abstract ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session); }
    /// <summary>
    /// 在 CommunicationRegistrationTests 中隔离 OpenFactory 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for OpenFactory within CommunicationRegistrationTests.</para>
    /// </summary>
    /// <typeparam name="T">约束 OpenFactory 所用的 T 类型。 / Type used for the T contract in OpenFactory.</typeparam>
    public sealed class OpenFactory<T> : ICommunicationSessionFactory
    {
        /// <inheritdoc />
        /// <remarks>
        /// 校验配置并返回独立会话，创建时不得提前占用设备通道。
        /// <para>Validates configuration and returns an independent session without opening the device channel.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">当前状态无法完成 Create 所要求的操作。 / The current state prevents completion of create.</exception>
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
            => throw new InvalidOperationException("Configuration validation must not create a session.");
    }
    private sealed class FixedClock : TimeProvider
    {
    /// <inheritdoc />
    /// <remarks>
    /// 提供当前时钟的 UTC 基准，比较时间间隔时应使用同一时钟。
    /// <para>Supplies UTC from this clock. Use the same clock when comparing elapsed intervals.</para>
    /// </remarks>
    public override DateTimeOffset GetUtcNow() => new(2026, 12, 8, 0, 0, 0, TimeSpan.Zero); }
    /// <summary>
    /// 在 CommunicationRegistrationTests 中隔离 StartObserver 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for StartObserver within CommunicationRegistrationTests.</para>
    /// </summary>
    public sealed class StartObserver {
    /// <summary>
    /// 记录 StartObserver 场景中的 Starts，用于核对预期和实际行为。
    /// <para>Captures starts for comparing expected and observed behavior in StartObserver.</para>
    /// </summary>
    public int Starts; }
    /// <summary>
    /// 在 CommunicationRegistrationTests 中隔离 ObservedHostedService 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for ObservedHostedService within CommunicationRegistrationTests.</para>
    /// </summary>
    /// <param name="observer">本次调用的 observer 输入，按 StartObserver 约定处理。 / StartObserver input for observer in this operation.</param>
    public sealed class ObservedHostedService(StartObserver observer) : IHostedService
    {
        /// <inheritdoc />
        /// <remarks>
        /// 进入宿主启动流程，调用方应等待初始化结果后再使用服务。
        /// <para>Starts the hosted operation. Await initialization before consuming the service.</para>
        /// </remarks>
        public Task StartAsync(CancellationToken cancellationToken)
        { observer.Starts++; return Task.CompletedTask; }
        /// <inheritdoc />
        /// <remarks>
        /// 发起有序停机，取消等待不表示后台工作已经结束。
        /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
        /// </remarks>
        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
