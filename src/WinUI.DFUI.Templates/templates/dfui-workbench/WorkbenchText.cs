// ============================================================================
// 文件名称 / File Name   : WorkbenchText.cs
// 项目/模块 / Module      : DFUI_APP_NAMESPACE
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 DFUI_APP_NAMESPACE 中组织 WorkbenchText 的界面文本与格式化。
//                          Coordinates UI text and formatting for WorkbenchText in DFUI_APP_NAMESPACE.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 WorkbenchText。
//                          Map view data and interaction results to WorkbenchText.
// 关键约束 / Constraints : 显示文本随区域变化，不用作持久化键。
//                          Do not persist localized labels as keys.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Xml.Linq;

namespace DFUI_APP_NAMESPACE;

internal static class WorkbenchText
{
    private static readonly Lazy<IReadOnlyDictionary<string, string>> English = new(() => Read("en-US"));
    private static readonly Lazy<IReadOnlyDictionary<string, string>> Chinese = new(() => Read("zh-CN"));
    private static string _language = CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? "zh-CN" : "en-US";
    /// <summary>
    /// 由当前实例的 <c>_language</c> 计算，读取时以 WorkbenchText 的状态为准。
    /// <para>Derived from <c>_language</c> in the current WorkbenchText context.</para>
    /// </summary>
    public static string Language => _language;
    /// <summary>
    /// 在 WorkbenchText 的 Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies WorkbenchText subscribers of Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    public static event Action? Changed;
    /// <summary>
    /// 为 WorkbenchText 约定 Get 的调用边界，依据界面文本与格式化的当前状态处理。
    /// <para>Defines the get operation for UI text and formatting within WorkbenchText.</para>
    /// </summary>
    /// <param name="key">传给 Get 的 string 输入。 / string input to Get.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of get.</returns>
    public static string Get(string key) => (Language == "zh-CN" ? Chinese.Value : English.Value)[key];
    /// <summary>
    /// WorkbenchText 处理 Set Language 时使用 not，结果受本次调用上下文约束。
    /// <para>Uses not in the WorkbenchText path for set language.</para>
    /// </summary>
    /// <param name="language">用于初始化 PrimaryLanguageOverride 的 string 值。 / string value used to initialize PrimaryLanguageOverride.</param>
    /// <exception cref="ArgumentException">SetLanguage 的输入不符合范围或格式要求。 / Invalid input range or format for SetLanguage.</exception>
    public static void SetLanguage(string language)
    {
        if (language is not ("zh-CN" or "en-US")) throw new ArgumentException("Unsupported language.", nameof(language));
        _language = language;
        Microsoft.Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = language;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture;
        Changed?.Invoke();
    }
    private static IReadOnlyDictionary<string, string> Read(string language)
    {
        using var stream = typeof(WorkbenchText).Assembly.GetManifestResourceStream("DFUI_APP_NAMESPACE.Workbench." + language + ".resw")
            ?? throw new InvalidOperationException("Application string catalog missing.");
        return XElement.Load(stream).Elements("data").ToDictionary(x => x.Attribute("name")!.Value, x => x.Element("value")!.Value);
    }
}
