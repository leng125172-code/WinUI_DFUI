// ============================================================================
// 文件名称 / File Name   : DeviceListQuery.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.DataLists
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DeviceListViewModel.cs 拆分 / Extracted from DeviceListViewModel.cs
// 功能说明 / Description : 将 Filter, Descending, PageIndex, PageSize 等关联数据传给 DeviceListViewModel，保持同一份上下文。
//                          Groups Filter, Descending, PageIndex, PageSize in a single DeviceListQuery context for DeviceListViewModel.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DeviceListViewModel。
//                          Map view data and interaction results to DeviceListViewModel.
// 关键约束 / Constraints : 刷新集合后重新核对选中项，避免沿用失效下标。
//                          Recheck selection after collection changes instead of reusing stale indices.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.DataLists;

/// <summary>
/// 将 DeviceListViewModel 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related DeviceListViewModel fields together for a single invocation.</para>
/// </summary>
/// <param name="Filter">本次调用的 Filter 输入，按 string 约定处理。 / string input for filter in this operation.</param>
/// <param name="Descending">控制结果集排序方向，分页前应采用同一顺序。 / Direction applied consistently before splitting the result set into pages.</param>
/// <param name="PageIndex">定位当前结果页，筛选条件变化后需重新确认有效范围。 / Result page to revalidate after filtering.</param>
/// <param name="PageSize">单页最多显示的记录数，最后一页可能少于此值。 / Upper bound on rows per page. The last page may contain fewer rows.</param>
/// <param name="Fail">本次调用的 Fail 输入，按 bool 约定处理。省略时为 <c>false</c>。 / bool input for fail in this operation. Defaults to <c>false</c>.</param>
/// <param name="SortKey">决定分页前按哪个字段排序。省略时为 <c>"Id"</c>。 / Field used to order results before pagination. Defaults to <c>"Id"</c>.</param>
public sealed record DeviceListQuery(string Filter, bool Descending, int PageIndex, int PageSize, bool Fail = false, string SortKey = "Id");
