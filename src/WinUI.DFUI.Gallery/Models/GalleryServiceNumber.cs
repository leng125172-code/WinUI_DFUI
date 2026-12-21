// ============================================================================
// 文件名称 / File Name   : GalleryServiceNumber.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Models 中组织 GalleryServiceNumber 的界面状态和数据绑定。
//                          Coordinates view state and data binding for GalleryServiceNumber in Models.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryServiceNumber。
//                          Map view data and interaction results to GalleryServiceNumber.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;

namespace WinUI.DFUI.Gallery.Models;

internal static class GalleryServiceNumber
{
    internal static bool IsRequired(string action) => action is "WriteOptions" or "SqliteBenchmark";
    internal static (int Minimum, int Maximum) Bounds(string action) => action switch
    {
        "WriteOptions" => (1, 3600),
        "SqliteBenchmark" => (100, 200000),
        _ => throw new ArgumentException("This action has no integer input.", nameof(action))
    };
    internal static bool TryRead(string action, string text, CultureInfo culture, out int count)
    {
        count = 0;
        return double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, culture, out double value)
            && TryGetCount(action, value, out count);
    }
    internal static bool TryGetCount(string action, double value, out int count)
    {
        count = 0;
        if (!IsRequired(action)) return false;
        var (minimum, maximum) = Bounds(action);
        // [AI-Note] 非有限数不能直接参与范围判断或坐标换算。
        // [AI-Note] Check nonfinite values before applying range or coordinate calculations.
        if (!double.IsFinite(value) || value != Math.Truncate(value) || value < minimum || value > maximum) return false;
        count = (int)value;
        return true;
    }
}
