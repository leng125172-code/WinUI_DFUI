// ============================================================================
// 文件名称 / File Name   : LineCatalog.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Demo 中组织 LineCatalog 的日志记录与显示。
//                          Coordinates log capture and display for LineCatalog in Demo.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 LineCatalog。
//                          Map view data and interaction results to LineCatalog.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.Windows.Globalization;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Demo.Localization;
using System.Globalization;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 在 Demo 中组织 LineCatalog 的日志记录与显示。
/// <para>Coordinates log capture and display for LineCatalog in Demo.</para>
/// </summary>
/// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
public sealed class LineCatalog(IOptions<DemoOptions> options) : IDfuiStartupTask
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter<StationState>() }
    };
    private bool _failureSimulated;

    /// <summary>
    /// 供 LineCatalog 呈现 Name，不作为持久化标识。
    /// <para>Presentation text for LineCatalog name. Do not use it as a persisted key.</para>
    /// </summary>
    public string Name => "LineCatalog";
    /// <summary>
    /// 由当前实例的 <c>10</c> 计算，读取时以 LineCatalog 的状态为准。
    /// <para>Derived from <c>10</c> in the current LineCatalog context.</para>
    /// </summary>
    public int Order => 10;
    /// <summary>
    /// 供 LineCatalog 处理日志记录与显示时使用的 Current，按 LineCatalogData? 契约传递。
    /// <para>Carries current as LineCatalogData? for log capture and display in LineCatalog.</para>
    /// </summary>
    public LineCatalogData? Current { get; private set; }

    /// <inheritdoc />
    /// <remarks>
    /// 在 LineCatalog 中执行 Execute，等待 LoadAsync 返回后再继续后续处理。
    /// <para>Coordinates execute in LineCatalog, awaiting LoadAsync before continuing.</para>
    /// </remarks>
    public async Task ExecuteAsync(IProgress<DfuiStartupProgress> progress, CancellationToken cancellationToken)
    {
        Current = await LoadAsync((value, status) => progress.Report(new DfuiStartupProgress(value, status)), cancellationToken);
    }

    /// <summary>
    /// 在 LineCatalog 中执行 Load，等待 Delay 返回后再继续后续处理。
    /// <para>Coordinates load in LineCatalog, awaiting Delay before continuing.</para>
    /// </summary>
    /// <param name="report">本次调用使用的 report 委托，由调用方提供。 / Caller-provided delegate for report.</param>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 LoadAsync 的处理结果。 / Await for the result of load.</returns>
    /// <exception cref="System.IO.IOException">不满足调用要求，触发条件包括 <c>options.Value.SimulateFirstLoadFailure &amp;&amp; !_failureSimulated</c>。 / Rejected when a guard holds, including <c>options.Value.SimulateFirstLoadFailure &amp;&amp; !_failureSimulated</c>.</exception>
    /// <exception cref="System.IO.InvalidDataException">当前状态无法完成 LoadAsync 所要求的操作。 / The current state prevents completion of load async.</exception>
    public async Task<LineCatalogData> LoadAsync(Action<double, string> report, CancellationToken token)
    {
        var delay = TimeSpan.FromMilliseconds(Math.Clamp(options.Value.StagePreviewMilliseconds, 0, 1_500));
        report(0.12, DemoText.Get("CatalogLoadingSettings"));
        await Task.Delay(delay, token);
        var language = ApplicationLanguages.PrimaryLanguageOverride;
        if (string.IsNullOrEmpty(language)) language = CultureInfo.CurrentUICulture.Name;
        var catalogFile = language.StartsWith("zh", StringComparison.OrdinalIgnoreCase)
            ? "line-data.json" : "line-data-english.json";
        await using var source = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Assets", catalogFile));
        report(0.44, DemoText.Get("CatalogLoadingStations"));
        var data = await JsonSerializer.DeserializeAsync<LineCatalogData>(source, JsonOptions, token);
        await Task.Delay(delay, token);
        if (options.Value.SimulateFirstLoadFailure && !_failureSimulated)
        {
            _failureSimulated = true;
            throw new IOException(DemoText.Get("CatalogSimulatedFailure"));
        }
        if (data is null || data.Stations is not { Length: > 0 } || data.Notices is not { Length: > 0 } ||
            !data.Notices.Any(notice => notice.Featured))
        {
            throw new InvalidDataException(DemoText.Get("CatalogMissingData"));
        }
        report(0.78, DemoText.Get("CatalogPreparingWorkbench"));
        await Task.Delay(delay, token);
        Current = data;
        return data;
    }
}
