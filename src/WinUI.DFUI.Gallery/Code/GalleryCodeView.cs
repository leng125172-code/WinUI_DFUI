// ============================================================================
// 文件名称 / File Name   : GalleryCodeView.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Code
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Code 中组织 GalleryCodeView 的代码展示与格式处理。
//                          Coordinates source presentation for GalleryCodeView in Code.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryCodeView。
//                          Map view data and interaction results to GalleryCodeView.
// 关键约束 / Constraints : 格式调整不能改动示例代码的实际含义。
//                          Preserve the semantics of displayed code during formatting.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.Gallery.Code;

/// <summary>Selectable, formatted syntax-coloured text; copying uses the same Source as the display.</summary>
internal sealed class GalleryCodeView : UserControl
{
    private readonly GallerySession _session;
    private readonly RichTextBlock _text = new() { IsTextSelectionEnabled = true, TextWrapping = TextWrapping.NoWrap, FontFamily = new FontFamily("Consolas"), FontSize = 13 };
    private CodeLanguage _language;
    internal string Source { get; private set; } = "";
    internal GalleryCodeView(GallerySession session)
    {
        _session = session;
        Content = new ScrollViewer { Content = _text, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollMode = ScrollMode.Enabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(16), MaxHeight = 420 };
        AutomationProperties.SetAutomationId(_text, "GalleryCodeText");
        Loaded += (_, _) => { _session.AppearanceChanged += OnAppearance; Render(); };
        Unloaded += (_, _) => _session.AppearanceChanged -= OnAppearance;
    }
    internal void SetCode(string source, CodeLanguage language)
    { Source = language == CodeLanguage.Xaml ? XamlCodeFormatter.Format(source) : source; _language = language; Render(); }
    private void OnAppearance(object? sender, EventArgs args) => Render();
    private void Render()
    {
        if (!IsLoaded) return;
        var paragraph = new Paragraph();
        bool highContrast = new AccessibilitySettings().HighContrast;
        var palette = (ResourceDictionary)Application.Current.Resources.ThemeDictionaries[ActualTheme == ElementTheme.Dark ? "Dark" : "Light"];
        Brush? systemForeground = highContrast ? new SolidColorBrush(new UISettings().GetColorValue(UIColorType.Foreground)) : null;
        foreach (var token in CodeTokenizer.Tokenize(Source, _language))
            paragraph.Inlines.Add(new Run { Text = Source.Substring(token.Start, token.Length), Foreground = systemForeground ?? (Brush)palette["Code" + token.Kind] });
        _text.Blocks.Clear(); _text.Blocks.Add(paragraph);
    }
}
