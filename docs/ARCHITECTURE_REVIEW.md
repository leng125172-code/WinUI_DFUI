# WinUI.DFUI 1.2.0 架构评审与整改清单

> 评审范围：`src/WinUI.DFUI`（Hosting / Storage / Controls / Themes / 打包）、`src/WinUI.DFUI.Demo`、`tests/`、`tools/Verify-Demo.ps1`
> 评审时间：2026-11-30
> 结论：**Demo 能跑、验收能过，但"框架"层面还不够格**。主要问题集中在三处：
> 1. 线程模型不清晰：SQLite "async" 调用其实会在 UI 线程上同步执行，事件也会跨线程触发；
> 2. 控件全部是 `UserControl` 加 code-behind 刷画刷，消费方既不能改模板，也无法绑定；
> 3. 能力被强绑定（SQLite、字体、Demo 文案、默认放行的鉴权都在核心包里），而且注册不幂等。
>
> 优先级说明：**P0 = 会出 Bug / 数据丢失 / 安全问题，必须修**；**P1 = 框架质量问题，正式发 1.x 之前要修**；**P2 = 体验与工程化改进**。

---

## 目录

- [P0 必须修复](#p0-必须修复)
- [P1 框架设计问题](#p1-框架设计问题)
- [P2 工程化与体验](#p2-工程化与体验)
- [建议的目标架构](#建议的目标架构)
- [推荐整改顺序](#推荐整改顺序)

---

## P0 必须修复

### P0-1 SQLite 的 "async" API 会阻塞 UI 线程

**位置**：[DfuiSqliteStore.cs](file:///home/user/GitRepos/WinUI_DFUI/src/WinUI.DFUI/Storage/DfuiSqliteStore.cs)

**问题**
- `Microsoft.Data.Sqlite` 的 `OpenAsync` / `ExecuteNonQueryAsync` / `ReaderAsync` **内部都是同步实现**（官方文档有说明），并不会真正让出线程。
- 库内所有 `await` 都没有加 `ConfigureAwait(false)`。从 `SettingsPage` 按钮（UI 线程）调用 `RunWriteBenchmarkAsync`、`GetStatsAsync`、`QueryRecentAuditAsync`、`FlushAsync` 时，后续工作都在 **UI 线程**上执行。
- `RunWriteBenchmarkAsync` 里有 5,000 次同步 `ExecuteNonQuery()` 循环，这段时间 UI 卡死（只是 8 ms 所以没被注意到；数据量一大或磁盘一慢就会明显卡顿）。

**修复**
```csharp
// 所有公开的读写 API 统一切到线程池，并全部 ConfigureAwait(false)
public Task<DfuiSqliteStats> GetStatsAsync(CancellationToken ct = default) =>
    Task.Run(() => GetStatsCoreAsync(ct), ct);
```
- 库项目开启 `CA2007`（ConfigureAwait）分析器，并设为 error。
- 写入只允许走 Channel + Writer 后台服务；读取用 `Task.Run` 包一层。

---

### P0-2 事件跨线程触发，会导致 UI 访问崩溃

**位置**：[IDfuiAuthService.cs](file:///home/user/GitRepos/WinUI_DFUI/src/WinUI.DFUI/Hosting/IDfuiAuthService.cs)、[Access.cs](file:///home/user/GitRepos/WinUI_DFUI/src/WinUI.DFUI/Controls/Access.cs)、[IDfuiConfigStore.cs](file:///home/user/GitRepos/WinUI_DFUI/src/WinUI.DFUI/Storage/IDfuiConfigStore.cs)

**问题**
- `DfuiAuthService.SignInAsync` 在 `await authenticator.AuthenticateAsync(...)` 之后直接触发 `SessionChanged`。如果用户自定义的 Authenticator 里调用了 HTTP / 数据库并 `ConfigureAwait(false)`，事件就会在**线程池线程**上触发，接着 `Access.RefreshAll()` 去改 `IsEnabled` / `Opacity`，结果抛出 `RPC_E_WRONG_THREAD`（COMException）。
- `IDfuiConfigStore.SettingsChanged`、`LineTelemetryService.HeartbeatUpdated` 也存在同类问题。

**修复**
- 框架约定：**所有"面向 UI"的服务事件都通过 `IDfuiDispatcher` 回到 UI 线程再触发**，或者在接口注释里明确写出"可能在任意线程触发"，并在 `Access` 内部自行 `DispatcherQueue.TryEnqueue`。
- 推荐方案：`DfuiAuthService` 注入 `IDfuiDispatcher`，在 `RaiseSessionChanged()` 内统一调度。

---

### P0-3 审计日志会被静默丢弃

**位置**：[DfuiSqliteStore.cs](file:///home/user/GitRepos/WinUI_DFUI/src/WinUI.DFUI/Storage/DfuiSqliteStore.cs) 构造函数、`DfuiSqliteWriterService`

**问题**
1. Channel 配置为 `BoundedChannelFullMode.DropOldest`。遥测数据允许丢，**审计日志绝对不能丢**（工业 / GMP / 21 CFR Part 11 合规场景）。
2. 在 `DropOldest` 模式下 `TryWrite` **永远返回 `true`**，所以 `EnqueueAudit` 的返回值毫无意义，调用方根本不知道数据被丢了。
3. `CommitBatchAsync` 失败后只打一条日志，**整批数据直接丢弃**，没有重试，也没有死信。
4. 关闭流程中 `CompleteQueue()` 之后再调用 `EnqueueAudit`（例如关窗时触发 SignOut），写入会静默失败。

**修复**
- 拆成两条队列：
  - `telemetry`：`DropOldest`，并对外暴露 `DroppedCount` 指标；
  - `audit`：`Wait` 模式（或无界队列），写入失败时抛异常或返回 `false` 并记录日志。
- 批量提交失败时做指数退避重试（3 次）；仍然失败就写到 `dfui-deadletter.jsonl`，下次启动时回放。
- 关闭顺序改为：先停止接收 UI 事件 → 写入最后的审计 → 再 Complete 队列 → 最后 Drain。

---

### P0-4 `AddWinUiDfui()` / `AddDfuiStartupTask<T>()` 重复调用会出错

**位置**：[DfuiHostExtensions.cs](file:///home/user/GitRepos/WinUI_DFUI/src/WinUI.DFUI/Hosting/DfuiHostExtensions.cs)

**问题**
- `AddWinUiDfui()` 里有 `AddSingleton<IDfuiSqliteMigration, CoreDfuiSqliteMigration>()` 和 `AddHostedService<DfuiSqliteWriterService>()`，它们**不是 Try 版本**。调用两次（例如插件模块各自调用一次）会导致：
  - 迁移 v1 被执行两次。`InitializeAsync` 循环里的 `applied` 集合在循环内不更新，第二次 `INSERT _dfui_migrations` 违反主键约束，**启动崩溃**；
  - 出现两个 Writer 同时读取一个 `SingleReader = true` 的 Channel，违反 Channel 的契约。
- `AddDfuiStartupTask<T>()` 用的是 `TryAddSingleton<T>` + `AddSingleton<IDfuiStartupTask>`，调用两次后**同一个任务会执行两次**。

**修复**
```csharp
// 幂等标记
if (services.Any(d => d.ServiceType == typeof(DfuiMarker))) return services;
services.AddSingleton<DfuiMarker>();
services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiSqliteMigration, CoreDfuiSqliteMigration>());
services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, DfuiSqliteWriterService>());
```
- 迁移执行器在启动时校验 **Version 唯一**，发现重复就抛出带明确信息的异常；执行成功后执行 `applied.Add(version)`。

---

### P0-5 默认鉴权器"任何账号密码都能登录"

**位置**：`DefaultDfuiAuthenticator`（[IDfuiAuthService.cs](file:///home/user/GitRepos/WinUI_DFUI/src/WinUI.DFUI/Hosting/IDfuiAuthService.cs)）、`IndustrialLoginView.ExecuteAuthAsync`

**问题**
- 消费方忘记调用 `AddDfuiAuthenticator<T>()` 时，**任意非空账号密码都会以 Operator 身份登录成功**，扫码模式也是直接成功。这是不安全的默认值（Secure by default 原则被违反）。
- `IndustrialLoginView` 在 `_authService == null` 时同样**直接放行**。
- 库里还硬编码了 Demo 信息：`DemoVerificationCodeHint = "演示动态验证码：202688"`。
- 没有失败次数限制和锁定，没有空闲自动锁屏，会话也没有过期时间（工业终端基本都要求这些）。

**修复**
- 默认鉴权器改为**一律拒绝**，并打 Warning 日志："未注册 IDfuiAuthenticator"。
- `IndustrialLoginView` 未绑定服务时显示配置错误，不要模拟成功。
- `DemoVerificationCodeHint` 默认值改为 `null`，Demo 自己设置。
- 新增 `DfuiAuthOptions`：`MaxFailedAttempts`、`LockoutDuration`、`IdleLockTimeout`、`SessionLifetime`。

---

### P0-6 SignOut 审计记录丢失操作人

**位置**：[DfuiStorageStartupTask.cs](file:///home/user/GitRepos/WinUI_DFUI/src/WinUI.DFUI/Storage/DfuiStorageStartupTask.cs)

**问题**：`SignOut()` 先把 `_session` 置空，再触发 `SessionChanged(null)`，所以审计里写的是 `"anonymous" SignOut`，**不知道是谁登出的**。

**修复**：把事件参数改成 `DfuiSessionChangedEventArgs(DfuiUserSession? Previous, DfuiUserSession? Current, DfuiSessionChangeReason Reason)`。

---

### P0-7 启动时主题闪烁、重复写盘

**位置**：`DfuiStorageStartupTask`、`DfuiHostLifecycle.LaunchWindow`

**问题**
- 持久化的主题要等到 **窗口激活 → Host 启动 → StartupRunner 执行**之后才恢复。用户上次选了深色，启动时会**先闪一下浅色再变深色**。
- `SetTheme` 触发 `ThemeChanged` → 又把同一个值写回 JSON（启动时多一次无意义的磁盘写入）。
- `IsNavigationRailPinned` 字段定义了，但**从来没有被读写**（死字段）。

**修复**
- 在 `InitializeResources()` 阶段（窗口创建前）**同步读取** JSON 配置（文件很小，同步读完全没问题），把主题和主题色直接写进 `DfuiHostOptions`，再交给 ThemeService 初始化。
- `PersistSafeAsync` 先比较新旧值，相同就不写；连续变更做 300 ms debounce 合并写入。
- 要么把 Rail 固定状态接上持久化，要么删掉这个字段。

---

### P0-8 没有单实例保护，多开会争用同一个库

**问题**：同一台工控机开两个实例时，两个进程会同时写 `dfui-config.json`（后写覆盖先写），同时对 `dfui-local.db` 做 checkpoint。WAL 本身支持多进程，但 `File.Move` 覆盖配置会丢失数据。

**修复**：`DfuiHostLifecycle` 提供 `UseSingleInstance(key)`，基于 `Microsoft.Windows.AppLifecycle.AppInstance.FindOrRegisterForKey` 实现，把第二个实例的激活参数重定向给主实例，然后退出。

---

### P0-9 没有全局异常兜底和落盘日志

**问题**
- 没有挂 `Application.UnhandledException`、`TaskScheduler.UnobservedTaskException`、`AppDomain.CurrentDomain.UnhandledException`。
- WinExe 下 `Host.CreateApplicationBuilder` 默认的 Console / Debug 日志**在现场根本看不到**。工控现场一旦崩溃，**没有任何日志可查**。
- 代码里有大量 `async void` 事件处理和 `catch { }`（例如 `SettingsPage.RefreshStorageStatsAsync`）吞掉异常。

**修复**
- `DfuiHostLifecycle` 构造时自动挂上述三个异常钩子，统一记录日志，并可选弹出致命错误页。
- 内置一个滚动文件日志 Provider（或者文档里推荐 Serilog.Sinks.File），日志写到 `DataDirectory/logs/`。
- 禁止空 `catch {}`，至少记一条日志。

---

## P1 框架设计问题

### P1-1 控件全是 `sealed UserControl` + code-behind 刷画刷（最大的结构性问题）

**位置**：`src/WinUI.DFUI/Controls/*.xaml.cs` 全部控件

**问题**
- 全部是 `sealed partial class X : UserControl`，消费方**不能重写模板，不能写 Style，不能继承**。
- 颜色通过 `DfuiThemeResources.GetBrush(this, "DfXxx")` 在 `Refresh()` / `ActualThemeChanged` 中**手动赋值**。这正是之前一连串"深色主题某处不变色"Bug 的根源（TitleBar 图标、导航高亮、Rail 按钮 hover……），每加一个控件就要再踩一遍坑。
- `ActionContent`、`ExpandedContent`、`Brand`、`Items`、`Footer`、`MainContent` 都是 **CLR 属性**而不是 DependencyProperty，**不能在 XAML 中 Binding**。
- `HeaderIcon` 是字符串 Glyph，而不是 `IconElement` / `IconSource`，没法用图片或 PathIcon。
- `FeatureCarousel` 用 `SetItems()` 方法，而不是 `ItemsSource` DP，无法和 MVVM 配合。
- 每次 DP 变更都重写全部文本，并且重新创建 `Rectangle` / `FontIconSource`（`RenderSegments`、`UpdateNavigation`）。

**修复（WinUI 官方推荐写法）**
- 改为 **Templated Control**：`public class IndustrialSettingsCard : ButtonBase`（或 `ContentControl`）+ `Themes/Generic.xaml` 中的 `DefaultStyleKey` + `ControlTemplate`。
- 颜色全部写在模板中，用 `{ThemeResource DfXxx}`；状态用 `VisualStateManager`（`PointerOver` / `Pressed` / `Disabled` / `Ready` / `Fault`）。**code-behind 里不再出现任何画刷赋值**。
- 内容属性统一使用 DP，并标 `[ContentProperty(Name = nameof(Content))]`。
- `DfuiThemeResources.GetBrush` 只作为逃生通道保留，不再被内部控件使用。

### P1-2 SettingsCard/Expander 自己造轮子，且不支持键盘和无障碍

**问题**
- `IndustrialSettingsCard` 在 `PointerReleased` 中触发 `Click`：**键盘 Enter/Space 无法触发**，Tab 也聚焦不到，UIA 中没有 Invoke Pattern。按下后把指针移出卡片再松开，依然会触发 Click。
- 用户最初提到的"官方 Card 组件"，其实是 **CommunityToolkit.WinUI.Controls.SettingsControls**（`SettingsCard` / `SettingsExpander`），WinUI 3 Gallery 用的就是它。

**修复（二选一）**
- 方案 A（推荐）：依赖 `CommunityToolkit.WinUI.Controls.SettingsControls`，只在 `Industrial.xaml` 里提供 `DfSettingsCardStyle` 来覆盖样式（直角、炭黑、信号黄等）。代码量最少，键盘和无障碍免费获得。
- 方案 B：自研时继承 `ButtonBase`，重写 `OnCreateAutomationPeer`。

### P1-3 主题服务设计问题

**位置**：[IDfuiThemeService.cs](file:///home/user/GitRepos/WinUI_DFUI/src/WinUI.DFUI/Hosting/IDfuiThemeService.cs)

1. **主题色只影响 DFUI 自己的画刷**：`ToggleSwitch`、`CheckBox`、`ProgressBar`、`Slider`、`ComboBox` 的选中态等原生控件仍然使用 Windows 系统强调色（`SystemAccentColor` / `AccentFillColorDefaultBrush`），**切换主题色后整个界面颜色不一致**。
   → 同时覆盖 `SystemAccentColor`、`SystemAccentColorLight1~3`、`SystemAccentColorDark1~3`（在 App 级 ThemeDictionaries 中替换，需要配合 `RequestedTheme` 抖动刷新，或者重建 `XamlControlsResources`）。
2. `RegisterElement` 给每个 DI 页面**显式设置 `RequestedTheme`**。页面本来就从 Window 根节点继承主题，再显式设置一次只会导致"单个页面想用独立主题"的需求无法实现，而且每个页面都要被弱引用跟踪。
   → 页面默认不设置，只在 Window.Content 上设置；`RegisterElement` 改为可选。
3. 只能有一个 `_industrialDictionary`，多 Window 场景下主题色修改依赖共享画刷，这一点没问题；但标题栏颜色是硬编码的 RGB，没有走资源。
4. `SetTheme` / `SetAccentColor` 没有校验调用线程。

### P1-4 导航与 MVVM 缺位，Demo 的 MainWindow 承担了框架职责

**位置**：[MainWindow.xaml.cs](file:///home/user/GitRepos/WinUI_DFUI/src/WinUI.DFUI.Demo/MainWindow.xaml.cs)（414 行）

**问题**
- 页面切换靠 `Visibility` 切换多个 ScrollViewer，除 Settings 之外的"页面"都不是 Page，没有导航栈、返回逻辑和页面生命周期（`OnNavigatedTo/From`）。
- Rail 选中态 `SetNavigation(...)` 写在 Demo 里，消费方要**全部重写一遍**。
- `AddDfuiPage<TPage, TViewModel>()` 把 ViewModel 注册进了 DI，但**从来没有把 VM 赋给 `DataContext`**，这个 API 名不副实。
- `SettingsPage` 注册为 Singleton，在 `Unloaded` 里取消订阅事件，`Loaded` 时却**不会重新订阅**：页面被移出可视树再挂回来后，心跳和会话显示就不再更新（潜伏 Bug）。

**修复**
- 新增 `IDfuiNavigationService`：基于 `Frame`，`NavigateAsync(key, parameter)`、`GoBack()`、`CanGoBack`、`Navigated` 事件；页面通过 `IDfuiNavigationAware` 接收 `OnNavigatedTo(parameter)`。
- `IndustrialNavigationRail` 提供 `MenuItems` / `FooterItems` / `SelectedItem` / `ItemInvoked`，自动和导航服务同步选中态。
- `PageFactory.CreatePage` 在注册了 VM 时自动赋值 `page.DataContext = vm`（并支持 `IDfuiViewModel` 的激活/失活）。
- 推荐依赖 `CommunityToolkit.Mvvm`。
- 页面订阅改为在 `Loaded` 中订阅、`Unloaded` 中取消，或者使用 WeakEvent。

### P1-5 `Access` 是静态全局状态

**位置**：[Access.cs](file:///home/user/GitRepos/WinUI_DFUI/src/WinUI.DFUI/Controls/Access.cs)

**问题**
- 静态的 `_authService` 和静态 `Tracked` 列表：没法写单元测试，也不支持多 Host。
- 直接覆盖元素的 `IsEnabled` / `Opacity` / `IsHitTestVisible`，会和开发者自己的绑定**互相覆盖**（例如按钮本身因"未连接设备"而禁用，登录 Engineer 后被 Access 强行启用）。
- 只监听 `SessionChanged`，不监听 `LockStateChanged`（锁屏期间权限并没有收回）。
- 角色是固定的 4 级枚举，不支持细粒度权限（例如 `Recipe.Edit`、`Alarm.Ack`）。

**修复**
- 内部维护一个"Access 计算出的禁用标志"，与原始 `IsEnabled` 做 **AND 合并**，不要覆盖原值。
- 引入权限字符串或 Claims：`Access.RequiredPermission="Recipe.Edit"`，角色和权限的映射由 `IDfuiAuthorizationPolicy` 提供。
- 锁屏时把所有受控元素视为未授权。

### P1-6 配置存储的设计问题

**位置**：[IDfuiConfigStore.cs](file:///home/user/GitRepos/WinUI_DFUI/src/WinUI.DFUI/Storage/IDfuiConfigStore.cs)

1. **原子性不完整**：先 `File.Copy(file → .bak)` 再 `File.Move(tmp → file)`，两步之间断电会出现"bak 是新的、主文件是旧的"等组合。Windows 上应使用 **`File.Replace(tmp, file, bak)`**（对应 `ReplaceFileW`，原子替换并自动生成备份）。
2. `Current` 直接暴露**可变对象**，`GetSection` 不加锁读取 `CustomSections`，和 `UpdateAsync` 存在数据竞争。
   → `Current` 返回不可变快照（record + `with`），所有修改只能通过 `UpdateAsync`。
3. 反序列化后 `CustomSections` 会被 System.Text.Json 重建为**默认（区分大小写）比较器**的 Dictionary，构造函数里设置的 `OrdinalIgnoreCase` 失效，读写时大小写行为不一致。
4. **没有配置版本号和迁移机制**：以后字段改名或改类型，旧配置会被静默丢弃。
   → 增加 `"schemaVersion": 1` 和 `IDfuiConfigMigration`。
5. 两套配置体系并存：`appsettings.json`（IConfiguration）与 `dfui-config.json`（自研）互不相通，消费方的自定义节也无法 `IOptions<T>` 注入。
   → 推荐把 `dfui-config.json` 作为 **IConfiguration 的最后一个 Source** 加载（用户偏好覆盖默认值），并提供 `IDfuiWritableOptions<T>`（`Value` + `UpdateAsync(Action<T>)`），这是业内常见的 WritableOptions 模式。
6. `LastSignedInAccount` 明文存储，属于个人信息，应可通过配置关闭。

### P1-7 SQLite 存储的设计问题

1. **每次打开连接都执行 7 条 PRAGMA**。连接池中的物理连接是复用的，但 PRAGMA 每次都会重新执行，相当于每个查询多 7 次往返。
   → `cache_size` / `mmap_size` / `busy_timeout` 只需要对每个物理连接执行一次（可以用连接字符串 `Default Timeout` 或者自行缓存长连接）；`journal_mode=WAL` 是持久化的，只需要初始化时设置一次。
2. **没有数据保留策略**：遥测 1 行/秒/指标，一年几千万行，库会无限增长。
   → 增加 `TelemetryRetention`（例如 30 天），后台每小时按时间删除 + `PRAGMA incremental_vacuum`；或者按天分表或分库。
3. `AUTOINCREMENT` 会带来额外的 `sqlite_sequence` 写入，日志表用 `INTEGER PRIMARY KEY` 就够了。
4. **压测 API `RunWriteBenchmarkAsync` 放在生产接口里**，并且会在**生产库**中建表、删表。
   → 移到 `WinUI.DFUI.Diagnostics` 或 Demo / 测试项目中。
5. 表结构写死成 `station_code / metric_name / metric_value`，不适合多值、字符串或数组类型的工业数据。
   → 通用层只提供 `IDfuiSqliteStore` 连接与批量写入的基础设施（`EnqueueAsync<T>(IDfuiBatchWriter<T>)`），遥测和审计作为可选模块。
6. 审计表可以被任意 SQL 修改，没有防篡改设计。合规场景下应提供可选的 **Hash 链**（每行存 `prev_hash` + `row_hash`）和只追加的触发器（`BEFORE UPDATE/DELETE → RAISE(ABORT)`）。
7. 没有加密选项（如果要加密，可以使用 SQLCipher 版的 `SQLitePCLRaw.bundle_e_sqlcipher`）。

### P1-8 存储目录与应用标识耦合

**问题**：数据目录默认取自 `DfuiHostOptions.ApplicationName`，而这个字段在 Demo 中是 UI 标题"工序台 · 装配线 A"，结果会在 `%LocalAppData%` 下生成中文 + 特殊字符的目录。1.2.0 中加了 `ApplicationFolderName` 作为临时补丁。

**修复**：`DfuiHostOptions` 拆成 `AppId`（稳定、ASCII，用于目录、单实例 Key、日志名）和 `DisplayName`（UI 显示）两个字段。MSIX 打包场景下改用 `ApplicationData.Current.LocalFolder`。

### P1-9 启动任务运行器

**位置**：[IDfuiStartupTask.cs](file:///home/user/GitRepos/WinUI_DFUI/src/WinUI.DFUI/Hosting/IDfuiStartupTask.cs)

- 任务在**调用方线程**（UI 线程）上执行。消费方在任务里写同步 IO 就会卡住启动动画。
  → Runner 内部 `await Task.Run(() => task.ExecuteAsync(...))`，进度经 Dispatcher 回到 UI 线程（这部分已经有了）。
- 进度条按任务数量平均分配，一个 10 ms 的任务和一个 10 s 的任务各占一半。→ 增加 `double Weight => 1`。
- 不支持并行任务和依赖关系（`DependsOn`）。可以先不做，但接口要预留。

### P1-10 宿主生命周期

**位置**：[DfuiHostLifecycle.cs](file:///home/user/GitRepos/WinUI_DFUI/src/WinUI.DFUI/Hosting/DfuiHostLifecycle.cs)

- 只支持一个主窗口（`_window`），多窗口工位（主屏 + 副屏看板）无法管理。→ `IDfuiWindowManager`。
- 关闭流程依赖 `async void OnWindowClosing` + `Cancel` + 再次 `Close()`，如果 `StopAsync` 期间用户再点一次关闭，事件会重入（目前靠 `_closing.IsCancellationRequested` 挡住，但 `_closing` 在 finally 中被 Dispose 之后，再访问 `.Token` 会抛异常）。
- `InitializeResources` 在 `LaunchWindow` 中被调用了 2~3 次（虽然幂等，但说明职责边界模糊）。

---

## P2 工程化与体验

### P2-1 包拆分（当前 nupkg 11.6 MB）

| 包 | 内容 | 依赖 |
| :--- | :--- | :--- |
| `WinUI.DFUI.Core` | Hosting、Theme、Dispatcher、Navigation、Auth 抽象 | WindowsAppSDK、Extensions.Hosting |
| `WinUI.DFUI.Controls` | 控件 + `Generic.xaml` + `Industrial.xaml` | Core |
| `WinUI.DFUI.Storage.Sqlite` | 配置存储 + SQLite | Core、Microsoft.Data.Sqlite |
| `WinUI.DFUI.Fonts.NotoSansSC` | 约 10 MB 的中文字体（可选） | — |

- 不需要 SQLite 的项目就不必带 `e_sqlite3.dll`；不打包中文字体时回退到系统自带的 `Microsoft YaHei UI`。

### P2-2 本地化

- 库内所有中文硬编码（"登录"、"工作台已就绪"、"请先勾选同意工业终端操作规程…"、"加载已中断"）改为 `Strings/zh-CN/Resources.resw` + `en-US`，XAML 中使用 `x:Uid`，代码中使用 `ResourceLoader`。
- 业务文案（协议名称、品牌标语）全部暴露为属性，由消费方设置。

### P2-3 测试体系

- `tests/WinUI.DFUI.HostingTests` 是自制的控制台测试运行器 → 迁移到 **MSTest / xUnit**（WinUI 有官方的 `Unit Test App (WinUI 3)` 模板，可以测试控件）。
- 测试直接写入真实的 `%LocalAppData%\WinUI.DFUI`，会污染开发机，并且多次运行之间互相影响。→ 每个测试使用 `Path.GetTempPath()/Guid` 目录。
- `Verify-Demo.ps1` 大量依赖 `Start-Sleep` 固定等待，容易偶发失败（之前已经出现过）。→ 尽量全部改用 `Wait-Until` 条件等待；长期可以迁移到 WinAppDriver 或 FlaUI。
- 补充测试：重复注册的幂等性、跨线程事件、审计不丢失、配置损坏恢复、迁移失败回滚、关闭时 Drain。

### P2-4 打包与发布规范

- 版本号同时写在 `Directory.Packages.props` 和 `WinUI.DFUI.csproj` 两处 → 统一到 `Directory.Build.props`，或使用 MinVer / Nerdbank.GitVersioning。
- 缺少：`PackageLicenseExpression`、`RepositoryUrl`、`PackageIcon`、SourceLink、`snupkg` 符号包、`Deterministic` / `ContinuousIntegrationBuild`。
- 引入 `Microsoft.CodeAnalysis.PublicApiAnalyzers`，锁定公开 API，避免无意的破坏性变更。
- `GetRequiredUiService` / `GetUiService` 和 `IHost.Services.GetRequiredService` 完全重复 → 删除。
- 命名空间分层：`IDfuiAuthService` 放在 `Hosting` 下，`Access`（Controls）反向依赖 Hosting → 建议改为 `WinUI.DFUI.Security`。
- 增加 CI（GitHub Actions `windows-latest`）：build、test、pack、验证 Public API。

### P2-5 性能细节

- `StartupOverlay` 用 16 ms 的 `DispatcherQueueTimer` 驱动进度动画 → 改用 Composition `ScalarKeyFrameAnimation`（Sweep 已经这么做了）。
- `UpdateNavigation()` 每次导航都 `new FontIconSource` → 在模板中用 VisualState 处理。
- `FeatureCarousel.RenderSegments` 每次切换都清空并重建 `Rectangle` → 改用 `ItemsRepeater` + 选中态。

### P2-6 文档

- `PACKAGE.md` / `README.md` 需要补充：线程模型约定（哪些事件在 UI 线程）、最小接入示例、各 Options 字段说明、迁移编写规范、发布与升级说明（Breaking Changes）。

---

## 建议的目标架构

```mermaid
flowchart TD
    App["App.xaml.cs"] --> Builder["DfuiHost.CreateApplicationBuilder"]
    Builder --> Core["WinUI.DFUI.Core"]
    Builder --> Ctrls["WinUI.DFUI.Controls"]
    Builder --> Store["WinUI.DFUI.Storage.Sqlite (可选)"]

    Core --> Lifecycle["DfuiHostLifecycle (单实例 / 异常兜底 / 多窗口)"]
    Core --> Theme["IDfuiThemeService (含 SystemAccentColor)"]
    Core --> Nav["IDfuiNavigationService (Frame + VM 自动绑定)"]
    Core --> Sec["IDfuiAuthService + IDfuiAuthorizationPolicy"]
    Core --> Disp["IDfuiDispatcher (所有 UI 事件统一回 UI 线程)"]

    Ctrls --> Templated["Templated Controls + Generic.xaml + VisualStateManager"]
    Ctrls --> Toolkit["CommunityToolkit SettingsCard 样式覆盖"]

    Store --> Config["IDfuiWritableOptions / File.Replace 原子写"]
    Store --> Sqlite["SQLite WAL 基础设施 (Task.Run + 批量写)"]
    Sqlite --> Telemetry["遥测模块 (DropOldest + 保留策略)"]
    Sqlite --> Audit["审计模块 (不丢弃 + 重试 + Hash 链)"]
```

---

## 推荐整改顺序

| 阶段 | 内容 | 预估工作量 |
| :--- | :--- | :--- |
| **1.2.1 热修复** | P0-1 Task.Run + ConfigureAwait、P0-2 事件回 UI 线程、P0-3 审计独立队列、P0-4 注册幂等、P0-5 默认拒绝登录、P0-6 SignOut 事件参数 | 1~2 天 |
| **1.3.0 稳定性** | P0-7 主题提前恢复、P0-8 单实例、P0-9 异常兜底 + 文件日志、P1-6 `File.Replace` + 不可变快照 + schemaVersion、P1-7 PRAGMA 优化 + 保留策略 + 压测 API 移出、P1-8 AppId 拆分 | 3~4 天 |
| **2.0.0 结构重构（破坏性）** | P1-1 Templated Control 重写、P1-2 改用 Toolkit SettingsCard、P1-3 SystemAccentColor、P1-4 导航服务 + MVVM、P1-5 Access 权限化、P2-1 拆包、P2-2 本地化 | 1~2 周 |
| **持续改进** | P2-3 测试迁移 + CI、P2-4 打包规范、P2-5 性能、P2-6 文档 | 穿插进行 |

> [!IMPORTANT]
> 如果只能做一件事：**先做 1.2.1 热修复**。P0-1、P0-2、P0-3、P0-4 在真实工业现场（自定义鉴权走网络、多模块注册、突发高频写入）中**几乎一定会触发**，而 Demo 验收目前覆盖不到这些路径。

> [!NOTE]
> 1.2.0 中为解决中文目录问题临时加入的 `DfuiStorageOptions.ApplicationFolderName`，在完成 P1-8（`AppId` / `DisplayName` 拆分）之后应标记为 `[Obsolete]`。
