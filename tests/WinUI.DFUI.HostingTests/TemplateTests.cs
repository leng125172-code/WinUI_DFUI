#pragma warning disable CA2007 // Assertions remain on the test context.
using DFUI_APP_NAMESPACE;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Logging;
using WinUI.DFUI.Security;
using WinUI.DFUI.Tasks;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class TemplateTests
{
    [TestMethod]
    public async Task WorkbenchAdapterDoesNotAcceptTheStarterExampleAccount()
    {
        foreach (var kind in Enum.GetValues<DfuiLoginKind>())
        {
            var result = await new WorkbenchAuthenticator().AuthenticateAsync(new(kind, "operator", "dfui-demo"));
            Assert.IsFalse(result.Succeeded);
            Assert.IsNull(result.Session);
        }
    }

    [TestMethod]
    public async Task WorkbenchAdapterHonorsCancellation()
    {
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() =>
            new WorkbenchAuthenticator().AuthenticateAsync(new(DfuiLoginKind.Password, "operator", "dfui-demo"), new CancellationToken(true)));
    }

    [TestMethod]
    public async Task ExplicitTemplateAuthenticatorRejectsOtherCredentialsAndModes()
    {
        var auth = new SampleAuthenticator();
        foreach (var kind in Enum.GetValues<DfuiLoginKind>())
        foreach (var pair in new[] { ("", ""), ("operator", "wrong"), ("other", "dfui-demo"), ("operator", "dfui-demo") })
        {
            if (kind == DfuiLoginKind.Password && pair == ("operator", "dfui-demo")) continue;
            var result = await auth.AuthenticateAsync(new(kind, pair.Item1, pair.Item2));
            Assert.IsFalse(result.Succeeded);
            Assert.IsNull(result.Session);
            Assert.IsFalse(string.IsNullOrWhiteSpace(result.ErrorMessage));
        }
    }

    [TestMethod]
    public async Task ExplicitTemplateAccountHasOnlyOperatorRole()
    {
        var result = await new SampleAuthenticator().AuthenticateAsync(new(DfuiLoginKind.Password, "operator", "dfui-demo"));
        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual("operator", result.Session!.Account);
        Assert.AreEqual(DfuiRole.Operator, result.Session.Role);
    }

    [TestMethod]
    public async Task TemplateAuthenticatorHonorsCancellationBeforeCheckingCredentials()
    {
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() =>
            new SampleAuthenticator().AuthenticateAsync(new(DfuiLoginKind.Password, "operator", "dfui-demo"), new CancellationToken(true)));
    }

    [TestMethod]
    public async Task GeneratedTaskCompletesThroughActualHostAndWritesLog()
    {
        using var host = CreateHost();
        await host.StartAsync();
        try
        {
            var result = await host.Services.GetRequiredService<IDfuiTaskService>().Enqueue("sample.task").Completion.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.AreEqual(DfuiTaskState.Succeeded, result.State);
            Assert.AreEqual(1d, result.Progress);
            Assert.IsTrue(host.Services.GetRequiredService<IDfuiLogBuffer>().Read().Entries.Any(x => x.Category == typeof(SampleTask).FullName && x.Message.Contains(result.ExecutionId.ToString(), StringComparison.Ordinal)));
        }
        finally { await host.StopAsync(); }
    }

    [TestMethod]
    public async Task GeneratedTaskCanBeCanceledAndDrainedWithoutSuccess()
    {
        using var host = CreateHost();
        await host.StartAsync();
        try
        {
            var tasks = host.Services.GetRequiredService<IDfuiTaskService>();
            var handle = tasks.Enqueue("sample.task");
            Assert.IsTrue(tasks.Cancel(handle.ExecutionId));
            var result = await handle.Completion.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.AreEqual(DfuiTaskState.Canceled, result.State);
            Assert.IsTrue(result.Progress < 1);
        }
        finally { await host.StopAsync(); }
    }

    private static IHost CreateHost()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddDfuiLogBuffer();
        builder.Services.AddDfuiTask<SampleTask>("sample.task");
        return builder.Build();
    }
}
