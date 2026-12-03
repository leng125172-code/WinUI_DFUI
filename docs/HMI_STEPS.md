# 工艺流程步骤条

`IndustrialStepIndicator` 是只读、可继承的模板控件。它展示 `Waiting / Running / Completed / Fault` 四种业务状态，复用现有 `IndustrialStatusBadge`、语义主题、字体、页面布局与原生 `ScrollViewer`，不新增 Core 或第三方依赖。当前为未发布的 `2.0.0-preview.82`，API 保持 Unshipped。

```xml
<controls:IndustrialPageLayout>
    <controls:IndustrialStepIndicator ItemsSource="{Binding Steps}" />
</controls:IndustrialPageLayout>
```

```csharp
var steps = new ObservableCollection<IndustrialProcessStep>
{
    new("Load", "Load material", IndustrialStepState.Completed),
    new("Locate", "Locate workpiece", IndustrialStepState.Running),
    new("Process", "Process part"),
    new("Inspect", "Quality check")
};

// Explicit application decision, on the view's UI dispatcher:
steps[1] = steps[1].WithState(IndustrialStepState.Fault);
steps[1] = steps[1].WithState(IndustrialStepState.Running);
```

## 数据与状态

步骤快照不可变，包含 `Id`、`Label`、`State`、`Description`。ID/名称不能全空白，最长分别为 128/512 个 UTF-16 字符，描述最长 1024；描述空值规范为空字符串。`WithState` 保留全部元数据，不修改原对象；同状态返回当前对象。创建快照不需要 UI 线程。

`ItemsSource` 接受 `IReadOnlyList<IndustrialProcessStep>` 或 `IList<IndustrialProcessStep>`，例如数组、List、ObservableCollection；数据必须位于内存，不能在 Count/索引器中进行网络或磁盘 IO。最多 `MaximumStepCount = 128` 项，各 ID 按 ordinal 比较必须唯一。单次流式枚举器、错误类型、空项、重复 ID 或超限会显示本地化错误，清除旧步骤，`IsSourceValid` 为 false，`State` 为 Error；修正源后可恢复。空源为 Empty，正常非空源为 Content。

集合变更在视图所属 UI 线程执行。后台可准备快照数组，再等待已有 `IDfuiDispatcher.EnqueueAsync` 将其赋给控件或 ViewModel。ObservableCollection 不是线程安全的数据采集队列，不要在后台直接改绑定中的集合。普通非通知 List 的原位修改不自动刷新，应替换源或使用通知集合。

状态完全由应用提供：支持异常重试、重置、并行运行和非顺序完成，不根据当前索引推导或改变其他步骤。控件没有选择、推进、确认或设备写入命令；滚动和阅读不执行业务动作。Demo 的推进/异常/重试按钮只演示页面如何替换本地快照。

## 布局与主题

默认横向排列，`StepWidth` 默认 220 DIP（包括连接箭头槽），支持 160..4096 的有限值。四态使用独立符号、本地化文字和状态标记，同时使用 `DfNeutral / DfAttention / DfReady / DfFault`；不只依赖颜色，也没有轮询或逐项动画定时器。

`Orientation=Vertical` 强制纵向；默认 Horizontal 在实际宽度小于 `CompactBreakpoint`（640 DIP）时自动改为纵向。设 `CompactBreakpoint=0` 可保留横向滚动。`EffectiveOrientation` 发布当前方向；横向长流程用原生水平滚动，纵向宽度随容器拉伸，标签与描述完整换行。末项不显示连接箭头，RTL 横向箭头同步反向。样式资源为 `DfStepWidth`、`DfStepCompactBreakpoint`、`DfStepMinimumHeight`。

请提供有限的展示高度，例如 `IndustrialPageLayout` 的内容槽或 Grid 的星号行。控件内部已经有原生滚动；不要额外包一层无限高 ScrollViewer 来代替它的视口。

## 模板、身份和生命周期

可选部件：`PART_Track`（Grid）、`PART_Scroll`（ScrollViewer）、`PART_State`（现有内容状态控件）、`PART_Summary`（摘要）。Track 的行列定义和生成的 `IndustrialStepItem` 由控件管理；额外装饰元素不会被删除，若需独立布局应放在 Track 外。按稳定 ID 复用步骤单元，移动、插删和状态快照替换会更新序号、总数、顺序和连接箭头。

加载后只订阅当前通知集合一次；替换源/卸载解除订阅。卸载或换模板清除生成单元的数据引用，重新加载从最新快照恢复。省略部件安全；重入刷新有界合并并通过带生命周期检查的 UI 队列收敛。单元可独立使用或换模板；未知序号用 Position=0 表示。

## 无障碍和 Demo

每个单元为只读 Text peer，名称包含完整 ID、名称、状态、描述和有效的一基序号/总数；隐藏装饰子树，提供 ItemStatus 与 PositionInSet/SizeOfSet，不提供 Invoke、SelectionItem 或 RangeValue。显式名称保留，HelpText 继续提供完整信息。步骤自身及内嵌状态标记没有 Tab 停靠；原生滚动视口保留键盘滚动能力。

普通 Demo：“反馈与状态 → 工艺流程步骤条”，提供推进、异常、重试、重置和长文案演示，离开页面或切换主题后保留页面的模拟状态。实际高对比度和多 DPI 的完整阶段 A 专项另行记录，不以资源定义代替实测。
