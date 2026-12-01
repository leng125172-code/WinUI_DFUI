using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// Endfield-inspired industrial section header with diagonal arrow tag, uppercase code,
/// CMY calibration strip, micro-dot matrix, bold display heading, and optional trailing actions.
/// </summary>
[ContentProperty(Name = nameof(Actions))]
public class IndustrialSectionHeader : Control
{
    public static readonly DependencyProperty EyebrowProperty = DependencyProperty.Register(
        nameof(Eyebrow), typeof(string), typeof(IndustrialSectionHeader), new PropertyMetadata(""));

    public static readonly DependencyProperty CodeProperty = DependencyProperty.Register(
        nameof(Code), typeof(string), typeof(IndustrialSectionHeader), new PropertyMetadata("SECTION"));

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(IndustrialSectionHeader), new PropertyMetadata(""));

    public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(
        nameof(Subtitle), typeof(string), typeof(IndustrialSectionHeader), new PropertyMetadata(""));

    public static readonly DependencyProperty TitleAutomationIdProperty = DependencyProperty.Register(
        nameof(TitleAutomationId), typeof(string), typeof(IndustrialSectionHeader), new PropertyMetadata(""));

    public static readonly DependencyProperty ShowCalibrationMarksProperty = DependencyProperty.Register(
        nameof(ShowCalibrationMarks), typeof(bool), typeof(IndustrialSectionHeader), new PropertyMetadata(true));

    public static readonly DependencyProperty ActionsProperty = DependencyProperty.Register(
        nameof(Actions), typeof(object), typeof(IndustrialSectionHeader), new PropertyMetadata(null));

    public IndustrialSectionHeader() => DefaultStyleKey = typeof(IndustrialSectionHeader);

    public string Eyebrow { get => (string)GetValue(EyebrowProperty); set => SetValue(EyebrowProperty, value); }
    public string Code { get => (string)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Subtitle { get => (string)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    public string TitleAutomationId { get => (string)GetValue(TitleAutomationIdProperty); set => SetValue(TitleAutomationIdProperty, value); }
    public bool ShowCalibrationMarks { get => (bool)GetValue(ShowCalibrationMarksProperty); set => SetValue(ShowCalibrationMarksProperty, value); }
    public object? Actions { get => GetValue(ActionsProperty); set => SetValue(ActionsProperty, value); }
}
