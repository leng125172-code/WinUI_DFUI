// ============================================================================
// 文件名称 / File Name   : IndustrialParameterEditor.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 ParameterEditor 的参数编辑、校验与提交。
//                          Coordinates parameter editing, validation and submission for ParameterEditor in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 ParameterEditor。
//                          Map view data and interaction results to ParameterEditor.
// 关键约束 / Constraints : 将编辑草稿与已提交值分开，提交前重新核对约束。
//                          Keep drafts separate from committed values and validate before applying changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 ParameterEditor 的参数编辑、校验与提交。
/// <para>Renders a UI-owned edit session; loading/unloading never implicitly writes, resets or disposes it.</para>
/// </summary>
public class IndustrialParameterEditor : Control
{
    /// <summary>
    /// Session 的元数据默认值为 <c>null</c>，有效值变化时调用 OnSessionChanged。
    /// <para>Session defaults to <c>null</c> in metadata. Effective changes invoke OnSessionChanged.</para>
    /// </summary>
    public static readonly DependencyProperty SessionProperty = DependencyProperty.Register(nameof(Session), typeof(DfuiParameterEditSession), typeof(IndustrialParameterEditor), new PropertyMetadata(null, OnSessionChanged));
    /// <summary>
    /// Header 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Header uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(object), typeof(IndustrialParameterEditor), new PropertyMetadata(null));
    /// <summary>
    /// Footer 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Footer uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(nameof(Footer), typeof(object), typeof(IndustrialParameterEditor), new PropertyMetadata(null));
    private ListView? _rows;
    private IndustrialValidationSummary? _summary;
    private Dictionary<string,Button> _commands=[];
    private long _focusGeneration;
    private bool _loaded;
    /// <summary>
    /// 建立 IndustrialParameterEditor 的初始状态，供参数编辑、校验与提交使用。
    /// <para>Prepares the initial IndustrialParameterEditor state for parameter editing, validation and submission.</para>
    /// </summary>
    public IndustrialParameterEditor()
    {
        DefaultStyleKey = typeof(IndustrialParameterEditor);
        Loaded += (_, _) => { _loaded = true; Attach(); };
        Unloaded += (_, _) => { _loaded = false; ++_focusGeneration; Detach(); };
    }
    /// <summary>
    /// 由 IndustrialParameterEditor 的绑定或样式提供 Session，本地赋值时注意依赖属性优先级。
    /// <para>Controls session on IndustrialParameterEditor. Local values take precedence over styles.</para>
    /// </summary>
    public DfuiParameterEditSession? Session { get => (DfuiParameterEditSession?)GetValue(SessionProperty); set => SetValue(SessionProperty, value); }
    /// <summary>
    /// 允许页面通过 Header 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom header content for the control template.</para>
    /// </summary>
    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    /// <summary>
    /// 允许页面通过 Footer 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom footer content for the control template.</para>
    /// </summary>
    public object? Footer { get => GetValue(FooterProperty); set => SetValue(FooterProperty, value); }
    private static void OnSessionChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ++((IndustrialParameterEditor)owner)._focusGeneration;
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        ++_focusGeneration; Detach(); var commands = _commands; _commands=[]; var oldRows = _rows; var oldSummary = _summary; base.OnApplyTemplate();
        _rows = GetTemplateChild("PART_Parameters") as ListView; _summary = GetTemplateChild("PART_Validation") as IndustrialValidationSummary;
        if (oldRows is not null && !ReferenceEquals(oldRows, _rows)) { oldRows.ClearValue(ItemsControl.ItemsSourceProperty); oldRows.IsEnabled = false; }
        if (oldSummary is not null && !ReferenceEquals(oldSummary, _summary)) oldSummary.ClearValue(IndustrialValidationSummary.ItemsSourceProperty);
        foreach (string name in new[] { "PART_Read", "PART_Save", "PART_Reset", "PART_Cancel", "PART_Reload" }) if (GetTemplateChild(name) is Button button) _commands.Add(name,button);
        foreach (var part in commands) if (!_commands.TryGetValue(part.Key,out var current) || !ReferenceEquals(part.Value,current)) { part.Value.ClearValue(Button.CommandProperty); part.Value.IsEnabled = false; }
        Attach();
    }
    private void Attach() { Detach(); if (_loaded && _summary is not null) _summary.ErrorInvoked += OnError; }
    private void Detach() { if (_summary is not null) _summary.ErrorInvoked -= OnError; }
    private void OnError(object? sender, object item)
    {
        if (!_loaded || !IsEnabled || Session is null || _rows is null || item is not DfuiParameterIssue issue) return;
        var row = Session.Rows.FirstOrDefault(x => x.Definition.Key == issue.Key); if (row is null) return;
        _rows.ScrollIntoView(row); long generation = ++_focusGeneration; var rows = _rows; var session = Session;
        DispatcherQueue.TryEnqueue(() =>
        {
            if (!_loaded || !IsLoaded || !IsEnabled || generation != _focusGeneration || !ReferenceEquals(rows, _rows) || !ReferenceEquals(session, Session)) return;
            if (rows.ContainerFromItem(row) is DependencyObject container) FindField(container)?.FocusEditor();
        });
    }
    private static IndustrialFormField? FindField(DependencyObject node)
    {
        if (node is IndustrialFormField field) return field;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++) if (FindField(VisualTreeHelper.GetChild(node, i)) is { } found) return found;
        return null;
    }
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new EditorPeer(this);
    private sealed class EditorPeer(IndustrialParameterEditor owner) : FrameworkElementAutomationPeer(owner)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialParameterEditor);
        /// <inheritdoc />
        /// <remarks>
        /// 向自动化客户端声明交互角色，影响屏幕阅读器的操作提示。
        /// <para>Identifies the interaction role used by screen readers and automation clients.</para>
        /// </remarks>
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        /// <inheritdoc />
        /// <remarks>
        /// 提供屏幕阅读器用于区分当前控件的名称。
        /// <para>Supplies the name used by screen readers to distinguish this control.</para>
        /// </remarks>
        protected override string GetNameCore() => string.IsNullOrWhiteSpace(AutomationProperties.GetName(owner)) ? ControlsText.Get("ParameterEditorName") : base.GetNameCore();
    }
}
