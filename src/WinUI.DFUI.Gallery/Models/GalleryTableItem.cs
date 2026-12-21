// ============================================================================
// 文件名称 / File Name   : GalleryTableItem.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 GalleryTableData.cs 拆分 / Extracted from GalleryTableData.cs
// 功能说明 / Description : 为 GalleryTableData 提供 ToString 操作，调用范围由 GalleryTableItem 限定。
//                          Provides ToString operations for GalleryTableData through GalleryTableItem.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryTableData。
//                          Map view data and interaction results to GalleryTableData.
// 关键约束 / Constraints : 更新显示时保留行列位置和对应状态。
//                          Preserve cell positions and states across updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Gallery.Models;

/// <summary>
/// 在 Models 中组织 GalleryTableData 的指示灯与点阵。
/// <para>Coordinates indicator cells for GalleryTableData in Models.</para>
/// </summary>
/// <param name="id">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
/// <param name="area">本次调用的 area 输入，按 string 约定处理。 / string input for area in this operation.</param>
/// <param name="pressure">本次调用的 pressure 输入，按 double 约定处理。 / double input for pressure in this operation.</param>
/// <param name="status">本次调用的 status 输入，按 string 约定处理。 / string input for status in this operation.</param>
public sealed partial class GalleryTableItem(string id, string area, double pressure, string status)
{
    /// <summary>
    /// 在所属集合内关联记录的标识，避免用界面文本匹配。
    /// <para>Identity for correlating records within the owning collection.</para>
    /// </summary>
    public string Id { get; } = id;
    /// <summary>
    /// 供 GalleryTableItem 处理指示灯与点阵时使用的 Area，按 string 契约传递。
    /// <para>Carries area as string for indicator cells in GalleryTableItem.</para>
    /// </summary>
    public string Area { get; } = area;
    /// <summary>
    /// 供 GalleryTableItem 处理指示灯与点阵时使用的 Pressure，按 double 契约传递。
    /// <para>Carries pressure as double for indicator cells in GalleryTableItem.</para>
    /// </summary>
    public double Pressure { get; } = pressure;
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public string Status { get; } = status;
    /// <summary>
    /// 供 GalleryTableItem 呈现 Pressure Text，不作为持久化标识。
    /// <para>Presentation text for GalleryTableItem pressure text. Do not use it as a persisted key.</para>
    /// </summary>
    public string PressureText => Pressure.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " MPa";
    /// <inheritdoc />
    /// <remarks>
    /// 生成 GalleryTableItem 的文本表示，不用作稳定的序列化协议。
    /// <para>Formats GalleryTableItem for display without defining a persistence format.</para>
    /// </remarks>
    public override string ToString() => Id;
}
