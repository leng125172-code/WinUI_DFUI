# WinUI.DFUI.Controls

版本 `2.0.0`；公开 API 基线已迁入 Shipped。

## 跨页面任务面板

`IndustrialTaskPanel` 绑定当前宿主的 `TaskService` 与可选的 `MessageBus`。每个控件独立维护快照集合，多个页面和窗口可以同时观察同一执行 ID。面板加载时先订阅任务事件再读取快照，卸载时只解除订阅与停止计时器，不取消任务。任务由 Host 持有。

```csharp
panel.TaskService = host.Services.GetRequiredService<IDfuiTaskService>();
panel.MessageBus = host.Services.GetRequiredService<IDfuiMessageBus>();
panel.DefinitionId = "reports.export"; // 空字符串显示所有定义
panel.MaximumItems = 12;
```

任务事件只触发所属控件 Dispatcher 的合并刷新，显示内容总是重新读取最新服务快照，避免积压事件使页面回退到旧状态。加载期间每秒补做一次快照核对，因此事件缓冲溢出或不提供 MessageBus 时，面板仍能恢复到实际终态。MaximumItems 按 1 至 1000 取值，定义 ID 精确匹配。Items 为只读 IndustrialTaskItem 展示集合，条目的 Snapshot 保存最新快照并通过属性变更更新；进度变化不替换整行，保留键盘焦点。ItemTemplate 与整个 Template 均可替换，模板绑定 Snapshot 获取执行状态。

默认模板使用原生 ListView、ProgressBar 和 Button。`IndustrialTaskCard` 可单独绑定 Snapshot 与 TaskService，也可以从父任务面板解析服务。取消只在可取消时启用，收到取消请求后显示“取消中”；重试只对失败或取消执行启用，显示新的执行 ID 与原执行来源。队列满、宿主停止或历史淘汰时，卡片通过本地化 OperationMessage 报告未受理结果。

面板模板部件为 PART_List，卡片部件为 PART_Cancel 与 PART_Retry。更换卡片模板会先解除旧按钮处理器。StatusText、CanCancel、CanRetry、RetrySourceText 和 OperationMessage 为展示属性。面板提供 UI Automation Group peer，内部按钮和进度条保留原生操作模式。

面板实现 IDisposable，须在所属 UI 线程释放；释放后不可重新激活。框架管理窗口的原始根可视树关闭时会自动释放其中的任务面板。窗口之外的 Popup 或自行管理的窗口应在自己的关闭流程中调用 Dispose。正常页面移除使用 Unloaded 自动停订，重新进入会恢复观察。释放控件始终不取消宿主任务。

Demo 的总览、设备页和设备看板副窗共用同一个任务服务，模拟导出约 16 秒，便于切页、取消和重试。三个位置的设备心跳通过同一类型化消息接收，副窗关闭不会停止宿主任务。

真实包控件回归可运行 `tests/WinUI.DFUI.PackageSmoke`，设置 SmokeControls=true 构建，设置 DFUI_SMOKE_CAPABILITIES=true 和独立 DFUI_SMOKE_RESULTS 目录后在交互桌面启动，覆盖通知外部绑定、换父级、重套模板、任务无消息对账、重进页面及关窗释放。此模式需要真实 WinUI 桌面环境。

## 通知中心

`AddDfuiControls()` 自动注册窗口通知服务。框架登记窗口时为其原始根布局创建独立范围，激活与失活由原生 Window.Activated 同步，关闭及宿主清理时释放。

```xml
<controls:IndustrialNotificationCenter MaxHeight="420" />
```

通知中心默认从可视树查找当前管理窗口的通知范围。Flyout/Popup 或独立布局不在原根树中时，在 UI 线程显式设置 `center.WindowContext = DfuiNotifications.FindWindowContext(windowRoot)`。根布局整体替换后须重新提供范围，不自动重新登记窗口。通知包含 Information、Success、Warning、Error 严重程度，卡片基于原生 InfoBar 和 Button，显示排队、操作进行中、已关闭等中英文状态。

`IndustrialNotificationCenter` 是可换 Template 的 Control，内部原生 ListView 展示快照。通过 `IncludeHistory=false` 过滤终态历史，保留排队和活动通知。绑定非 null 的 `ItemsSource` 时进入外部数据源模式并保留该绑定，清为 null 后恢复服务模式。模板使用只读展示属性 `PresentedItems`，内部源不覆盖外部 ItemsSource。`ItemTemplate` 可以替换，默认生成 `IndustrialNotificationCard`。离开窗口或移到无范围布局时解除订阅并清空内部显示。

默认中心模板部件是 `PART_List`。默认卡片模板部件是 `PART_InfoBar`、`PART_Action` 与 `PART_Dismiss`，其中按钮为原生 Button。卡片可单独绑定 `Notification` 与 `WindowContext`。重套模板时会先解除旧按钮处理器，保留调用方提供的 WindowContext 与 Notification 绑定。`StatusText` 为本地化只读展示文字。配色使用原生 InfoBar 主题及 DfSurface、DfInk、DfLine、DfMuted 资源，业务样式可以覆盖这些资源或整个模板。

通知服务、控件模板与交互桌面的视觉、键盘、UI Automation、高对比度和 DPI 专项已完成阶段 A / B1 验收；正式包验收进度见仓库 `docs/COMMERCIAL_STAGE_B_ACCEPTANCE.md`。

适用于 Windows App SDK 2.7 与 .NET 10 的原生 WinUI 3 工业自动化桌面 UI 控件与 `IHost` 托管库。视觉设计采用高对比纯白画布、深炭灰工业面板、信号黄 `#FFF044` 架构竖条与左黄条技术按钮、CMY 校准色带、微点阵与 `//` 技术元数据语汇。

## 安装与自动资源初始化

在 WinUI 3 应用中引用 `WinUI.DFUI.Controls`，NuGet 会一并还原 `WinUI.DFUI.Core`。SQLite 存储和 Noto Sans SC 中文字体各有独立包。

在构建宿主前调用 `builder.Services.AddDfuiControls()`。生命周期会在创建窗口前合并工业主题。为自定义初始化而手动合并时，字典 URI 是 `ms-appx:///WinUI.DFUI.Controls/Themes/Industrial.xaml`。

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;

public partial class App : Application
{
    private readonly DfuiHostLifecycle _lifecycle;

    public IHost Host => _lifecycle.Host;

    public static T GetService<T>() where T : notnull =>
        ((App)Current)._lifecycle.GetRequiredService<T>();

    public App()
    {
        InitializeComponent();

        var builder = DfuiHost.CreateApplicationBuilder(configure: options =>
        {
            options.AppId = "Line.Workbench";
            options.DisplayName = "工序台";
            options.DefaultTheme = DfuiThemeMode.Light;          // Light / Dark / System
            options.AccentColor = DfuiAccentPresets.SignalYellow; // 支持任意全局主题色
            options.AutoLoadThemeResources = true;                // 自动加载 Industrial.xaml
        });

        builder.Services.AddDfuiControls();
        builder.Services.AddDfuiAuthenticator<MyIndustrialAuthenticator>();
        builder.Services.AddDfuiStartupTask<MyLineCatalogTask>();
        builder.Services.AddHostedService<MyTelemetryBackgroundService>();
        builder.Services.AddDfuiPage<SettingsPage>("Settings", ServiceLifetime.Singleton);
        builder.Services.AddDfuiWindow<MainWindow>();

        _lifecycle = new DfuiHostLifecycle(builder.Build(), this);
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _lifecycle.InitializeResources(this);
        var mainWindow = _lifecycle.GetRequiredService<MainWindow>();
        _lifecycle.LaunchWindow(
            mainWindow,
            onWindowStarted: (window, token) => window.LoadAsync(token),
            onHostStartFailed: (window, _) => window.ReportHostFailure());
        mainWindow.StartupRequested += _lifecycle.RunStartupAsync;
    }
}
```

### 托管层核心 API（`WinUI.DFUI.Hosting`）

| 类型 / 扩展 | 用途 |
| --- | --- |
| `DfuiHost.CreateApplicationBuilder` | 以 `AppContext.BaseDirectory` 作为 `ContentRootPath` 创建 `HostApplicationBuilder`，自动注册 DFUI 服务并配置 `DefaultTheme`、`AccentColor` 与 `AutoLoadThemeResources`。 |
| `AddWinUiDfui` / `AddDfuiWindow<T>` / `AddDfuiPage<T>` / `AddDfuiStartupTask<T>` | 注册主窗口、DI 注入页面与有序启动任务。 |
| `DfuiHostLifecycle` | 传入 `MainWindow`（或泛型解析）自动完成资源加载、窗体主题与原生 `TitleBar` 按钮配色初始化、`IDfuiDispatcher` 绑定、`IHost.StartAsync` 及关闭时优雅停止释放。 |
| `IDfuiPageFactory` / `IDfuiNavigationServiceFactory` | 从 DI 创建页面和 ViewModel，为窗口的 Frame 提供按键导航、返回和页面生命周期。 |
| `IDfuiThemeService` / `DfuiAccentPresets` | 统一管理全局明暗主题（`SetTheme`）与全局主题色（`SetAccentColor` 原地更新工业主题字典画刷与前景色）。 |
| `IDfuiDispatcher` | 供 `BackgroundService` / `IHostedService` 将遥测、报警与设备状态安全投递到 WinUI UI 线程。 |
| `IDfuiStartupTask` / `IDfuiStartupRunner` | 将多阶段初始化按 `Order` 串行编排，并将单调进度 `0.0–1.0` 推送到 `StartupOverlay`。 |
| `IDfuiAuthService` / `IDfuiAuthenticator` / `AddDfuiAuthenticator<T>` | 管理工业操作员会话（`Operator` / `Engineer` / `Administrator`）、登录校验、工作台锁屏与注销。 |
| `IDfuiConfigStore` / `ConfigureDfuiStorage` | 崩溃安全的原子 JSON 配置持久化（`WriteThrough` 临时文件 + 原子替换 + `.bak` 自动恢复），自动记忆主题与主题色并支持 `GetSection<T>` / `SetSectionAsync<T>` 自定义业务配置段。 |
| `IDfuiWindowManager` | 在主窗的 UI 线程创建并跟踪副窗。关副窗时宿主继续运行，关主窗时先关闭副窗，再排空并释放宿主。 |

## 鉴权、配置与 SQLite 接入

- 在创建登录界面前调用 `AddDfuiAuthenticator<T>()`，并通过 `IndustrialLoginView.BindAuthService` 绑定宿主的鉴权服务。读卡器或扫码器将读到的凭证交给 `SubmitScanAsync`。演示的扫码按钮和验证码提示是可选配置。
- `DfuiAuth` 配置节包含 `MaxFailedAttempts`（默认 5 次，0 关闭）、`LockoutDuration`（默认 1 分钟）、`IdleLockTimeout`（默认 15 分钟）与 `SessionLifetime`（默认 12 小时）。时间使用 .NET `TimeSpan` 格式，空闲与会话时限可设 `-00:00:00.0010000` 表示无限。失败计数覆盖同一工作台的登录方式，宿主通过窗口内输入记录活动。
- 在宿主窗口绑定后，内置鉴权的 `SessionChanged`、`LockStateChanged`、`SessionTransitioned` 和配置更新的 `SettingsChanged` 都由 UI 线程通知。无窗口时，订阅方可在调用线程或线程池收到通知。后台调用同步的 `Lock()` / `SignOut()` 会排队，使用对应事件观察结果。
- 引用 `WinUI.DFUI.Storage.Sqlite` 并调用 `builder.AddDfuiSqlite()` 后，`IDfuiSqliteStore` 的数据库操作在后台执行。调用 `OpenConnectionAsync` 后自行执行的 SQLite 命令由调用方负责调度。遥测队列达到 `WriteQueueCapacity` 时会淘汰最早的遥测记录，累计数见 `DroppedTelemetryCount`。
- 通过 `builder.Services.AddDfuiSqliteTelemetry().AddDfuiSqliteAudit()` 按需启用内置模块。单独启用 SQLite 也可注册 `IDfuiBatchWriter<T>`，保存自定义结构。启用审计后，`EnqueueAudit` 返回 `true` 表示已进入内存队列。需要确认数据库提交时，等待 `FlushAsync`。重试仍失败的审计追加到数据目录下的 `dfui-deadletter.jsonl`，下次启动自动回放，这种情况下 `FlushAsync` 会报告失败。宿主关闭时先结束当前会话并记录注销操作，再停止队列接收并排空。数据库提交受阻时，关闭期限到达后会写入恢复文件以保留剩余记录。
- 自定义迁移须使用唯一的版本号，框架占用版本 `1`。迁移中的命令使用传入的连接和事务，迁移与应用记录在同一事务提交。多个模块可重复注册 DFUI 和同一个迁移类型。

## 工业自动化 UI 控件（`WinUI.DFUI.Controls`）

在页面声明 `xmlns:controls="using:WinUI.DFUI.Controls"` 后可直接使用：

| 控件 | 用途 |
| --- | --- |
| `IndustrialLoginView` | 50/50 工业网格分屏登录与锁屏控件，支持账号密码、动态验证码（含 60s 倒计时）与 45° 切角扫码/工卡三种模式，适配浅色/深色与全局主题色。 |
| `Access`（附加属性） | 可声明 `RequiredRole`、`RequiredPermission` 或同时声明两项。使用所在窗口的宿主会话按授权切换禁用或折叠状态。 |
| `StartupOverlay` | 深炭工业启动遮罩，含左侧竖向信号黄进度轨、三角/微点阵 HUD 装饰、错误与重试面板以及 GPU Composition 向右黄扫转场（`Begin` / `Report` / `RevealAsync` / `ShowError` / `RetryRequested`）。 |
| `IndustrialNavigationRail` | 可替换模板的双列导航侧栏，可绑定宽度及内容。标题栏按钮控制展开和收起，固定时推开主工作区。Demo 使用 80 DIP 窄轨与 236 DIP 展开宽度，在较矮窗口中收紧品牌区与底部操作区的间距。 |
| `IndustrialSectionHeader` | 工业节标题，包含 `//` 微眉标、灰色 `↘` 箭头代码徽章、CMY 三色校准条、6×2 微点阵、粗体主标题与右侧 `Actions` 插槽。 |
| `IndustrialMetricCard` | 锐利工业 KPI 指标卡，支持 `Title`、`IndexTag`、`Value`、`Unit`、`Subtitle`、`ShowAccent`、`Status` 与 `ValueAutomationId`。 |
| `IndustrialStatusBadge` | 工业状态语义标签，提供 `Neutral`、`Ready`、`Attention`、`Fault` 四种状态并支持浅色、深色与高对比度主题。 |
| `FeatureCarousel` | 主图在上，页码、标题和说明在下。圆形翻页按钮跨在主图下沿，宽窗显示右侧信号黄标记，支持键盘左右方向键。 |
| Toolkit `SettingsCard` / `SettingsExpander` | 工业主题提供 `DfSettingsCardStyle` 与 `DfSettingsExpanderStyle`，支持键盘和 UI Automation。 |

### 将授权和业务条件用于同一个控件

```xaml
<Button Content="校准产线参数"
        IsEnabled="{Binding CanCalibrateLine}"
        controls:Access.RequiredRole="Engineer"
        controls:Access.RequiredPermission="Recipe.Edit" />
```

按钮需要同时满足 `CanCalibrateLine`、角色和操作权限。登录、锁屏、重新认证和注销会更新授权。拒绝时，`Disable` 禁用控件并阻止指针命中，`Collapse` 折叠元素。恢复授权后，原有绑定提供当前的启用、命中和可见状态。透明度继续使用应用样式或绑定。可通过 `Access.IsAuthorized` 读取控件的授权状态。

角色映射和操作入口的权限检查见 [Core 接入说明](../WinUI.DFUI.Core/PACKAGE.md#在操作入口检查权限)。

### 界面语言与应用文案

控件、Core 和 SQLite 包提供 `zh-CN` 与 `en-US` 字符串。WinUI 会依据应用语言从 PRI 读取模板标题、占位文字和无障碍名称。程序提示也从同一份资源目录读取。应用可在 `App.InitializeComponent()` 前调用 Core 的 [`AddDfuiLanguageResources`](../WinUI.DFUI.Core/PACKAGE.md#界面语言)，从自己的 RESW 自动发现语言、保存选择并设置应用语言。变更后重启进程，让模板和控件默认值一起重新载入。

```xaml
<controls:IndustrialLoginView BrandTitle="装配线 A 认证"
                              AgreementText="{Binding SiteAgreement}"
                              AgreementRequiredMessage="{Binding AgreementRequiredNotice}"
                              SupportText="{Binding SupportContact}" />
```

同意说明同时用于复选框的无障碍名称。应用也可以设置 `BrandSubtitle`、`BrandContent`、`HeroFooterText`、`FormFooterText` 以及 `StartupOverlay.Slogan`。应用自己的业务文字使用应用资源维护。

### 侧栏连接导航

在 `IndustrialNavigationRail.MenuItems` 中声明 `IndustrialNavigationRailItem`，通过 `RouteKey` 对应已注册的页面。把窗口的导航服务交给 `BindNavigation(navigation)` 即可处理点击与选中态。进入详情页时沿用来源的 `SelectionKey`，侧栏会继续高亮对应栏目。可以通过 `FooterItems` 放置操作按钮或分隔线，通过 `ItemInvoked` 监听调用。旧的 `Items` 与 `Footer` 仍可用于完全自定义的内容。

导航项使用 `Glyph` 显示字体图标。设置 `IconData` 可为同一导航项提供自定义矢量轮廓，默认模板会沿用选中和主题状态的前景色。

通过数据绑定提供 `Brand`、`Items`、`Footer`、`ActionTile`、`MainContent`、`CompactWidth` 与 `ExpandedWidth`。替换 `ControlTemplate` 时，保留 `PART_Pane` 作为侧栏容器、`PART_RailSpacerColumn` 为固定侧栏预留宽度。默认模板支持 `Compact`、`OverlayExpanded`、`PinnedExpanded`、`MinimalClosed`、`MinimalOpen`。标题栏按钮调用 `TogglePinned()` 控制常规宽度下的展开与收起。窗口过窄时调用 `SetMinimal(true)` 会收起整条侧栏，标题栏按钮可调用 `ToggleMinimalPane()` 打开覆盖式导航；点击导航项或导航外部会关闭。恢复宽窗口时调用 `SetMinimal(false)`，原有的固定状态继续生效。

`Brand` 所在的模板行按内容高度测量。Logo 的具体尺寸由调用方决定；Demo 将 SVG 图形限制在 40×40 DIP 内并按比例缩放，品牌行本身不设置固定高度。换用宽高比不同的 SVG 时，图形仍会限制在该显示区域内；如果品牌内容整体需要更多高度，菜单区会相应缩小并滚动。Demo 的图标换色逻辑使用 `#FFF044` 作为主题色槽，替换 SVG 若需跟随主题色，应保留这个色值或同步修改应用层的换色逻辑。

### 替换启动遮罩模板

可绑定 `BrandContent`、`Heading`、`Slogan`。模板可以读取 `Progress`（0–1）、`Status` 与 `ErrorMessage`，通过 `Loading`、`Failed`、`RetryableFailure` 显示启动状态。提供 `PART_RetryButton` 将按钮点击传递给 `RetryRequested`。向右扫出使用 `PART_Layer`、`PART_Sweep` 和 `Revealing` 状态。缺少动画部件时，`RevealAsync` 会直接结束遮罩。

`Report` 即时更新 `Progress`、百分比文字和无障碍读数。默认模板的 `PART_ProgressFill` 与 `PART_ProgressMarker` 随同一个 Composition 标量平滑移动，并在完成右扫前到达百分之百。Windows 关闭动画时直接到达目标。旧模板也可以继续使用 `PART_ProgressScale` 或 `PART_MarkerOffset`，对应变换直接反映报告值。

### 登录与公告轮播模板

登录模板可绑定品牌、扩展操作、主图地址和页脚。表单用 `PasswordLogin`、`VerificationCodeLogin`、`ScanLogin` 三个视觉状态，读取 `LoginMode`、`LockNotice`、`ErrorMessage`、`VerificationSecondsRemaining` 和 `CodeRequestText`。替换模板时，密码或动态码只在控件内部转交给对应输入部件，登录成功后清除。验证仍通过 `BindAuthService` 接入，生产扫描器使用 `SubmitScanAsync` 提交凭证。

公告轮播可绑定 `ItemsSource`、`RibbonLabel`，通过 `ActiveItem` 和 `PositionText` 读取当前公告及页码。支持在 UI 线程更新的可观察集合，集合重排时按公告 ID 保持选中项。默认模板用 `ItemsRepeater` 展示 `Segments`，切换公告时复用已显示的指示段。自定义模板可以使用 `PART_PreviousButton`、`PART_NextButton`、`PART_DetailsButton` 和 `PART_Cover` 接入默认交互。提供可选的 `PART_MediaStage` 容器可按控件宽度调整媒体区高度。

### 设置控件迁移与自定义模板

设置页使用 `CommunityToolkit.WinUI.Controls.SettingsControls`。将旧设置卡片和折叠卡片替换为 Toolkit 的 `SettingsCard`、`SettingsExpander`，并为它们指定相应工业样式。把旧 `ActionContent` 迁移到 `Content`，折叠内容迁移到 `ItemsHeader`、`Items` 或 `ItemsSource`。为 `HeaderIcon` 提供 `FontIcon`、`SymbolIcon` 或其它 `IconElement`。可点击的卡片用 `IsClickEnabled="True"` 和 `Click` 或 `Command`。

```xaml
<toolkit:SettingsCard xmlns:toolkit="using:CommunityToolkit.WinUI.Controls"
                      Style="{StaticResource DfSettingsCardStyle}"
                      Header="设备看板" IsClickEnabled="True"
                      Command="{Binding OpenDashboardCommand}">
    <toolkit:SettingsCard.HeaderIcon>
        <FontIcon Glyph="&#xE8A7;" />
    </toolkit:SettingsCard.HeaderIcon>
</toolkit:SettingsCard>
```

`IndustrialMetricCard`、`IndustrialStatusBadge` 和 `IndustrialSectionHeader` 的默认模板位于 `Themes/Generic.xaml`。应用可设置 `Template` 或通过样式替换模板。节标题的 `Actions` 支持数据绑定及 XAML 内容。为指标和状态模板复用现有状态时，定义 `StatusNeutral`、`StatusReady`、`StatusAttention`、`StatusFault` 四个视觉状态。

## 主题与样式资源（`Themes/Industrial.xaml`）

- **明暗主题字典**：提供 `Default`（高对比纯白浅色）、`Dark`（深炭黑 HUD 深色 + 信号黄高亮）与 `HighContrast` 三套主题。
- **按钮与交互样式**：`DfTechActionButton`（深炭灰底 + 左侧内嵌信号黄竖条）、`DfRailActionTileButton`（侧栏底部高对比 CTA 按钮，悬停/按下防反白）、`DfPrimaryButton`、`DfPlainButton`、`DfRoundButton`、`DfRoundAccentButton`、`DfRailButton`、`DfFilterComboBox`、`DfTitleBar`。
- **排版字阶**：`DfDisplayText`、`DfSectionText`、`DfFeatureTitleText`、`DfBody`、`DfSecondaryText`、`DfMetadataText`、`DfMicroTechText`、`DfNumberText`。
- **字体**。控件包含 `Manrope`（日期与拉丁元数据）和 `Space Grotesk`（数字、进度与技术编号），按 SIL OFL 1.1 分发。中文标题和正文默认使用 Microsoft YaHei UI。安装 `WinUI.DFUI.Fonts.NotoSansSC` 后使用随应用发布的 Noto Sans SC。

### Opening task records

`IndustrialTaskPanel.ExecutionInvoked` reports the selected `DfuiTaskSnapshot` on the owning UI thread when a native list row is activated (pointer or keyboard). Use its `ExecutionId` as an in-memory route parameter, then query `IDfuiTaskService.GetSnapshot(id)` on entry and periodically while the detail view is active. Events are best effort; a missing snapshot means the execution is unknown or has left retained history. Leaving a page releases observation and never cancels host work.

`IndustrialTaskCard.ExecutionRetried` reports the accepted new `DfuiTaskHandle` after a retry. The card stays bound to the original execution. A consuming app can open the new handle's ID and display `RetryOfExecutionId`; a rejected operation keeps the current record and exposes `OperationMessage`. These CLR events run on the UI thread and application handlers follow normal UI event exception behavior. Custom panel templates should provide `PART_List` as a native `ListView` with `IsItemClickEnabled=True`; card templates keep `PART_Retry` and `PART_Cancel` for their standard actions.

The Demo's task center and execution details show navigation registration, retained-history handling, snapshot reconciliation, retry navigation and return focus. Tasks are not persisted by this runtime service.

### Native input and selection presets

After `services.AddDfuiControls()`, opt in to `DfTextBox`, `DfPasswordBox`, `DfNumberBox`, `DfAutoSuggestBox`, `DfDatePicker`, `DfCalendarDatePicker`, `DfTimePicker`, `DfCheckBox`, `DfRadioButton`, `DfRadioButtons`, `DfToggleSwitch`, `DfComboBox`, and `DfSlider` with `Style="{StaticResource DfTextBox}"` (substitute the control's key). These styles supply industrial typography, normal-state surfaces and field dimensions. They leave WinUI templates, state resources, popup behavior, validation and keyboard/UI Automation contracts in place. Existing application styles and unstyled controls keep their normal lookup behavior.

Use normal native bindings and events: the presets do not own your values or register event handlers. The Demo's **输入与选择** page shows all thirteen presets, a two-column/single-column responsive layout, native suggestions and bound input values. Do not put production secrets in showcase models.

A 320-DIP layout check is a logical sizing check. It does not replace actual per-monitor DPI testing; likewise, a HighContrast resource dictionary does not establish that the system high-contrast mode was exercised. Those acceptance results are reported separately.

### Feedback presets and content states

Opt in to `DfInfoBar`, `DfProgressBar`, and `DfProgressRing` on the corresponding native controls. They retain native templates, severity colors, paused/error states, progress ranges and automation; values and active/indeterminate flags remain application-owned. `DfInfoBar` enables `NativeFeedback.RefreshInfoBarTheme`, which re-enters the native severity visual state on load and actual-theme changes. This refreshes cached controls after off-tree theme changes without replacing the template, changing bound `Severity`/`IsOpen`, or mutating shared theme brushes. Custom templates may retain the native Informational/Error/Warning/Success state names to use this behavior. Set the attached property to false to disable it. Theme dictionaries retain native resources and follow the [WinUI theme resource rules](https://learn.microsoft.com/en-us/windows/uwp/controls-and-patterns/xaml-theme-resources).

`IndustrialStateView` is a templated `ContentControl` with bindable `State` (`Empty`, `Busy`, `Error`, `Content`), `Title`, `Description`, `RetryLabel`, `IsRetryEnabled`, `RetryCommand`, and `RetryCommandParameter`. Blank titles and retry labels use packaged English/Chinese strings. Switching state preserves the content instance and its bindings. Its group automation peer exposes the effective title and description, accepts explicit automation overrides, and announces title changes as a polite live region by default. Applications may override `AutomationProperties.LiveSetting`.

The consumer owns work, cancellation and state changes. Retry uses a native button, including `ICommand.CanExecute`, command parameter and keyboard behavior. Without a command, the UI-thread `RetryRequested` event is an alternative; it does not fire alongside a command. With neither action, retry is disabled. `IsRetryEnabled=False`, an unloaded control or a disabled parent prevents interaction. Busy animation stops on unload. No task is automatically started or cancelled by this control; the Demo shows cancellation when its page deactivates.

Custom templates may read `EffectiveTitle`, `EffectiveRetryLabel`, `IsBusy` and `CanRetry`. Provide a native `Button` named `PART_Retry`; the control owns its command, parameter and enabled bindings and detaches the old button when templates change. The default template uses `StateEmpty`, `StateBusy`, `StateError`, and `StateContent` visual states and retains `PART_Content` while hiding it outside content mode.

### Native dialogs and popups

Opt in to `DfContentDialog` and `DfToolTip` on native controls. Apply `DfFlyoutPresenter` through `Flyout.FlyoutPresenterStyle`, and `DfMenuFlyoutPresenter` through `MenuFlyout.MenuFlyoutPresenterStyle`. Menu items opt in separately to `DfMenuFlyoutItem`, `DfToggleMenuFlyoutItem`, `DfMenuFlyoutSubItem`, and `DfMenuFlyoutSeparator`. These keys retain native templates, popup sizing/scrolling, check marks, keyboard navigation, commands and disabled-state resources. They do not register global implicit styles or modify shared theme brushes.

The application owns `ShowAsync`/`ShowAt`, commands, cancellation and disposal. For a ContentDialog, set the owning view's `XamlRoot` and choose its `ActualTheme` as `RequestedTheme` before showing it. WinUI permits one dialog per XamlRoot at a time; serialize requests in the consuming application. This release adds visual presets, not a dialog queue service. The Demo hides its owned popups when its page deactivates. Flyout content and menu command bindings receive their data context explicitly because they can live outside the page's visual tree.

String dialog titles may opt in to `TitleTemplate="{StaticResource DfContentDialogTitleTemplate}"` for industrial typography. The preset leaves the native title contract intact, including UIElement titles and application-provided title templates. ToolTip retains its native 320-DIP maximum and automatic wrapping. See [native dialog ownership](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/dialogs-and-flyouts/dialogs) and [menu presenter styles](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.menuflyoutpresenter).

Associate a tooltip with its owner through `ToolTipService.ToolTip` (or `ToolTipService.SetToolTip`) before opening it programmatically. For sequential reuse of the same flyout/menu, await its `Closed` event before showing it again; an unloaded content element alone does not establish that the closing animation has finished.

```xaml
<Button Content="Device details">
    <ToolTipService.ToolTip>
        <ToolTip Style="{StaticResource DfToolTip}" Content="Current device parameters" />
    </ToolTipService.ToolTip>
</Button>
```

### Native navigation and command presets

Opt in to `DfTabView`, `DfTabViewItem`, `DfBreadcrumbBar`, `DfBreadcrumbBarItem`, `DfCommandBar`, `DfCommandBarOverflowPresenter`, `DfAppBarButton`, `DfAppBarToggleButton`, and `DfAppBarSeparator`. Native templates, selection/close geometry, keyboard shortcuts, disabled states and focus behavior remain in WinUI. TabView, TabViewItem and breadcrumb presets use the native ThemeStyle fallback with required non-template defaults; SDK reference XAML contains named base styles that are not all exposed to application resource lookup. Tab header state colors and breadcrumb current/ellipsis states keep their native resource contracts; setting a single Foreground property does not recolor every native state. Breadcrumb data templates may use the optional `DfBreadcrumbBarItemTemplate` to apply the item preset.

For document editors and data-bound tab collections, opt in to `controls:NativeTabNavigation.IsEnabled="True"` and bind `controls:NativeTabNavigation.CloseCommand` to an application `ICommand`. This local behavior handles Ctrl+Tab / Ctrl+Shift+Tab and Ctrl+F4 from the native tab header or its content. Selection wraps past disabled or hidden realized containers. Navigation uses the count of an in-memory source implementing `ICollection`, `ICollection<object>` or `IReadOnlyCollection<object>` (or native `TabItems`); other source shapes retain native navigation. Keyboard handling never re-enumerates a lazy source. The close command receives the native view's authoritative `SelectedItem`; `IsClosable` and `CanExecute` protect pinned or unauthorized documents. Without a close command, Ctrl+F4 does nothing. Pointer close buttons still raise the native `TabCloseRequested` event, so wire both paths to the same application close policy. The behavior leaves templates and bindings intact, detaches its input handler on unload, excludes nested tab groups and unrelated modifier combinations, and never registers window-wide shortcuts. Native text editing, Ctrl+A and ordinary Tab remain owned by the focused controls. Fixed-SDK keyboard acceptance is recorded separately from resource/style checks.

Applications own tab collections, add/close policy, routing and command execution. Handle TabView's AddTabButtonClick/TabCloseRequested to update your source collection, and BreadcrumbBar.ItemClicked to update your route/path. The Demo's “导航与命令” page shows a pinned tab, bound document notes, path changes, commands and a toggle. Compiled bindings to its injected view model keep commands attached when items move to overflow.

Use `DfAppBarButtonOverflow` / `DfAppBarToggleButtonOverflow` for secondary commands. Their Width is Auto and alignment Stretch. An explicit primary style overrides the native overflow container's implicit style, so dynamically moved commands need the matching variant when their native `IsInOverflow` state changes. On the pinned SDK, dynamic moves change the getter without notifying registered dependency-property callbacks. The Demo reads its own commands on `LayoutUpdated`, changes only mismatched styles, and removes the handler on unload. This avoids repeated layout invalidation and preserves the command/toggle bindings. `DfCommandBar` supplies its themed overflow presenter automatically. Do not overwrite a consuming application's style/width bindings in a generic callback.

See [native tab ownership](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/tab-view), [breadcrumb routing](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/breadcrumbbar), and [native overflow state](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.appbarbutton.isinoverflowproperty). Pagination/data loading remains a separate capability; these presets do not create or fetch pages of records.

### Pagination and application-owned loading

`IndustrialPagination` is a templated control. Bind `PageIndex` (zero-based), `PageCount` (0 for empty data), and `IsBusy` to your application. It never changes these bindings or starts a query. A native Previous/Next button requests an integer target through `RequestCommand`, or through `PageRequested` when no command is supplied. A present command always takes precedence, including when its `CanExecute` returns false. No recipient, busy/disabled state, an invalid index or an out-of-range target disables the action. Shrinking page counts does not silently coerce the application's page index. Set dependency properties and raise command availability changes on the UI thread.

```xml
<controls:IndustrialPagination PageIndex="{Binding PageIndex}"
    PageCount="{Binding PageCount}" IsBusy="{Binding IsBusy}"
    RequestCommand="{Binding RequestCommand}" />
```

The default template uses theme resources and native keyboard-focusable buttons. Replace `Template` freely; optional `PART_Previous` and `PART_Next` Button parts receive control-owned commands. Old parts lose those commands when a template is replaced. `StatusText`, `PreviousLabel`, `NextLabel`, `CanPrevious` and `CanNext` are derived presentation values. A group automation peer announces the localized current page or an empty/invalid range. `PageCount` is supplied by the app, so the control does not assume a record count, page size, query service or storage backend.

The Demo's “分页与数据加载” page (entered from “导航与命令”) shows a local asynchronous device source, page-size reset, failure/retry, empty results, stale responses and leaving-page cancellation. Its UI-thread coordinator cancels superseded requests and checks a generation before applying success or failure, even when the source ignores cancellation. Only a successful latest result commits the page. This is consumer example code, not a public data-grid or network API.

### Data list with application-owned queries

`IndustrialDataList` composes a native single-selection `ListView`, `IndustrialStateView`, and optional `Header`/`Footer` slots. Supply `ItemsSource`, `ItemTemplate`, two-way `SelectedItem`, `State`, `Description`, and `RetryCommand`. `ItemInvoked` forwards native row activation on the owning UI thread while loaded/enabled and in content state. The control does not execute sorting/filtering/queries or infer an empty/busy state from your source.

Place the list in a finite-height Grid star row or give it Height/MaxHeight. Do not place an unconstrained list inside a vertical StackPanel/ScrollViewer: that defeats native UI virtualization. The default template preserves native ListView templates, single-selection, focus and ItemsStackPanel behavior. It has optional `PART_List` (ListView) and `PART_State` (IndustrialStateView) parts. Its selected-item link uses an explicit TwoWay templated-parent binding. Replaced list parts lose selection/source/template bindings and row event handlers; unloaded controls stop forwarding row events.

```xml
<controls:IndustrialDataList Grid.Row="1" ItemsSource="{Binding Rows}"
    ItemTemplate="{StaticResource DeviceRowTemplate}" SelectedItem="{Binding SelectedRow, Mode=TwoWay}"
    State="{Binding State}" Description="{Binding Status}" RetryCommand="{Binding RetryCommand}" />
```

The Demo's “数据列表” page, entered from “分页与数据加载”, filters/sorts/pages a local 10,000-device source away from the UI thread and uses `IndustrialPagination` in the footer. The example retains a selected device ID when it is hidden by paging/filtering, resolves that ID against new row instances returned by each refresh, and uses an explicit Clear selection button to forget the key. This policy belongs to the example application. A 10,000-row mode demonstrates UI virtualization; it is not data virtualization or a performance guarantee for arbitrary remote sources. The component is a data list; resizable table columns and chart foundations remain separate work.

### Hierarchy and master/detail

`IndustrialTreeDetails` composes a native single-selection TreeView with application-owned detail content. Bind `ItemsSource`, hierarchical `ItemTemplate` and explicit TwoWay `SelectedItem`. Supply `Header`, `Detail`/`DetailTemplate` and optional whole-tree `State`, `Description`, `RetryCommand`. It does not fetch data, decide a hierarchy schema, or commit details on your behalf. `NodeExpanding` and `NodeCollapsed` forward native event arguments on the owning UI thread while loaded/enabled and in content state; the consumer owns cancellation/retry and `HasUnrealizedChildren`. Tree dragging/reordering/drop are disabled by default. Give the composite a finite height.

The default template shows a 250-DIP tree pane beside details, stacking a 180-DIP tree viewport above details below 640 DIP. Derived `IsCompact` reports that logical layout state. Optional parts are `PART_Tree` (TreeView), `PART_State` (IndustrialStateView), and `PART_Detail` (ScrollViewer). Replaced tree parts lose old selection/source/template bindings and event handlers. Supply a TreeViewItem as the root of the hierarchical item template, with its ItemsSource bound to the child collection; keep native row foreground states when styling text.

The Demo's “层级导航与详情” page is reached from “数据列表”. It keeps per-node child requests independent, deduplicates repeated expansions, cancels pending work on collapse/leave, preserves loaded children, rejects invalid child IDs, and guards detail requests against stale results. Empty successful branches stop advertising unrealized children. Failed/canceled loads remain retryable. Selection is retained until the example's explicit Clear selection action. This is a small lazy hierarchy example, not a claim of tree virtualization or a general remote hierarchy service.

### Form fields and validation summary

`IndustrialFormField` is a ContentControl for an existing native editor. Bind `Label`, `Description`, `Error`, and `IsRequired`; put the editor in Content. The template displays a textual required marker and error text, and its group peer exposes label/help/status. `FocusEditor()` finds the first loaded, enabled tab-stop control in the `PART_Editor` presenter (including ContentTemplate editors), falling back to Content for custom templates without that part and returns whether focus moved. It never overwrites editor bindings, native templates, headers or automation properties. Associate the native input explicitly with `AutomationProperties.LabeledBy="{x:Bind NameField}"` bind its HelpText to the field error, and set/bind `AutomationProperties.IsRequiredForForm` to the same required rule. Give native inputs their normal styles and two-way value bindings.

`IndustrialValidationSummary` displays application-owned messages through a native non-selecting, invokable ListView. Bind `ItemsSource`, optional `ItemTemplate`, and `Title` (blank uses localized text). `ErrorInvoked` forwards the original source item on the UI thread while loaded/enabled; resolve its field key and call the matching field's `FocusEditor()`. Optional template part: `PART_Errors` (ListView with IsItemClickEnabled). Replaced parts lose old sources/templates/handlers; unload releases invocation handlers. The default item template uses each item's string representation. The application owns summary visibility and validation-message updates; the native list exposes collection changes through UI Automation.

The Demo's “表单与异步校验” page is registered with its view model and store and is reached from “层级导航与详情”. It demonstrates local field rules, asynchronous code uniqueness checks, save acknowledgement, save failure/retry, cancel-to-last-save, disabled editing during a request, and draft retention on page leave. A generation guard rejects late validation/save responses after cancellation, editing or deactivation. Cancellation of a client request is not a guarantee that a remote server rolled back a commit: production stores must define idempotency, transactional and reconciliation semantics. This showcase store is simulated and does not write device configuration.

### Resizable read-only data tables

`IndustrialDataTable` composes the existing native ListView with application-owned `IndustrialTableColumn` descriptors, column-header sort buttons and `IndustrialColumnResizeGrip` thumbs. No additional table dependency is introduced. The pinned WinUI package's native list is used; the separately documented experimental TableView is not required. WinUI's MIT license and the project's new MIT code license are separate grants. Foundation references: https://github.com/microsoft/microsoft-ui-xaml/blob/main/LICENSE and https://learn.microsoft.com/windows/apps/develop/performance/optimize-gridview-and-listview .

Bind `ItemsSource`, explicit TwoWay `SelectedItem`, `State`, `Description`, `RetryCommand`, `Header`, `Footer`, `SortKey` and `IsSortDescending`. Give the table a finite viewport. `Columns` is a bindable observable collection, initialized per instance. Each column has a unique nonblank `Key`, `Header`, `CellTemplate`, `Width`, `MinimumWidth`, `MaximumWidth`, `CanSort` and `CanResize`. Supply a cell DataTemplate against the original row object; the table does not reflect field names. Column models are observable mutable application state; bind other controls to their Width rather than binding a view model into a column's non-DP Width. Width writes clamp to current bounds; invalid/nonfinite constraints throw before mutation. Supported bounds are 24–4096 DIP. Mutate columns/collections on the owning UI thread.

`SortRequested` forwards the requested key/direction without changing bound sort properties. The application commits the requested sort and loads rows. Sort buttons remain usable during loading to supersede earlier queries. Row `ItemInvoked` is delivered only in content state while loaded/enabled. The Demo uses the same asynchronous catalog/query coordinator as the data list, with independent per-page query and selection state, multi-column sort keys, stable ID tie-breaking, filtering, paging, explicit clear, retry and stale-result rejection.

Headers and rows share column widths inside one horizontal viewport; only the native list scrolls vertically. Width changes update existing cells without rebuilding rows. The default `IndustrialTableRow` attaches to its containing table while loaded; explicit Columns bindings override this convention. Custom row templates can use that presenter separately. Native row selection, focus and UI virtualization remain in place. Header sorting works with Enter/Space; resize grips support pointer dragging, Left/Right (10 DIP), Home/End, and UI Automation RangeValue. Their unload/template lifecycle releases handlers and owner bindings. PART_Thumb inside a resize grip is a native Thumb; the outer control provides keyboard/RangeValue behavior because the SDK Thumb is sealed. Missing/duplicate keys disable header sorting and use slot-based resize identities until repaired. Application replacement bindings on row Columns are preserved on unload. Default optional parts are PART_Headers (Panel), PART_List (ListView), PART_State (IndustrialStateView), PART_HorizontalScroll (ScrollViewer); row PART_Cells is a Panel.

This is read-only table presentation with native List/ListItem accessibility. It does not claim DataGrid/Grid-cell editing providers, frozen/reordered columns, or remote data virtualization. Supply editing through a detail/form view. Preserve native row foreground inheritance in cell templates so selection/high contrast remain readable. Actual system high-contrast and multi-DPI acceptance are tracked separately from logical viewport checks.

### Diagnostic log viewer

`IndustrialLogView : IndustrialDataList` retains the native single-selection, virtualizing ListView and application-owned `ItemsSource`, `SelectedItem`, `State`, `RetryCommand`, `Header`, `Footer` and `ItemTemplate` bindings. Supply `DfuiLogEntry` items from an `IDfuiLogBuffer` snapshot and give the control a finite viewport. The default rows use the existing WinUI foundation; no new UI dependency is added. Default native row names use the entry’s compact level/message string instead of an implementation type. `PART_Detail` is a read-only native TextBox with the selected entry's full bounded `Detail` text, including newlines. WinUI normalizes displayed TextBox line endings; `DetailText` and the entry passed to `CopyCommand` retain the original bounded text. `CopyCommand` receives the original entry only on explicit user activation and when CanExecute allows it. The application owns clipboard access and error reporting; the library does not read/write the clipboard. Optional parts are inherited `PART_List`/`PART_State`, plus `PART_Copy` and `PART_Detail`. Template changes release detached data and command links; unload detaches command observation. Set DPs and raise CanExecuteChanged on the owning UI thread.

The registered Demo's log page samples the opt-in host-local ILogger buffer every 250 ms on the UI thread. Unchanged revisions retain the same ItemsSource; high-frequency background writes are coalesced into bounded snapshots. Pausing freezes the displayed snapshot and selection while collection/eviction continue; filters apply to that frozen snapshot. Resume reconciles current retention, removing evicted/filtered selection. The Demo preserves a visible selected identity across transient native nulls during source replacement; use its explicit Clear selection action to clear details without clearing the buffer. Clear explicitly empties both the buffer and frozen display while retaining the pause choice. Leaving the route stops the page timer and projection refresh. Returning resumes according to the stored pause choice. The page displays retention counters and offers a synthetic 10000-entry background burst plus explicit copying with success/failure feedback. It does not tail old JSONL files or replace the separate audit query API. Logical narrow-window and theme checks do not establish actual system high contrast or multi-DPI acceptance.

### Alarm list and acknowledgment

`IndustrialAlarmList : IndustrialDataList` retains native single selection, virtualization and consumer-owned source, selection, templates, loading/retry state and header/footer slots. Supply `DfuiAlarmOccurrence` snapshots and a finite height. Default row names announce severity/title/state; active versus acknowledged remain independent in both rows and details. `PART_Detail` is a native read-only selectable TextBox. Raw `DetailText` retains bounded multiline details; displayed TextBox line endings follow WinUI normalization.

`AcknowledgeCommand` receives the exact selected occurrence only on explicit activation, when loaded/enabled/in content state, not already acknowledged, and when the application's CanExecute allows it. The control does not change alarm state or assert backend success. Use AsyncRelayCommand or an equivalent application command for remote confirmation and expose failures without committing acknowledgment. Optional parts: inherited PART_List/PART_State plus PART_Acknowledge and PART_Detail. Old template parts release source/selection/command/text links; unload removes command observation. Dependency properties and CanExecuteChanged belong to the UI thread.

The registered Demo polls a host-local snapshot every 250 ms, filters source/key/title plus independent state and severity, resolves immutable replacement rows by occurrence ID, and stops refresh on page leave. It offers local rise/recovery and a bounded 128-point background burst against 64 slots. Protected rows are retained and capacity rejection is shown. Explicit Clear selection does not remove alarms. Acknowledgment uses the current logged-in/unlocked account, is rechecked at execution and only applies to the selected occurrence; confirmation is distinct from device recovery. The source is simulated and memory-only; native high-contrast/multi-DPI acceptance remains separate.

### Native vector trend view

`IndustrialTrendView` is a replaceable template using the existing WinUI Polyline/Canvas foundation, with no new chart package. WinUI Polyline documentation: https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.shapes.polyline ; foundation MIT license: https://github.com/microsoft/microsoft-ui-xaml/blob/main/LICENSE . The project's own code uses MIT from the 2.2.0 source line. The pinned SDK build and native package tests establish actual API compatibility.

Bind an immutable `Snapshot`, `SelectedPoint`, state/description/retry, and Header/Footer. `MaximumPlotPoints` bounds vertices (default1024), while `DataPoints` remains the complete raw query window. PlotBrush is bindable and uses the theme accent by default. The control does not capture data, query a database or decide pause behavior. The plot uses elapsed-time coordinates, separate polylines across gaps, dots for single retained values, and finite normalized ranges. Its summary states raw/gap counts, extrema and plotted/valid counts. A native virtualizing ListView provides readable time/value names and keyboard selection; the read-only selection text preserves full numeric detail. Clicking the plot chooses the nearest raw non-gap sample. Optional parts are PART_Plot(Canvas), PART_Samples(ListView) and PART_State. Replacement/unload detach plot handlers and remove only renderer-owned shapes, preserving consumer decorations. Old list bindings are released. DPs and UI callbacks belong to the owning UI thread.

The registered Demo queries latest source-time windows at250ms. Pause freezes the window, statistics and selected sample while capture continues; resume reconciles retention. An explicit channel/window change queries a new frozen view even while paused, keeping the pause choice. Display-budget changes never modify raw samples. Leaving the route stops refresh. The existing IHost telemetry producer supplies live cycle/pressure channels alongside the independent SQLite queue. The synthetic channel injects10000 samples with explicit gaps and isolated extrema, plus controlled gap/value appends; it is labeled separately from live metrics. Actual high contrast/multiple DPI and screen-reader applications remain separate from logical layout and UIA checks.

The default PlotBrush uses the foreground (DfInk) role for readable curves on light and dark surfaces; applications may override PlotBrush.


### Parameter editor

`IndustrialParameterEditor.Session` binds an application-owned `DfuiParameterEditSession`. The replaceable default template composes native text editors, ToggleSwitch and ComboBox, labelled IndustrialFormField rows, a validation summary, command buttons and Header/Footer slots. Numeric/text drafts use invariant text and validated typed transport values. Only the applicable editor template is instantiated; read-only text stays selectable and permission-locked choices/toggles remain disabled.

The control never writes on load/unload, never resets drafts on navigation and never disposes a shared session. The page owns `SetActive` and disposal. Replacing templates clears obsolete list/error sources and command bindings. Validation focus requests are invalidated on unload, source changes or retemplating. Independent package-consumer and desktop acceptance are recorded in the release verification; source compilation alone is not that evidence.


### Functional secondary text contrast

Task execution IDs, retry-source captions and notification status labels use
`DfQuiet` in the default templates. These labels identify and explain operations;
they remain readable small text on both standard surfaces and retain system
WindowText ownership in high contrast. The shared decorative/disabled muted
role is unchanged. No public API or execution/notification contract changes.

### Page layout and feedback spacing

`IndustrialPageLayout` is a templated page container with optional `Header`,
`Toolbar`, and `Footer` slots around its finite-height `Content`. It exposes a
localized main landmark and preserves inherited data bindings and native list
virtualization. Compact gutters follow the allocated page width, including rail
expansion, and can be customized with `Padding`, `CompactPadding`,
`CompactBreakpoint`, and `SectionSpacing` or the shared layout resources.

`IndustrialStateView.FeedbackPadding` insets loading/empty/error feedback without
reducing the normal content viewport. Compound data views use the shared
`DfPanelPadding`; standalone state cards keep their original outer inset.
See the repository's `docs/PAGE_LAYOUT.md` for resource names and composition.

`IndustrialAlarmBanner` provides a window-local live strip over the existing alarm service, with severity, outstanding count, cyclic navigation and application-owned acknowledge/silence commands. See [alarm banner usage](https://github.com/leng125172-code/WinUI_DFUI/blob/feature/capability-expansion/docs/ALARM_BANNER.md).

`IndustrialConfirmAction` provides hold and rightward-slide confirmation with keyboard cancellation and a staged assistive activation path. The application supplies the command and authorization; progress cannot invoke a command by itself. See [confirmation usage](https://github.com/leng125172-code/WinUI_DFUI/blob/feature/capability-expansion/docs/CONFIRM_ACTION.md).


### 数字小键盘（2.0）

`IndustrialNumPad` 提供独立草稿、整数/小数/正负、闭区间范围校验、退格/清空/取消/确认，以及原生键盘和触屏尺寸按键。`DfuiNumPad.ShowFor(numberBox)` 复用原生 `NumberBox` 打开单次编辑 Flyout，确认才写回且保留 TwoWay 绑定；目标改值/范围、禁用、卸载或取消会使会话失效。已结束的 Flyout 不复用，重新调用 `ShowFor`。

2.0.0 公开 API 已转正至 Shipped；详见仓库 `docs/NUMERIC_KEYPAD.md` 和 `docs/COMMERCIAL_NUMPAD_ACCEPTANCE.md`。此控件不承担设备权限或设备通讯。


### 环形与液位仪表（2.0）

`IndustrialRadialGauge` 提供 Radial / Level 两种只读视图，高侧预警/故障区段、实体边界、原始越界/缺测、数值/单位和原生只读无障碍接口。使用现有工业主题资源和状态标记；窄/厚刻度可将读数放到图形下方，不依赖图形库或后台定时器。

2.0.0 公开 API 已转正至 Shipped。详见仓库 `docs/HMI_GAUGE.md` 与 `docs/COMMERCIAL_GAUGE_ACCEPTANCE.md`。

### IO 灯矩阵（2.0）

`IndustrialLedMatrix` 复用数据列表合约，使用原生 GridView / ItemsWrapGrid 呈现有限视口内的五态点位；`IndustrialLedCell` 可单独换模板。`IndustrialIoPoint` 保留不可变 ID 与原位状态更新，通过附着的 UI dispatcher 发布后台采集展示。脉冲使用符号和双轮廓，不创建逐点计时器。详见仓库 `docs/HMI_LED_MATRIX.md`；步骤条与阶段 A 门禁已完成。


### 工艺步骤条（2.0）

`IndustrialStepIndicator` 使用不可变的 `IndustrialProcessStep` 快照呈现等待、运行中、完成、异常，不提供设备动作或选择推进语义。复用现有状态标记、主题和原生滚动，支持最多 128 个唯一 ID 的有序步骤、横向/紧凑纵向布局与完整无障碍文本。后台准备快照后，通过视图的 `IDfuiDispatcher` 在 UI 线程替换集合或步骤。详见仓库 `docs/HMI_STEPS.md`；2.0.0 公开 API 已转正至 Shipped。

## 多标签与双栏工作区

`IndustrialWorkspaceTabs` 是可继承模板控件，绑定 `IndustrialWorkspaceModel` 并复用原生 TabView 与 `NativeTabNavigation`。支持打开、关闭、固定、跨栏移动、合并与窄屏上下排列；每栏保留最小可用高度，空间不足时在有限视口内滚动。内容为普通模型时提供 `DocumentTemplate`，独立 UIElement 可直接展示。

`IndustrialWorkspaceLayoutStore` 通过 `IDfuiConfigStore` 保存版本化的 ID/顺序/固定/选中项与栏位布局，包含后台合并写入、失败重试与有界关闭；页面内容、标题、笔记和凭据均不保存。加载成功前不写默认布局，窗口关闭前等待 FlushAsync，再异步释放保存器。详细合约与模板部件见仓库 docs/HMI_WORKSPACE.md；完整交付门禁见 docs/COMMERCIAL_WORKSPACE_ACCEPTANCE.md。
