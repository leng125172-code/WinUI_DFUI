# 工作区文档与布局契约（A2.5 功能已交付）

工作区模板控件、持久化与 Demo 已完成单测、真实包、双架构 CI、桌面交互、完整进程重启恢复及固定入口交付，证据见验收记录。阶段 A 的全量高对比度、多 DPI 和窗口矩阵仍待执行。版本保持未发布的 `2.0.0-preview.82`，API 为 Unshipped。

## 文档与栏位

`IndustrialWorkspaceDocument` 是运行时文档：稳定的 `Id`、展示用 `Title`、应用提供的 `Content`、永久关闭权限 `CanClose`。ID 使用 Ordinal 比较、最长 128 字符，拒绝空白、首尾空白和控制字符；标题最长 512 字符。工作区最多打开 128 项。

`IndustrialWorkspaceModel` 在所属 UI 调度器上使用。它不创建 Frame、ViewModel 或设备动作，也不负责页面的 DI/导航生命周期。应用自行提供每个文档的独立内容；未来视图层仍沿用原生 TabView 与现有快捷键路由。

```csharp
var workspace = new IndustrialWorkspaceModel();
workspace.Open(new IndustrialWorkspaceDocument("overview", "Overview", overviewView, canClose: false));
workspace.Open(new IndustrialWorkspaceDocument("device-A", "Device A", deviceViewA));
workspace.Open(new IndustrialWorkspaceDocument("device-B", "Device B", deviceViewB), IndustrialWorkspacePane.Secondary);
workspace.SetPinned("device-A", true);
workspace.Move("device-A", IndustrialWorkspacePane.Secondary, index: 0);
```

- 同 ID 再次打开会激活原文档，不替换它的内容、不复制页面。
- 固定不自动改顺序；所有关闭入口必须调用 `Close(id)`。只有 `Document.CanClose && !IsPinned` 时允许关闭；取消固定不能解除永久关闭保护。
- 每栏独立选中，活动栏单独记录。关闭当前项优先选下一个，否则选前一个；关闭非当前项保留选择。
- `Move` 的索引为目标栏移动完成后的索引，`-1` 表示追加；一次移动只发一次变更，保留文档及内容身份、固定状态，选择目标项，并为源栏选择相邻项。
- 移空一栏不会擅自取消分屏。`SetSplit(false)` 明确合并：主栏在前、副栏在后，保留固定与当前活动文档。
- `Documents` 是不可修改的快照视图，`CaptureLayout()` 与后续状态变更脱离。`Changed` 在状态完整提交后同步触发；它不是跨线程 UI 调度服务。

## 只保存布局

`IndustrialWorkspaceLayout` 格式版本为 1，仅保存分屏、活动栏、文档 ID/栏位/顺序/固定与每栏选中 ID。标题、Content、页面、ViewModel、登录凭据、导航服务均不序列化。

`TryRestoreLayout(layout, availableDocuments)` 由应用提供有限文档注册表，原子恢复全部布局：未知 ID 跳过，未列出的文档不会自动打开；失效选中项回落到该栏第一项，非分屏布局中的副栏项归入主栏。重复 ID、无效栏位、超限或未知格式返回 false，当前工作区不变。永久关闭权限来自当前运行时文档，不能由保存的布局提升权限。

## 窗口拥有保存器

`IndustrialWorkspaceLayoutStore` 复用 `IDfuiConfigStore` 的原子更新，每个工作区保存为独立 section `Dfui.Workspace.<workspaceKey>`。不要在控件或页面卸载时销毁仍由窗口使用的保存器。

1. 窗口创建保存器，调用并等待 `LoadAsync()`；读取成功前禁止排队写默认布局。
2. 使用应用注册表恢复模型。仅在成功恢复后订阅 `Changed`，用 `QueueSave(workspace.CaptureLayout())` 接收后续变更。
3. 关窗前等待 `FlushAsync()`。若失败，可保持窗口开启并重试；错误不会伪装成功，后台失败可从 `LastSaveError` 查看。
4. 最后取消模型订阅并 `await store.DisposeAsync()`。默认关闭期限 5 秒，构造参数可设为大于 0 且不超过 1 分钟；超时抛 `TimeoutException` 并取消尚在运行的操作。

所有配置加载、调用自定义存储及序列化/写入均在后台执行，库内 await 使用 `ConfigureAwait(false)`。保存器不引用模型、视图或窗口；快速变更合并为最新脱离快照，写入中收到的新快照不会被旧批次清除。取消 Load/Flush 的等待不会丢弃已接受状态；载入临时失败可以重试，重复 Load 返回最近成功载入或保存的快照。

读取存储时要求明确且唯一的 `version: 1`，重复属性、缺失标记、未知版本或损坏数据抛 `InvalidDataException`，保留原 section。每次写入还会重新检查当前 section，避免覆盖其他写入者引入的新格式。

关闭取消异步通知自定义存储，取消回调抛错或阻塞不会延长关闭等待；迟到返回的加载、调用迟到 mutation 的存储会被令牌检查拒绝。应用提供的存储仍应遵守取消令牌：库不能替不合作的存储撤回它已经执行的外部 IO，也不能强行终止其线程。

## 模板控件接入

`IndustrialWorkspaceTabs : Control` 可继承、可换模板。绑定 `Model`；内容为普通数据对象时提供 `DocumentTemplate`，内容为独立 UIElement 时可以直接展示。重复的 UIElement 实例会进入 Error 状态，纠正模型后可恢复；共享数据可以通过模板生成各自的视图。

```xml
<c:IndustrialWorkspaceTabs Model="{x:Bind Workspace}"
                           DocumentTemplate="{StaticResource DocumentTemplate}"
                           MinimumPaneHeight="240"
                           CompactBreakpoint="760" />
```

置于 `IndustrialPageLayout` 的 body 或有限高度的 Grid 星号行，避免页面级 ScrollViewer/StackPanel 无限测量。默认每栏独立的原生 TabView，保留原生选择、关闭按钮、标签溢出及自动化语义；固定、移栏、关闭和合并按钮使用同一模型规则。Ctrl+Tab、Ctrl+Shift+Tab、Ctrl+F4 复用 `NativeTabNavigation`，按焦点所属栏路由。

跨栏时先清旧内容，再创建目标栏的原生 TabViewItem，避免重用原生容器的旧栏位归属。稳定 ID 和应用内容实例保留；若使用 DataTemplate，新视觉由相同内容模型重新生成。固定不改变当前顺序，合并仍按主栏/副栏顺序保留活动文档。

当宽度低于 `CompactBreakpoint` 时，两栏上下排列。`MinimumPaneHeight` 默认 240 DIP、有效范围 160–4096；空间不足时工作区自己的有限滚动视口保留该高度，避免工具栏和标签条挤掉文档正文。文档中的长内容仍由各自的 ScrollViewer/ListView 滚动。

模板替换与卸载会清空旧容器 Content/DataContext、解除原生事件/关闭命令/快捷键及模型和视口订阅。嵌套模板应用先完成整批拆卸再渲染当前模板；卸载不会 Dispose 应用拥有的文档内容。应用负责其页面、ViewModel 和导航服务的最终生命周期。

Demo 入口为“反馈与状态 → 多标签与双栏工作区”。Demo 使用同一窗口宿主的保存协调器，`IHostedService.StopAsync` 排空已同步捕获的布局，再由 DI 异步释放。停止期间不再接受新的布局；不会在 `async void Closed` 内启动不受等待的保存。文档笔记在会话内保留，不写进布局。

相同选中 ID 的延迟原生 SelectionChanged 回报不会再次激活该栏；真实焦点进入仍更新活动栏。因此启动恢复两栏选择不会被原生事件顺序覆盖，正常关闭后仍保留完整布局（包含活动栏）。

## 后续阶段门禁

产品 `6983280` 的真实 NuGet/包来源证明、x64/原生 ARM64 CI、进程重启恢复与桌面入口更新已通过；阶段 A 全量高对比度、多 DPI 和窗口矩阵仍需后续统一验收，阶段 B 与 GA 尚未完成。详见 [`COMMERCIAL_WORKSPACE_ACCEPTANCE.md`](COMMERCIAL_WORKSPACE_ACCEPTANCE.md)。
