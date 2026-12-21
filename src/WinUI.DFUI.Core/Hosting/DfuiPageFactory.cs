// ============================================================================
// 文件名称 / File Name   : DfuiPageFactory.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiPageFactory.cs 拆分 / Extracted from IDfuiPageFactory.cs
// 功能说明 / Description : 为 IDfuiPageFactory 提供 CreatePage, InvalidOperationException 操作，调用范围由 DfuiPageFactory 限定。
//                          Provides CreatePage, InvalidOperationException operations for IDfuiPageFactory through DfuiPageFactory.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 PageFactory 的数据边界。
//                          Coordinates data exchanged with PageFactory in Hosting.
// 关键约束 / Constraints : 保持服务生命周期和调用方作用域一致，禁止隐式启动额外宿主。
//                          Match service lifetime to its owner without implicitly starting another host.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;

namespace WinUI.DFUI.Hosting;

internal sealed class DfuiPageFactory(
    IServiceProvider services,
    IDfuiPageRegistry registry,
    IEnumerable<DfuiPageRegistration> registrations) : IDfuiPageFactory
{
    private readonly Dictionary<Type, Type> _models = registrations.Where(registration => registration.ViewModelType is not null)
        .GroupBy(registration => registration.PageType)
        .ToDictionary(group => group.Key, group => group.Select(registration => registration.ViewModelType!).Distinct().Single());

    private readonly ConditionalWeakTable<FrameworkElement, object> _boundModels = new();

    /// <summary>
    /// 为 DfuiPageFactory 约定 Create Page 的调用边界，依据组件调用与数据传递的当前状态处理。
    /// <para>Defines the create page operation for component calls and data flow within DfuiPageFactory.</para>
    /// </summary>
    /// <typeparam name="TPage">约束 CreatePage 所用的 TPage 类型。 / Type used for the TPage contract in CreatePage.</typeparam>
    /// <returns>供调用方继续处理的 TPage 结果。 / TPage result for the caller of create page.</returns>
    public TPage CreatePage<TPage>() where TPage : FrameworkElement => (TPage)CreatePage(typeof(TPage));

    /// <summary>
    /// DfuiPageFactory 处理 Create Page 时使用 GetPageType，结果受本次调用上下文约束。
    /// <para>Uses GetPageType in the DfuiPageFactory path for create page.</para>
    /// </summary>
    /// <param name="key">传给 GetPageType 的 string 输入。 / string input to GetPageType.</param>
    /// <returns>供调用方继续处理的 FrameworkElement 结果。 / FrameworkElement result for the caller of create page.</returns>
    public FrameworkElement CreatePage(string key) => CreatePage(registry.GetPageType(key));

    /// <summary>
    /// DfuiPageFactory 处理 Create Page 时使用 GetRequiredService，结果受本次调用上下文约束。
    /// <para>Uses GetRequiredService in the DfuiPageFactory path for create page.</para>
    /// </summary>
    /// <param name="pageType">传给 TryGetValue 的 Type 输入。不可为空。 / Type input to TryGetValue. Required.</param>
    /// <returns>供调用方继续处理的 FrameworkElement 结果。 / FrameworkElement result for the caller of create page.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>services.GetRequiredService(pageType) is not FrameworkElement element</c>。 / Rejected when a guard holds, including <c>services.GetRequiredService(pageType) is not FrameworkElement element</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public FrameworkElement CreatePage(Type pageType)
    {
        ArgumentNullException.ThrowIfNull(pageType);
        if (services.GetRequiredService(pageType) is not FrameworkElement element)
            throw new InvalidOperationException($"Resolved service {pageType.FullName} is not a FrameworkElement.");
        if (_models.TryGetValue(pageType, out var modelType))
        {
            element.DataContext = _boundModels.GetValue(element, _ => services.GetRequiredService(modelType));
        }
        return element;
    }
}
