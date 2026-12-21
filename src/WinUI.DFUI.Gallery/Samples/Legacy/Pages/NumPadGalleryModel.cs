// ============================================================================
// 文件名称 / File Name   : NumPadGalleryModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 NumPadGalleryPage.xaml.cs 拆分 / Extracted from NumPadGalleryPage.xaml.cs
// 功能说明 / Description : 将 TargetValue 等关联数据传给 NumPadGalleryPage，保持同一份上下文。
//                          Groups TargetValue in a single NumPadGalleryModel context for NumPadGalleryPage.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 NumPadGalleryPage。
//                          Map view data and interaction results to NumPadGalleryPage.
// 关键约束 / Constraints : 输入确认前不写回原值。
//                          Commit only on confirmation.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Localization;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 NumPadGalleryPage 中隔离 NumPadGalleryModel 的数字键盘。
/// <para>Isolates numeric entry for NumPadGalleryModel within NumPadGalleryPage.</para>
/// </summary>
public sealed class NumPadGalleryModel : ObservableObject
{
    private double _targetValue = 25;
    /// <summary>
    /// 由当前实例的 <c>_targetValue; set =&gt; SetProperty(ref _targetValue, value); }</c> 计算，读取时以 NumPadGalleryModel 的状态为准。
    /// <para>Derived from <c>_targetValue; set =&gt; SetProperty(ref _targetValue, value); }</c> in the current NumPadGalleryModel context.</para>
    /// </summary>
    public double TargetValue { get => _targetValue; set => SetProperty(ref _targetValue, value); }
}
