// ============================================================================
// 文件名称 / File Name   : TemplateTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-30 Codex 核对终态进度文案 / Check the retained progress message
// 功能说明 / Description : 验证 Template 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for Template.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将 HostingTests 的实际输出与场景预期比对。
//                          Compare the observed HostingTests output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

/// <summary>
/// 验证 Template 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Template.</para>
/// </summary>
[TestClass]
public sealed class TemplateTests
{
    /// <summary>
    /// 验证 TemplateTests 的场景 WorkbenchAdapterDoesNotAcceptTheStarterExampleAccount，核对触发条件和可观察结果。
    /// <para>Checks that workbench Adapter Does Not Accept The Starter Example Account.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 TemplateTests 的场景 WorkbenchAdapterHonorsCancellation，核对触发条件和可观察结果。
    /// <para>Checks that workbench Adapter Honors Cancellation.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkbenchAdapterHonorsCancellation()
    {
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() =>
            new WorkbenchAuthenticator().AuthenticateAsync(new(DfuiLoginKind.Password, "operator", "dfui-demo"), new CancellationToken(true)));
    }

    /// <summary>
    /// 检查 Template 场景结束时 <c>string.IsNullOrWhiteSpace(result.ErrorMessage)</c> 为假。
    /// <para>Checks that Explicit Template Authenticator Rejects Other Credentials And Modes. The final condition <c>string.IsNullOrWhiteSpace(result.ErrorMessage)</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Template 场景下核对 <c>result.Session.Role</c>，期望结果为 <c>DfuiRole.Operator</c>。
    /// <para>Checks that Explicit Template Account Has Only Operator Role by comparing <c>result.Session.Role</c> with <c>DfuiRole.Operator</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ExplicitTemplateAccountHasOnlyOperatorRole()
    {
        var result = await new SampleAuthenticator().AuthenticateAsync(new(DfuiLoginKind.Password, "operator", "dfui-demo"));
        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual("operator", result.Session!.Account);
        Assert.AreEqual(DfuiRole.Operator, result.Session.Role);
    }

    /// <summary>
    /// 验证 TemplateTests 的场景 TemplateAuthenticatorHonorsCancellationBeforeCheckingCredentials，核对触发条件和可观察结果。
    /// <para>Checks that template Authenticator Honors Cancellation Before Checking Credentials.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task TemplateAuthenticatorHonorsCancellationBeforeCheckingCredentials()
    {
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() =>
            new SampleAuthenticator().AuthenticateAsync(new(DfuiLoginKind.Password, "operator", "dfui-demo"), new CancellationToken(true)));
    }

    /// <summary>
    /// 任务完成时核对末次进度、完成步数和同一执行编号的日志。
    /// <para>Verify that the final count and completion log belong to the same finished execution.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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
            string expected = System.Globalization.CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase)
                ? "已完成 10 / 10 步" : "10 of 10 steps complete";
            Assert.AreEqual(expected, result.Message);
            Assert.IsTrue(host.Services.GetRequiredService<IDfuiLogBuffer>().Read().Entries.Any(x => x.Category == typeof(SampleTask).FullName && x.Message.Contains(result.ExecutionId.ToString(), StringComparison.Ordinal)));
        }
        finally { await host.StopAsync(); }
    }

    /// <summary>
    /// 验证 TemplateTests 的场景 GeneratedTaskCanBeCanceledAndDrainedWithoutSuccess，核对触发条件和可观察结果。
    /// <para>Checks that generated Task Can Be Canceled And Drained Without Success.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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
