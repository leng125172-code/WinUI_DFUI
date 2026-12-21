// ============================================================================
// 文件名称 / File Name   : DfuiHost.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiHostExtensions.cs 拆分 / Extracted from DfuiHostExtensions.cs
// 功能说明 / Description : 为 DfuiHostExtensions 提供 CreateApplicationBuilder 操作，调用范围由 DfuiHost 限定。
//                          Provides CreateApplicationBuilder operations for DfuiHostExtensions through DfuiHost.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 HostExtensions 的数据边界。
//                          Coordinates data exchanged with HostExtensions in Hosting.
// 关键约束 / Constraints : 显示文本随区域变化，不用作持久化键。
//                          Do not persist localized labels as keys.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Reflection;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Localization;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Security;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Shortcuts;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// 在 HostExtensions 中隔离 DfuiHost 的界面文本与格式化。
/// <para>Entry point for creating a Microsoft-recommended <see cref="IHost"/> builder configured for WinUI.DFUI.</para>
/// </summary>
public static class DfuiHost
{
    /// <summary>
    /// DfuiHost 处理 Create Application Builder 时使用 AddWinUiDfui，结果受本次调用上下文约束。
    /// <para>Uses AddWinUiDfui in the DfuiHost path for create application builder.</para>
    /// </summary>
    /// <param name="args">当前调用提供的输入参数。省略时为 <c>null</c>。 / Arguments supplied for the current invocation. Defaults to <c>null</c>.</param>
    /// <param name="configure">应用于当前配置的调用方委托。省略时为 <c>null</c>。 / Caller delegate applied to this configuration. Defaults to <c>null</c>.</param>
    /// <returns>供调用方继续处理的 HostApplicationBuilder 结果。 / HostApplicationBuilder result for the caller of create application builder.</returns>
    public static HostApplicationBuilder CreateApplicationBuilder(
        string[]? args = null,
        Action<DfuiHostOptions>? configure = null)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory
        });
        builder.AddWinUiDfui(configure);
        return builder;
    }
}
