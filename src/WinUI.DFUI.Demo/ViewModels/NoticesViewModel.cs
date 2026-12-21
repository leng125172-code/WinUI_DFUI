// ============================================================================
// 文件名称 / File Name   : NoticesViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Pages
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 WorkbenchViewModels.cs 拆分 / Extracted from WorkbenchViewModels.cs
// 功能说明 / Description : 为 WorkbenchViewModels 提供 Filter, Activate, Deactivate 操作，调用范围由 NoticesViewModel 限定。
//                          Provides Filter, Activate, Deactivate operations for WorkbenchViewModels through NoticesViewModel.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 WorkbenchViewModels。
//                          Map view data and interaction results to WorkbenchViewModels.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Localization;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Messaging;

namespace WinUI.DFUI.Demo.Pages;

/// <summary>
/// 在 WorkbenchViewModels 中隔离 NoticesViewModel 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for NoticesViewModel within WorkbenchViewModels.</para>
/// </summary>
/// <param name="catalog">解析标识时使用的定义集合，引用项须在该集合中登记。 / Definitions against which referenced identifiers are resolved.</param>
public sealed class NoticesViewModel(LineCatalog catalog) : ObservableObject, IDfuiViewModel
{
    private string _category = DemoText.Get("NoticesAllCategory");
    private LineCatalogData? _data;

    /// <summary>
    /// 供 NoticesViewModel 处理组件调用与数据传递时使用的 Category，按 string 契约传递。
    /// <para>Carries category as string for component calls and data flow in NoticesViewModel.</para>
    /// </summary>
    public string Category
    {
        get => _category;
        set
        {
            if (!string.IsNullOrEmpty(value) && SetProperty(ref _category, value))
                Filter();
        }
    }

    /// <summary>
    /// 供 NoticesViewModel 处理组件调用与数据传递时使用的 Filtered，按 IReadOnlyList&lt;Notice&gt; 契约传递。
    /// <para>Carries filtered as IReadOnlyList&lt;Notice&gt; for component calls and data flow in NoticesViewModel.</para>
    /// </summary>
    public IReadOnlyList<Notice> Filtered { get; private set; } = [];
    /// <summary>
    /// 供 NoticesViewModel 呈现 Count Label，不作为持久化标识。
    /// <para>Presentation text for NoticesViewModel count label. Do not use it as a persisted key.</para>
    /// </summary>
    public string CountLabel => Filtered.Count == 0 ? DemoText.Get("NoticesEmpty") :
        string.Format(System.Globalization.CultureInfo.CurrentCulture, DemoText.Get("NoticesCount"), Filtered.Count);

    /// <summary>
    /// 使当前对象参与活动上下文，切换上下文时需对应停用。
    /// <para>Enters the active context. Pair activation with deactivation when switching contexts.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Activate(DfuiNavigationContext context)
    {
        if (ReferenceEquals(_data, catalog.Current))
            return;
        _data = catalog.Current;
        Filter();
    }

    /// <summary>
    /// 停止响应当前活动上下文的事件，实例仍可能再次启用。
    /// <para>Stops responding to the active context without assuming permanent disposal.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Deactivate(DfuiNavigationContext context) { }

    private void Filter()
    {
        Filtered = _data?.Notices.Where(item => Category == DemoText.Get("NoticesAllCategory") || item.Category == Category).ToArray() ?? [];
        OnPropertyChanged(nameof(Filtered));
        OnPropertyChanged(nameof(CountLabel));
    }
}
