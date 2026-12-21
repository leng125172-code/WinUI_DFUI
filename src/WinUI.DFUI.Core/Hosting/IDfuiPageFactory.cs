// ============================================================================
// 文件名称 / File Name   : IDfuiPageFactory.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 PageFactory 中的模块服务与调用契约。
//                          Handles module contracts and services in PageFactory.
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

/// <summary>
/// 处理 PageFactory 中的模块服务与调用契约。
/// <para>Resolves DI-injected pages from <see cref="Microsoft.Extensions.Hosting.IHost"/> and binds a registered view model before the view enters the visual tree.</para>
/// </summary>
public interface IDfuiPageFactory
{
    /// <summary>
    /// 为 IDfuiPageFactory 约定 Create Page 的调用边界，依据组件调用与数据传递的当前状态处理。
    /// <para>Defines the create page operation for component calls and data flow within IDfuiPageFactory.</para>
    /// </summary>
    /// <typeparam name="TPage">约束 CreatePage 所用的 TPage 类型。 / Type used for the TPage contract in CreatePage.</typeparam>
    /// <returns>供调用方继续处理的 TPage 结果。 / TPage result for the caller of create page.</returns>
    TPage CreatePage<TPage>() where TPage : FrameworkElement;
    /// <summary>
    /// 为 IDfuiPageFactory 约定 Create Page 的调用边界，依据组件调用与数据传递的当前状态处理。
    /// <para>Defines the create page operation for component calls and data flow within IDfuiPageFactory.</para>
    /// </summary>
    /// <param name="key">传给 CreatePage 的 string 输入。 / string input to CreatePage.</param>
    /// <returns>供调用方继续处理的 FrameworkElement 结果。 / FrameworkElement result for the caller of create page.</returns>
    FrameworkElement CreatePage(string key);
    /// <summary>
    /// 为 IDfuiPageFactory 约定 Create Page 的调用边界，依据组件调用与数据传递的当前状态处理。
    /// <para>Defines the create page operation for component calls and data flow within IDfuiPageFactory.</para>
    /// </summary>
    /// <param name="pageType">传给 CreatePage 的 Type 输入。 / Type input to CreatePage.</param>
    /// <returns>供调用方继续处理的 FrameworkElement 结果。 / FrameworkElement result for the caller of create page.</returns>
    FrameworkElement CreatePage(Type pageType);
}
