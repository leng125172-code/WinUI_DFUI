// ============================================================================
// 文件名称 / File Name   : HmiPage.xaml.cs
// 项目/模块 / Module      : DFUI_APP_NAMESPACE.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 HmiPage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for HmiPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 HmiPage。
//                          Map view data and interaction results to HmiPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml.Controls;

namespace DFUI_APP_NAMESPACE.Pages;

/// <summary>
/// 在 Pages 中组织 HmiPage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for HmiPage in Pages.</para>
/// </summary>
public sealed partial class HmiPage : Page
{
    /// <summary>
    /// 载入 HmiPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for HmiPage. Access named elements only after initialization.</para>
    /// </summary>
    public HmiPage()
    {
        InitializeComponent();
        Heading.Text = AppText.Get("Hmi");
        Gauge.Label = AppText.Get("Pressure");
    }
}
