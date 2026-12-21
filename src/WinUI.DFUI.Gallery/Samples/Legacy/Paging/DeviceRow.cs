// ============================================================================
// 文件名称 / File Name   : DeviceRow.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Paging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 PagedDevicesViewModel.cs 拆分 / Extracted from PagedDevicesViewModel.cs
// 功能说明 / Description : 将 Id, Name 等关联数据传给 PagedDevicesViewModel，保持同一份上下文。
//                          Groups Id, Name in a single DeviceRow context for PagedDevicesViewModel.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 PagedDevicesViewModel。
//                          Map view data and interaction results to PagedDevicesViewModel.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Paging;

/// <summary>
/// 将 PagedDevicesViewModel 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related PagedDevicesViewModel fields together for a single invocation.</para>
/// </summary>
/// <param name="Id">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
/// <param name="Name">本次调用的 Name 输入，按 string 约定处理。 / string input for name in this operation.</param>
public sealed record DeviceRow(string Id, string Name)
{
/// <inheritdoc />
/// <remarks>
/// 生成 DeviceRow 的文本表示，不用作稳定的序列化协议。
/// <para>Formats DeviceRow for display without defining a persistence format.</para>
/// </remarks>
public override string ToString() => $"{Id} · {Name}"; }
