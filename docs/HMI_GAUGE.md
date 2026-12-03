# 环形与液位仪表

`IndustrialRadialGauge` 是可继承模板控件，不写设备、不创建后台轮询或动画定时器。它复用现有工业主题、状态标记、字体及页面布局；没有新增第三方依赖，也没有向 Core 加入图形依赖。当前仍为未发布的 `2.0.0-preview.82` 开发候选，API 保持 Unshipped。

```xml
<controls:IndustrialRadialGauge
    Label="Pressure" Unit="MPa"
    Value="{Binding Pressure}"
    Minimum="0" Maximum="10"
    WarningThreshold="6" FaultThreshold="8"
    ValueFormat="F1" />

<controls:IndustrialRadialGauge
    Mode="Level" Label="Tank level" Unit="%"
    Value="{Binding TankLevel}"
    Minimum="0" Maximum="100"
    WarningThreshold="60" FaultThreshold="80" />
```

## 读数与阈值

- 量程必须为有限的 `Minimum < Maximum`，支持负量程、极小量程、跨越 double 正负极限及大数附近的窄量程。
- 采用包含边界的高侧阈值：`Value >= FaultThreshold` 为故障，否则 `Value >= WarningThreshold` 为预警，其余为正常。任一阈值可用 `double.NaN` 关闭；启用的阈值必须在量程内，且预警不大于故障。同值边界优先故障，零长度区段不绘制。
- `Value` 始终保留原始读数。越界只限制指示位置，不改绑定源，`IsOutOfRange` 为 true，状态明确区分低于/高于量程。越界状态属于 `IndustrialStatus.Fault`。
- 非有限读数显示无读数状态并清除指示线/液位填充，仍可显示有效刻度；无效量程、阈值、格式或显示配置不绘制旧刻度。`IsReadingAvailable` 只表示配置有效且读数有限，越界另由 `IsOutOfRange` 表达。
- `ValueText` 使用当前文化与指定 `ValueFormat`。为避免无限精度分配，仅支持标准 `G/F/N/E` 加可选 `0..17` 精度，或 `R`；默认 `G6`。量程和阈值文本独立采用可往返精度，不因显示格式把两个不同边界写成相同数字。

`Status`、`StatusText`、`RangeText`、`LegendText` 等只读依赖属性可用于替换模板。无效配置与无读数采用独立文字状态，不把缺测转换为零值。

## 绘图与模板

环形模式为从左下到右下、顺时针 270° 的开口刻度。液位模式从底部向上填充，旁侧刻度复用同一阈值区段；当前值另有独立指示线。阈值位置有实体分隔标记，状态文字和图形边界不只依赖颜色。

默认模板使用 `DfReady`、`DfAttention`、`DfFault`、`DfSurface` 和 VSM。`ScaleThickness` 支持有限正数且不超过 4096 DIP；无效值不会直接传入原生 Path，而是发布安全的 `EffectiveScaleThickness`。尺寸放不下刻度时省略几何；厚刻度或窄表盘放不下中心读数时，默认模板把读数移到图形下方。

可用模板部件为 `PART_Plot`、`PART_Track`、`PART_NormalBand`、`PART_WarningBand`、`PART_FaultBand`、`PART_LevelFill`、`PART_Indicator`、`PART_WarningMarker`、`PART_FaultMarker`。部件均可省略，绘图不清空宿主 Canvas 的其他装饰。重新应用模板会清除旧部件的数据并解除尺寸监听；卸载停止绘图，重新加载根据最新绑定恢复。连续同步绑定更新有界合并，不以递归重绘阻塞 UI。

## 无障碍

仪表暴露只读 ProgressBar 及文本 Value 模式，包含原始读数、单位、状态和量程。数值 RangeValue 仅在配置有效且读数位于量程内时提供；越界或缺测时不制造一个看似正常的数值，保留的旧 provider 同样拒绝返回过期测量。禁用仪表仍可读，所有 setter 均拒绝写入。显式 `AutomationProperties.Name` 保留用户标签，详细 HelpText 和文本值继续提供完整读数。

数值与文本/状态变化通知之后，客户端应重新查询当前可用模式。只读进度表盘的 SmallChange、LargeChange 为 NaN，遵循 [Microsoft ProgressBar UI Automation 约定](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-supportprogressbarcontroltype)。本控件不接管键盘输入或系统事件。

普通 Demo 入口为“反馈与状态 → HMI 仪表示例”，提供正常、预警、故障、越界、缺测和原生数值输入，宽屏并列、窄屏上下排列。所有输入只修改模拟读数。
