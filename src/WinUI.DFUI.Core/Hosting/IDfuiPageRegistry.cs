// ============================================================================
// 文件名称 / File Name   : IDfuiPageRegistry.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiPageFactory.cs 拆分 / Extracted from IDfuiPageFactory.cs
// 功能说明 / Description : 为 IDfuiPageFactory 提供 Register, GetPageType, TryGetPageType 操作，调用范围由 IDfuiPageRegistry 限定。
//                          Provides Register, GetPageType, TryGetPageType operations for IDfuiPageFactory through IDfuiPageRegistry.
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
/// 在 PageFactory 中隔离 IDfuiPageRegistry 的组件调用与数据传递。
/// <para>Maps logical page keys to DI-registered WinUI page / view types.</para>
/// </summary>
public interface IDfuiPageRegistry
{
    /// <summary>
    /// 为 IDfuiPageRegistry 约定 Register 的调用边界，依据组件调用与数据传递的当前状态处理。
    /// <para>Defines the register operation for component calls and data flow within IDfuiPageRegistry.</para>
    /// </summary>
    /// <param name="key">传给 Register 的 string 输入。 / string input to Register.</param>
    /// <param name="pageType">传给 Register 的 Type 输入。 / Type input to Register.</param>
    void Register(string key, Type pageType);
    /// <summary>
    /// 为 IDfuiPageRegistry 约定 Get Page Type 的调用边界，依据组件调用与数据传递的当前状态处理。
    /// <para>Defines the get page type operation for component calls and data flow within IDfuiPageRegistry.</para>
    /// </summary>
    /// <param name="key">传给 GetPageType 的 string 输入。 / string input to GetPageType.</param>
    /// <returns>供调用方继续处理的 Type 结果。 / Type result for the caller of get page type.</returns>
    Type GetPageType(string key);
    /// <summary>
    /// 尝试在 IDfuiPageRegistry 中执行 Get Page Type，调用方须检查返回结果再推进状态。
    /// <para>Attempts to get page type in IDfuiPageRegistry. Check the outcome before advancing state.</para>
    /// </summary>
    /// <param name="key">传给 TryGetPageType 的 string 输入。 / string input to TryGetPageType.</param>
    /// <param name="pageType">传给 TryGetPageType 的 Type? 输入。 / Type? input to TryGetPageType.</param>
    /// <returns>满足 TryGetPageType 判定条件时为真。 / True when the try get page type condition holds.</returns>
    bool TryGetPageType(string key, out Type? pageType);
}
