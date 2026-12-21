// ============================================================================
// 文件名称 / File Name   : TableGalleryViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 TableGalleryViewModel 的表格列与行数据。
//                          Coordinates table columns and rows for TableGalleryViewModel in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 TableGalleryViewModel。
//                          Map view data and interaction results to TableGalleryViewModel.
// 关键约束 / Constraints : 显示顺序可能变化，定位数据时使用行或列标识。
//                          Use stable row or column identities across presentation order changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Gallery.Samples.Legacy.DataLists;
using WinUI.DFUI.Hosting;
namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;
/// <summary>
/// 在 Pages 中组织 TableGalleryViewModel 的表格列与行数据。
/// <para>Coordinates table columns and rows for TableGalleryViewModel in Pages.</para>
/// </summary>
/// <param name="source">本次调用的 source 输入，按 IDeviceListSource 约定处理。 / IDeviceListSource input for source in this operation.</param>
public sealed class TableGalleryViewModel(IDeviceListSource source) : IDfuiViewModel
{
    /// <summary>
    /// 供 TableGalleryViewModel 处理表格列与行数据时使用的 Data，按 DeviceListViewModel 契约传递。
    /// <para>Carries data as DeviceListViewModel for table columns and rows in TableGalleryViewModel.</para>
    /// </summary>
    public DeviceListViewModel Data { get; } = new(source);
    /// <summary>
    /// 使当前对象参与活动上下文，切换上下文时需对应停用。
    /// <para>Enters the active context. Pair activation with deactivation when switching contexts.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Activate(DfuiNavigationContext context) => Data.Activate(context);
    /// <summary>
    /// 停止响应当前活动上下文的事件，实例仍可能再次启用。
    /// <para>Stops responding to the active context without assuming permanent disposal.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Deactivate(DfuiNavigationContext context) => Data.Deactivate(context);
}
