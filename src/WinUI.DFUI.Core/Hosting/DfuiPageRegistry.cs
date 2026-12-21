// ============================================================================
// 文件名称 / File Name   : DfuiPageRegistry.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiPageFactory.cs 拆分 / Extracted from IDfuiPageFactory.cs
// 功能说明 / Description : 为 IDfuiPageFactory 提供 Register, ArgumentException, GetPageType 操作，调用范围由 DfuiPageRegistry 限定。
//                          Provides Register, ArgumentException, GetPageType operations for IDfuiPageFactory through DfuiPageRegistry.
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

internal sealed class DfuiPageRegistry : IDfuiPageRegistry
{
    private readonly Dictionary<string, Type> _pages = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// DfuiPageRegistry 处理 Register 时使用 ThrowIfNullOrWhiteSpace，结果受本次调用上下文约束。
    /// <para>Uses ThrowIfNullOrWhiteSpace in the DfuiPageRegistry path for register.</para>
    /// </summary>
    /// <param name="key">用于关联同一条目的稳定标识，不能用本地化标题替代。不可为空。 / Stable lookup identifier independent of translated captions. Required.</param>
    /// <param name="pageType">传给 ArgumentException 的 Type 输入。不可为空。 / Type input to ArgumentException. Required.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>!typeof(FrameworkElement).IsAssignableFrom(pageType)</c>。 / Rejected when a guard holds, including <c>!typeof(FrameworkElement).IsAssignableFrom(pageType)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public void Register(string key, Type pageType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(pageType);
        if (!typeof(FrameworkElement).IsAssignableFrom(pageType))
            throw new ArgumentException($"{pageType.FullName} must derive from FrameworkElement.", nameof(pageType));
        _pages[key] = pageType;
    }

    /// <summary>
    /// DfuiPageRegistry 处理 Get Page Type 时使用 TryGetValue，结果受本次调用上下文约束。
    /// <para>Uses TryGetValue in the DfuiPageRegistry path for get page type.</para>
    /// </summary>
    /// <param name="key">传给 KeyNotFoundException 的 string 输入。 / string input to KeyNotFoundException.</param>
    /// <returns>供调用方继续处理的 Type 结果。 / Type result for the caller of get page type.</returns>
    /// <exception cref="System.Collections.Generic.KeyNotFoundException">当前状态无法完成 GetPageType 所要求的操作。 / The current state prevents completion of get page type.</exception>
    public Type GetPageType(string key) =>
        _pages.TryGetValue(key, out var type)
            ? type
            : throw new KeyNotFoundException($"No DFUI page registered for key '{key}'.");

    /// <summary>
    /// 尝试在 DfuiPageRegistry 中执行 Get Page Type，调用方须检查返回结果再推进状态。
    /// <para>Attempts to get page type in DfuiPageRegistry. Check the outcome before advancing state.</para>
    /// </summary>
    /// <param name="key">传给 TryGetValue 的 string 输入。 / string input to TryGetValue.</param>
    /// <param name="pageType">传给 TryGetValue 的 Type? 输入。 / Type? input to TryGetValue.</param>
    /// <returns>满足 TryGetPageType 判定条件时为真。 / True when the try get page type condition holds.</returns>
    public bool TryGetPageType(string key, out Type? pageType) => _pages.TryGetValue(key, out pageType);
}
