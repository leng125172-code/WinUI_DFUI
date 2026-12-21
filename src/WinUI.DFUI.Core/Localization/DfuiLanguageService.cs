// ============================================================================
// 文件名称 / File Name   : DfuiLanguageService.cs
// 项目/模块 / Module      : WinUI.DFUI.Localization
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-15
// 修改记录 / History     : 2026-12-15 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiLanguageService.cs 拆分 / Extracted from IDfuiLanguageService.cs
// 功能说明 / Description : 为 IDfuiLanguageService 提供 InvalidOperationException, ArgumentException, Match 操作，调用范围由 DfuiLanguageService 限定。
//                          Provides InvalidOperationException, ArgumentException, Match operations for IDfuiLanguageService through DfuiLanguageService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-15
// 核心职责 / Core Duty   : 在 Localization 内协调调用方和 LanguageService 的数据边界。
//                          Coordinates data exchanged with LanguageService in Localization.
// 关键约束 / Constraints : 语言切换仅刷新显示文本，保留资源键和设备标识。
//                          Refresh display text without changing resource keys or device identifiers.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Reflection;
using Microsoft.Windows.Globalization;

namespace WinUI.DFUI.Localization;

internal sealed class DfuiLanguageService : IDfuiLanguageService
{
    private readonly string _preferenceFile;

    /// <summary>
    /// 为 DfuiLanguageService 绑定本次使用的依赖与初始条件（assembly, resourcePrefix, preferenceFile, startupOverride）。
    /// <para>Initializes DfuiLanguageService with the supplied assembly, resourcePrefix, preferenceFile, startupOverride context.</para>
    /// </summary>
    /// <param name="assembly">用于初始化 AvailableLanguages 的 Assembly 值。不可为空。 / Assembly value used to initialize AvailableLanguages. Required.</param>
    /// <param name="resourcePrefix">传给 InvalidOperationException 的 string 输入。不可为空。 / string input to InvalidOperationException. Required.</param>
    /// <param name="preferenceFile">传给 GetFullPath 的 string 输入。不可为空。 / string input to GetFullPath. Required.</param>
    /// <param name="startupOverride">传给 Match 的 string? 输入。 / string? input to Match.</param>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>AvailableLanguages.Count == 0</c>。 / Rejected when a guard holds, including <c>AvailableLanguages.Count == 0</c>.</exception>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>startupOverride is not null &amp;&amp; Match(startupOverride) is null</c>。 / Rejected when a guard holds, including <c>startupOverride is not null &amp;&amp; Match(startupOverride) is null</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiLanguageService(Assembly assembly, string resourcePrefix, string preferenceFile, string? startupOverride)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentException.ThrowIfNullOrWhiteSpace(resourcePrefix);
        ArgumentException.ThrowIfNullOrWhiteSpace(preferenceFile);
        _preferenceFile = Path.GetFullPath(preferenceFile);
        AvailableLanguages = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(resourcePrefix, StringComparison.Ordinal)
                && name.EndsWith(".resw", StringComparison.OrdinalIgnoreCase))
            .Select(name => name[resourcePrefix.Length..^5])
            .Select(tag => TryCulture(tag))
            .Where(culture => culture is not null)
            .Select(culture => new DfuiLanguage(culture!.Name, culture.NativeName))
            .DistinctBy(language => language.Tag, StringComparer.OrdinalIgnoreCase)
            .OrderBy(language => language.Tag, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (AvailableLanguages.Count == 0)
            throw new InvalidOperationException($"No RESW language resources match '{resourcePrefix}' in {assembly.GetName().Name}.");

        if (startupOverride is not null && Match(startupOverride) is null)
            throw new ArgumentException("The requested startup language has no registered RESW resources.", nameof(startupOverride));
        string? preferred = startupOverride ?? ReadPreference() ?? ApplicationLanguages.PrimaryLanguageOverride;
        CurrentLanguage = Match(preferred) ?? Match(CultureInfo.CurrentUICulture.Name)
            ?? Match("en-US") ?? AvailableLanguages[0].Tag;
        ApplicationLanguages.PrimaryLanguageOverride = CurrentLanguage;
    }

    /// <summary>
    /// 语言选择器可列出的资源语言集合。
    /// <para>Resource languages offered by the language selector.</para>
    /// </summary>
    public IReadOnlyList<DfuiLanguage> AvailableLanguages { get; }
    /// <summary>
    /// 当前界面选用的语言，缺失的资源仍按回退规则解析。
    /// <para>Selected UI language. Missing resources still follow fallback rules.</para>
    /// </summary>
    public string CurrentLanguage { get; private set; }
    /// <summary>
    /// 在 DfuiLanguageService 的 Language Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies DfuiLanguageService subscribers of Language Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<string>? LanguageChanged;

    /// <summary>
    /// DfuiLanguageService 处理 Set Language 时使用 FirstOrDefault，结果受本次调用上下文约束。
    /// <para>Uses FirstOrDefault in the DfuiLanguageService path for set language.</para>
    /// </summary>
    /// <param name="tag">传给 Equals 的 string 输入。 / string input to Equals.</param>
    /// <exception cref="ArgumentException">SetLanguage 的输入不符合范围或格式要求。 / Invalid input range or format for SetLanguage.</exception>
    public void SetLanguage(string tag)
    {
        string selected = AvailableLanguages.FirstOrDefault(language =>
            string.Equals(language.Tag, tag, StringComparison.OrdinalIgnoreCase))?.Tag
            ?? throw new ArgumentException("The requested language has no registered RESW resources.", nameof(tag));
        if (string.Equals(CurrentLanguage, selected, StringComparison.OrdinalIgnoreCase)) return;
        string previous = ApplicationLanguages.PrimaryLanguageOverride;
        ApplicationLanguages.PrimaryLanguageOverride = selected;
        try
        {
            string directory = Path.GetDirectoryName(_preferenceFile)!;
            Directory.CreateDirectory(directory);
            string temporary = Path.Combine(directory, "." + Path.GetFileName(_preferenceFile) + "." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllText(temporary, selected);
                File.Move(temporary, _preferenceFile, true);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
        catch
        {
            ApplicationLanguages.PrimaryLanguageOverride = previous;
            throw;
        }
        CurrentLanguage = selected;
        LanguageChanged?.Invoke(this, selected);
    }

    private string? Match(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return null;
        string? exact = AvailableLanguages.FirstOrDefault(language =>
            string.Equals(language.Tag, tag, StringComparison.OrdinalIgnoreCase))?.Tag;
        if (exact is not null) return exact;
        string neutral = tag.Split('-')[0];
        return AvailableLanguages.FirstOrDefault(language =>
            string.Equals(language.Tag.Split('-')[0], neutral, StringComparison.OrdinalIgnoreCase))?.Tag;
    }

    private string? ReadPreference()
    {
        try { return File.Exists(_preferenceFile) ? File.ReadAllText(_preferenceFile).Trim() : null; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private static CultureInfo? TryCulture(string tag)
    {
        try { return CultureInfo.GetCultureInfo(tag); }
        catch (CultureNotFoundException) { return null; }
    }
}
