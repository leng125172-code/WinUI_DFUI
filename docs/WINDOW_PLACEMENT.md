# 窗口 Key 与布局恢复（开发候选）

阶段 A / A1.3 的窗口位置部分，版本仍为未发布的 `2.0.0-preview.82`。窗口/页面快捷键与阶段 A 全量桌面矩阵尚未完成。

## 启动与窗口身份

在 WinUI 的 `OnLaunched` 中，先完成原有单实例判断，再等待异步启动入口：

```csharp
if (!await lifecycle.UseSingleInstance())
{
    await lifecycle.DisposeAsync();
    Exit();
    return;
}

await lifecycle.LaunchWindowAsync<MainWindow>(
    onWindowStarted: (window, token) => window.LoadAsync(token));
```

加载和反序列化在后台执行，窗口创建、恢复与激活回到原 WinUI Dispatcher。恢复不依赖尚未加载的默认 `Snapshot`。内置配置已异步加载后，原有主题初始化直接使用该内存快照；自定义配置存储的启动主题接口解耦仍属于阶段 B2。

对于自行创建的窗口，可在创建/激活前 `await lifecycle.WindowManager.LoadPlacementsAsync(token)`，再调用已有 `LaunchWindow(window)`。原同步启动接口继续可用；如果没有预加载布局，它保持原行为，不附加自动位置捕获，也不会用构造函数的默认位置覆盖已有记录。

副窗使用稳定、区分大小写的业务 Key：

```csharp
var board = lifecycle.WindowManager.OpenSecondary<TelemetryWindow>("telemetry");
await lifecycle.WindowManager.SavePlacementsAsync(token);
```

- 同一个 Key、兼容的窗口类型会重新激活现有实例；关闭后再次打开会创建实例并恢复该 Key 的布局。
- 不同 Key 相互独立；已有实例换 Key、Key 被其他类型占用、把主窗当作带 Key 副窗都会明确拒绝。
- 主窗默认 Key 为 `main`，副窗不能占用。Key 为 1–128 字符，不允许前后空白或控制字符，不使用本地化标题或 HWND 充当身份。
- 原无 Key 副窗入口继续支持临时/重复窗口，不自动持久化。调用带 Key 的入口前也应完成布局预加载；未预加载时只管理实例身份，不捕获或覆盖尚未观察到的磁盘布局。
- 已有自定义 `IDfuiWindowManager` 实现可继续编译；新增加载/保存接口的默认实现不做操作，带 Key 默认接口明确返回不支持。`DfuiHostLifecycle` 的原有内置主窗挂接与新异步预加载使用同一个内置管理器。

## 偏好与存储

```csharp
builder.Services.Configure<DfuiWindowPlacementOptions>(options =>
{
    options.PrimaryWindowKey = "main";
    options.SaveDelay = TimeSpan.FromMilliseconds(300);
    options.Enabled = true;
});
```

同时遵守 `DfuiStorageOptions.AutoPersistPreferences`。关闭任一开关后，布局模块不自动加载或写入。配置继续复用 `IDfuiConfigStore` 的原子更新，在 `customSections["Dfui.WindowPlacement"]` 中存放独立的布局版本：

```json
{
  "version": 1,
  "windows": {
    "main": {
      "normalBounds": { "x": 100, "y": 80, "width": 1100, "height": 740 },
      "isMaximized": false
    }
  }
}
```

坐标和大小为物理像素。恢复时检查当前所有显示器工作区，选择最大相交区域或最近区域，缩小超大窗口并将其放回可见范围，保留负坐标显示器。真实显示器集合使用 WinRT 索引接口读取，避免当前运行时的集合投影枚举兼容问题。

正常矩形独立于最大化/最小化状态：最小化不会覆盖还原矩形，最大化记录保留正常尺寸。首次附加已经最大化的窗口时，使用只读原生窗口位置查询取得正常矩形，避免临时还原窗口或保存整屏尺寸；工作区坐标按所在显示器转换，工具窗使用其原有屏幕坐标。参考 [WINDOWPLACEMENT 坐标约定](https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-windowplacement)。首次附加已经最小化、且没有任何历史最大化状态时，采用正常打开意图；无法可靠取得正常矩形时等待窗口恢复后再捕获。

格式损坏的单条记录被忽略；未知布局版本保留原文，使用默认位置并在本次运行停止布局写入。加载 IO 故障可重试，异步主窗启动会记录故障并使用默认布局。它不会因此以默认位置覆盖未加载的旧记录。

## 线程、失败和关闭

移动/缩放事件只在窗口 UI 线程捕获轻量数据。后台写入合并连续事件，并在配置存储自己的串行 `UpdateAsync` 中按 Key 合并，保留其他窗口和业务配置段；写入中的更新仍保留到下一批。

`SavePlacementsAsync` 在窗口 UI 线程调用，等待已接受更新实际提交；调用方取消只取消等待。失败记录日志、保留待写数据，显式保存可重试。关闭主窗时先采集副窗最后位置、关闭副窗，再采集并停止主窗位置监听，最后等待布局写入，然后进入原有宿主停止/释放流程。窗口关闭解除原生监听和 Key。

关闭期限使用 `DfuiHostOptions.ShutdownTimeout`。自定义配置实现应遵守取消；超过期限会请求取消，并给予一个同长度的取消排空期限，随后记录告警并继续关闭。违约的自定义实现可能仍保留自己的任务，但延迟的配置修改回调会先检查取消，不能提交过期位置。框架无法强行终止第三方已经开始且拒绝取消的 IO；释放和并行释放复用同一次受管停止任务。

## 本批验证

- 纯产品逻辑辅助运行器 `31/31`，使用明确标注的存储类型替身，不代替真实文件 IO 或 WinUI 验收。
- Windows 最终解决方案与 PublicAPI：0 警告 / 0 错误；HostingTests `316/316`，包含 18 项新增协调回归、2 项真实配置/注册回归。
- 独立缓存中恢复的真实 NuGet 消费者，Win11 x64 原生 `6/6`：激活前离屏恢复、Key 复用与冲突、最大化/最小化、关闭重开、两个窗口分别保存、首次附加已最大化窗口。正常退出后只读核对最后主窗矩形已提交，测试中保存合并延迟设为 30 秒，正常关闭小于 15 秒。
- 同一组开发包的 Demo，UI Automation 实际移动/缩放设备看板、重复打开、关闭重开、正常关程序后以新进程恢复主窗与副窗、主窗关闭带动副窗关闭，6 项主检查通过，两个进程均正常退出。

首轮消费者因显示器集合投影枚举失败未到激活，原始失败结果保留，未计作通过。注入离屏记录验证的是恢复路径，没有宣称物理拔屏；系统高对比度、多 DPI、多屏工作区差异仍需阶段 A 专项。上述是开发包结果，最终提交的双架构 CI 与同源 CI 包复验须以独立记录为准，尚未发布或转正 API。

## 同源 CI 包桌面复验

产品提交 `65f1ded` 包含本项位置实现和后续快捷键贡献；完整 CI [46908061199](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/46908061199) Windows x64 与原生 ARM64 各 342/342。使用该次 CI 包重新发布独立消费者和隔离实例的 Demo，Win11 x64 原生位置检查 **6/6**，Demo 主检查 **6/6**，均正常退出。最后主窗 `100,80,850,620` 在正常退出后直接从 JSON 配置读取并与预期四个矩形字段核对一致；没有以待写内存值代替实际写盘。

两轮均使用已核对包 SHA512/运行库 SHA256 的同一消费者和 Demo 程序，驱动来源和二进制哈希与快捷键桌面证据一致。补充证据 `evidence-placement-ci65.zip` SHA256：`52dfdb0a91803e8904cc782334935da2083f8be99d9251943ed7dabbda79ed58`；直接读盘和身份核对结果见验收工作目录的 `placement-ci65-verification.json`。这补齐了上述开发包结果的同源 CI 包复验，完整阶段 A 系统主题/DPI/物理多屏专项仍未完成。
