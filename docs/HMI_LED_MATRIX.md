# IO 点位状态矩阵

`IndustrialLedMatrix`、`IndustrialLedCell` 是可继承模板控件，位于现有 Controls 包，不引入图形库或新的 Core 依赖。当前为未发布的 `2.0.0-preview.82` 开发候选，API 保持 Unshipped。

矩阵复用 `IndustrialDataList` 的数据源、选择、内容状态、头尾插槽和单次 `ItemInvoked` 合约，默认模板使用原生 `GridView` / `ItemsWrapGrid`。原有列表仍使用 `ListView` / `ItemsStackPanel`，没有重新实现列表或自建容器池。

```xml
<controls:IndustrialPageLayout>
    <controls:IndustrialLedMatrix
        ItemsSource="{Binding Inputs}"
        SelectedItem="{Binding SelectedInput,Mode=TwoWay}"
        State="Content" />
</controls:IndustrialPageLayout>
```

矩阵需要有限的布局高度，例如上面的页面内容槽或 `Grid` 的 `*` 行。不要放入垂直 `StackPanel` 或外层无限高 `ScrollViewer` 而不设置 `Height` / `MaxHeight`；矩阵内部已经提供原生滚动。`DfLedCellWidth`（148 DIP）和 `DfLedCellHeight`（112 DIP）是默认布局资源，容器另保留 4 DIP 间距。单独嵌入 cell 也应分配有限大小。

## 点位身份和更新线程

```csharp
// On the view's UI thread, using its attached IDfuiDispatcher:
var point = new IndustrialIoPoint("DI-001", "Door closed", IndustrialIoState.Offline, dispatcher);
Inputs.Add(point);

// A background acquisition service can await publication:
await point.UpdateAsync(IndustrialIoState.Normal, "Door closed").ConfigureAwait(false);
```

- `Id` 不可变且不自动裁剪，1..128 个字符，不能全空白。集合中的唯一性由应用负责；重复的显示名称不会合并两个对象。
- `Label` 可变，最长 512 个字符；构造和赋值会规范空值为空字符串。`UpdateAsync` 的 `label: null` 则表示在实际投递时保留最新名称。
- `State` 限定为五种枚举值。一次更新先完成状态与名称的快照，再发出属性通知，不替换当前对象，选择仍指向原点位。
- 有 dispatcher 时，必须是该视图所属且已附着的 UI dispatcher。直接 setter 只允许在其 UI 线程调用；后台使用并等待 `UpdateAsync`。未附着、队列取消、执行失败均对调用方可见。
- 未传 dispatcher 时，此模型只允许构造线程更新。应在 UI 线程创建并维护绑定中的默认模型；它不是可任意跨线程修改的设备状态实体。集合增删同样由应用在 UI 线程执行。
- 控件不采集设备信号、不写设备、不自动调度采集。高频采集可在业务层合并成展示快照，再投递到 UI；模型不提供无界采集缓存或采样保证。

## 五种状态与无障碍

`Normal / Warning / Fault / Offline / Pulse` 分别使用正常、警告、故障、离线、脉冲的本地化文字、独立符号与语义画刷。脉冲使用持续波形符号和双轮廓，**没有每个点位的闪烁计时器**，也不保证捕获硬件窄脉冲；需要锁存的采集逻辑由业务实现。

原生 GridViewItem 保留方向键、选择和激活语义，名称为“ID · 名称 · 状态”。cell 自身为不可编辑、无额外 Tab 停靠的文本 peer，提供状态，并保留显式 `AutomationProperties.Name`。中英文 RESW 共同覆盖默认名称与五种状态，文字较长时截断但完整提示和无障碍名称保留。

## 模板和生命周期

矩阵沿用可选的 `PART_List`（现在接受 `ListViewBase`）和 `PART_State`，模板替换会先解除旧选择绑定再释放旧数据源，避免回写清空应用的选择。省略部件安全。默认 cell 的 PointStates 为 `StateEmpty / StateNormal / StateWarning / StateFault / StateOffline / StatePulse`，CommonStates 为 `Normal / Disabled`。

cell 在加载后监听当前点位，替换 Point 或卸载时立即解除旧订阅；重新加载从当前数据恢复一次订阅，不保留旧行的状态或创建定时器。所有默认画刷来自现有浅色、深色和高对比度主题资源。实际系统高对比度、多 DPI 的完整阶段 A 验收另行记录，不以模板资源存在替代真实桌面证据。

普通 Demo 入口：“反馈与状态 → IO 灯矩阵”。512 个模拟点位支持原生选择、切换选中状态和批量原位更新，页头/工具栏/内容沿用统一页面布局。示例不执行设备 IO。
