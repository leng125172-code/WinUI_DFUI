// ============================================================================
// 文件名称 / File Name   : Program.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 WinUI.DFUI.Hosting 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for WinUI.DFUI.Hosting.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 通过独立用例核对宿主服务与生命周期。
//                          Checks host service lifetime using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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
