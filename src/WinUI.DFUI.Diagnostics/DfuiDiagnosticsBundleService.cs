// ============================================================================
// 文件名称 / File Name   : DfuiDiagnosticsBundleService.cs
// 项目/模块 / Module      : WinUI.DFUI.Diagnostics
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 DiagnosticsBundleService 中的诊断材料与导出。
//                          Handles diagnostic records and export in DiagnosticsBundleService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 在 Diagnostics 内协调调用方和 DiagnosticsBundleService 的数据边界。
//                          Coordinates data exchanged with DiagnosticsBundleService in Diagnostics.
// 关键约束 / Constraints : 诊断输出仅保留排查所需信息，避免记录凭据。
//                          Limit output to useful diagnostics and exclude credentials.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Diagnostics;

internal sealed class DfuiDiagnosticsBundleService : IDfuiDiagnosticsBundleService
{
    private const int SectionByteLimit = 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IDfuiConfigStore _config;
    private readonly DfuiStorageOptions _storage;
    private readonly DfuiHostOptions _host;
    private readonly TimeProvider _clock;
    private readonly (string Name, IDfuiDiagnosticsSource Source)[] _sources;
    private readonly DfuiDiagnosticsBundleOptions _options;
    private readonly ILogger<DfuiDiagnosticsBundleService> _logger;

    /// <summary>
    /// 为 DfuiDiagnosticsBundleService 绑定本次使用的依赖与初始条件（config, storage, host, options）。
    /// <para>Initializes DfuiDiagnosticsBundleService with the supplied config, storage, host, options context.</para>
    /// </summary>
    /// <param name="config">传给 DfuiDiagnosticsBundleService 的 IDfuiConfigStore 输入。 / IDfuiConfigStore input to DfuiDiagnosticsBundleService.</param>
    /// <param name="storage">传给 DfuiDiagnosticsBundleService 的 IOptions&lt;DfuiStorageOptions&gt; 输入。 / IOptions&lt;DfuiStorageOptions&gt; input to DfuiDiagnosticsBundleService.</param>
    /// <param name="host">本次调用的 host 输入，按 IOptions&lt;DfuiHostOptions&gt; 约定处理。 / IOptions&lt;DfuiHostOptions&gt; input for host in this operation.</param>
    /// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
    /// <param name="sources">本次处理使用的 sources 集合，调用期间保持内容稳定。 / Input sequence for sources. Keep it stable during the call.</param>
    /// <param name="clock">提供时间基准，测试时可替换为受控时钟。 / Time source that tests can replace with a controlled clock.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    /// <exception cref="ArgumentOutOfRangeException">DfuiDiagnosticsBundleService 的输入不符合范围或格式要求。 / Invalid input range or format for DfuiDiagnosticsBundleService.</exception>
    /// <exception cref="ArgumentException">DfuiDiagnosticsBundleService 的输入不符合范围或格式要求。 / Invalid input range or format for DfuiDiagnosticsBundleService.</exception>
    public DfuiDiagnosticsBundleService(IDfuiConfigStore config, IOptions<DfuiStorageOptions> storage,
        IOptions<DfuiHostOptions> host, IOptions<DfuiDiagnosticsBundleOptions> options,
        IEnumerable<IDfuiDiagnosticsSource> sources, TimeProvider clock, ILogger<DfuiDiagnosticsBundleService> logger)
    {
        _config = config; _storage = storage.Value; _host = host.Value; _clock = clock; _logger = logger;
        var value = options.Value;
        if (value.MaximumLogFiles is < 1 or > 100 || value.MaximumLogFileBytes is < 1024 or > 16 * 1024 * 1024
            || value.MaximumTotalLogBytes < value.MaximumLogFileBytes || value.MaximumTotalLogBytes > 32 * 1024 * 1024
            || value.MaximumLogRecords is < 1 or > 100_000)
            throw new ArgumentOutOfRangeException(nameof(options), "Invalid diagnostics collection limits.");
        _options = new() { MaximumLogFiles = value.MaximumLogFiles, MaximumLogFileBytes = value.MaximumLogFileBytes,
            MaximumTotalLogBytes = value.MaximumTotalLogBytes, MaximumLogRecords = value.MaximumLogRecords, LogTextRedactor = value.LogTextRedactor };
        _sources = sources.Select(source => (source.Name, source)).ToArray();
        if (_sources.Length > 32 || _sources.Any(source => string.IsNullOrEmpty(source.Name) || source.Name.Length > 64
            || source.Name.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '_')))
            || _sources.Select(source => source.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != _sources.Length)
            throw new ArgumentException("Diagnostics sources require unique safe names and at most 32 sections.", nameof(sources));
    }

    /// <summary>
    /// 在 DfuiDiagnosticsBundleService 中调度 Export，调用方需要观察异步结果及异常。
    /// <para>Coordinates export in DfuiDiagnosticsBundleService. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="destinationPath">传给 GetFullPath 的 string 输入。不可为空。 / string input to GetFullPath. Required.</param>
    /// <param name="context">限定本次处理范围的上下文。省略时为 <c>null</c>。 / Context delimiting this invocation. Defaults to <c>null</c>.</param>
    /// <param name="overwrite">传给 ExportCoreAsync 的 bool 输入。省略时为 <c>false</c>。 / bool input to ExportCoreAsync. Defaults to <c>false</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 ExportAsync 的处理结果。 / Await for the result of export.</returns>
    /// <exception cref="ArgumentException">ExportAsync 的输入不符合范围或格式要求。 / Invalid input range or format for ExportAsync.</exception>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>context?.RasterizationScale is { } scale &amp;&amp; (!double.IsFinite(scale) || scale &lt;= 0 || scale &gt; 16)</c>。 / Rejected when a guard holds, including <c>context?.RasterizationScale is { } scale &amp;&amp; (!double.IsFinite(scale) || scale &lt;= 0 || scale &gt; 16)</c>.</exception>
    public Task<DfuiDiagnosticsBundleResult> ExportAsync(string destinationPath, DfuiDiagnosticsContext? context = null,
        bool overwrite = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        if (!Path.IsPathFullyQualified(destinationPath) || !string.Equals(Path.GetExtension(destinationPath), ".zip", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Choose an absolute ZIP destination.", nameof(destinationPath));
        // [AI-Note] 非有限数不能直接参与范围判断或坐标换算。
        // [AI-Note] Check nonfinite values before applying range or coordinate calculations.
        if (context?.RasterizationScale is { } scale && (!double.IsFinite(scale) || scale <= 0 || scale > 16))
            throw new ArgumentOutOfRangeException(nameof(context));
        string path = Path.GetFullPath(destinationPath);
        return Task.Run(() => ExportCoreAsync(path, context, overwrite, cancellationToken), cancellationToken);
    }

    private async Task<DfuiDiagnosticsBundleResult> ExportCoreAsync(string path, DfuiDiagnosticsContext? context, bool overwrite, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (File.Exists(path) && !overwrite) throw new IOException("The diagnostics destination already exists.");
        string directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        string temporary = Path.Combine(directory, ".dfui-diagnostics-" + Guid.NewGuid().ToString("N") + ".tmp");
        var warnings = new HashSet<string>(StringComparer.Ordinal);
        var entries = new List<EntrySummary>();
        var sourceStates = new List<object>();
        long archiveBytes;
        bool temporaryCreated = false;
        try
        {
            using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                temporaryCreated = true;
                using (var zip = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true))
                {
                    AddJson(zip, "environment.json", new { capturedUtc = _clock.GetUtcNow(), appId = _host.AppId,
                        applicationVersion = Assembly.GetEntryAssembly()?.GetName().Version?.ToString(),
                        coreVersion = typeof(DfuiHost).Assembly.GetName().Version?.ToString(),
                        osVersion = Environment.OSVersion.Version.ToString(), osArchitecture = RuntimeInformation.OSArchitecture.ToString(),
                        processArchitecture = RuntimeInformation.ProcessArchitecture.ToString(), frameworkVersion = Environment.Version.ToString(),
                        rasterizationScale = context?.RasterizationScale, highContrast = context?.IsHighContrast }, entries, token);
                    // Explicit projection: no arbitrary settings, accounts, paths or environment variables.
                    var settings = _config.Snapshot;
                    AddJson(zip, "configuration.json", new { settings.SchemaVersion,
                        themeMode = Enum.IsDefined(settings.ThemeMode) ? settings.ThemeMode.ToString() : "Unknown",
                        accentColorHex = DfuiAppSettings.TryParseHex(settings.AccentColorHex, out var accent) ? DfuiAppSettings.ToHex(accent) : null,
                        settings.IsNavigationRailPinned, accountConfigured = !string.IsNullOrEmpty(settings.LastSignedInAccount),
                        customSectionCount = settings.CustomSections.Count, additionalPropertyCount = settings.AdditionalProperties.Count,
                        projection = "framework-fields-only" }, entries, token);
                    foreach (var (name, source) in _sources)
                    {
                        token.ThrowIfCancellationRequested();
                        byte[] bytes;
                        string status = "collected";
                        try
                        {
                            var section = await source.CaptureAsync(token).ConfigureAwait(false);
                            bytes = Serialize(section);
                            if (section.ValueKind == JsonValueKind.Object && section.TryGetProperty("status", out var state)
                                && state.ValueKind == JsonValueKind.String && state.GetString() is "disabled" or "not_started" or "partial" or "unavailable")
                                status = state.GetString()!;
                        }
                        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
                        catch (Exception)
                        {
                            warnings.Add("source_unavailable:" + name);
                            sourceStates.Add(new { name, status = "unavailable" });
                            continue;
                        }
                        AddBytes(zip, "sources/" + name + ".json", bytes, entries, token);
                        sourceStates.Add(new { name, status });
                        if (status is "not_started" or "partial" or "unavailable") warnings.Add("source_status:" + name + ":" + status);
                    }
                    CollectLogs(zip, entries, warnings, token);
                    AddJson(zip, "manifest.json", new { schemaVersion = 1, createdUtc = _clock.GetUtcNow(),
                        configurationPolicy = "framework-fields-only", logTextPolicy = _options.LogTextRedactor is null ? "metadata-only" : "host-redactor",
                        sources = sourceStates, files = entries.ToArray(), warnings = warnings.Order(StringComparer.Ordinal).ToArray() }, entries, token);
                }
                token.ThrowIfCancellationRequested();
                file.Flush(flushToDisk: true);
                archiveBytes = file.Length;
            }
            token.ThrowIfCancellationRequested();
            // This publish is the commit point: late cancellation cannot retract a published ZIP.
            if (overwrite && File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
            temporaryCreated = false;
            return new(path, entries.Count, archiveBytes, warnings.Order(StringComparer.Ordinal).ToArray());
        }
        finally
        {
            if (temporaryCreated)
                try { File.Delete(temporary); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                { _logger.LogError(error, "Could not remove diagnostics temporary output"); }
        }
    }

    private void CollectLogs(ZipArchive zip, List<EntrySummary> entries, HashSet<string> warnings, CancellationToken token)
    {
        string logs = Path.Combine(_storage.ResolveApplicationDataDirectory(_host), "logs");
        FileInfo[] files;
        try
        {
            if (!Directory.Exists(logs)) return;
            if ((File.GetAttributes(logs) & FileAttributes.ReparsePoint) != 0) { warnings.Add("log_directory_link_skipped"); return; }
            var discovered = new DirectoryInfo(logs).EnumerateFiles("*.jsonl", SearchOption.TopDirectoryOnly)
                .Where(file => file.Name.StartsWith(_host.AppId + "-", StringComparison.OrdinalIgnoreCase))
                .Take(1025).ToArray();
            if (discovered.Length > 1024) warnings.Add("log_discovery_limited");
            files = discovered.Take(1024).OrderByDescending(file => file.LastWriteTimeUtc)
                .ThenBy(file => file.Name, StringComparer.Ordinal).Take(_options.MaximumLogFiles).ToArray();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { warnings.Add("logs_unavailable"); return; }
        int inputRemaining = _options.MaximumTotalLogBytes, outputRemaining = _options.MaximumTotalLogBytes, recordsRemaining = _options.MaximumLogRecords;
        int sequence = 0;
        var categories = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var source in files)
        {
            token.ThrowIfCancellationRequested();
            if (inputRemaining <= 0 || outputRemaining <= 0 || recordsRemaining <= 0) { warnings.Add("log_collection_limited"); break; }
            byte[] input;
            bool cut;
            try
            {
                if ((source.Attributes & FileAttributes.ReparsePoint) != 0) { warnings.Add("log_link_skipped"); continue; }
                using var stream = new FileStream(source.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                int count = (int)Math.Min(stream.Length, Math.Min(_options.MaximumLogFileBytes, inputRemaining));
                cut = stream.Length > count;
                if (cut) { stream.Seek(-count, SeekOrigin.End); warnings.Add("log_file_truncated"); }
                input = new byte[count];
                int read = 0;
                while (read < input.Length) { token.ThrowIfCancellationRequested(); int n = stream.Read(input, read, input.Length - read); if (n == 0) break; read += n; }
                if (read != input.Length) Array.Resize(ref input, read);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { warnings.Add("log_read_failed"); continue; }
            inputRemaining -= input.Length;
            using var output = new MemoryStream();
            int lower = cut ? Array.IndexOf(input, (byte)'\n') + 1 : 0;
            if (cut && lower == 0) { warnings.Add("log_record_incomplete"); continue; }
            var retained = new List<byte[]>();
            int outputBytes = 0, end = input.Length;
            if (end > lower && input[end - 1] == (byte)'\n') end--;
            while (end > lower && recordsRemaining > 0)
            {
                token.ThrowIfCancellationRequested();
                int start = Math.Max(lower, Array.LastIndexOf(input, (byte)'\n', end - 1, end - lower) + 1);
                int length = end - start;
                var line = input.AsMemory(start, length); end = start - 1;
                if (length == 0) continue;
                byte[] record;
                try { using var document = JsonDocument.Parse(line); record = ProjectLog(document.RootElement, warnings, categories); }
                catch (Exception error) when (error is JsonException or InvalidDataException or InvalidOperationException)
                { warnings.Add("log_record_incomplete"); continue; }
                if (record.Length + 1 > Math.Min(_options.MaximumLogFileBytes, outputRemaining) - outputBytes) { warnings.Add("log_collection_limited"); break; }
                retained.Add(record); outputBytes += record.Length + 1; recordsRemaining--;
            }
            for (int index = retained.Count - 1; index >= 0; index--) { output.Write(retained[index]); output.WriteByte((byte)'\n'); }
            if (recordsRemaining == 0) warnings.Add("log_collection_limited");
            outputRemaining -= (int)output.Length;
            if (output.Length != 0) AddBytes(zip, $"logs/{++sequence:D4}.jsonl", output.ToArray(), entries, token);
        }
    }

    private byte[] ProjectLog(JsonElement source, HashSet<string> warnings, Dictionary<string, string> categories)
    {
        if (source.ValueKind != JsonValueKind.Object || !source.TryGetProperty("utc", out var utc) || !utc.TryGetDateTimeOffset(out var timestamp))
            throw new InvalidDataException("Malformed log record.");
        var row = new Dictionary<string, object?> { ["utc"] = timestamp.ToUniversalTime() };
        row["level"] = source.TryGetProperty("level", out var level) && level.ValueKind == JsonValueKind.String
            && Enum.TryParse<LogLevel>(level.GetString(), out var parsed) && Enum.IsDefined(parsed) ? parsed.ToString() : "Unknown";
        row["eventId"] = source.TryGetProperty("eventId", out var id) && id.TryGetInt32(out int eventId) ? eventId : 0;
        if (source.TryGetProperty("category", out var category) && category.ValueKind == JsonValueKind.String)
        {
            string name = category.GetString()!;
            if (!categories.TryGetValue(name, out string? alias)) { alias = "category-" + (categories.Count + 1).ToString(System.Globalization.CultureInfo.InvariantCulture); categories.Add(name, alias); }
            row["categoryId"] = alias;
        }
        row["hasException"] = source.TryGetProperty("exception", out var exception) && exception.ValueKind == JsonValueKind.String;
        if (_options.LogTextRedactor is not null)
            foreach (string name in new[] { "message", "exception" })
                if (source.TryGetProperty(name, out var field) && field.ValueKind == JsonValueKind.String)
                {
                    try
                    {
                        string? text = _options.LogTextRedactor(field.GetString()!);
                        if (text is null || text.Length > _options.MaximumLogFileBytes / 4) { warnings.Add("log_redactor_output_rejected"); continue; }
                        row[name] = text;
                    }
                    catch (Exception) { warnings.Add("log_redactor_failed"); }
                }
        return JsonSerializer.SerializeToUtf8Bytes(row);
    }

    private static byte[] Serialize<T>(T value)
    {
        using var output = new LimitedMemoryStream(SectionByteLimit);
        using (var writer = new Utf8JsonWriter(output)) JsonSerializer.Serialize(writer, value, JsonOptions);
        return output.ToArray();
    }
    private static void AddJson<T>(ZipArchive zip, string name, T value, List<EntrySummary> entries, CancellationToken token) => AddBytes(zip, name, Serialize(value), entries, token);
    private static void AddBytes(ZipArchive zip, string name, byte[] bytes, List<EntrySummary> entries, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var stream = zip.CreateEntry(name, CompressionLevel.Optimal).Open();
        for (int offset = 0; offset < bytes.Length; offset += 16_384)
        { token.ThrowIfCancellationRequested(); stream.Write(bytes, offset, Math.Min(16_384, bytes.Length - offset)); }
        entries.Add(new(name, bytes.Length, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()));
    }
    private sealed record EntrySummary(string Name, int Bytes, string Sha256);
    private sealed class LimitedMemoryStream(int limit) : MemoryStream
    {
        /// <inheritdoc />
        /// <remarks>
        /// LimitedMemoryStream 处理 Write 时使用 Check，结果受本次调用上下文约束。
        /// <para>Uses Check in the LimitedMemoryStream path for write.</para>
        /// </remarks>
        public override void Write(byte[] buffer, int offset, int count) { Check(count); base.Write(buffer, offset, count); }
        /// <inheritdoc />
        /// <remarks>
        /// LimitedMemoryStream 处理 Write 时使用 Check，结果受本次调用上下文约束。
        /// <para>Uses Check in the LimitedMemoryStream path for write.</para>
        /// </remarks>
        public override void Write(ReadOnlySpan<byte> buffer) { Check(buffer.Length); base.Write(buffer); }
        private void Check(int count) { if (Length + count > limit) throw new InvalidDataException("Diagnostic section is too large."); }
    }
}
