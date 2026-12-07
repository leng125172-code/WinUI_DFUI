using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Controls;

/// <summary>
/// Controls how an element responds to denied access.
/// </summary>
public enum DfuiUnauthorizedMode
{
    Disable,
    Collapse
}

/// <summary>
/// Applies the owning window's access requirements to the element's effective state.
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

    public static readonly DependencyProperty RequiredRoleProperty = DependencyProperty.RegisterAttached(
        "RequiredRole",
        typeof(DfuiRole),
        typeof(Access),
        new PropertyMetadata(DfuiRole.None, OnAccessPropertyChanged));

    public static readonly DependencyProperty RequiredPermissionProperty = DependencyProperty.RegisterAttached(
        "RequiredPermission", typeof(string), typeof(Access), new PropertyMetadata(null, OnAccessPropertyChanged));

    public static readonly DependencyProperty UnauthorizedModeProperty = DependencyProperty.RegisterAttached(
        "UnauthorizedMode",
        typeof(DfuiUnauthorizedMode),
        typeof(Access),
        new PropertyMetadata(DfuiUnauthorizedMode.Disable, OnAccessPropertyChanged));

    /// <summary>Reports whether the active session meets this element's access requirements.</summary>
    public static readonly DependencyProperty IsAuthorizedProperty = DependencyProperty.RegisterAttached(
        "IsAuthorized", typeof(bool), typeof(Access), new PropertyMetadata(true));

    public static DfuiRole GetRequiredRole(DependencyObject element) => (DfuiRole)element.GetValue(RequiredRoleProperty);
    public static void SetRequiredRole(DependencyObject element, DfuiRole value) => element.SetValue(RequiredRoleProperty, value);

    public static string? GetRequiredPermission(DependencyObject element) => (string?)element.GetValue(RequiredPermissionProperty);
    public static void SetRequiredPermission(DependencyObject element, string? value) => element.SetValue(RequiredPermissionProperty, value);

    public static DfuiUnauthorizedMode GetUnauthorizedMode(DependencyObject element) =>
        (DfuiUnauthorizedMode)element.GetValue(UnauthorizedModeProperty);
    public static void SetUnauthorizedMode(DependencyObject element, DfuiUnauthorizedMode value) =>
        element.SetValue(UnauthorizedModeProperty, value);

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

        public Scope? Scope { get; set; }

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

        public void Attach(FrameworkElement element)
        {
            _callback = element.RegisterPropertyChangedCallback(_property, OnEffectiveValueChanged);
            Apply();
        }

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

        public Scope(FrameworkElement root, IDfuiAuthService auth, IDfuiAuthorizationService authorization)
        {
            _dispatcher = root.DispatcherQueue;
            _auth = auth;
            Authorization = authorization;
            auth.SessionChanged += OnSessionChanged;
            auth.LockStateChanged += OnLockStateChanged;
        }

        public IDfuiAuthorizationService Authorization { get; }
        public Dictionary<ElementState, FrameworkElement> Members { get; } = new(ReferenceEqualityComparer.Instance);

        private void OnSessionChanged(object? sender, DfuiUserSession? session) => Refresh();

        private void OnLockStateChanged(object? sender, bool locked) => Refresh();

        private void Refresh()
        {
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
