using Microsoft.Extensions.DependencyInjection;
using Microsoft.Testing.Extensions;
using Microsoft.Testing.Platform.Builder;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.HostingTests;
using WinUI.DFUI.Storage;

if (args is ["--verify-localization-roundtrip", var localizationReport])
{
    try { LocalizationTests.VerifyInChild(); File.WriteAllText(localizationReport, "PASS"); return 0; }
    catch (Exception error) { File.WriteAllText(localizationReport, error.ToString()); return 1; }
}

if (args is ["--inject-fatal-domain-error", var childDataDirectory])
{
    var fatalBuilder = DfuiHost.CreateApplicationBuilder();
    fatalBuilder.Services.ConfigureDfuiStorage(options => options.DataDirectory = childDataDirectory);
    _ = new DfuiHostLifecycle(fatalBuilder.Build());
    throw new InvalidOperationException("DFUI fatal domain logging fixture");
}

ITestApplicationBuilder builder = await TestApplication.CreateBuilderAsync(args);
builder.AddMSTest(() => [typeof(HostingTests).Assembly]);
builder.AddTrxReportProvider();
using ITestApplication app = await builder.BuildAsync();
return await app.RunAsync();
