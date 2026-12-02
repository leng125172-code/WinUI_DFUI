namespace WinUI.DFUI.Hosting;

/// <summary>Automatic placement also respects DfuiStorageOptions.AutoPersistPreferences.</summary>
public sealed class DfuiWindowPlacementOptions
{
    private string _primaryWindowKey = "main";
    private TimeSpan _saveDelay = TimeSpan.FromMilliseconds(300);

    public bool Enabled { get; set; } = true;

    /// <summary>Stable, case-sensitive identity for the primary window.</summary>
    public string PrimaryWindowKey
    {
        get => _primaryWindowKey;
        set { ValidateKey(value); _primaryWindowKey = value; }
    }

    /// <summary>Coalesces movement updates; an explicit flush skips this delay.</summary>
    public TimeSpan SaveDelay
    {
        get => _saveDelay;
        set
        {
            if (value < TimeSpan.Zero || value > TimeSpan.FromSeconds(30))
                throw new ArgumentOutOfRangeException(nameof(value));
            _saveDelay = value;
        }
    }

    internal static void ValidateKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (key.Length > 128 || key != key.Trim() || key.Any(char.IsControl))
            throw new ArgumentException("A window key must contain 1–128 characters without surrounding whitespace or control characters.", nameof(key));
    }
}
