// ============================================================================
// 文件名称 / File Name   : LocalizedControlDefault.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 LocalizedControlDefault 的界面状态和数据绑定。
//                          Coordinates view state and data binding for LocalizedControlDefault in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 LocalizedControlDefault。
//                          Map view data and interaction results to LocalizedControlDefault.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;

namespace WinUI.DFUI.Controls;

// Own only the default value we supplied. Preserve local values (including null),
// bindings and nonempty style values present before we supply a local default.
internal sealed class LocalizedControlDefault(DependencyProperty property)
{
    private DependencyObject? _target;
    private string? _last;
    private bool _owned;
    internal void Apply(DependencyObject target, string value)
    {
        if (!ReferenceEquals(_target, target)) { _target = target; _last = null; _owned = false; }
        object local = target.ReadLocalValue(property);
        if (local != DependencyProperty.UnsetValue && (!_owned || !Equals(local, _last))) return;
        if (local == DependencyProperty.UnsetValue && target.GetValue(property) is { } current && !Equals(current, "")) return;
        target.SetValue(property, value);
        _last = value;
        _owned = true;
    }
}
