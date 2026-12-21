// ============================================================================
// 文件名称 / File Name   : DfuiWindowPlacementOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 WindowPlacementOptions 中的窗口位置恢复。
//                          Handles window placement restoration in WindowPlacementOptions.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 WindowPlacementOptions 的数据边界。
//                          Coordinates data exchanged with WindowPlacementOptions in Hosting.
// 关键约束 / Constraints : 恢复窗口时应考虑显示器变化和可用工作区。
//                          Account for monitor changes and available work area during restoration.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Hosting;

/// <summary>
/// 处理 WindowPlacementOptions 中的窗口位置恢复。
/// <para>Automatic placement also respects DfuiStorageOptions.AutoPersistPreferences.</para>
/// </summary>
public sealed class DfuiWindowPlacementOptions
{
    private string _primaryWindowKey = "main";
    private TimeSpan _saveDelay = TimeSpan.FromMilliseconds(300);

    /// <summary>
    /// 供 DfuiWindowPlacementOptions 在处理 Enabled 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for enabled in DfuiWindowPlacementOptions. Re-evaluate after a state change.</para>
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 用于在 DfuiWindowPlacementOptions 范围内关联 Primary Window Key 对应的记录，不能以显示文本替代。
    /// <para>Stable, case-sensitive identity for the primary window.</para>
    /// </summary>
    public string PrimaryWindowKey
    {
        get => _primaryWindowKey;
        set { ValidateKey(value); _primaryWindowKey = value; }
    }

    /// <summary>
    /// 用于 DfuiWindowPlacementOptions 的 Save Delay 时间计算，调用方应保持计时基准一致。
    /// <para>Coalesces movement updates; an explicit flush skips this delay.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>value &lt; TimeSpan.Zero || value &gt; TimeSpan.FromSeconds(30)</c>。 / Rejected when a guard holds, including <c>value &lt; TimeSpan.Zero || value &gt; TimeSpan.FromSeconds(30)</c>.</exception>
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
