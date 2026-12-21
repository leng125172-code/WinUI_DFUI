// ============================================================================
// 文件名称 / File Name   : DemoHierarchySource.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Hierarchy
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 HierarchyViewModel.cs 拆分 / Extracted from HierarchyViewModel.cs
// 功能说明 / Description : 为 HierarchyViewModel 提供 LoadChildrenAsync, LoadDetailAsync, new 操作，调用范围由 DemoHierarchySource 限定。
//                          Provides LoadChildrenAsync, LoadDetailAsync, new operations for HierarchyViewModel through DemoHierarchySource.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 HierarchyViewModel。
//                          Map view data and interaction results to HierarchyViewModel.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Hierarchy;

/// <summary>
/// 在 HierarchyViewModel 中隔离 DemoHierarchySource 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for DemoHierarchySource within HierarchyViewModel.</para>
/// </summary>
public sealed class DemoHierarchySource : IHierarchySource
{
    /// <summary>
    /// 在 DemoHierarchySource 中执行 Load Children，等待 Delay 返回后再继续后续处理。
    /// <para>Coordinates load children in DemoHierarchySource, awaiting Delay before continuing.</para>
    /// </summary>
    /// <param name="id">传给 LoadChildrenAsync 的 string 输入。 / string input to LoadChildrenAsync.</param>
    /// <param name="fail">传给 LoadChildrenAsync 的 bool 输入。 / bool input to LoadChildrenAsync.</param>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 LoadChildrenAsync 的处理结果。 / Await for the result of load children.</returns>
    /// <exception cref="System.IO.IOException">不满足调用要求，触发条件包括 <c>fail</c>。 / Rejected when a guard holds, including <c>fail</c>.</exception>
    public async Task<IReadOnlyList<HierarchyItem>> LoadChildrenAsync(string id, bool fail, CancellationToken token)
    {
        await Task.Delay(600, token);
        if (fail) throw new IOException("模拟层级读取失败");
        return id switch
        {
            "factory" => [new("line-a", "装配线 A", true), new("line-b", "装配线 B", true), new("empty", "空分组", true)],
            "line-a" => [new("a01", "工位 A-01", false), new("a02", "工位 A-02", false)],
            "line-b" => [new("b01", "工位 B-01", false), new("b02", "工位 B-02", false)],
            _ => []
        };
    }
    /// <summary>
    /// 在 DemoHierarchySource 中执行 Load Detail，等待 Delay 返回后再继续后续处理。
    /// <para>Coordinates load detail in DemoHierarchySource, awaiting Delay before continuing.</para>
    /// </summary>
    /// <param name="id">传给 Delay 的 string 输入。 / string input to Delay.</param>
    /// <param name="fail">传给 LoadDetailAsync 的 bool 输入。 / bool input to LoadDetailAsync.</param>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 LoadDetailAsync 的处理结果。 / Await for the result of load detail.</returns>
    /// <exception cref="System.IO.IOException">不满足调用要求，触发条件包括 <c>fail</c>。 / Rejected when a guard holds, including <c>fail</c>.</exception>
    public async Task<HierarchyDetail> LoadDetailAsync(string id, bool fail, CancellationToken token)
    {
        await Task.Delay(id == "a01" ? 800 : 150, id == "a01" ? CancellationToken.None : token);
        if (fail) throw new IOException("模拟详情读取失败，请重试。");
        return new("节点详情：" + id, $"节点编号：{id}。这里展示应用提供的设备说明与参数摘要。");
    }
}
