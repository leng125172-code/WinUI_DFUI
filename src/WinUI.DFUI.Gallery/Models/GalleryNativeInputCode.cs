// ============================================================================
// 文件名称 / File Name   : GalleryNativeInputCode.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Models 中组织 GalleryNativeInputCode 的代码展示与格式处理。
//                          Coordinates source presentation for GalleryNativeInputCode in Models.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryNativeInputCode。
//                          Map view data and interaction results to GalleryNativeInputCode.
// 关键约束 / Constraints : 格式调整不能改动示例代码的实际含义。
//                          Preserve the semantics of displayed code during formatting.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Security;

namespace WinUI.DFUI.Gallery.Models;

/// <summary>
/// 在 Models 中组织 GalleryNativeInputCode 的代码展示与格式处理。
/// <para>Coordinates source presentation for GalleryNativeInputCode in Models.</para>
/// </summary>
public static class GalleryNativeInputCode
{
    /// <summary>
    /// GalleryNativeInputCode 处理 Xaml 时使用 Escape，结果受本次调用上下文约束。
    /// <para>Uses Escape in the GalleryNativeInputCode path for xaml.</para>
    /// </summary>
    /// <param name="on">传给 Escape 的 string 输入。 / string input to Escape.</param>
    /// <param name="off">传给 Escape 的 string 输入。 / string input to Escape.</param>
    /// <param name="disabled">传给 Xaml 的 bool 输入。省略时为 <c>false</c>。 / bool input to Xaml. Defaults to <c>false</c>.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of xaml.</returns>
    public static string Xaml(string on, string off, bool disabled = false)
    {
        string enabled = disabled ? " IsEnabled=\"False\"" : "";
        return
        "<StackPanel Spacing=\"12\"><TextBox" + enabled + " Style=\"{StaticResource DfTextBox}\" Text=\"LINE-A\"/><NumberBox" + enabled + " Style=\"{StaticResource DfNumberBox}\" Value=\"35\"/>" +
        "<ToggleSwitch" + enabled + " Style=\"{StaticResource DfToggleSwitch}\" OnContent=\"" + SecurityElement.Escape(on) + "\" OffContent=\"" + SecurityElement.Escape(off) + "\"/>" +
        "<CheckBox" + enabled + " Style=\"{StaticResource DfCheckBox}\" Content=\"LINE-A\"/><ComboBox" + enabled + " Style=\"{StaticResource DfComboBox}\" SelectedIndex=\"0\"><x:String>LINE-A</x:String><x:String>LINE-B</x:String></ComboBox></StackPanel>";
    }
}
