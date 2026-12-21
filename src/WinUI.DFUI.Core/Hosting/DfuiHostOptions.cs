// ============================================================================
// 文件名称 / File Name   : DfuiHostOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 HostOptions 中的宿主服务与生命周期。
//                          Handles host service lifetime in HostOptions.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 HostOptions 的数据边界。
//                          Coordinates data exchanged with HostOptions in Hosting.
// 关键约束 / Constraints : 按作用域持有依赖，退出时等待所属任务结束。
//                          Keep dependencies within their scope and drain owned work on shutdown.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Windows.UI;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// 处理 HostOptions 中的宿主服务与生命周期。
/// <para>Configuration options for a WinUI.DFUI hosted desktop application.</para>
/// </summary>
public sealed class DfuiHostOptions
{
    internal const string DefaultAppId = "WinUI.DFUI";
    private string? _appId;
    private string? _legacyApplicationName;

    /// <summary>
    /// 用于 DfuiHostOptions 的 Shutdown Timeout 时间计算，调用方应保持计时基准一致。
    /// <para>Maximum duration to wait for <see cref="Microsoft.Extensions.Hosting.IHost.StopAsync"/> during window shutdown.</para>
    /// </summary>
    public TimeSpan ShutdownTimeout { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// 用于在 DfuiHostOptions 范围内关联 App Id 对应的记录，不能以显示文本替代。
    /// <para>Stable ASCII application identifier for storage, activation and logs.</para>
    /// </summary>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>!IsValidAppId(value)</c>。 / Rejected when a guard holds, including <c>!IsValidAppId(value)</c>.</exception>
    public string AppId
    {
        get => _appId ?? DefaultAppId;
        set
        {
            if (!IsValidAppId(value))
                throw new ArgumentException("AppId must be 1–100 ASCII letters, digits, dots, hyphens or underscores, and a valid Windows folder name.", nameof(value));
            _appId = value;
        }
    }

    /// <summary>
    /// 供 DfuiHostOptions 呈现 Display Name，不作为持久化标识。
    /// <para>Human-readable application name. May be localized.</para>
    /// </summary>
    public string DisplayName { get; set; } = DefaultAppId;

    /// <summary>
    /// 供 DfuiHostOptions 呈现 Application Name，不作为持久化标识。
    /// <para>Compatibility alias that also preserves the data location of hosts configured before 1.3.</para>
    /// </summary>
    [Obsolete("Use AppId for stable storage and DisplayName for UI labels.")]
    public string ApplicationName
    {
        get => DisplayName;
        set
        {
            _legacyApplicationName = value;
            DisplayName = value;
        }
    }

    internal bool HasExplicitAppId => _appId is not null;
    internal string? LegacyApplicationName => _legacyApplicationName;

    private static bool IsValidAppId(string? value)
    {
        if (value is not { Length: > 0 and <= 100 } || !char.IsAsciiLetterOrDigit(value[0])
            || value.EndsWith('.') || value.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch is not ('.' or '-' or '_')))
            return false;
        string firstSegment = value.Split('.', 2)[0].ToUpperInvariant();
        return firstSegment is not ("CON" or "PRN" or "AUX" or "NUL")
            && !(firstSegment.Length == 4 && firstSegment[3] is >= '0' and <= '9'
                && (firstSegment.StartsWith("COM", StringComparison.Ordinal) || firstSegment.StartsWith("LPT", StringComparison.Ordinal)));
    }

    /// <summary>
    /// 供 DfuiHostOptions 处理宿主服务与生命周期时使用的 DefaultTheme，按 DfuiThemeMode 契约传递。
    /// <para>Initial global theme applied automatically to attached windows and DI-created pages.</para>
    /// </summary>
    public DfuiThemeMode DefaultTheme { get; set; } = DfuiThemeMode.Light;

    /// <summary>
    /// 供 DfuiHostOptions 处理宿主服务与生命周期时使用的 AccentColor，按 Color? 契约传递。
    /// <para>Optional global accent color override applied across all DFUI controls and theme dictionaries. When null, the built-in Signal Yellow (#FFF044) is used.</para>
    /// </summary>
    public Color? AccentColor { get; set; }

    /// <summary>
    /// 供 DfuiHostOptions 在处理 Auto Load Theme Resources 条件时选择分支，状态变化后需重新判断。
    /// <para>Loads standard WinUI and registered theme resources before creating windows.</para>
    /// </summary>
    public bool AutoLoadThemeResources { get; set; } = true;

    /// <summary>
    /// 用于 DfuiHostOptions 的 Idle Lock Timeout 时间计算，调用方应保持计时基准一致。
    /// <para>Optional idle timeout after which <see cref="IDfuiAuthService.Lock"/> is triggered automatically. Null disables automatic idle locking.</para>
    /// </summary>
    public TimeSpan? IdleLockTimeout { get; set; }
}
