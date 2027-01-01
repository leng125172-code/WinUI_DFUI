// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationPollingPreferences.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2027-01-02
// 修改记录 / History     : 2027-01-02 Codex 初始创建 / Initial creation
// 功能说明 / Description : 在工作台偏好设置中按设备保存轮询周期和读取超时。
//                          Store the polling interval and read timeout per device in workbench preferences.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2027-01-02
// 核心职责 / Core Duty   : 在创建新通讯宿主前读取快照，使用现有配置存储提交修改。
//                          Read a snapshot before a new Host and commit changes through the existing settings store.
// 关键约束 / Constraints : 不持久化连接、授权或点表，不修改已经运行的会话。
//                          Never persist connections, authorization or point lists or change a running session.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Communication.DfuiBridge;

/// <summary>
/// 将采集周期和读超时保存在 DFUI 自定义配置节中。设备标识按序号区分大小写。
/// <para>Store polling intervals and read timeouts in a DFUI custom section. Device IDs use ordinal case-sensitive comparison.</para>
/// </summary>
/// <remarks>
/// 在工作台加载配置之后为新宿主调用读取方法。通过 <see cref="IDfuiConfigStore.UpdateAsync"/> 提交编辑。
/// <para>Read after the workbench has loaded settings and before starting a new Host. Commit edits via <see cref="IDfuiConfigStore.UpdateAsync"/>.</para>
/// </remarks>
public static class DfuiCommunicationPollingPreferences
{
    /// <summary>
    /// 为一次新连接读取已保存的采集时限。未配置的设备沿用调用方提供的默认值。
    /// <para>Read timing for a new connection. Devices without preferences retain the supplied defaults.</para>
    /// </summary>
    /// <param name="snapshot">已加载的工作台配置快照。 / Loaded workbench settings snapshot.</param>
    /// <param name="deviceId">与轮询定义完全相同的设备标识。 / Exact device ID from the polling definition.</param>
    /// <param name="defaults">没有保存值时使用的采集时限。 / Timing used when no preference exists.</param>
    /// <returns>不可变的采集时限。 / Immutable polling options.</returns>
    /// <exception cref="ArgumentNullException">快照或默认值为空。 / Snapshot or defaults are null.</exception>
    /// <exception cref="ArgumentException">标识不符合轮询定义要求。 / The ID violates polling identity rules.</exception>
    /// <exception cref="InvalidDataException">配置节损坏或版本不受支持。 / Malformed or unsupported settings section.</exception>
    public static CommunicationPollingOptions GetCommunicationPolling(this DfuiAppSettingsSnapshot snapshot,
        string deviceId, CommunicationPollingOptions defaults)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(defaults);
        DfuiPollingSection.CheckDeviceId(deviceId);
        return DfuiPollingSection.Read(snapshot.CustomSections).GetValueOrDefault(deviceId, defaults);
    }

    /// <summary>
    /// 在配置存储的编辑回调内设置一台设备的采集时限。传入空值恢复应用默认值。
    /// <para>Set timing for one device in the store's edit callback. Pass null to restore application defaults.</para>
    /// </summary>
    /// <param name="settings">本次编辑的配置副本。 / Editable settings for this update.</param>
    /// <param name="deviceId">轮询设备标识。 / Polling device ID.</param>
    /// <param name="options">下一次连接使用的时限，空值删除该项。 / Timing for the next connection, or null to remove it.</param>
    /// <exception cref="ArgumentNullException">配置副本为空。 / Settings are null.</exception>
    /// <exception cref="ArgumentException">标识不符合轮询定义要求。 / The ID violates polling identity rules.</exception>
    /// <exception cref="InvalidDataException">配置节损坏、版本不受支持或超出设备上限。 / Malformed, unsupported or over-capacity section.</exception>
    public static void SetCommunicationPolling(this DfuiAppSettings settings, string deviceId,
        CommunicationPollingOptions? options)
    {
        ArgumentNullException.ThrowIfNull(settings);
        DfuiPollingSection.CheckDeviceId(deviceId);
        // [AI-Note] 读取本次编辑副本，不能用页面打开时的旧快照覆盖其他设备刚提交的时限。
        // [AI-Note] Read this edit's copy so that stale page state cannot overwrite a different device's recent update.
        var devices = DfuiPollingSection.Read(settings.CustomSections);
        if (options is null)
        {
            if (!devices.Remove(deviceId)) return;
        }
        else
        {
            devices[deviceId] = options;
        }

        if (devices.Count == 0)
            settings.CustomSections.Remove(DfuiPollingSection.Name);
        else
            settings.CustomSections[DfuiPollingSection.Name] = DfuiPollingSection.Encode(devices);
    }
}
