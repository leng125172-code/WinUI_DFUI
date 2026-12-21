// ============================================================================
// 文件名称 / File Name   : InputGalleryViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 InputGalleryViewModel 的界面状态和数据绑定。
//                          Coordinates view state and data binding for InputGalleryViewModel in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 InputGalleryViewModel。
//                          Map view data and interaction results to InputGalleryViewModel.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 Pages 中组织 InputGalleryViewModel 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for InputGalleryViewModel in Pages.</para>
/// </summary>
public sealed class InputGalleryViewModel : ObservableObject
{
    private string _station = "ST-01", _password = "", _device = "";
    private double _quantity = 20, _speed = 50;
    private bool? _inspection = true;
    private bool _automatic = true;
    private int _modeIndex, _priorityIndex;
    private DateTimeOffset? _productionDate = DateTimeOffset.Now.Date, _deliveryDate = DateTimeOffset.Now.Date.AddDays(1);
    private TimeSpan? _startTime = TimeSpan.FromHours(8);
    /// <summary>
    /// 供 InputGalleryViewModel 处理组件调用与数据传递时使用的 Devices，按 IReadOnlyList&lt;string&gt; 契约传递。
    /// <para>Carries devices as IReadOnlyList&lt;string&gt; for component calls and data flow in InputGalleryViewModel.</para>
    /// </summary>
    public IReadOnlyList<string> Devices { get; } = ["ST-01", "ST-02", "ST-03"];
    /// <summary>
    /// 由当前实例的 <c>_station; set { if (SetProperty(ref _station, value)) Refresh(); } }</c> 计算，读取时以 InputGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_station; set { if (SetProperty(ref _station, value)) Refresh(); } }</c> in the current InputGalleryViewModel context.</para>
    /// </summary>
    public string Station { get => _station; set { if (SetProperty(ref _station, value)) Refresh(); } }
    /// <summary>
    /// 由当前实例的 <c>_password; set { if (SetProperty(ref _password, value)) Refresh(); } }</c> 计算，读取时以 InputGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_password; set { if (SetProperty(ref _password, value)) Refresh(); } }</c> in the current InputGalleryViewModel context.</para>
    /// </summary>
    public string Password { get => _password; set { if (SetProperty(ref _password, value)) Refresh(); } }
    /// <summary>
    /// 由当前实例的 <c>_device; set { if (SetProperty(ref _device, value)) Refresh(); } }</c> 计算，读取时以 InputGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_device; set { if (SetProperty(ref _device, value)) Refresh(); } }</c> in the current InputGalleryViewModel context.</para>
    /// </summary>
    public string Device { get => _device; set { if (SetProperty(ref _device, value)) Refresh(); } }
    /// <summary>
    /// 由当前实例的 <c>_quantity; set { if (SetProperty(ref _quantity, value)) Refresh(); } }</c> 计算，读取时以 InputGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_quantity; set { if (SetProperty(ref _quantity, value)) Refresh(); } }</c> in the current InputGalleryViewModel context.</para>
    /// </summary>
    public double Quantity { get => _quantity; set { if (SetProperty(ref _quantity, value)) Refresh(); } }
    /// <summary>
    /// 由当前实例的 <c>_speed; set { if (SetProperty(ref _speed, value)) Refresh(); } }</c> 计算，读取时以 InputGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_speed; set { if (SetProperty(ref _speed, value)) Refresh(); } }</c> in the current InputGalleryViewModel context.</para>
    /// </summary>
    public double Speed { get => _speed; set { if (SetProperty(ref _speed, value)) Refresh(); } }
    /// <summary>
    /// 由当前实例的 <c>_inspection; set { if (SetProperty(ref _inspection, value)) Refresh(); } }</c> 计算，读取时以 InputGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_inspection; set { if (SetProperty(ref _inspection, value)) Refresh(); } }</c> in the current InputGalleryViewModel context.</para>
    /// </summary>
    public bool? Inspection { get => _inspection; set { if (SetProperty(ref _inspection, value)) Refresh(); } }
    /// <summary>
    /// 供 InputGalleryViewModel 在处理 Automatic 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for automatic in InputGalleryViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool Automatic { get => _automatic; set { if (SetProperty(ref _automatic, value)) Refresh(); } }
    /// <summary>
    /// 由当前实例的 <c>_modeIndex; set { if (SetProperty(ref _modeIndex, value)) Refresh(); } }</c> 计算，读取时以 InputGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_modeIndex; set { if (SetProperty(ref _modeIndex, value)) Refresh(); } }</c> in the current InputGalleryViewModel context.</para>
    /// </summary>
    public int ModeIndex { get => _modeIndex; set { if (SetProperty(ref _modeIndex, value)) Refresh(); } }
    /// <summary>
    /// 由当前实例的 <c>_priorityIndex; set { if (SetProperty(ref _priorityIndex, value)) Refresh(); } }</c> 计算，读取时以 InputGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_priorityIndex; set { if (SetProperty(ref _priorityIndex, value)) Refresh(); } }</c> in the current InputGalleryViewModel context.</para>
    /// </summary>
    public int PriorityIndex { get => _priorityIndex; set { if (SetProperty(ref _priorityIndex, value)) Refresh(); } }
    /// <summary>
    /// 由当前实例的 <c>_productionDate; set { if (SetProperty(ref _productionDate, value)) Refresh(); } }</c> 计算，读取时以 InputGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_productionDate; set { if (SetProperty(ref _productionDate, value)) Refresh(); } }</c> in the current InputGalleryViewModel context.</para>
    /// </summary>
    public DateTimeOffset? ProductionDate { get => _productionDate; set { if (SetProperty(ref _productionDate, value)) Refresh(); } }
    /// <summary>
    /// 由当前实例的 <c>_deliveryDate; set { if (SetProperty(ref _deliveryDate, value)) Refresh(); } }</c> 计算，读取时以 InputGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_deliveryDate; set { if (SetProperty(ref _deliveryDate, value)) Refresh(); } }</c> in the current InputGalleryViewModel context.</para>
    /// </summary>
    public DateTimeOffset? DeliveryDate { get => _deliveryDate; set { if (SetProperty(ref _deliveryDate, value)) Refresh(); } }
    /// <summary>
    /// 用于 InputGalleryViewModel 的 Start Time 时间计算，调用方应保持计时基准一致。
    /// <para>Time interval for InputGalleryViewModel start time. Use a consistent time base.</para>
    /// </summary>
    public TimeSpan? StartTime { get => _startTime; set { if (SetProperty(ref _startTime, value)) Refresh(); } }
    /// <summary>
    /// 供 InputGalleryViewModel 呈现 Summary，不作为持久化标识。
    /// <para>Presentation text for InputGalleryViewModel summary. Do not use it as a persisted key.</para>
    /// </summary>
    public string Summary => $"工位 {Station} · 数量 {Quantity:0} · 速度 {Speed:0} · 模式 {ModeIndex} · 自动运行 {(Automatic ? "开" : "关")} · 优先级 {PriorityIndex}";
    private void Refresh() => OnPropertyChanged(nameof(Summary));
}
