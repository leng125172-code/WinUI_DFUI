// ============================================================================
// 文件名称 / File Name   : NoticeDetailViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Pages
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 WorkbenchViewModels.cs 拆分 / Extracted from WorkbenchViewModels.cs
// 功能说明 / Description : 为 WorkbenchViewModels 提供 Activate, InvalidOperationException, OnPropertyChanged 操作，调用范围由 NoticeDetailViewModel 限定。
//                          Provides Activate, InvalidOperationException, OnPropertyChanged operations for WorkbenchViewModels through NoticeDetailViewModel.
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
/// 在 WorkbenchViewModels 中隔离 NoticeDetailViewModel 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for NoticeDetailViewModel within WorkbenchViewModels.</para>
/// </summary>
/// <param name="catalog">解析标识时使用的定义集合，引用项须在该集合中登记。 / Definitions against which referenced identifiers are resolved.</param>
public sealed class NoticeDetailViewModel(LineCatalog catalog) : ObservableObject, IDfuiViewModel
{
    /// <summary>
    /// 供 NoticeDetailViewModel 处理组件调用与数据传递时使用的 Meta，按 string 契约传递。
    /// <para>Carries meta as string for component calls and data flow in NoticeDetailViewModel.</para>
    /// </summary>
    public string Meta { get; private set; } = "";
    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get; private set; } = "";
    /// <summary>
    /// 供 NoticeDetailViewModel 呈现 Summary，不作为持久化标识。
    /// <para>Presentation text for NoticeDetailViewModel summary. Do not use it as a persisted key.</para>
    /// </summary>
    public string Summary { get; private set; } = "";
    /// <summary>
    /// 供 NoticeDetailViewModel 处理组件调用与数据传递时使用的 Paragraphs，按 IReadOnlyList&lt;string&gt; 契约传递。
    /// <para>Carries paragraphs as IReadOnlyList&lt;string&gt; for component calls and data flow in NoticeDetailViewModel.</para>
    /// </summary>
    public IReadOnlyList<string> Paragraphs { get; private set; } = [];
    /// <summary>
    /// 供 NoticeDetailViewModel 处理组件调用与数据传递时使用的 Image，按 ImageSource? 契约传递。
    /// <para>Carries image as ImageSource? for component calls and data flow in NoticeDetailViewModel.</para>
    /// </summary>
    public ImageSource? Image { get; private set; }
    /// <summary>
    /// 由当前实例的 <c>Image is null ? Visibility.Collapsed : Visibility.Visible</c> 计算，读取时以 NoticeDetailViewModel 的状态为准。
    /// <para>Derived from <c>Image is null ? Visibility.Collapsed : Visibility.Visible</c> in the current NoticeDetailViewModel context.</para>
    /// </summary>
    public Visibility ImageVisibility => Image is null ? Visibility.Collapsed : Visibility.Visible;

    /// <summary>
    /// 使当前对象参与活动上下文，切换上下文时需对应停用。
    /// <para>Enters the active context. Pair activation with deactivation when switching contexts.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    /// <exception cref="InvalidOperationException">当前状态无法完成 Activate 所要求的操作。 / The current state prevents completion of activate.</exception>
    public void Activate(DfuiNavigationContext context)
    {
        var item = catalog.Current?.Notices.FirstOrDefault(candidate => Equals(candidate.Id, context.Parameter))
            ?? throw new InvalidOperationException($"Unknown notice '{context.Parameter}'.");
        Meta = $"{item.Meta}  /  {item.Id}";
        Title = item.Title;
        Summary = item.Summary;
        Paragraphs = item.Paragraphs;
        Image = ImageUri(item) is { } uri ? new BitmapImage(uri) : null;
        OnPropertyChanged(nameof(Meta));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(Paragraphs));
        OnPropertyChanged(nameof(Image));
        OnPropertyChanged(nameof(ImageVisibility));
    }

    /// <summary>
    /// 停止响应当前活动上下文的事件，实例仍可能再次启用。
    /// <para>Stops responding to the active context without assuming permanent disposal.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Deactivate(DfuiNavigationContext context) { }

    internal static Uri? ImageUri(Notice item) => item.Image is { Length: > 0 } file
        ? new Uri($"ms-appx:///Assets/{Uri.EscapeDataString(file)}")
        : null;
}
