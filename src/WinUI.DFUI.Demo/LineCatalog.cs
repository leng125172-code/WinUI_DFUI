using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.Windows.Globalization;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Demo.Localization;
using System.Globalization;

namespace WinUI.DFUI.Demo;

public sealed class DemoOptions
{
    public int StagePreviewMilliseconds { get; set; }
    public bool SimulateFirstLoadFailure { get; set; }
}

public sealed record LineCatalogData(Station[] Stations, Notice[] Notices);
public sealed record Station(string Code, string Name, string Detail, StationState State);
public enum StationState { Offline, Running, Attention, Fault, Idle }
public sealed record Notice(string Id, string Category, string Title, string Summary, string[] Paragraphs,
    string Date, bool Featured, string? Image)
{
    public string Meta => $"{Category}  /  {Date}";
}

public sealed class LineCatalog(IOptions<DemoOptions> options) : IDfuiStartupTask
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter<StationState>() }
    };
    private bool _failureSimulated;

    public string Name => "LineCatalog";
    public int Order => 10;
    public LineCatalogData? Current { get; private set; }

    public async Task ExecuteAsync(IProgress<DfuiStartupProgress> progress, CancellationToken cancellationToken)
    {
        Current = await LoadAsync((value, status) => progress.Report(new DfuiStartupProgress(value, status)), cancellationToken);
    }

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
