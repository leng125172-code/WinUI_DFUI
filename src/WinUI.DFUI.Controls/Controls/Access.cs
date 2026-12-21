// ============================================================================
// 文件名称 / File Name   : Access.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 Access 的控件访问权限。
//                          Coordinates control access policy for Access in Controls.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 Access。
//                          Map view data and interaction results to Access.
// 关键约束 / Constraints : 权限变化时重新核对当前窗口的会话。
//                          Re-evaluate the current window session when permissions change.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 Access 的控件访问权限。
/// <para>Applies the owning window's access requirements to the element's effective state.</para>
/// </summary>
public static class Access
{
    // Native XAML can project one element through different managed wrappers.
    // Keep state on the native dependency object rather than a wrapper identity.
    private static readonly DependencyProperty ScopeProperty = DependencyProperty.RegisterAttached(
        "DfuiAccessScope", typeof(object), typeof(Access), new PropertyMetadata(null));
    private static readonly DependencyProperty StateProperty = DependencyProperty.RegisterAttached(
        "DfuiAccessState", typeof(object), typeof(Access), new PropertyMetadata(null));

    private static Scope? GetScope(DependencyObject element) => element.GetValue(ScopeProperty) as Scope;
    private static ElementState? GetState(DependencyObject element) => element.GetValue(StateProperty) as ElementState;

    /// <summary>
    /// RequiredRole 的元数据默认值为 <c>DfuiRole.None</c>，有效值变化时调用 OnAccessPropertyChanged。
    /// <para>RequiredRole defaults to <c>DfuiRole.None</c> in metadata. Effective changes invoke OnAccessPropertyChanged.</para>
    /// </summary>
    public static readonly DependencyProperty RequiredRoleProperty = DependencyProperty.RegisterAttached(
        "RequiredRole",
        typeof(DfuiRole),
        typeof(Access),
        new PropertyMetadata(DfuiRole.None, OnAccessPropertyChanged));

    /// <summary>
    /// RequiredPermission 的元数据默认值为 <c>null</c>，有效值变化时调用 OnAccessPropertyChanged。
    /// <para>RequiredPermission defaults to <c>null</c> in metadata. Effective changes invoke OnAccessPropertyChanged.</para>
    /// </summary>
    public static readonly DependencyProperty RequiredPermissionProperty = DependencyProperty.RegisterAttached(
        "RequiredPermission", typeof(string), typeof(Access), new PropertyMetadata(null, OnAccessPropertyChanged));

    /// <summary>
    /// UnauthorizedMode 的元数据默认值为 <c>DfuiUnauthorizedMode.Disable</c>，有效值变化时调用 OnAccessPropertyChanged。
    /// <para>UnauthorizedMode defaults to <c>DfuiUnauthorizedMode.Disable</c> in metadata. Effective changes invoke OnAccessPropertyChanged.</para>
    /// </summary>
    public static readonly DependencyProperty UnauthorizedModeProperty = DependencyProperty.RegisterAttached(
        "UnauthorizedMode",
        typeof(DfuiUnauthorizedMode),
        typeof(Access),
        new PropertyMetadata(DfuiUnauthorizedMode.Disable, OnAccessPropertyChanged));

    /// <summary>
    /// IsAuthorized 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>true</c>。
    /// <para>Reports whether the active session meets this element's access requirements.</para>
    /// </summary>
    public static readonly DependencyProperty IsAuthorizedProperty = DependencyProperty.RegisterAttached(
        "IsAuthorized", typeof(bool), typeof(Access), new PropertyMetadata(true));

    /// <summary>
    /// 界面操作要求的最低角色，角色改变后重新判定。
    /// <para>Role requirement evaluated when the session changes.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。 / Target element that owns the attached value or behavior.</param>
    /// <returns>供调用方继续处理的 DfuiRole 结果。 / DfuiRole result for the caller of get required role.</returns>
    public static DfuiRole GetRequiredRole(DependencyObject element) => (DfuiRole)element.GetValue(RequiredRoleProperty);
    /// <summary>
    /// 界面操作要求的最低角色，角色改变后重新判定。
    /// <para>Role requirement evaluated when the session changes.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。 / Target element that owns the attached value or behavior.</param>
    /// <param name="value">传给 SetValue 的 DfuiRole 输入。 / DfuiRole input to SetValue.</param>
    public static void SetRequiredRole(DependencyObject element, DfuiRole value) => element.SetValue(RequiredRoleProperty, value);

    /// <summary>
    /// 用于核对当前身份的权限键。
    /// <para>Permission key checked against the active identity.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。 / Target element that owns the attached value or behavior.</param>
    /// <returns>可用时返回 string，否则为空。 / A string when available, otherwise null.</returns>
    public static string? GetRequiredPermission(DependencyObject element) => (string?)element.GetValue(RequiredPermissionProperty);
    /// <summary>
    /// 用于核对当前身份的权限键。
    /// <para>Permission key checked against the active identity.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。 / Target element that owns the attached value or behavior.</param>
    /// <param name="value">传给 SetValue 的 string? 输入。 / string? input to SetValue.</param>
    public static void SetRequiredPermission(DependencyObject element, string? value) => element.SetValue(RequiredPermissionProperty, value);

    /// <summary>
    /// 决定未授权时禁用元素还是折叠布局。
    /// <para>Chooses between disabling and collapsing inaccessible elements.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。 / Target element that owns the attached value or behavior.</param>
    /// <returns>供调用方继续处理的 DfuiUnauthorizedMode 结果。 / DfuiUnauthorizedMode result for the caller of get unauthorized mode.</returns>
    public static DfuiUnauthorizedMode GetUnauthorizedMode(DependencyObject element) =>
        (DfuiUnauthorizedMode)element.GetValue(UnauthorizedModeProperty);
    /// <summary>
    /// 决定未授权时禁用元素还是折叠布局。
    /// <para>Chooses between disabling and collapsing inaccessible elements.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。 / Target element that owns the attached value or behavior.</param>
    /// <param name="value">传给 SetValue 的 DfuiUnauthorizedMode 输入。 / DfuiUnauthorizedMode input to SetValue.</param>
    public static void SetUnauthorizedMode(DependencyObject element, DfuiUnauthorizedMode value) =>
        element.SetValue(UnauthorizedModeProperty, value);

    /// <summary>
    /// 当前身份是否符合元素的访问约束。
    /// <para>Whether the current identity meets this element’s access requirements.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。 / Target element that owns the attached value or behavior.</param>
    /// <returns>满足 GetIsAuthorized 判定条件时为真。 / True when the get is authorized condition holds.</returns>
    public static bool GetIsAuthorized(DependencyObject element) => (bool)element.GetValue(IsAuthorizedProperty);

    // A window contribution calls this before activation, including for secondary windows.
    internal static void Attach(FrameworkElement root, IDfuiAuthService auth, IDfuiAuthorizationService authorization)
    {
        if (GetScope(root) is not null)
            throw new InvalidOperationException("The access root already belongs to a DFUI host.");
        root.SetValue(ScopeProperty, new Scope(root, auth, authorization));
        RefreshTree(root);
    }

    internal static void Detach(FrameworkElement root)
    {
        if (GetScope(root) is not { } scope)
            return;
        root.ClearValue(ScopeProperty);
        scope.Dispose();
    }

    private static void RefreshTree(DependencyObject current)
    {
        if (current is FrameworkElement element && GetState(element) is { } state)
            UpdateScope(element, state);
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(current); index++)
            RefreshTree(VisualTreeHelper.GetChild(current, index));
    }

    private static void OnAccessPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
            return;

        var state = GetState(element);
        if (state is null)
        {
            state = new ElementState();
            element.SetValue(StateProperty, state);
            element.Loaded += OnLoaded;
            element.Unloaded += OnUnloaded;
        }
        UpdateScope(element, state);
    }

    private static void OnLoaded(object sender, RoutedEventArgs args)
    {
        var element = (FrameworkElement)sender;
        if (GetState(element) is { } state)
            UpdateScope(element, state, presenting: true);
    }

    private static void OnUnloaded(object sender, RoutedEventArgs args)
    {
        var element = (FrameworkElement)sender;
        if (GetState(element) is not { } state)
            return;
        ReconcileAfterUnload(element, state);
        // A move between XAML roots can deliver an old Unloaded event after the
        // new Loaded event. Read the live visual tree again once the move settles.
        element.DispatcherQueue.TryEnqueue(() => ReconcileAfterUnload(element, state));
    }

    private static void ReconcileAfterUnload(FrameworkElement element, ElementState state)
    {
        if (element.IsLoaded)
        {
            UpdateScope(element, state, presenting: true);
            return;
        }
        state.Scope?.Members.Remove(state);
        state.Scope = null;
        state.Apply(element, canPresent: false);
    }

    private static void UpdateScope(FrameworkElement element, ElementState state, bool presenting = false)
    {
        var scope = HasRequirement(element)
            ? FindScope(element) ?? (element.XamlRoot?.Content is FrameworkElement root ? GetScope(root) : null)
            : null;
        if (!ReferenceEquals(scope, state.Scope))
        {
            state.Scope?.Members.Remove(state);
            state.Scope = scope;
        }
        if (scope is not null) scope.Members[state] = element;
        state.Apply(element, presenting || scope is not null || element.IsLoaded);
    }

    private static Scope? FindScope(FrameworkElement element)
    {
        for (DependencyObject? ancestor = element; ancestor is not null; ancestor = VisualTreeHelper.GetParent(ancestor))
        {
            if (ancestor is FrameworkElement root && GetScope(root) is { } scope)
                return scope;
        }
        return null;
    }

    private static bool HasRequirement(FrameworkElement element) =>
        GetRequiredRole(element) != DfuiRole.None || !string.IsNullOrEmpty(GetRequiredPermission(element));

    private sealed class ElementState
    {
        private PropertySuppression[] _suppression = [];
        private DfuiUnauthorizedMode? _suppressedMode;

        /// <summary>
        /// 供 ElementState 处理控件访问权限时使用的 Scope，按 Scope? 契约传递。
        /// <para>Carries scope as Scope? for control access policy in ElementState.</para>
        /// </summary>
        public Scope? Scope { get; set; }

        /// <summary>
        /// ElementState 处理 Apply 时使用 HasRequirement，结果受本次调用上下文约束。
        /// <para>Uses HasRequirement in the ElementState path for apply.</para>
        /// </summary>
        /// <param name="element">承载附加属性或交互行为的目标元素。 / Target element that owns the attached value or behavior.</param>
        /// <param name="canPresent">传给 Apply 的 bool 输入。省略时为 <c>true</c>。 / bool input to Apply. Defaults to <c>true</c>.</param>
        public void Apply(FrameworkElement element, bool canPresent = true)
        {
            bool authorized = !HasRequirement(element)
                || Scope?.Authorization.IsAuthorized(GetRequiredRole(element), GetRequiredPermission(element)) == true;
            if (authorized != GetIsAuthorized(element))
                element.SetValue(IsAuthorizedProperty, authorized);

            DfuiUnauthorizedMode? mode = !authorized && canPresent ? GetUnauthorizedMode(element) : null;
            if (mode != _suppressedMode)
            {
                foreach (var effect in _suppression)
                    effect.Detach(element);
                _suppressedMode = mode;
                _suppression = mode switch
                {
                    null => [],
                    DfuiUnauthorizedMode.Collapse =>
                        [new(element, UIElement.VisibilityProperty, nameof(UIElement.Visibility), Visibility.Collapsed)],
                    _ when element is Control =>
                    [
                        new(element, UIElement.IsHitTestVisibleProperty, nameof(UIElement.IsHitTestVisible), false),
                        new(element, Control.IsEnabledProperty, nameof(Control.IsEnabled), false)
                    ],
                    _ => [new(element, UIElement.IsHitTestVisibleProperty, nameof(UIElement.IsHitTestVisible), false)]
                };
                foreach (var effect in _suppression)
                    effect.Attach(element);
                return;
            }

            foreach (var effect in _suppression)
                effect.EnsureApplied(element);
        }

    }

    private sealed class PropertySuppression
    {
        private readonly DependencyProperty _property;
        private readonly object _value;
        private readonly Storyboard _storyboard = new();
        private long? _callback;
        private bool _applying;
        private bool _queued;

        /// <summary>
        /// 为 PropertySuppression 绑定本次使用的依赖与初始条件（element, property, path, value）。
        /// <para>Initializes PropertySuppression with the supplied element, property, path, value context.</para>
        /// </summary>
        /// <param name="element">承载附加属性或交互行为的目标元素。 / Target element that owns the attached value or behavior.</param>
        /// <param name="property">传给 PropertySuppression 的 DependencyProperty 输入。 / DependencyProperty input to PropertySuppression.</param>
        /// <param name="path">传给 SetTargetProperty 的 string 输入。 / string input to SetTargetProperty.</param>
        /// <param name="value">用于初始化 Value 的 object 值。 / object value used to initialize Value.</param>
        public PropertySuppression(FrameworkElement element, DependencyProperty property, string path, object value)
        {
            _property = property;
            _value = value;
            // A zero-duration keyframe also applies when dependent animations are off.
            // It changes the effective value while preserving the application's base value.
            var animation = new ObjectAnimationUsingKeyFrames { Duration = new Duration(TimeSpan.Zero) };
            animation.KeyFrames.Add(new DiscreteObjectKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero), Value = value });
            Storyboard.SetTarget(animation, element);
            Storyboard.SetTargetProperty(animation, path);
            _storyboard.Children.Add(animation);
        }

        /// <summary>
        /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
        /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
        /// </summary>
        /// <param name="element">承载附加属性或交互行为的目标元素。 / Target element that owns the attached value or behavior.</param>
        public void Attach(FrameworkElement element)
        {
            _callback = element.RegisterPropertyChangedCallback(_property, OnEffectiveValueChanged);
            Apply();
        }

        /// <summary>
        /// PropertySuppression 处理 Ensure Applied 时使用 Equals，结果受本次调用上下文约束。
        /// <para>Uses Equals in the PropertySuppression path for ensure applied.</para>
        /// </summary>
        /// <param name="element">承载附加属性或交互行为的目标元素。 / Target element that owns the attached value or behavior.</param>
        public void EnsureApplied(FrameworkElement element)
        {
            if (_callback.HasValue && !_applying && !Equals(element.GetValue(_property), _value))
                Apply();
        }

        private void Apply()
        {
            _applying = true;
            try
            {
                _storyboard.Begin();
                _storyboard.SeekAlignedToLastTick(TimeSpan.Zero);
            }
            finally { _applying = false; }
        }

        private void OnEffectiveValueChanged(DependencyObject sender, DependencyProperty property)
        {
            if (!_callback.HasValue || _applying || _queued || Equals(sender.GetValue(property), _value))
                return;

            var element = (FrameworkElement)sender;
            // Wait for the dependency property write to commit before seeking its storyboard.
            _queued = element.DispatcherQueue.TryEnqueue(() =>
            {
                try { EnsureApplied(element); }
                finally { _queued = false; }
            });
        }

        /// <summary>
        /// 结束当前目标的绑定，避免旧订阅继续影响新实例。
        /// <para>Ends the target association so stale subscriptions cannot affect another instance.</para>
        /// </summary>
        /// <param name="element">承载附加属性或交互行为的目标元素。 / Target element that owns the attached value or behavior.</param>
        public void Detach(FrameworkElement element)
        {
            if (_callback is { } token)
            {
                _callback = null;
                element.UnregisterPropertyChangedCallback(_property, token);
                _storyboard.Stop();
            }
        }
    }

    private sealed class Scope : IDisposable
    {
        private readonly DispatcherQueue _dispatcher;
        private readonly IDfuiAuthService _auth;
        private bool _disposed;

        /// <summary>
        /// 为 Scope 绑定本次使用的依赖与初始条件（root, auth, authorization）。
        /// <para>Initializes Scope with the supplied root, auth, authorization context.</para>
        /// </summary>
        /// <param name="root">限定查找范围的根对象。 / Root that bounds the lookup.</param>
        /// <param name="auth">传给 Scope 的 IDfuiAuthService 输入。 / IDfuiAuthService input to Scope.</param>
        /// <param name="authorization">用于初始化 Authorization 的 IDfuiAuthorizationService 值。 / IDfuiAuthorizationService value used to initialize Authorization.</param>
        public Scope(FrameworkElement root, IDfuiAuthService auth, IDfuiAuthorizationService authorization)
        {
            _dispatcher = root.DispatcherQueue;
            _auth = auth;
            Authorization = authorization;
            auth.SessionChanged += OnSessionChanged;
            auth.LockStateChanged += OnLockStateChanged;
        }

        /// <summary>
        /// 决定当前身份是否获准执行操作，不能从按钮可见性推断。
        /// <para>Determines whether the current identity may act independently of UI visibility.</para>
        /// </summary>
        public IDfuiAuthorizationService Authorization { get; }
        /// <summary>
        /// 供 Scope 处理控件访问权限时使用的 Members，按 Dictionary&lt;ElementState, FrameworkElement&gt; 契约传递。
        /// <para>Carries members as Dictionary&lt;ElementState, FrameworkElement&gt; for control access policy in Scope.</para>
        /// </summary>
        public Dictionary<ElementState, FrameworkElement> Members { get; } = new(ReferenceEqualityComparer.Instance);

        private void OnSessionChanged(object? sender, DfuiUserSession? session) => Refresh();

        private void OnLockStateChanged(object? sender, bool locked) => Refresh();

        private void Refresh()
        {
            // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
            // [AI-Note] Check thread affinity before touching UI state from background work.
            if (!_dispatcher.HasThreadAccess)
            {
                _dispatcher.TryEnqueue(Refresh);
                return;
            }
            if (_disposed)
                return;
            foreach (var (state, element) in Members.ToArray())
            {
                if (ReferenceEquals(state.Scope, this))
                    state.Apply(element);
            }
        }

        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose()
        {
            _disposed = true;
            _auth.SessionChanged -= OnSessionChanged;
            _auth.LockStateChanged -= OnLockStateChanged;
            foreach (var (state, element) in Members.ToArray())
            {
                if (ReferenceEquals(state.Scope, this))
                {
                    state.Scope = null;
                    state.Apply(element, canPresent: element.IsLoaded);
                }
            }
            Members.Clear();
        }
    }
}
