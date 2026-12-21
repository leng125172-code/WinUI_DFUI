// ============================================================================
// 文件名称 / File Name   : GalleryTile.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 MainWindow.xaml.cs 拆分 / Extracted from MainWindow.xaml.cs
// 功能说明 / Description : 为 MainWindow 提供 ToString 操作，调用范围由 GalleryTile 限定。
//                          Provides ToString operations for MainWindow through GalleryTile.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 Gallery MainWindow。
//                          Map view data and interaction results to Gallery MainWindow.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.UI.System;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using WinUI.DFUI.Gallery.Models;
using WinUI.DFUI.Hosting;
using Windows.UI;
using Windows.Storage.Streams;

namespace WinUI.DFUI.Gallery;

/// <summary>
/// 在 Gallery MainWindow 中隔离 GalleryTile 的窗口作用域与生命周期。
/// <para>Isolates window scope and lifetime for GalleryTile within Gallery MainWindow.</para>
/// </summary>
[Microsoft.UI.Xaml.Data.Bindable]
public sealed class GalleryTile
{
    internal GalleryTile(GalleryEntry entry, GallerySession session)
    { Id = entry.Id; Title = session.Get(entry.TitleKey); Description = session.Get(entry.DescriptionKey); TypeName = entry.TypeName; Package = "WinUI.DFUI." + entry.Package; Glyph = entry.Glyph; }
    /// <summary>
    /// 供 GalleryTile 处理窗口作用域与生命周期时使用的 Glyph，按 string 契约传递。
    /// <para>Carries glyph as string for window scope and lifetime in GalleryTile.</para>
    /// </summary>
    public string Glyph { get; }
    /// <summary>
    /// 在所属集合内关联记录的标识，避免用界面文本匹配。
    /// <para>Identity for correlating records within the owning collection.</para>
    /// </summary>
    public string Id { get; }
    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get; }
    /// <summary>
    /// 供 GalleryTile 呈现 Type Name，不作为持久化标识。
    /// <para>Presentation text for GalleryTile type name. Do not use it as a persisted key.</para>
    /// </summary>
    public string TypeName { get; }
    /// <summary>
    /// 补充当前项目的上下文，供界面展示。
    /// <para>Additional context for the displayed item.</para>
    /// </summary>
    public string Description { get; }
    /// <summary>
    /// 供 GalleryTile 处理窗口作用域与生命周期时使用的 Package，按 string 契约传递。
    /// <para>Carries package as string for window scope and lifetime in GalleryTile.</para>
    /// </summary>
    public string Package { get; }
    /// <inheritdoc />
    /// <remarks>
    /// 生成 GalleryTile 的文本表示，不用作稳定的序列化协议。
    /// <para>Formats GalleryTile for display without defining a persistence format.</para>
    /// </remarks>
    public override string ToString() => Title;
}
