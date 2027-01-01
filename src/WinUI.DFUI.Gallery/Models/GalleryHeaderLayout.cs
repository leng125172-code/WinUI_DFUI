// ============================================================================
// 文件名称 / File Name   : GalleryHeaderLayout.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 区分工具行与导航断点 / Separate the search row and navigation thresholds
//                          2027-01-01 Codex 按标题栏可用区定位同一组控件 / Align the same controls to the measured title slot
// 功能说明 / Description : 在 Models 中组织 GalleryHeaderLayout 的界面状态和数据绑定。
//                          Coordinates view state and data binding for GalleryHeaderLayout in Models.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryHeaderLayout。
//                          Map view data and interaction results to GalleryHeaderLayout.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Gallery.Models;

internal readonly record struct GalleryHeaderLayout(bool ShowTitle, bool UseAppearanceFlyout, bool SearchBelowTitle)
{
    // 窗口宽度使用逻辑像素。独立搜索行不改变原有的外观菜单和侧栏切换宽度。
    // Use logical pixels. Moving search must not change the existing menu and pane thresholds.
    internal static GalleryHeaderLayout For(double width) => new(width >= 1100, width < 900, width < 720);

    /// <summary>
    /// 只在标题栏位置有效时占用首行，窄窗和首次测量前保留独立行。
    /// <para>Use the title row only for a valid slot. Keep a separate row on narrow windows or before measurement.</para>
    /// </summary>
    /// <param name="width">客户区宽度。 / Client width in DIPs.</param>
    /// <param name="left">标题栏内容相对于根网格的横坐标。 / Slot offset from the root grid.</param>
    /// <param name="available">标题栏内容区实测宽度。 / Measured title slot width.</param>
    /// <returns>行号与标题栏两侧留白。 / Row index and title row margins.</returns>
    internal (int Row, double Left, double Right) PlaceTools(double width, double left, double available)
    {
        const double trailingGap = 8;
        return SearchBelowTitle || !double.IsFinite(width) || !double.IsFinite(left) || !double.IsFinite(available)
            || left <= 0 || available <= trailingGap || left + available > width
            ? (1, 0, 0)
            : (0, left, width - left - available + trailingGap);
    }
}
