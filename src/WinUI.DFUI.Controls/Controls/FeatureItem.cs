// ============================================================================
// 文件名称 / File Name   : FeatureItem.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 FeatureCarousel.cs 拆分 / Extracted from FeatureCarousel.cs
// 功能说明 / Description : 将 Id, Title, Metadata, Summary 等关联数据传给 FeatureCarousel，保持同一份上下文。
//                          Groups Id, Title, Metadata, Summary in a single FeatureItem context for FeatureCarousel.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 FeatureCarousel。
//                          Map view data and interaction results to FeatureCarousel.
// 关键约束 / Constraints : 集合变化后校验当前位置，卸载时停止自动切换。
//                          Recheck selection after collection changes and stop rotation on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml.Automation;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.System;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 FeatureCarousel 的轮播项和选中索引。
/// <para>Coordinates carousel selection for FeatureCarousel in Controls.</para>
/// </summary>
/// <param name="Id">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
/// <param name="Title">本次调用的 Title 输入，按 string 约定处理。 / string input for title in this operation.</param>
/// <param name="Metadata">本次调用的 Metadata 输入，按 string 约定处理。 / string input for metadata in this operation.</param>
/// <param name="Summary">本次调用的 Summary 输入，按 string 约定处理。 / string input for summary in this operation.</param>
/// <param name="Image">本次调用的 Image 输入，按 Uri? 约定处理。省略时为 <c>null</c>。 / Uri? input for image in this operation. Defaults to <c>null</c>.</param>
/// <param name="ImageCaption">本次调用的 ImageCaption 输入，按 string 约定处理。省略时为 <c>""</c>。 / string input for image caption in this operation. Defaults to <c>""</c>.</param>
/// <param name="Symbol">本次调用的 Symbol 输入，按 string 约定处理。省略时为 <c>"\uE7C3"</c>。 / string input for symbol in this operation. Defaults to <c>"\uE7C3"</c>.</param>
public sealed record FeatureItem(string Id, string Title, string Metadata, string Summary,
    Uri? Image = null, string ImageCaption = "", string Symbol = "\uE7C3");
