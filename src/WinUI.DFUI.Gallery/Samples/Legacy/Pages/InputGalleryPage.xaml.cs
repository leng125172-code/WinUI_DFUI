// ============================================================================
// 文件名称 / File Name   : InputGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 InputGalleryPage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for InputGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 InputGalleryPage。
//                          Map view data and interaction results to InputGalleryPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 Pages 中组织 InputGalleryPage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for InputGalleryPage in Pages.</para>
/// </summary>
public sealed partial class InputGalleryPage : Page, IWorkbenchPage
{
    /// <summary>
    /// 载入 InputGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for InputGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    public InputGalleryPage() => InitializeComponent();
    /// <summary>
    /// 按实际可用宽度重新计算布局，避免用屏幕分辨率代替窗口视口。
    /// <para>Recalculates layout from available width rather than screen resolution.</para>
    /// </summary>
    /// <param name="width">布局计算可用的横向空间。 / Horizontal space available to the layout calculation.</param>
    public void SetViewportWidth(double width)
    {
        GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
        bool narrow = width < 900;
        FieldsSecondColumn.Width = narrow ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        FrameworkElement[] items = [Station, Password, Quantity, Suggestion, Date, Calendar, Time, Mode, Inspection, Automatic, Priority, RadioGroup, Speed, Disabled];
        int rows = narrow ? items.Length : (items.Length + 1) / 2;
        if (Fields.RowDefinitions.Count != rows)
        {
            Fields.RowDefinitions.Clear();
            for (int index = 0; index < rows; index++)
                Fields.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }
        for (int index = 0; index < items.Length; index++)
        {
            Grid.SetColumn(items[index], narrow ? 0 : index % 2);
            Grid.SetRow(items[index], narrow ? index : index / 2);
        }
    }
    private void OnSuggestionTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput && DataContext is InputGalleryViewModel model)
            sender.ItemsSource = model.Devices.Where(item => item.Contains(sender.Text, StringComparison.OrdinalIgnoreCase)).ToArray();
    }
    private void OnSuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args) => sender.Text = args.SelectedItem.ToString();
}
