# 页面布局与状态留白

`IndustrialPageLayout` 提供统一的页面容器，相当于 Web 界面常用的 Container + Header + Toolbar + Body + Footer。它复用现有 `IndustrialSectionHeader`，不替换列表、表格等原生虚拟化视口。

```xml
<controls:IndustrialPageLayout>
    <controls:IndustrialPageLayout.Header>
        <controls:IndustrialSectionHeader Title="设备列表" Code="DEVICES" />
    </controls:IndustrialPageLayout.Header>
    <controls:IndustrialPageLayout.Toolbar>
        <Button Content="刷新" Command="{Binding RefreshCommand}" />
    </controls:IndustrialPageLayout.Toolbar>
    <controls:IndustrialDataList ItemsSource="{Binding Rows}" />
</controls:IndustrialPageLayout>
```

Header、Toolbar、Footer 为可选内容槽，设为 `null` 后连同相邻间隔一起收起。Body 采用有限高度的星号行；文档页面可在 Body 内放 ScrollViewer，数据页面直接放列表或表格，避免再套一个纵向滚动容器破坏虚拟化。

## 共用尺度

| 资源 | 默认值 | 用途 |
| --- | --- | --- |
| `DfPagePadding` | 28,22,28,26 | 宽页面四周留白 |
| `DfPageCompactPadding` | 14,18,14,18 | 窄页面四周留白 |
| `DfPageCompactBreakpoint` | 850 DIP | 实际页面宽度的切换点 |
| `DfSectionSpacing` | 16 DIP | 标题、工具栏、主体、页脚之间的间隔 |
| `DfPanelPadding` | 16 DIP | 复合控件内部的反馈与筛选区留白 |
| `DfStandaloneStatePadding` | 20 DIP | 独立状态卡原有的外层留白 |

可在应用资源中覆盖这些尺度，或给单个容器设置 `Padding`、`CompactPadding`、`CompactBreakpoint`、`SectionSpacing`。`MaxWidth` 与对齐方式沿用 WinUI 原生属性，用于限宽内容。`EffectivePadding` 是当前宽度对应的只读解析结果，供替换模板绑定；`HeaderVisibility`、`ToolbarVisibility`、`FooterVisibility` 是可选槽的呈现结果。替换模板可使用 `Wide` / `Compact` VisualState。

响应宽度取容器自己的 ActualWidth。展开固定侧栏后，内容区变窄就会重新计算；不再用整个窗口的宽度判断页面。暂未改用容器的滚动页面，也从同一资源表读取边距，并由 WorkspaceFrame 的尺寸事件传入实际可用宽度。

数据列表、数据表格、树与详情、日志、告警和趋势六个页面已采用同一页面骨架，保留原来的数据绑定、导航、焦点和业务控件。

## 加载、空数据与错误提示

`IndustrialStateView.FeedbackPadding` 只作用于反馈区域，不缩小 Content 状态的视口。独立状态卡保持原有外层 20 DIP；列表等复合控件保持内容区满幅，并为内部反馈单独应用 16 DIP。数据列表筛选区与反馈标题因此共享左侧基线。

数据列表的原生 `Padding` 现在也由外边框模板应用，消费者可以再为整个控件增加留白；它与反馈专用留白分别负责不同层级。

## 参考与验证范围

参考了[终末地官网](https://endfield.hypergryph.com/#notice)和用户提供的玩法介绍截图中的模块分区、内容基线与留白节奏；[非官方官网设计分析](https://github.com/CheeseGhostfox/hypergryph-design-md/blob/main/endfield-website.md)作为辅助对照。官网海报尺度需要按桌面业务界面的阅读和操作密度调整。本轮没有把网页展示区域的巨大字号或满屏转场尺寸直接用于数据控件，也不声称这是游戏本体 UI 的实测规范。

旧版真实 NuGet 消费者已复现加载标题相对状态区左侧为 0 DIP。回归通过实际渲染坐标检查加载、空数据、错误和 320 DIP 长文案；同时检查独立状态卡没有重复留白，列表内容保持有限视口与 10,000 行虚拟化。窗口主题和实际侧栏切换以 Win11 交互结果为准。

实际结果、截图留档和桌面体验入口见 [`PAGE_LAYOUT_ACCEPTANCE.md`](PAGE_LAYOUT_ACCEPTANCE.md)。
