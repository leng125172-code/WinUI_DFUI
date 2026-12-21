// ============================================================================
// 文件名称 / File Name   : IndustrialTaskItem.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialTaskPanel.cs 拆分 / Extracted from IndustrialTaskPanel.cs
// 功能说明 / Description : 为 IndustrialTaskPanel 提供 Update, ToString 操作，调用范围由 IndustrialTaskItem 限定。
//                          Provides Update, ToString operations for IndustrialTaskPanel through IndustrialTaskItem.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 TaskPanel。
//                          Map view data and interaction results to TaskPanel.
// 关键约束 / Constraints : 取消请求与执行结束分别记录，释放资源前等待在途工作。
//                          Distinguish cancellation requests from completion and drain work before release.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Hosting;
using System.ComponentModel;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 TaskPanel 中隔离 IndustrialTaskItem 的后台任务与进度。
/// <para>Isolates background tasks and progress for IndustrialTaskItem within TaskPanel.</para>
/// </summary>
[Microsoft.UI.Xaml.Data.Bindable]
public sealed class IndustrialTaskItem : INotifyPropertyChanged
{
    internal IndustrialTaskItem(DfuiTaskSnapshot snapshot) => Snapshot = snapshot;
    /// <summary>
    /// 供使用方核对当前观测结果，不能用于推断后续变化。
    /// <para>Exposes the observed state without predicting later transitions.</para>
    /// </summary>
    public DfuiTaskSnapshot Snapshot { get; private set; }
    /// <summary>
    /// 在 IndustrialTaskItem 的 Property Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IndustrialTaskItem subscribers of Property Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;
    internal void Update(DfuiTaskSnapshot snapshot)
    {
        if (Snapshot.Revision == snapshot.Revision) return;
        Snapshot = snapshot;
        PropertyChanged?.Invoke(this, new(nameof(Snapshot)));
    }
    /// <inheritdoc />
    /// <remarks>
    /// 生成 IndustrialTaskItem 的文本表示，不用作稳定的序列化协议。
    /// <para>Formats IndustrialTaskItem for display without defining a persistence format.</para>
    /// </remarks>
    public override string ToString() => Snapshot.ToString();
}
