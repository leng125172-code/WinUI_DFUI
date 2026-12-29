// ============================================================================
// 文件名称 / File Name   : GalleryHomePage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-30 Codex 显示当前控件库的版本 / Read the version of the loaded controls
// 功能说明 / Description : 在 Pages 中组织 GalleryHomePage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for GalleryHomePage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryHomePage。
//                          Map view data and interaction results to GalleryHomePage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Models;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Pages;

/// <summary>
/// 在 Pages 中组织 GalleryHomePage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for GalleryHomePage in Pages.</para>
/// </summary>
public sealed partial class GalleryHomePage : Page, IDfuiNavigationAware
{
    private readonly GallerySession _session;
    private string? _category;
    /// <summary>
    /// 载入 GalleryHomePage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for GalleryHomePage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
    public GalleryHomePage(GallerySession session)
    {
        _session = session; InitializeComponent();
        // [AI-Note] 用户可单独选择模板版本，首页只显示当前进程实际加载的控件版本。
        // [AI-Note] Templates have their own version. Report the controls loaded in this process.
        var controlsVersion = typeof(IndustrialNavigationRail).Assembly.GetName().Version?.ToString(3) ?? "—";
        LibraryTitle.Text = $"WinUI.DFUI {controlsVersion}";
        Loaded += (_, _) => { _session.LanguageChanged += OnLanguage; Render(); };
        Unloaded += (_, _) => _session.LanguageChanged -= OnLanguage;
    }
    private void OnLanguage(object? sender, EventArgs args) => Render();
    private void Render()
    {
        Heading.Title = _session.Get(_category is null ? "Home" : "Category_" + _category);
        Heading.Subtitle = _session.Get("Intro"); Intro.Text = _session.Get("Intro");
        GettingStarted.Content = _session.Get("Sample_getting-started");
        Cards.ItemsSource = GalleryCatalog.Search(null, _category, GallerySession.SearchText).Select(e => new GalleryTile(e, _session)).ToArray();
    }
    private async void OnCard(object sender, ItemClickEventArgs args)
    {
        if (args.ClickedItem is GalleryTile item && _session.Navigation is { } nav)
        {
            var entry = GalleryCatalog.Find(item.Id);
            await nav.NavigateAsync(entry.Route, entry.Route == "sample" ? entry.Id : null);
        }
    }
    private async void OnGettingStarted(object sender, RoutedEventArgs args)
    { if (_session.Navigation is { } nav) await nav.NavigateAsync("sample", "getting-started"); }
    /// <summary>
    /// 按本次导航上下文准备页面，缓存页面重新进入时也会触发。
    /// <para>Prepares the page for this navigation, including re-entry into a cached page.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedTo(DfuiNavigationContext context) { _category = context.Parameter as string; if (IsLoaded) Render(); }
    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedFrom(DfuiNavigationContext context) { }
}
