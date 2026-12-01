using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// Maps logical page keys to DI-registered WinUI page / view types.
/// </summary>
public interface IDfuiPageRegistry
{
    void Register(string key, Type pageType);
    Type GetPageType(string key);
    bool TryGetPageType(string key, out Type? pageType);
}

/// <summary>
/// Resolves DI-injected pages from <see cref="Microsoft.Extensions.Hosting.IHost"/> and
/// binds a registered view model before the view enters the visual tree.
/// </summary>
public interface IDfuiPageFactory
{
    TPage CreatePage<TPage>() where TPage : FrameworkElement;
    FrameworkElement CreatePage(string key);
    FrameworkElement CreatePage(Type pageType);
}

internal sealed class DfuiPageRegistry : IDfuiPageRegistry
{
    private readonly Dictionary<string, Type> _pages = new(StringComparer.OrdinalIgnoreCase);

    public void Register(string key, Type pageType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(pageType);
        if (!typeof(FrameworkElement).IsAssignableFrom(pageType))
            throw new ArgumentException($"{pageType.FullName} must derive from FrameworkElement.", nameof(pageType));
        _pages[key] = pageType;
    }

    public Type GetPageType(string key) =>
        _pages.TryGetValue(key, out var type)
            ? type
            : throw new KeyNotFoundException($"No DFUI page registered for key '{key}'.");

    public bool TryGetPageType(string key, out Type? pageType) => _pages.TryGetValue(key, out pageType);
}

internal sealed class DfuiPageFactory(
    IServiceProvider services,
    IDfuiPageRegistry registry,
    IEnumerable<DfuiPageRegistration> registrations) : IDfuiPageFactory
{
    private readonly Dictionary<Type, Type> _models = registrations.Where(registration => registration.ViewModelType is not null)
        .GroupBy(registration => registration.PageType)
        .ToDictionary(group => group.Key, group => group.Select(registration => registration.ViewModelType!).Distinct().Single());

    private readonly ConditionalWeakTable<FrameworkElement, object> _boundModels = new();

    public TPage CreatePage<TPage>() where TPage : FrameworkElement => (TPage)CreatePage(typeof(TPage));

    public FrameworkElement CreatePage(string key) => CreatePage(registry.GetPageType(key));

    public FrameworkElement CreatePage(Type pageType)
    {
        ArgumentNullException.ThrowIfNull(pageType);
        if (services.GetRequiredService(pageType) is not FrameworkElement element)
            throw new InvalidOperationException($"Resolved service {pageType.FullName} is not a FrameworkElement.");
        if (_models.TryGetValue(pageType, out var modelType))
        {
            element.DataContext = _boundModels.GetValue(element, _ => services.GetRequiredService(modelType));
        }
        return element;
    }
}
