# 按钮尺寸约定

使用场景决定密度；不通过缩小所有按钮解决局部布局问题。

| 场景 | 样式或约定 | 尺寸 |
| --- | --- | --- |
| 常规页面操作 | DfPlainButton | 最小高度 38 DIP |
| 主要技术操作 | DfTechActionButton | 最小高度 38 DIP，保留既有最小宽度 |
| 标题栏、紧凑次要操作 | DfCompactButton，继承 DfPlainButton | 最小高度 32 DIP，Padding 10,4，字体 12 |
| 快捷账号 | DfCompactButton | 保留局部 Padding 6,4 |
| 主题预设色块 | DfAccentSwatchButton | 请求 30×30 DIP；实际尺寸由桌面验收核对 |
| 导航轨工具 | 既有 WorkbenchRailToolButton | 常规 38 / 矮窗口 32 DIP |

设置 Height 时应同时核对样式继承链中的 MinHeight；Height=32 配合 MinHeight=38 会被最小高度撑大。本次使用紧凑预设修正标题栏通知按钮，并归并已有设置页刷新、快捷账号的紧凑配置；常规按钮的 38 DIP 密度保留。

DfCompactButton 仅覆盖密度属性，沿用原生 Button 模板、命令、键盘焦点与交互状态。业务方仍可覆盖 Padding 或请求更高的触屏尺寸。

新增真实 NuGet 消费者检查：控件布局完成后，紧凑按钮确实能放入 32 DIP 工具栏槽位、常规按钮保留其最小高度，且紧凑按钮仍提供原生 Invoke 与键盘焦点。设置页验收辅助观察实际标题栏两按钮与五个色块的大小；未运行桌面验收前不将实现视为验收通过。
