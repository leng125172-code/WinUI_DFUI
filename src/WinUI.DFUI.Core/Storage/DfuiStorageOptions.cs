// ============================================================================
// 文件名称 / File Name   : DfuiStorageOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 StorageOptions 中的存储初始化与保留策略。
//                          Handles storage initialization and retention in StorageOptions.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 StorageOptions 的数据边界。
//                          Coordinates data exchanged with StorageOptions in Storage.
// 关键约束 / Constraints : 持久化结果以实际写入完成为准，不能仅凭排队成功判定。
//                          Require completed persistence rather than successful queue admission.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.ComponentModel;
using System.Runtime.InteropServices;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Storage;

/// <summary>
/// 处理 StorageOptions 中的存储初始化与保留策略。
/// <para>Configuration options for the host data directory and local JSON preferences.</para>
/// </summary>
public sealed class DfuiStorageOptions
{
    private const int NoPackageIdentity = 15700;
    private const int InsufficientBuffer = 122;
    private string _legacyFolderName = "";

    /// <summary>
    /// 供 DfuiStorageOptions 处理存储初始化与保留策略时使用的 DataDirectory，按 string 契约传递。
    /// <para>Root folder for local application configuration and SQLite database files. Defaults to the package LocalFolder, or <c>%LocalAppData%\&lt;AppId&gt;</c> for unpackaged apps.</para>
    /// </summary>
    public string DataDirectory { get; set; } = "";

    /// <summary>
    /// 供 DfuiStorageOptions 呈现 Application Folder Name，不作为持久化标识。
    /// <para>Preserves the data folder of hosts configured before 1.3.</para>
    /// </summary>
    [Obsolete("Set DfuiHostOptions.AppId, or use DataDirectory for a custom location.")]
    public string ApplicationFolderName
    {
        get => _legacyFolderName;
        set => _legacyFolderName = value;
    }

    /// <summary>
    /// 供 DfuiStorageOptions 呈现 Config File Name，不作为持久化标识。
    /// <para>Presentation text for DfuiStorageOptions config file name. Do not use it as a persisted key.</para>
    /// </summary>
    public string ConfigFileName { get; set; } = "dfui-config.json";

    /// <summary>
    /// 供 DfuiStorageOptions 在处理 Auto Persist Preferences 条件时选择分支，状态变化后需重新判断。
    /// <para>Automatically loads and saves theme mode, accent color, and UI layout preferences.</para>
    /// </summary>
    public bool AutoPersistPreferences { get; set; } = true;

    /// <summary>
    /// 供 DfuiStorageOptions 在处理 Remember Last Signed In Account 条件时选择分支，状态变化后需重新判断。
    /// <para>Whether the preferences JSON may store the previous account identifier.</para>
    /// </summary>
    public bool RememberLastSignedInAccount { get; set; } = true;

    /// <summary>
    /// DfuiStorageOptions 处理 Resolve Application Data Directory 时使用 IsNullOrWhiteSpace，结果受本次调用上下文约束。
    /// <para>Resolves the data path for the configured application identity.</para>
    /// </summary>
    /// <param name="host">传给 ResolveDataDirectory 的 DfuiHostOptions 输入。不可为空。 / DfuiHostOptions input to ResolveDataDirectory. Required.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of resolve application data directory.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public string ResolveApplicationDataDirectory(DfuiHostOptions host)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (!string.IsNullOrWhiteSpace(DataDirectory))
            return Path.GetFullPath(DataDirectory);
        if (HasPackageIdentity())
            return Windows.Storage.ApplicationData.Current.LocalFolder.Path;
        return host.HasExplicitAppId ? UnderLocalAppData(host.AppId) : ResolveDataDirectory(host.LegacyApplicationName ?? host.AppId);
    }

    /// <summary>
    /// DfuiStorageOptions 处理 Resolve Data Directory 时使用 IsNullOrWhiteSpace，结果受本次调用上下文约束。
    /// <para>Uses IsNullOrWhiteSpace in the DfuiStorageOptions path for resolve data directory.</para>
    /// </summary>
    /// <param name="fallbackAppName">传给 ResolveDataDirectory 的 string 输入。 / string input to ResolveDataDirectory.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of resolve data directory.</returns>
    public string ResolveDataDirectory(string fallbackAppName)
    {
        if (!string.IsNullOrWhiteSpace(DataDirectory))
            return Path.GetFullPath(DataDirectory);
        string folderSource = !string.IsNullOrWhiteSpace(_legacyFolderName) ? _legacyFolderName : fallbackAppName;
        string safeName = SanitizeFolderName(folderSource ?? "");
        return UnderLocalAppData(string.IsNullOrEmpty(safeName) ? DfuiHostOptions.DefaultAppId : safeName);
    }

    private static string UnderLocalAppData(string folder)
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localAppData))
            localAppData = AppContext.BaseDirectory;
        return Path.Combine(localAppData, folder);
    }

    private static bool HasPackageIdentity()
    {
        uint length = 0;
        return GetCurrentPackageFullName(ref length, nint.Zero) switch
        {
            InsufficientBuffer => true,
            NoPackageIdentity => false,
            var error => throw new Win32Exception(error)
        };
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern int GetCurrentPackageFullName(ref uint packageFullNameLength, nint packageFullName);

    private static string SanitizeFolderName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = name.Select(c => invalid.Contains(c) ? '_' : c).ToArray();
        return new string(chars).Trim().Trim('.');
    }
}
