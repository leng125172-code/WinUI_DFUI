// ============================================================================
// 文件名称 / File Name   : GalleryHistoryRow.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-30
// 修改记录 / History     : 2026-12-30 Codex 首次创建 / Initial creation
// 功能说明 / Description : 原地更新通讯模拟页的趋势与告警文字。
//                          Updates trend and alarm text in place on the communication simulation page.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-30
// 核心职责 / Core Duty   : 只通知文字有变化的行，保留仍在显示的行对象。
//                          Notifies only changed rows and preserves the objects still on screen.
// 关键约束 / Constraints : 在界面线程按显示位置更新，不保存采集或告警历史。
//                          Update by display position on the UI thread without retaining sample or alarm history.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace WinUI.DFUI.Gallery.Models;

/// <summary>
/// 表示列表中的固定显示位置，最新采样和告警排在前面。
/// <para>Represents a stable display position in a list ordered newest first.</para>
/// </summary>
public sealed partial class GalleryHistoryRow : INotifyPropertyChanged
{
    private static readonly PropertyChangedEventArgs TextChanged = new(nameof(Text));

    private GalleryHistoryRow(string text) => Text = text;

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// 已按当前语言与区域格式化的读数、告警或空态提示。
    /// <para>The localized reading, alarm or empty-state message for this row.</para>
    /// </summary>
    public string Text { get; private set; }

    /// <inheritdoc />
    public override string ToString() => Text;

    /// <summary>
    /// 按显示顺序更新已有行，仅在行数变化时增删末尾元素。
    /// <para>Update rows in display order and change the collection only at its tail when the count changes.</para>
    /// </summary>
    /// <param name="rows">页面持有的绑定集合。 / Bound collection owned by the page.</param>
    /// <param name="lines">本次快照的全部显示文字。 / Complete set of display strings for this snapshot.</param>
    internal static void Update(ObservableCollection<GalleryHistoryRow> rows, IEnumerable<string> lines)
    {
        // [AI-Note] 相同位置替换对象也会触发容器过渡，定时刷新只需通知文字变化。
        // [AI-Note] Replacing an item can replay container transitions. A periodic refresh only needs a text notification.
        int index = 0;
        foreach (string text in lines)
        {
            if (index == rows.Count)
                rows.Add(new GalleryHistoryRow(text));
            else
            {
                var row = rows[index];
                if (row.Text != text)
                {
                    row.Text = text;
                    row.PropertyChanged?.Invoke(row, TextChanged);
                }
            }
            index++;
        }
        while (rows.Count > index)
            rows.RemoveAt(rows.Count - 1);
    }
}
