// ============================================================================
// 文件名称 / File Name   : HmiGalleryModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 HmiGalleryPage.xaml.cs 拆分 / Extracted from HmiGalleryPage.xaml.cs
// 功能说明 / Description : 将 Value, Level 等关联数据传给 HmiGalleryPage，保持同一份上下文。
//                          Groups Value, Level in a single HmiGalleryModel context for HmiGalleryPage.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 HmiGalleryPage。
//                          Map view data and interaction results to HmiGalleryPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 HmiGalleryPage 中隔离 HmiGalleryModel 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for HmiGalleryModel within HmiGalleryPage.</para>
/// </summary>
public sealed class HmiGalleryModel : ObservableObject
{
    private double _value = 3.5;
    /// <summary>
    /// 由当前实例的 <c>_value; set { if (SetProperty(ref _value, value)) OnPropertyChanged(nameof(Level)); } }</c> 计算，读取时以 HmiGalleryModel 的状态为准。
    /// <para>Derived from <c>_value; set { if (SetProperty(ref _value, value)) OnPropertyChanged(nameof(Level)); } }</c> in the current HmiGalleryModel context.</para>
    /// </summary>
    public double Value { get => _value; set { if (SetProperty(ref _value, value)) OnPropertyChanged(nameof(Level)); } }
    /// <summary>
    /// 由当前实例的 <c>Value * 10</c> 计算，读取时以 HmiGalleryModel 的状态为准。
    /// <para>Derived from <c>Value * 10</c> in the current HmiGalleryModel context.</para>
    /// </summary>
    public double Level => Value * 10;
}
