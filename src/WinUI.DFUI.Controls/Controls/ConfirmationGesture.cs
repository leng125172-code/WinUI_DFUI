// ============================================================================
// 文件名称 / File Name   : ConfirmationGesture.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 ConfirmationGesture 的操作确认。
//                          Coordinates operator confirmation for ConfirmationGesture in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 ConfirmationGesture。
//                          Map view data and interaction results to ConfirmationGesture.
// 关键约束 / Constraints : 取消或中断不得视作确认成功。
//                          Cancellation or interruption cannot count as confirmation.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Controls;

// No XAML or wall clock dependency. Input identity survives timer and release races.
internal sealed class ConfirmationGesture
{
    /// <summary>
    /// 供 ConfirmationGesture 处理操作确认时使用的 Input，按 ConfirmationInput 契约传递。
    /// <para>Carries input as ConfirmationInput for operator confirmation in ConfirmationGesture.</para>
    /// </summary>
    public ConfirmationInput Input { get; private set; }
    /// <summary>
    /// 向本次操作传播取消请求，不能替代资源释放确认。
    /// <para>Propagates cancellation for the operation without certifying resource release.</para>
    /// </summary>
    public long Token { get; private set; }
    /// <summary>
    /// 当前执行进度，完成状态以最终结果为准。
    /// <para>Execution progress independent of the final outcome.</para>
    /// </summary>
    public double Progress { get; private set; }
    /// <summary>
    /// 供 ConfirmationGesture 在处理 Is Ready 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is ready in ConfirmationGesture. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsReady => Input != ConfirmationInput.None && Progress >= 1;
    private TimeSpan _duration;

    /// <summary>
    /// ConfirmationGesture 处理 Valid Duration 时使用 FromMilliseconds，结果受本次调用上下文约束。
    /// <para>Uses FromMilliseconds in the ConfirmationGesture path for valid duration.</para>
    /// </summary>
    /// <param name="duration">本次处理的 duration 字节区间，不得超出可用长度。 / Byte range for duration, bounded by the available length.</param>
    /// <returns>满足 ValidDuration 判定条件时为真。 / True when the valid duration condition holds.</returns>
    public static bool ValidDuration(TimeSpan duration) => duration >= TimeSpan.FromMilliseconds(250) && duration <= TimeSpan.FromSeconds(30);
    /// <summary>
    /// ConfirmationGesture 处理 Begin 时使用 ValidDuration，结果受本次调用上下文约束。
    /// <para>Uses ValidDuration in the ConfirmationGesture path for begin.</para>
    /// </summary>
    /// <param name="input">用于初始化 Input 的 ConfirmationInput 值。 / ConfirmationInput value used to initialize Input.</param>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <param name="duration">本次处理的 duration 字节区间，不得超出可用长度。 / Byte range for duration, bounded by the available length.</param>
    /// <returns>满足 Begin 判定条件时为真。 / True when the begin condition holds.</returns>
    public bool Begin(ConfirmationInput input, long token, TimeSpan duration)
    {
        if (input is <= ConfirmationInput.None or > ConfirmationInput.Assisted || token <= 0 || !ValidDuration(duration)) return false;
        if (Input != ConfirmationInput.None) return false;
        Input = input; Token = token; Progress = 0; _duration = duration; return true;
    }
    /// <summary>
    /// ConfirmationGesture 处理 Advance Hold 时使用 not，结果受本次调用上下文约束。
    /// <para>Uses not in the ConfirmationGesture path for advance hold.</para>
    /// </summary>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <param name="elapsed">本次处理的 elapsed 字节区间，不得超出可用长度。 / Byte range for elapsed, bounded by the available length.</param>
    public void AdvanceHold(long token, TimeSpan elapsed)
    {
        if (Token != token || Input is not (ConfirmationInput.PointerHold or ConfirmationInput.KeyboardHold or ConfirmationInput.Assisted)) return;
        Progress = Math.Max(Progress, Math.Clamp(elapsed.TotalMilliseconds / _duration.TotalMilliseconds, 0, 1));
    }
    /// <summary>
    /// ConfirmationGesture 处理 Move Slide 时使用 not，结果受本次调用上下文约束。
    /// <para>Uses not in the ConfirmationGesture path for move slide.</para>
    /// </summary>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <param name="value">传给 Clamp 的 double 输入。 / double input to Clamp.</param>
    public void MoveSlide(long token, double value)
    {
        if (Token != token || Input is not (ConfirmationInput.PointerSlide or ConfirmationInput.KeyboardSlide)) return;
        // [AI-Note] 非有限数不能直接参与范围判断或坐标换算。
        // [AI-Note] Check nonfinite values before applying range or coordinate calculations.
        if (!double.IsFinite(value)) { Cancel(); return; }
        Progress = Math.Clamp(value, 0, 1);
    }
    /// <summary>
    /// ConfirmationGesture 处理 Complete 时使用 Cancel，结果受本次调用上下文约束。
    /// <para>Uses Cancel in the ConfirmationGesture path for complete.</para>
    /// </summary>
    /// <param name="input">传给 Complete 的 ConfirmationInput 输入。 / ConfirmationInput input to Complete.</param>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>满足 Complete 判定条件时为真。 / True when the complete condition holds.</returns>
    public bool Complete(ConfirmationInput input, long token)
    {
        if (input != Input || token != Token || !IsReady) return false;
        Cancel(); return true;
    }
    /// <summary>
    /// 为 ConfirmationGesture 约定 Cancel 的调用边界，依据操作确认的当前状态处理。
    /// <para>Defines the cancel operation for operator confirmation within ConfirmationGesture.</para>
    /// </summary>
    public void Cancel() { Input = ConfirmationInput.None; Token = 0; Progress = 0; _duration = default; }
}
