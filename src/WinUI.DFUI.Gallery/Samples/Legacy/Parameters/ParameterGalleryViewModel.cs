// ============================================================================
// 文件名称 / File Name   : ParameterGalleryViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Parameters
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Parameters 中组织 ParameterGalleryViewModel 的参数编辑、校验与提交。
//                          Coordinates parameter editing, validation and submission for ParameterGalleryViewModel in Parameters.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 ParameterGalleryViewModel。
//                          Map view data and interaction results to ParameterGalleryViewModel.
// 关键约束 / Constraints : 将编辑草稿与已提交值分开，提交前重新核对约束。
//                          Keep drafts separate from committed values and validate before applying changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Gallery.Samples.Parameters;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Parameters;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Parameters;
/// <summary>
/// 在 Parameters 中组织 ParameterGalleryViewModel 的参数编辑、校验与提交。
/// <para>Coordinates parameter editing, validation and submission for ParameterGalleryViewModel in Parameters.</para>
/// </summary>
public sealed class ParameterGalleryViewModel : ObservableObject,IDfuiViewModel,IDisposable
{
    private readonly DemoParameterAdapter _adapter;
    private string _operation="模拟设备；未连接现场控制器。";
    /// <summary>
    /// 为 ParameterGalleryViewModel 绑定本次使用的依赖与初始条件（adapter, authorization, auth）。
    /// <para>Initializes ParameterGalleryViewModel with the supplied adapter, authorization, auth context.</para>
    /// </summary>
    /// <param name="adapter">传给 ParameterGalleryViewModel 的 DemoParameterAdapter 输入。 / DemoParameterAdapter input to ParameterGalleryViewModel.</param>
    /// <param name="authorization">传给 ParameterGalleryViewModel 的 IDfuiAuthorizationService 输入。 / IDfuiAuthorizationService input to ParameterGalleryViewModel.</param>
    /// <param name="auth">读取当前登录会话并执行身份校验，权限判定以最新会话为准。 / Resolves and authenticates the current session. Recheck permissions when the session changes.</param>
    public ParameterGalleryViewModel(DemoParameterAdapter adapter,IDfuiAuthorizationService authorization,IDfuiAuthService auth)
    {
        _adapter=adapter;Session=new(adapter,"SIM-LINE-A",()=>authorization.IsAuthorized(DfuiRole.Engineer,"Parameters.Write"),()=>auth.CurrentSession?.Account??"");
        Session.PropertyChanged+=OnSessionChanged;
        ExternalChangeCommand=new RelayCommand(()=>Operation=_adapter.SimulateExternalChange()?"模拟外部修改完成；未覆盖当前草稿。":"当前身份无模拟写权限。",()=>CanSimulate);
    }
    /// <summary>
    /// 限定事件和操作所属的连接代次，重连后需重新匹配。
    /// <para>Connection generation used to correlate events and operations across reconnects.</para>
    /// </summary>
    public DfuiParameterEditSession Session { get; }
    /// <summary>
    /// 供 ParameterGalleryViewModel 在处理 Can Simulate 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can simulate in ParameterGalleryViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CanSimulate=>Session.CanRead&&Session.HasWriteAccess;
    /// <summary>
    /// 将 ParameterGalleryViewModel 的 External Change 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes External Change through the command bound to ParameterGalleryViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand ExternalChangeCommand { get; }
    /// <summary>
    /// 供 ParameterGalleryViewModel 在处理 Reject Next Write 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for reject next write in ParameterGalleryViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool RejectNextWrite {get=>_adapter.RejectNextWrite;set{_adapter.RejectNextWrite=value;OnPropertyChanged();}}
    /// <summary>
    /// 供 ParameterGalleryViewModel 在处理 Lose Next Confirmation 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for lose next confirmation in ParameterGalleryViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool LoseNextConfirmation {get=>_adapter.LoseNextConfirmation;set{_adapter.LoseNextConfirmation=value;OnPropertyChanged();}}
    /// <summary>
    /// 由当前实例的 <c>_operation;private set=&gt;SetProperty(ref _operation,value);}</c> 计算，读取时以 ParameterGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_operation;private set=&gt;SetProperty(ref _operation,value);}</c> in the current ParameterGalleryViewModel context.</para>
    /// </summary>
    public string Operation {get=>_operation;private set=>SetProperty(ref _operation,value);}
    /// <summary>
    /// 使当前对象参与活动上下文，切换上下文时需对应停用。
    /// <para>Enters the active context. Pair activation with deactivation when switching contexts.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Activate(DfuiNavigationContext context){Session.SetActive(true);if(Session.Baseline is null&&!Session.IsBusy)_=Session.ReadAsync();}
    /// <summary>
    /// 停止响应当前活动上下文的事件，实例仍可能再次启用。
    /// <para>Stops responding to the active context without assuming permanent disposal.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Deactivate(DfuiNavigationContext context)=>Session.SetActive(false);
    private void OnSessionChanged(object? sender,System.ComponentModel.PropertyChangedEventArgs args){if(args.PropertyName is nameof(Session.CanRead) or nameof(Session.HasWriteAccess)){OnPropertyChanged(nameof(CanSimulate));ExternalChangeCommand.NotifyCanExecuteChanged();}if(args.PropertyName==nameof(Session.IsBusy)){OnPropertyChanged(nameof(RejectNextWrite));OnPropertyChanged(nameof(LoseNextConfirmation));}}
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose(){Session.PropertyChanged-=OnSessionChanged;Session.Dispose();}
}
