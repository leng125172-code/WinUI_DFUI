// ============================================================================
// 文件名称 / File Name   : WorkspaceGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 WorkspaceGalleryPage 的工作区与选项卡布局。
//                          Coordinates workspace and tab layout for WorkspaceGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 WorkspaceGalleryPage。
//                          Map view data and interaction results to WorkspaceGalleryPage.
// 关键约束 / Constraints : 用稳定标识恢复布局，不能按本地化标题匹配。
//                          Restore layout using stable identifiers rather than translated titles.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Localization;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 Pages 中组织 WorkspaceGalleryPage 的工作区与选项卡布局。
/// <para>Coordinates workspace and tab layout for WorkspaceGalleryPage in Pages.</para>
/// </summary>
public sealed partial class WorkspaceGalleryPage : Page, IDfuiNavigationAware
{
    private readonly IndustrialWorkspaceModel _model = new();
    private readonly IndustrialWorkspaceDocument[] _documents;
    private readonly WorkspaceGalleryPersistence _persistence;
    private readonly ILogger<WorkspaceGalleryPage> _logger;
    private IDfuiNavigationService? _navigation;
    private Task? _initialization;
    private bool _persist;
    private string _status = LegacyText.Get("WorkspaceLoading");
    /// <summary>
    /// 载入 WorkspaceGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for WorkspaceGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="persistence">传给 WorkspaceGalleryPage 的 WorkspaceGalleryPersistence 输入。 / WorkspaceGalleryPersistence input to WorkspaceGalleryPage.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    public WorkspaceGalleryPage(WorkspaceGalleryPersistence persistence, ILogger<WorkspaceGalleryPage> logger)
    {
        _persistence = persistence; _logger = logger;
        InitializeComponent(); IsEnabled = false;
        _documents = new[] { "Overview", "DeviceA", "DeviceB", "Notes" }.Select(id => new IndustrialWorkspaceDocument(id, LegacyText.Get("Workspace" + id), new WorkspaceDocumentDetails(id, LegacyText.Get("Workspace" + id), LegacyText.Get("WorkspaceDocumentHint")), canClose: id != "Overview")).ToArray();
        Workspace.Model = _model; Defaults();
        _model.Changed += (_, _) => { if (_persist) _persistence.TryQueueSave(_model.CaptureLayout()); };
        Loaded += OnLoaded;
    }
    private async void OnLoaded(object sender, RoutedEventArgs args)
    { _initialization ??= InitializeAsync(); await _initialization; if (IsLoaded) { Status.Text = _status; IsEnabled = true; } }
    private async Task InitializeAsync()
    {
        try
        {
            var saved = await _persistence.LoadAsync();
            if (saved is not null && !_model.TryRestoreLayout(saved, _documents)) throw new InvalidDataException("Unsupported workspace layout.");
            _persist = true; _status = LegacyText.Get("WorkspacePersistenceReady");
        }
        catch (Exception error) when (error is IOException or InvalidDataException or OperationCanceledException)
        { _persist = false; _status = LegacyText.Get("WorkspacePersistenceError"); _logger.LogWarning(error, "Workspace gallery layout was preserved after a load failure"); }
    }
    private void Defaults()
    {
        var layout = new IndustrialWorkspaceLayout { IsSplit = true, ActivePane = IndustrialWorkspacePane.Primary, PrimarySelectedId = "DeviceA", SecondarySelectedId = "DeviceB", Documents = new[] { new IndustrialWorkspacePlacement { Id = "Overview", IsPinned = true }, new IndustrialWorkspacePlacement { Id = "DeviceA" }, new IndustrialWorkspacePlacement { Id = "DeviceB", Pane = IndustrialWorkspacePane.Secondary } } };
        _model.TryRestoreLayout(layout, _documents);
    }
    private void OnOpen(object sender, RoutedEventArgs args)
    { if (sender is Button { Tag: string id } && _documents.FirstOrDefault(d => d.Id == id) is { } doc) _model.Open(doc, _model.ActivePane); }
    private void OnReset(object sender, RoutedEventArgs args) => Defaults();
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    /// <summary>
    /// 按本次导航上下文准备页面，缓存页面重新进入时也会触发。
    /// <para>Prepares the page for this navigation, including re-entry into a cached page.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedTo(DfuiNavigationContext context) => _navigation = context.Navigation;
    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedFrom(DfuiNavigationContext context) => _navigation = null;
}
