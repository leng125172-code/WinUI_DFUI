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
