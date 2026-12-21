// ============================================================================
// 文件名称 / File Name   : FeedbackGalleryViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 FeedbackGalleryViewModel 的界面状态和数据绑定。
//                          Coordinates view state and data binding for FeedbackGalleryViewModel in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 FeedbackGalleryViewModel。
//                          Map view data and interaction results to FeedbackGalleryViewModel.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 Pages 中组织 FeedbackGalleryViewModel 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for FeedbackGalleryViewModel in Pages.</para>
/// </summary>
public sealed class FeedbackGalleryViewModel : ObservableObject, IDfuiViewModel
{
    private IndustrialViewState _state = IndustrialViewState.Empty;
    private string _description = "暂无设备记录，可切换到失败状态后重试。", _note = "ST-01 · 装配工位";
    private double _percent = 40;
    private bool _indeterminate, _paused, _progressError;
    private int _attempts;
    /// <summary>
    /// 建立 FeedbackGalleryViewModel 的初始状态，供组件调用与数据传递使用。
    /// <para>Prepares the initial FeedbackGalleryViewModel state for component calls and data flow.</para>
    /// </summary>
    public FeedbackGalleryViewModel()
    {
        ReloadCommand = new AsyncRelayCommand(ReloadAsync);
        ReloadCommand.PropertyChanged += (_, args) =>
        { if (args.PropertyName == nameof(ReloadCommand.IsRunning)) OnPropertyChanged(nameof(CanChangeState)); };
    }
    /// <summary>
    /// 将 FeedbackGalleryViewModel 的 Reload 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Reload through the command bound to FeedbackGalleryViewModel. Check availability before invocation.</para>
    /// </summary>
    public IAsyncRelayCommand ReloadCommand { get; }
    /// <summary>
    /// 当前生命周期或显示阶段，使用前核对是否发生转换。
    /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
    /// </summary>
    public IndustrialViewState State { get => _state; private set => SetProperty(ref _state, value); }
    /// <summary>
    /// 补充当前项目的上下文，供界面展示。
    /// <para>Additional context for the displayed item.</para>
    /// </summary>
    public string Description { get => _description; private set => SetProperty(ref _description, value); }
    /// <summary>
    /// 由当前实例的 <c>_note; set =&gt; SetProperty(ref _note, value); }</c> 计算，读取时以 FeedbackGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_note; set =&gt; SetProperty(ref _note, value); }</c> in the current FeedbackGalleryViewModel context.</para>
    /// </summary>
    public string Note { get => _note; set => SetProperty(ref _note, value); }
    /// <summary>
    /// 由当前实例的 <c>_percent; set =&gt; SetProperty(ref _percent, value); }</c> 计算，读取时以 FeedbackGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_percent; set =&gt; SetProperty(ref _percent, value); }</c> in the current FeedbackGalleryViewModel context.</para>
    /// </summary>
    public double Percent { get => _percent; set => SetProperty(ref _percent, value); }
    /// <summary>
    /// 供 FeedbackGalleryViewModel 在处理 Indeterminate 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for indeterminate in FeedbackGalleryViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool Indeterminate { get => _indeterminate; set => SetProperty(ref _indeterminate, value); }
    /// <summary>
    /// 供 FeedbackGalleryViewModel 在处理 Paused 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for paused in FeedbackGalleryViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool Paused { get => _paused; set => SetProperty(ref _paused, value); }
    /// <summary>
    /// 供 FeedbackGalleryViewModel 在处理 Progress Error 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for progress error in FeedbackGalleryViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool ProgressError { get => _progressError; set => SetProperty(ref _progressError, value); }
    /// <summary>
    /// 供 FeedbackGalleryViewModel 在处理 Can Change State 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can change state in FeedbackGalleryViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CanChangeState => !ReloadCommand.IsRunning;
    /// <summary>
    /// 供 FeedbackGalleryViewModel 呈现 Attempts Label，不作为持久化标识。
    /// <para>Presentation text for FeedbackGalleryViewModel attempts label. Do not use it as a persisted key.</para>
    /// </summary>
    public string AttemptsLabel => $"重试次数：{_attempts}";
    /// <summary>
    /// 为 FeedbackGalleryViewModel 约定 Select 的调用边界，依据组件调用与数据传递的当前状态处理。
    /// <para>Defines the select operation for component calls and data flow within FeedbackGalleryViewModel.</para>
    /// </summary>
    /// <param name="state">用于初始化 State 的 IndustrialViewState 值。 / IndustrialViewState value used to initialize State.</param>
    public void Select(IndustrialViewState state)
    {
        if (!CanChangeState) return;
        State = state;
        Description = state switch
        {
            IndustrialViewState.Empty => "暂无设备记录，可切换到失败状态后重试。",
            IndustrialViewState.Busy => "正在等待设备数据。",
            IndustrialViewState.Error => "设备读取失败，重试后显示模拟记录。",
            _ => ""
        };
    }
    private async Task ReloadAsync(CancellationToken token)
    {
        _attempts++; OnPropertyChanged(nameof(AttemptsLabel));
        State = IndustrialViewState.Busy;
        Description = "正在读取模拟设备数据。";
        try
        {
            await Task.Delay(900, token);
            State = IndustrialViewState.Content;
            Description = "";
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        { State = IndustrialViewState.Error; Description = "加载已取消，可再次重试。"; }
    }
    /// <summary>
    /// 使当前对象参与活动上下文，切换上下文时需对应停用。
    /// <para>Enters the active context. Pair activation with deactivation when switching contexts.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Activate(DfuiNavigationContext context) { }
    /// <summary>
    /// 停止响应当前活动上下文的事件，实例仍可能再次启用。
    /// <para>Stops responding to the active context without assuming permanent disposal.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Deactivate(DfuiNavigationContext context) => ReloadCommand.Cancel();
}
