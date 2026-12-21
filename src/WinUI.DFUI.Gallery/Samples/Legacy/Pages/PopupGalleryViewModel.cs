// ============================================================================
// 文件名称 / File Name   : PopupGalleryViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 PopupGalleryViewModel 的界面状态和数据绑定。
//                          Coordinates view state and data binding for PopupGalleryViewModel in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 PopupGalleryViewModel。
//                          Map view data and interaction results to PopupGalleryViewModel.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 Pages 中组织 PopupGalleryViewModel 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for PopupGalleryViewModel in Pages.</para>
/// </summary>
public sealed class PopupGalleryViewModel : ObservableObject
{
    private string _note = "ST-01", _outcome = "等待操作";
    private bool _simulation = true;
    private int _commands;
    /// <summary>
    /// 建立 PopupGalleryViewModel 的初始状态，供组件调用与数据传递使用。
    /// <para>Prepares the initial PopupGalleryViewModel state for component calls and data flow.</para>
    /// </summary>
    public PopupGalleryViewModel() => ApplyCommand = new RelayCommand(() => { _commands++; Outcome = $"菜单：已执行 {_commands} 次"; });
    /// <summary>
    /// 将 PopupGalleryViewModel 的 Apply 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Apply through the command bound to PopupGalleryViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand ApplyCommand { get; }
    /// <summary>
    /// 由当前实例的 <c>_note; set =&gt; SetProperty(ref _note, value); }</c> 计算，读取时以 PopupGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_note; set =&gt; SetProperty(ref _note, value); }</c> in the current PopupGalleryViewModel context.</para>
    /// </summary>
    public string Note { get => _note; set => SetProperty(ref _note, value); }
    /// <summary>
    /// 供 PopupGalleryViewModel 在处理 Simulation 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for simulation in PopupGalleryViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool Simulation { get => _simulation; set => SetProperty(ref _simulation, value); }
    /// <summary>
    /// 由当前实例的 <c>_outcome; set =&gt; SetProperty(ref _outcome, value); }</c> 计算，读取时以 PopupGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_outcome; set =&gt; SetProperty(ref _outcome, value); }</c> in the current PopupGalleryViewModel context.</para>
    /// </summary>
    public string Outcome { get => _outcome; set => SetProperty(ref _outcome, value); }
}
