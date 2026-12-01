using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace WinUI.DFUI.Storage;

/// <summary>Reads merged application settings and persists edits to the local preference file.</summary>
public interface IDfuiWritableOptions<T> where T : class, new()
{
    /// <summary>Returns an independent value from the latest configuration revision.</summary>
    T Value { get; }

    Task UpdateAsync(Action<T> update, CancellationToken cancellationToken = default);
}

internal sealed class DfuiWritableOptions<T>(
    IConfiguration configuration,
    IDfuiConfigStore store,
    string section) : IDfuiWritableOptions<T> where T : class, new()
{
    private static readonly JsonSerializerOptions Serializer = new(JsonSerializerDefaults.Web);

    public T Value => configuration.GetSection(section).Get<T>() ?? new T();

    public Task UpdateAsync(Action<T> update, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        return store.UpdateAsync(settings =>
        {
            T value = Value;
            update(value);
            settings.CustomSections[section] = JsonSerializer.SerializeToElement(value, Serializer);
        }, cancellationToken);
    }
}

internal sealed class DfuiPreferencesConfiguration : ConfigurationProvider, IConfigurationSource
{
    public IConfigurationProvider Build(IConfigurationBuilder builder) => this;

    public bool SetSnapshot(DfuiAppSettingsSnapshot snapshot)
    {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in snapshot.CustomSections)
        {
            if (IsApplicationSection(entry.Key))
                AddJson(values, entry.Key, entry.Value);
        }

        if (values.Count == Data.Count && values.All(pair => Data.TryGetValue(pair.Key, out var previous) && pair.Value == previous))
            return false;
        Data = values;
        return true;
    }

    public override void Set(string key, string? value)
    {
        var updated = new Dictionary<string, string?>(Data, StringComparer.OrdinalIgnoreCase) { [key] = value };
        Data = updated;
    }

    public void NotifyChanged() => OnReload();

    public static bool IsApplicationSection(string section)
    {
        return !string.IsNullOrWhiteSpace(section) && !section.Contains(ConfigurationPath.KeyDelimiter) &&
            !section.Equals("Dfui", StringComparison.OrdinalIgnoreCase) &&
            !section.Equals("DfuiAuth", StringComparison.OrdinalIgnoreCase) &&
            !section.Equals("DfuiStorage", StringComparison.OrdinalIgnoreCase) &&
            !section.Equals("DfuiLogging", StringComparison.OrdinalIgnoreCase);
    }

    internal static void AddJson(Dictionary<string, string?> values, string? prefix, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var member in value.EnumerateObject())
                    AddJson(values, Join(prefix, member.Name), member.Value);
                break;
            case JsonValueKind.Array:
                int index = 0;
                foreach (var member in value.EnumerateArray())
                    AddJson(values, Join(prefix, (index++).ToString(System.Globalization.CultureInfo.InvariantCulture)), member);
                break;
            default:
                if (prefix is not null)
                    values[prefix] = value.ValueKind == JsonValueKind.Null ? null : value.ToString();
                break;
        }
    }

    private static string Join(string? prefix, string member) =>
        prefix is null ? member : ConfigurationPath.Combine(prefix, member);
}
