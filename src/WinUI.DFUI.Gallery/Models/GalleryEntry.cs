// ============================================================================
// 文件名称 / File Name   : GalleryEntry.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 GalleryCatalog.cs 拆分 / Extracted from GalleryCatalog.cs
// 功能说明 / Description : 将 TitleKey, DescriptionKey, Glyph, _ 等关联数据传给 GalleryCatalog，保持同一份上下文。
//                          Groups TitleKey, DescriptionKey, Glyph, _ in a single GalleryEntry context for GalleryCatalog.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryCatalog。
//                          Map view data and interaction results to GalleryCatalog.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Gallery.Models;

internal sealed record GalleryEntry(string Id, string Category, string TypeName, string Package, string Keywords, string Route = "sample")
{
    /// <summary>
    /// 用于在 GalleryEntry 范围内关联 Title Key 对应的记录，不能以显示文本替代。
    /// <para>Correlates title key records within GalleryEntry independently of display text.</para>
    /// </summary>
    public string TitleKey => "Sample_" + Id;
    /// <summary>
    /// 用于在 GalleryEntry 范围内关联 Description Key 对应的记录，不能以显示文本替代。
    /// <para>Correlates description key records within GalleryEntry independently of display text.</para>
    /// </summary>
    public string DescriptionKey => "Description_" + Id;
    /// <summary>
    /// 供 GalleryEntry 处理日志记录与显示时使用的 Glyph，按 string 契约传递。
    /// <para>Carries glyph as string for log capture and display in GalleryEntry.</para>
    /// </summary>
    /// <exception cref="InvalidOperationException">当前状态无法完成 Glyph 所要求的操作。 / The current state prevents completion of glyph.</exception>
    public string Glyph => Category switch
    {
        "Input" => "\uE70F", "Navigation" => "\uE8A5", "Data" => "\uE8F1", "Hmi" => "\uE9D9",
        "Feedback" => "\uE7F4", "Security" => "\uE72E", "Storage" => "\uE713", "Start" => "\uE8A7",
        _ => throw new InvalidOperationException("Unknown Gallery category.")
    };
}
