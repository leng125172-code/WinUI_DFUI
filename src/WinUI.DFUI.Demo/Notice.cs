// ============================================================================
// 文件名称 / File Name   : Notice.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 LineCatalog.cs 拆分 / Extracted from LineCatalog.cs
// 功能说明 / Description : 将 Meta 等关联数据传给 LineCatalog，保持同一份上下文。
//                          Groups Meta in a single Notice context for LineCatalog.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 LineCatalog。
//                          Map view data and interaction results to LineCatalog.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.Windows.Globalization;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Demo.Localization;
using System.Globalization;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 将 LineCatalog 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related LineCatalog fields together for a single invocation.</para>
/// </summary>
/// <param name="Id">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
/// <param name="Category">本次调用的 Category 输入，按 string 约定处理。 / string input for category in this operation.</param>
/// <param name="Title">本次调用的 Title 输入，按 string 约定处理。 / string input for title in this operation.</param>
/// <param name="Summary">本次调用的 Summary 输入，按 string 约定处理。 / string input for summary in this operation.</param>
/// <param name="Paragraphs">本次调用的 Paragraphs 输入，按 string[] 约定处理。 / string[] input for paragraphs in this operation.</param>
/// <param name="Date">本次调用的 Date 输入，按 string 约定处理。 / string input for date in this operation.</param>
/// <param name="Featured">本次调用的 Featured 输入，按 bool 约定处理。 / bool input for featured in this operation.</param>
/// <param name="Image">本次调用的 Image 输入，按 string? 约定处理。 / string? input for image in this operation.</param>
public sealed record Notice(string Id, string Category, string Title, string Summary, string[] Paragraphs,
    string Date, bool Featured, string? Image)
{
    /// <summary>
    /// 供 Notice 处理日志记录与显示时使用的 Meta，按 string 契约传递。
    /// <para>Carries meta as string for log capture and display in Notice.</para>
    /// </summary>
    public string Meta => $"{Category}  /  {Date}";
}
