# 窗口与页面快捷键（开发候选）

阶段 A / A1.3 的快捷键候选实现，尚未发布。窗口布局部分见 `WINDOW_PLACEMENT.md`。真实键盘、NuGet 消费者与 Demo 桌面门禁仍须完成，不能据此认定 A1.3 或阶段 A 已验收。

## 注册与释放

`AddWinUiDfui()` 幂等注册 `IDfuiShortcutService`；`AddDfuiControls()` 在每个受管窗口的原始根布局绑定输入，使用同窗口的弹窗上下文身份。不同窗口可以使用相同组合键；同一窗口内，窗口范围和活动页面范围的重复组合键明确拒绝。

```csharp
// 在页面 Loaded 中，每次重新进入都创建新的范围。
pageScope = DfuiShortcuts.CreatePageScope(this);
pageScope.Register(
    new(VirtualKey.F9, VirtualKeyModifiers.Control),
    token => viewModel.RefreshAsync(token),
    () => viewModel.CanRefresh);
```

页面 `Unloaded` 自动注销该范围，也可在导航离开时显式 `Dispose()`。缓存页面返回后创建新范围。单条注册返回的令牌可独立释放，立即释放手势；原范围先原子撤销全部注册，再在锁外发出取消，避免消费者的取消回调阻塞其他手势注销。

窗口范围可通过 `DfuiShortcuts.FindWindowContext(element)` 获取上下文后 `CreateScope()`。业务主动触发 `InvokeAsync(gesture, token)` 时，命令和执行资格都在所属 Dispatcher 运行；排队时绑定注册身份，页面切换不会把旧调用重定向到新页面的同键命令。页面和窗口的打开、加载及导航仍遵守原 WinUI 生命周期。

Core 范围支持跨线程注销。页面辅助范围先清理 Core 注册，再把原生事件解绑投递到拥有的 UI Dispatcher。窗口拆卸解除根 `KeyDown` 和所有范围，清除业务委托。异步工作应遵守收到的取消令牌。

## 输入规则

输入入口使用普通根 `KeyDown`，只处理原生控件未消费的按键。TabView 内保留 Ctrl+Tab、Ctrl+Shift+Tab 及 Ctrl+F4 等文档组组合键，复用基线 `NativeTabNavigation`。按住按键产生的重复 KeyDown 不重复启动窗口命令。

默认在文本编辑器中暂停窗口命令；可通过 `DfuiShortcutOptions.AllowInTextInput` 显式允许应用组合键。原生复制、剪切、粘贴、撤消、选择、方向编辑及 AltGr 输入仍保留。支持功能键及 Ctrl/Alt 组合，拒绝纯文字、修饰键自身及已知操作系统保留组合。它是应用窗口内的输入服务。

框架弹窗队列进入实际 presenter 时暂停同窗口命令，直到原生关闭完成；排队、取消与失败保持同一 FIFO 语义。业务自行显示模态内容时，可以用 `using var lease = window.Suppress()` 包围其完整呈现任务。嵌套暂停令牌独立、可重复释放。

`CanExecute` 求值前即预占注册，避免谓词重入自身。一个异步命令运行期间再次触发返回 `Busy`；谓词或执行异常被记录并返回 `Failed`，不会变为输入事件的未处理异步异常。调用方令牌取消遵循 .NET 任务取消；范围注销取消活动命令。

宿主开始关闭时先调用 `Stop()`，暂停新调用并取消已有范围，然后进入布局排空、签出及宿主停止流程。晚到页面获得不保存委托的停用范围，避免关闭期间重新持有 ViewModel。窗口与宿主隔离，停止不影响另一个宿主。

## 当前验证范围

- 同源协调逻辑辅助运行器 **24/24**；使用明确标注的 Windows 枚举/Dispatcher 替身，不代替原生键盘。
- Windows 最终解决方案和 PublicAPI **0 警告 / 0 错误**，HostingTests **342/342**（24 项快捷键逻辑、2 项弹窗暂停联动为本批新增）。
- 覆盖范围冲突与重建、执行资格、谓词重入、异步忙碌、调用/范围取消、排队后换页、原子注销、停机及委托回收。弹窗测试覆盖取消至实际呈现关闭期间的暂停，以及呈现失败后的恢复。
- 首轮测试编译中 WinRT/WinUI 的 Dispatcher 同名引用已修正为明确别名；原失败日志保留。

- 产品提交 `65f1ded` 的完整 CI [46908061199](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/46908061199) 全绿：Windows x64 与原生 ARM64 各 **342/342**，实际 TRX 无失败、无跳过。
- 同一次 CI 产出的真实 NuGet 包在 Win11 x64 通过六组实际键盘检查：窗口执行资格、编辑器保护/显式允许、缓存页面切换、原有 TabView 快捷键、框架模态暂停至关闭、多窗口隔离与释放。
- 现有 Demo 交互页通过 Ctrl+F8 打开原有危险确认框；真实输入、编辑器保护、离开/返回与正常关闭均已验收。新增说明使用中英文 RESW，没有新增控件或独立页面。

详见 [`COMMERCIAL_SHORTCUTS_ACCEPTANCE.md`](COMMERCIAL_SHORTCUTS_ACCEPTANCE.md)。本次桌面为 100% 缩放、高对比度关闭；阶段 A 的完整系统主题和 DPI 矩阵仍待完成。Demo/消费者集成提交 `7ee7101` 已另行通过完整 CI [46914058079](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/46914058079)，x64 与原生 ARM64 实际 TRX 各 342/342、0 失败/0 跳过。PublicAPI 仍保留在 Unshipped。
