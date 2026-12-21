// ============================================================================
// 文件名称 / File Name   : NavigationGalleryViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 NavigationGalleryViewModel 的页面导航与选中状态。
//                          Coordinates page navigation and selection for NavigationGalleryViewModel in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 NavigationGalleryViewModel。
//                          Map view data and interaction results to NavigationGalleryViewModel.
// 关键约束 / Constraints : 导航标识独立于显示名称，页面退出后停止响应旧事件。
//                          Keep navigation keys independent of labels and detach handlers on exit.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 Pages 中组织 NavigationGalleryViewModel 的页面导航与选中状态。
/// <para>Coordinates page navigation and selection for NavigationGalleryViewModel in Pages.</para>
/// </summary>
public sealed class NavigationGalleryViewModel : ObservableObject
{
    private int _selectedIndex, _commands, _nextDocument = 3;
    private bool? _autoMode = false;
    private double _barWidth = 540;
    private string _lastCommand = "无";
    /// <summary>
    /// 建立 NavigationGalleryViewModel 的初始状态，供页面导航与选中状态使用。
    /// <para>Prepares the initial NavigationGalleryViewModel state for page navigation and selection.</para>
    /// </summary>
    public NavigationGalleryViewModel()
    {
        Documents.Add(new("NavigationTabOverview", "概览", false, "工位 A"));
        Documents.Add(new("NavigationTabDevice", "设备", true, "ST-01"));
        ResetPath();
        CloseDocumentCommand = new RelayCommand<NavigationDocument>(document => { if (document is not null) CloseDocument(document); }, document => document?.CanClose == true);
        ExecuteCommand = new RelayCommand<object?>(value => { _commands++; _lastCommand = value?.ToString() ?? "无"; NotifySummary(); });
        Documents.CollectionChanged += (_, _) => NotifySummary();
        Path.CollectionChanged += (_, _) => OnPropertyChanged(nameof(PathLabel));
    }
    /// <summary>
    /// 供 NavigationGalleryViewModel 处理页面导航与选中状态时使用的 Documents，按 ObservableCollection&lt;NavigationDocument&gt; 契约传递。
    /// <para>Carries documents as ObservableCollection&lt;NavigationDocument&gt; for page navigation and selection in NavigationGalleryViewModel.</para>
    /// </summary>
    public ObservableCollection<NavigationDocument> Documents { get; } = [];
    /// <summary>
    /// 供 NavigationGalleryViewModel 处理页面导航与选中状态时使用的 Path，按 ObservableCollection&lt;string&gt; 契约传递。
    /// <para>Carries path as ObservableCollection&lt;string&gt; for page navigation and selection in NavigationGalleryViewModel.</para>
    /// </summary>
    public ObservableCollection<string> Path { get; } = [];
    /// <summary>
    /// 将 NavigationGalleryViewModel 的 Execute 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Execute through the command bound to NavigationGalleryViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand<object?> ExecuteCommand { get; }
    /// <summary>
    /// 将 NavigationGalleryViewModel 的 Close Document 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Close Document through the command bound to NavigationGalleryViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand<NavigationDocument> CloseDocumentCommand { get; }
    /// <summary>
    /// 由当前实例的 <c>_selectedIndex; set { if (SetProperty(ref _selectedIndex, value)) NotifySummary(); } }</c> 计算，读取时以 NavigationGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_selectedIndex; set { if (SetProperty(ref _selectedIndex, value)) NotifySummary(); } }</c> in the current NavigationGalleryViewModel context.</para>
    /// </summary>
    public int SelectedIndex { get => _selectedIndex; set { if (SetProperty(ref _selectedIndex, value)) NotifySummary(); } }
    /// <summary>
    /// 由当前实例的 <c>_autoMode; set { if (SetProperty(ref _autoMode, value)) NotifySummary(); } }</c> 计算，读取时以 NavigationGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_autoMode; set { if (SetProperty(ref _autoMode, value)) NotifySummary(); } }</c> in the current NavigationGalleryViewModel context.</para>
    /// </summary>
    public bool? AutoMode { get => _autoMode; set { if (SetProperty(ref _autoMode, value)) NotifySummary(); } }
    /// <summary>
    /// 由当前实例的 <c>_barWidth; set =&gt; SetProperty(ref _barWidth, value); }</c> 计算，读取时以 NavigationGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_barWidth; set =&gt; SetProperty(ref _barWidth, value); }</c> in the current NavigationGalleryViewModel context.</para>
    /// </summary>
    public double BarWidth { get => _barWidth; set => SetProperty(ref _barWidth, value); }
    /// <summary>
    /// 供 NavigationGalleryViewModel 呈现 Summary，不作为持久化标识。
    /// <para>Presentation text for NavigationGalleryViewModel summary. Do not use it as a persisted key.</para>
    /// </summary>
    public string Summary => $"标签：{(SelectedIndex >= 0 && SelectedIndex < Documents.Count ? Documents[SelectedIndex].Title : "未选择")}；文档：{Documents.Count}；命令：{_commands}；来源：{_lastCommand}；自动：{(AutoMode == true ? "开" : "关")}";
    /// <summary>
    /// 供 NavigationGalleryViewModel 呈现 Path Label，不作为持久化标识。
    /// <para>Presentation text for NavigationGalleryViewModel path label. Do not use it as a persisted key.</para>
    /// </summary>
    public string PathLabel => "路径：" + string.Join(" / ", Path);
    /// <summary>
    /// NavigationGalleryViewModel 处理 Add Document 时使用 Add，结果受本次调用上下文约束。
    /// <para>Uses Add in the NavigationGalleryViewModel path for add document.</para>
    /// </summary>
    public void AddDocument()
    {
        int id = _nextDocument++;
        Documents.Add(new("NavigationTabDocument" + id, "文档 " + id, true, "新记录"));
        SelectedIndex = Documents.Count - 1;
    }
    /// <summary>
    /// NavigationGalleryViewModel 处理 Close Document 时使用 Remove，结果受本次调用上下文约束。
    /// <para>Uses Remove in the NavigationGalleryViewModel path for close document.</para>
    /// </summary>
    /// <param name="document">传给 Remove 的 NavigationDocument 输入。 / NavigationDocument input to Remove.</param>
    public void CloseDocument(NavigationDocument document)
    { if (document.CanClose) Documents.Remove(document); }
    /// <summary>
    /// NavigationGalleryViewModel 处理 Navigate Path 时使用 RemoveAt，结果受本次调用上下文约束。
    /// <para>Uses RemoveAt in the NavigationGalleryViewModel path for navigate path.</para>
    /// </summary>
    /// <param name="index">当前集合内的位置，使用前需核对范围。 / Position within the current collection bounds.</param>
    public void NavigatePath(int index)
    { if (index >= 0 && index < Path.Count) while (Path.Count > index + 1) Path.RemoveAt(Path.Count - 1); }
    /// <summary>
    /// NavigationGalleryViewModel 处理 Reset Path 时使用 Clear，结果受本次调用上下文约束。
    /// <para>Uses Clear in the NavigationGalleryViewModel path for reset path.</para>
    /// </summary>
    public void ResetPath()
    { Path.Clear(); Path.Add("工厂"); Path.Add("装配线 A"); Path.Add("工位 ST-01"); OnPropertyChanged(nameof(PathLabel)); }
    private void NotifySummary() => OnPropertyChanged(nameof(Summary));
}
