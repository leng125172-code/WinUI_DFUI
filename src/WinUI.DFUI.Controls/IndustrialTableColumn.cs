// ============================================================================
// 文件名称 / File Name   : IndustrialTableColumn.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 TableColumn 的表格列与行数据。
//                          Coordinates table columns and rows for TableColumn in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 TableColumn。
//                          Map view data and interaction results to TableColumn.
// 关键约束 / Constraints : 显示顺序可能变化，定位数据时使用行或列标识。
//                          Use stable row or column identities across presentation order changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 TableColumn 的表格列与行数据。
/// <para>Application-owned observable column state. Mutate on the owning UI thread.</para>
/// </summary>
[Bindable]
public sealed class IndustrialTableColumn : ObservableObject
{
    private string _key = "", _header = "";
    private double _width = 180, _minimumWidth = 64, _maximumWidth = 800;
    private bool _canSort = true, _canResize = true;
    private DataTemplate? _cellTemplate;
    /// <summary>
    /// 用于在 IndustrialTableColumn 范围内关联 Key 对应的记录，不能以显示文本替代。
    /// <para>Correlates key records within IndustrialTableColumn independently of display text.</para>
    /// </summary>
    public string Key { get => _key; set { ArgumentException.ThrowIfNullOrWhiteSpace(value); SetProperty(ref _key, value); } }
    /// <summary>
    /// 供 IndustrialTableColumn 呈现 Header，不作为持久化标识。
    /// <para>Presentation text for IndustrialTableColumn header. Do not use it as a persisted key.</para>
    /// </summary>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public string Header { get => _header; set { ArgumentNullException.ThrowIfNull(value); SetProperty(ref _header, value); } }
    /// <summary>
    /// 供 IndustrialTableColumn 处理表格列与行数据时使用的 Width，按 double 契约传递。
    /// <para>Carries width as double for table columns and rows in IndustrialTableColumn.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!double.IsFinite(value) || value &lt;= 0</c>。 / Rejected when a guard holds, including <c>!double.IsFinite(value) || value &lt;= 0</c>.</exception>
    public double Width
    {
        get => _width;
        set { if (!double.IsFinite(value) || value <= 0) throw new ArgumentOutOfRangeException(nameof(value)); SetProperty(ref _width, Math.Clamp(value, MinimumWidth, MaximumWidth)); }
    }
    /// <summary>
    /// 用于 IndustrialTableColumn 的 Minimum Width 边界判断，应在分配或执行前核对。
    /// <para>Bounds minimum width in IndustrialTableColumn. Check it before allocating or starting work.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!double.IsFinite(value) || value &lt; 24 || value &gt; MaximumWidth</c>。 / Rejected when a guard holds, including <c>!double.IsFinite(value) || value &lt; 24 || value &gt; MaximumWidth</c>.</exception>
    public double MinimumWidth
    {
        get => _minimumWidth;
        set { if (!double.IsFinite(value) || value < 24 || value > MaximumWidth) throw new ArgumentOutOfRangeException(nameof(value)); if (SetProperty(ref _minimumWidth, value)) Width = Width; }
    }
    /// <summary>
    /// 用于 IndustrialTableColumn 的 Maximum Width 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum width in IndustrialTableColumn. Check it before allocating or starting work.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!double.IsFinite(value) || value &lt; MinimumWidth || value &gt; 4096</c>。 / Rejected when a guard holds, including <c>!double.IsFinite(value) || value &lt; MinimumWidth || value &gt; 4096</c>.</exception>
    public double MaximumWidth
    {
        get => _maximumWidth;
        set { if (!double.IsFinite(value) || value < MinimumWidth || value > 4096) throw new ArgumentOutOfRangeException(nameof(value)); if (SetProperty(ref _maximumWidth, value)) Width = Width; }
    }
    /// <summary>
    /// 供 IndustrialTableColumn 在处理 Can Sort 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can sort in IndustrialTableColumn. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CanSort { get => _canSort; set => SetProperty(ref _canSort, value); }
    /// <summary>
    /// 供 IndustrialTableColumn 在处理 Can Resize 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can resize in IndustrialTableColumn. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CanResize { get => _canResize; set => SetProperty(ref _canResize, value); }
    /// <summary>
    /// 由当前实例的 <c>_cellTemplate; set =&gt; SetProperty(ref _cellTemplate, value); }</c> 计算，读取时以 IndustrialTableColumn 的状态为准。
    /// <para>Derived from <c>_cellTemplate; set =&gt; SetProperty(ref _cellTemplate, value); }</c> in the current IndustrialTableColumn context.</para>
    /// </summary>
    public DataTemplate? CellTemplate { get => _cellTemplate; set => SetProperty(ref _cellTemplate, value); }
}
