// ============================================================================
// 文件名称 / File Name   : FeatureCarouselSegment.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 FeatureCarousel.cs 拆分 / Extracted from FeatureCarousel.cs
// 功能说明 / Description : 为 FeatureCarousel 提供 SetActive 操作，调用范围由 FeatureCarouselSegment 限定。
//                          Provides SetActive operations for FeatureCarousel through FeatureCarouselSegment.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 FeatureCarousel。
//                          Map view data and interaction results to FeatureCarousel.
// 关键约束 / Constraints : 集合变化后校验当前位置，卸载时停止自动切换。
//                          Recheck selection after collection changes and stop rotation on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml.Automation;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.System;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 FeatureCarousel 中隔离 FeatureCarouselSegment 的轮播项和选中索引。
/// <para>One reusable indicator in the carousel template.</para>
/// </summary>
public sealed class FeatureCarouselSegment : INotifyPropertyChanged
{
    private bool _isActive;
    /// <summary>
    /// 供 FeatureCarouselSegment 在处理 Is Active 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is active in FeatureCarouselSegment. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsActive => _isActive;
    /// <summary>
    /// 由当前实例的 <c>IsActive ? 34 : 18</c> 计算，读取时以 FeatureCarouselSegment 的状态为准。
    /// <para>Derived from <c>IsActive ? 34 : 18</c> in the current FeatureCarouselSegment context.</para>
    /// </summary>
    public double Width => IsActive ? 34 : 18;
    /// <summary>
    /// 在 FeatureCarouselSegment 的 Property Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies FeatureCarouselSegment subscribers of Property Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    internal void SetActive(bool active)
    {
        if (_isActive == active)
            return;
        _isActive = active;
        PropertyChanged?.Invoke(this, new(nameof(IsActive)));
        PropertyChanged?.Invoke(this, new(nameof(Width)));
    }
}
