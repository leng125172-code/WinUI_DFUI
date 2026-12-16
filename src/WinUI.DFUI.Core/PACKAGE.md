# WinUI.DFUI.Core

版本 `2.0.0`；公开 API 基线已迁入 Shipped。

窗口弹窗队列已完成阶段 A 验收。`AddWinUiDfui` 自动注册 `IDfuiDialogService`；独立使用可调用 `AddDfuiDialogs`。每个窗口通过 `AttachWindow` 提供自己的 `IDfuiDispatcher` 和 `IDfuiDialogPresenter`，得到可释放的 `IDfuiDialogWindow`。Controls 会自动完成托管窗口的附加与释放。

`ShowAsync` 支持确认、文本和数值请求；同窗口按 FIFO 等待前一弹窗实际关闭，不同窗口独立。排队容量默认 32，满时明确返回 `QueueFull`，没有丢弃旧请求。调用方取消使用标准取消异常；窗口关闭返回 `WindowClosed`，解除排队取消监听并清除窗口 presenter / dispatcher 引用。自定义 presenter 须在所属 dispatcher 上响应取消，关闭原生弹窗后再完成任务。所有原生模态弹窗应走同一队列；业务自行直接 `ContentDialog.ShowAsync` 无法纳入这项串行保证。

`PickAsync` 使用 `DfuiFilePickerRequest` 描述 OpenFile、SaveFile 或 Folder，请求的扩展名集合在入队时复制。SaveFile 必须提供实际扩展名，例如 `[".json"]`。返回的 `Paths` 为只读快照；原生取消为 `Dismissed`，窗口关闭为 `WindowClosed`。Controls 自动初始化所属窗口 HWND，业务代码使用 `DfuiDialogs.FindWindowContext(page)` 获取上下文。

`RunBusyAsync` 与确认框、选择器共用一条队列。工作委托在后台线程运行，必须响应传入的取消令牌；成功、失败和取消都等待任务结束及原生遮罩关闭。用户取消返回 `Dismissed`，调用方取消抛取消异常。窗口关闭会取消工作，并完成所有排队请求。自定义 presenter 可选择实现 `IDfuiInteractionPresenter`；旧的仅确认框 presenter 继续支持 `ShowAsync`，其他操作明确抛 `NotSupportedException`。呈现失败会取消已启动的工作并等待退出，再传播错误；单个窗口的取消回调故障会被记录，并继续释放其他窗口。

在 WinUI 3 应用中使用 .NET Generic Host，管理窗口生命周期、UI 调度、启动及运行期任务、跨页面通信、鉴权、JSON 偏好和主题模式。

还提供 `IDfuiReAuthService.VerifyAsync`：在当前页面验证另一位复核人的密码、角色和命名权限，不替换操作员会话，并复用同一窗口弹窗队列。凭证验证、审计及提交等待均在后台执行；操作员变化、窗口关闭、拒绝或取消均不得放行。

应用必须提供确认审计提交的 `IDfuiReAuthAuditSink`；启用可选 SQLite 包的 `AddDfuiSqliteAudit()` 会自动注册适配器，检查入队并等待 `FlushAsync`。没有确认接收器或提交失败时返回 `AuditFailed`，普通日志不能代替提交确认。已形成的拒绝决定不会因页面取消而跳过审计。`DfuiReAuthOptions` 配置复核次数限制、暂停时间和独立审计期限；调用方取消仍使用标准取消异常。密码不进入结果或审计 DTO。

```csharp
using WinUI.DFUI.Hosting;

var builder = DfuiHost.CreateApplicationBuilder(configure: options =>
{
    options.AppId = "Example.Workbench";
    options.DisplayName = "工序台";
});
builder.Services.AddDfuiWindow<MainWindow>();
var lifecycle = new DfuiHostLifecycle(builder.Build(), this);
```

在应用的 `OnLaunched` 中调用 `lifecycle.LaunchWindow<MainWindow>()`。有单实例需求时先调用 `await lifecycle.UseSingleInstance()`，收到 `false` 时释放当前生命周期并退出。需要鉴权时，通过 `builder.Services.AddDfuiAuthenticator<T>()` 注册应用自身的凭据校验器。

主实例在创建主窗前可订阅 `ActivationRedirected`。主窗挂接后，框架在该窗口的 UI 线程交付启动期间排队的激活参数。某个订阅者抛出的异常会写入日志，当前激活仍交给其他订阅者。

后台服务可调用 `IHostApplicationLifetime.StopApplication()` 请求退出。主窗已登记后，生命周期会在 WinUI 调度线程启动和关窗相同的关闭流程，关闭副窗、签出会话、停止后台服务，再关闭主窗。默认 Generic Host 策略下，要求停止宿主的后台服务故障也走这条路径。

若 `ShutdownToken` 的取消回调抛出异常，宿主将异常写入日志，并继续关闭窗口、签出和排空后台写入。

工序台控件和工业主题由 `WinUI.DFUI.Controls` 提供。数据库由 `WinUI.DFUI.Storage.Sqlite` 提供。

## 界面语言

应用把 `Strings/<语言标签>/Resources.resw` 编入程序集，并以 `Dfui.App.<语言标签>.resw` 作为逻辑名。创建宿主后、调用 `App.InitializeComponent()` 前注册语言资源：

```csharp
builder.Services.AddDfuiLanguageResources(
    typeof(App).Assembly, "Dfui.App.",
    Path.Combine(dataDirectory, "ui-language.txt"));
InitializeComponent();
```

`IDfuiLanguageService.AvailableLanguages` 从已编入的 RESW 目录生成，不维护固定语言名单。`SetLanguage(tag)` 保存选择并设置 WinUI 应用语言；随后重启应用，让已加载的 XAML、模板和 `x:Uid` 一起使用新语言。应用需要自行维护品牌和业务文案的对应 RESW。登录页可参考 [Demo](../WinUI.DFUI.Demo/App.xaml.cs) 的注册与选择框。

## 事件与线程

附加主窗口的 `IDfuiDispatcher` 后，内置鉴权的 `SessionChanged`、`LockStateChanged` 和 `SessionTransitioned`，以及配置的 `SettingsChanged` 会发往宿主 UI 线程。无窗口的宿主可在调用线程或工作线程收到通知。主题切换从 UI 线程调用，导航变更在所属 Frame 的 UI 线程通知。

`SessionTransitioned` 按提交顺序交付身份变动，可用于审计。`SessionChanged` 和 `LockStateChanged` 提供给使用当前状态的界面。若订阅者在通知中立即锁定或签出，权限立即收回，后续订阅者只收到仍然有效的界面状态。关闭宿主时会等签出通知交付后再停止后台写入。

启动任务默认在后台执行。只有真正操作 UI 的任务才声明 `RequiresUiThread`。任务通过 `DependsOn` 声明前置任务，通过 `Weight` 决定进度占比，进度回调在附加窗口时交给 UI Dispatcher。

## 常用配置

| 节 | 字段 | 默认值与用途 |
| --- | --- | --- |
| `Dfui` | `AppId`、`DisplayName` | 默认均为 `WinUI.DFUI`。应用标识使用稳定 ASCII，显示名可以本地化 |
| `Dfui` | `ShutdownTimeout` | 5 秒，用于窗口关闭时等待宿主停止 |
| `Dfui` | `DefaultTheme`、`AccentColor`、`AutoLoadThemeResources` | 默认浅色、信号黄与自动加载主题资源。已保存的偏好会在窗口显示前恢复 |
| `DfuiStorage` | `DataDirectory`、`ConfigFileName` | 默认使用 MSIX 的 LocalFolder 或 `%LocalAppData%\<AppId>`，文件名为 `dfui-config.json` |
| `DfuiStorage` | `AutoPersistPreferences`、`RememberLastSignedInAccount` | 默认启用。关闭账号记忆会清除保存在偏好文件中的账号 |
| `DfuiAuth` | `MaxFailedAttempts`、`LockoutDuration` | 默认 5 次、1 分钟。次数设为 `0` 可关闭失败锁定 |
| `DfuiAuth` | `IdleLockTimeout`、`SessionLifetime` | 默认 15 分钟、12 小时。对应字段采用 `Timeout.InfiniteTimeSpan` 可关闭其期限 |
| `DfuiLogging` | `Enabled`、`MinimumLevel` | 文件日志默认启用，最低为 `Information` |
| `DfuiLogging` | `MaximumFileBytes`、`RetainedFiles` | 单文件默认 5 MiB，保留 7 个文件 |

## 自定义配置存储的启动主题

替换 `IDfuiConfigStore` 时，可实现 `ReadStartupSnapshot()`，在首个窗口和主题资源创建前返回并提交已保存的偏好。`DfuiHostLifecycle.InitializeResources()` 通过接口调用它，再应用主题模式与有效的主题色；每个生命周期只初始化一次。后续 `Snapshot` 与 `LoadAsync()` 应反映同一份已提交偏好，避免宿主启动后又恢复旧值。

已有实现无需新增成员：默认实现返回 `Snapshot`。持久化存储应在此同步读取启动所需的最小数据，或返回提前加载的快照；不要等待需要当前 UI 线程继续执行的异步操作，也不要向尚未附加的 UI 发事件。框架内置 JSON 存储仍复用异步窗口布局加载时已提交的快照。

`AutoPersistPreferences=false` 会跳过启动主题回调与自动应用，不代表禁止业务调用配置读取或宿主启动阶段加载其他配置。预期的文件访问/格式错误会记录警告并保留默认主题；无效主题色不会覆盖当前主题色。

## 在操作入口检查权限

使用 `DfuiAuthorizationOptions.Grant` 为角色定义命名权限。权限名称区分大小写。授权适用于指定角色及更高角色，未配置的权限默认拒绝。需要按账号、班组或外部身份声明决定权限时，使用 `AddDfuiAuthorizationPolicy<T>()` 注册本地同步策略。会话不存在或处于锁定状态时，受保护操作均拒绝。

```csharp
using Microsoft.Extensions.DependencyInjection;
using WinUI.DFUI.Security;

builder.Services.Configure<DfuiAuthorizationOptions>(options =>
{
    options.Grant(DfuiRole.Operator, "Alarm.Ack");
    options.Grant(DfuiRole.Engineer, "Recipe.Edit");
});
```

在执行受保护操作前，调用从当前宿主注入的 `IDfuiAuthorizationService.IsAuthorized(DfuiRole.Engineer, "Recipe.Edit")`。同时传入角色和权限时，两项条件都须满足。

## 应用主题与原生标题栏

在窗口的 UI 线程使用 `IDfuiThemeService.SetTheme` 选择浅色、深色或跟随系统，使用 `SetAccentColor` 切换应用强调色。同一应用中的 XAML 窗口共享强调色。原生开关、复选框、进度条、滑块和下拉选中标记会同步更新。应用可通过 `ThemeResource` 使用 `SystemAccentColor` 及 `SystemAccentColorLight1` 至 `Light3`、`SystemAccentColorDark1` 至 `Dark3` 对应的资源。

标题栏按钮沿用 WinUI 的 `AppWindowTitleBar`。在窗口根元素的资源中提供 `SolidColorBrush` 可以设置 `DfuiCaptionForeground`、`DfuiCaptionHoverForeground`、`DfuiCaptionPressedForeground`、`DfuiCaptionBackground`、`DfuiCaptionHoverBackground`、`DfuiCaptionPressedBackground`、`DfuiCaptionInactiveForeground` 和 `DfuiCaptionInactiveBackground`。需要按模式区分时，将画刷分别放在 `Light` 和 `Dark` 字典中。启用 Windows 对比度主题时，使用系统标题栏按钮颜色。

## 使用 Frame 导航

用 `AddDfuiPage<TPage, TViewModel>("route")` 注册视图。页面工厂会在创建视图时设置对应的 `DataContext`。窗口中的页面默认继承窗口的主题，需要单独纳入主题服务管理的元素可以显式调用 `IDfuiThemeService.RegisterElement`。

```csharp
builder.Services.AddDfuiPage<OverviewPage, OverviewViewModel>("Overview");
builder.Services.AddDfuiPage<DetailPage, DetailViewModel>("Detail");
```

在每个窗口中把空的 `Frame` 交给 `IDfuiNavigationServiceFactory.Create(frame)`。推入详情时传入记录 ID，需要沿用来源的导航项时设置 `SelectionKey`。

```csharp
await navigation.NavigateAsync("Overview", options: new(ResetHistory: true));
await navigation.NavigateAsync("Detail", recordId, new(SelectionKey: "Overview"));
if (navigation.CanGoBack)
    navigation.GoBack();
```

`NavigateAsync` 可以从后台线程调用，实际转换在 Frame 的 UI 线程运行。视图可用 `IDfuiNavigationAware` 接收进入和离开的回调，ViewModel 可用 `IDfuiViewModel` 订阅与释放当前页面需要的服务事件。原生返回栈保留最近 32 个条目和相应的视图状态。导航记录在当前进程中生效，页面共享跨窗口时请注册为瞬态。通过服务执行导航，每个服务与它的 Frame 同生命周期。窗口关闭时在 UI 线程释放服务。

导航转换期间调用 `Dispose()` 会在当前转换结束时清理。转换已提交时，目标视图和 ViewModel 先收到进入与激活回调，再收到离开与停用回调，并在导航调用返回前释放。

## 跨页面消息

宿主默认注册独立的 `IMessenger` 与 `IDfuiMessageBus`，重复调用 `AddDfuiMessaging()` 保留同一份注册。消息按精确 CLR 类型和频道分发，默认频道为 `null` 或空字符串，频道名区分大小写。使用 `WinUI.DFUI.Messaging` 命名空间。

在 ViewModel 的 `Activate` 中创建订阅范围，在 `Deactivate` 中释放。重复激活前释放旧范围。声明 `UiThread` 的处理器由当前宿主的 `IDfuiDispatcher` 交付，需要已经附加窗口。默认 `Caller` 在发布调用所在的线程同步处理。

```csharp
_messages = bus.CreateScope();
_messages.Subscribe<DeviceStatusChanged>(message => Status = message.Status,
    channel: "line-a", delivery: DfuiMessageDelivery.UiThread);
await bus.PublishAsync(new DeviceStatusChanged("Running"), channel: "line-a");
// 页面停用时
_messages.Dispose();
```

`DeviceStatusChanged` 为应用定义的引用类型。`PublishAsync` 等待所有订阅的本次交付。某个处理器失败时，其他处理器仍会获得该消息，发布任务报告失败并记录日志。消息服务提供进程内的当前订阅分发，应用可用配置或业务服务保存需要在页面重新进入时读取的状态。宿主关闭后拒绝发布。

释放范围会取消未来回调及尚未开始的 UI 回调。已执行中的处理器可继续完成。取消发布会在分发前和回调开始前检查取消标记，已完成处理器的副作用由调用方按业务需求处理。订阅范围应保持强引用到页面停用，底层弱引用 messenger 允许丢弃的范围被回收。通过 `IDfuiMessageBus` 发布到其管理的订阅。

## DI 消息处理器与模块

`AddDfuiMessageHandler<TMessage, THandler>(channel, delivery)` 注册实现 `IDfuiMessageHandler<TMessage>` 的处理器。宿主启动时建立订阅，每次消息交付创建独立的异步 DI scope，处理完成后释放其依赖。处理器可以注入 scoped 服务。相同消息类型、处理器和频道重复注册只生效一次，冲突的交付模式会在注册时报告错误。

```csharp
builder.Services.AddScoped<LineRepository>();
builder.Services.AddDfuiMessageHandler<DeviceStatusChanged, SaveDeviceStatus>("line-a");

public sealed class SaveDeviceStatus(LineRepository repository)
    : IDfuiMessageHandler<DeviceStatusChanged>
{
    public Task HandleAsync(DeviceStatusChanged message, CancellationToken token) =>
        repository.SaveAsync(message.Status, token);
}
```

宿主尚未启动时，这些处理器尚未订阅。`Host.StopAsync` 注销处理器、请求取消活动消息并等待其依赖 scope 释放，等待期限由宿主停止令牌决定。处理器应响应收到的取消令牌。超时后的执行可能仍在完成自己的清理。需要页面级订阅时使用 `CreateScope`，处理异步工作时调用 `SubscribeAsync`。

`IDfuiModule.ConfigureServices(IServiceCollection)` 用于组合页面、消息处理器和其他服务注册。调用 `AddDfuiModule<TModule>()` 添加具有公共无参构造函数的模块；同一模块类型在同一个服务集合只运行一次。模块可添加其他模块，循环依赖会报告错误。注册先在临时服务集合完成，失败时原服务描述符集合保留。依赖实例在构建宿主后再由 DI 创建。

```csharp
public sealed class LineModule : IDfuiModule
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<LineRepository>();
        services.AddDfuiMessageHandler<DeviceStatusChanged, SaveDeviceStatus>("line-a");
        services.AddDfuiPage<LinePage, LineViewModel>("Line");
    }
}
builder.Services.AddDfuiModule<LineModule>();
```

模块类型位于 `WinUI.DFUI.Modules` 命名空间。`SubscribeAsync` 交付与同步订阅使用相同的频道及范围释放规则。发布可并发发生，不承诺多个发布之间的全局顺序，业务顺序要求由应用的状态版本或队列处理。

## 运行期任务

`WinUI.DFUI.Tasks` 管理页面切换后仍需运行的工作，与影响启动顺序的 `IDfuiStartupTask` 分别注册。每个宿主拥有独立的队列和执行历史，宿主启动后接受任务，停止后拒绝新任务。任务在线程池运行，每次执行创建独立异步 DI scope，并等待依赖释放后提交终态。

```csharp
using WinUI.DFUI.Tasks;

builder.Services.AddDfuiTasks(options =>
{
    options.MaxConcurrency = 2;
    options.QueueCapacity = 64;
    options.HistoryCapacity = 100;
    options.EventCapacity = 256;
});
builder.Services.AddDfuiTask<ExportTask>("reports.export", maxConcurrency: 1);

public sealed class ExportTask(ReportRepository repository) : IDfuiTask
{
    public async Task ExecuteAsync(DfuiTaskContext context)
    {
        context.ReportProgress(0.1, "读取数据");
        await repository.ExportAsync(context.CancellationToken).ConfigureAwait(false);
        context.ReportProgress(0.9, "完成写入");
    }
}
```

`AddDfuiTask` 自动注册任务服务，相同定义 ID、任务类型和并发设置重复调用只生效一次，冲突在注册时抛错。默认值为全局并发 2、每定义并发 1、排队容量 64、终态历史 100、事件缓冲 256。排队容量不含正在运行的任务。调度器会跳过受自身并发上限限制的定义，让其他定义使用空闲全局槽位。队列满时 `Enqueue` 立即抛出 `InvalidOperationException`，未知定义抛出 `KeyNotFoundException`，均不会返回未受理的句柄。

```csharp
var tasks = host.Services.GetRequiredService<IDfuiTaskService>();
var handle = tasks.Enqueue("reports.export");
Guid executionId = handle.ExecutionId;
// 页面离开只释放页面消息范围，保留 executionId 即可重新观察任务。
var current = tasks.GetSnapshot(executionId);
bool requested = tasks.Cancel(executionId);
DfuiTaskSnapshot terminal = await handle.Completion;
if (terminal.State is DfuiTaskState.Failed or DfuiTaskState.Canceled)
{
    var retry = tasks.Retry(executionId);
    // retry.ExecutionId 是新 ID，RetryOfExecutionId 指向原执行。
}
```

句柄的 `Completion` 始终返回终态快照，用 `State` 区分成功、失败、取消，业务异常写入 `Error` 和日志，不将 Completion 变成无人观察的故障 Task。进度须为 `[0,1]` 内的有限值且不能倒退，成功时归为 1。任务取消或结束后的迟到进度返回 `false`。取消排队任务立即释放队列容量；运行中取消先设置 `CancellationRequested` 并异步请求取消令牌，任务实际退出并释放依赖后才标记 `Canceled`。取消已被接受时，即便任务正常返回，也不会标成成功。没有请求取消却抛 `OperationCanceledException` 按失败处理。

历史仅驻留当前进程，按终态完成顺序保留最近 `HistoryCapacity` 条，容量可以为零。活动任务持续可查询，已淘汰执行的 `GetSnapshot` 返回 null，`Retry` 抛出未知执行错误。调用方持有的句柄仍可读取自己的快照和完成结果。不要让长期服务保留不再需要的句柄或任务上下文。服务不持久化待执行队列，进程退出后不自动续跑。

## 任务状态事件与关闭

通过当前宿主的消息范围订阅 `DfuiTaskEvent`，默认频道，类型包含 Queued、Started、Progress、Completed、Failed、Canceled。`Snapshot` 携带执行 ID、定义 ID、重试来源、修订号、进度和时间戳。状态先提交，事件随后交付。事件在独立线程池事件泵中按提交顺序交付，界面订阅需显式选择 `UiThread`，并确保已附加 UI Dispatcher。

```csharp
pageMessages.Subscribe<DfuiTaskEvent>(notification => RefreshTask(notification.Snapshot),
    delivery: DfuiMessageDelivery.UiThread);
```

事件是有界、尽力交付的变更提示。慢订阅者占满缓冲时，新事件被拒绝，`DroppedEvents` 增加并记录限频警告；任务执行和状态提交不等待订阅者。订阅者异常记录日志并增加 `FailedEvents`，不会改变任务结果，其余订阅者仍会处理本条消息。关闭期限届满时未交付的事件计入 `DroppedEvents`。页面进入时以及发现修订号跳跃或丢失计数变化时，应通过 `GetSnapshots()` 重新同步当前保留状态。

`Host.StopAsync` 先拒绝新任务、取消排队工作，再请求取消活动任务并等待依赖释放，最后排空事件。等待期限由宿主停止令牌控制。期限届满会停止事件等待并向订阅者传递取消，任务本身若仍未退出，快照保持 Running 和 CancellationRequested，实际退出后才进入终态。此时后续事件可能被拒绝，状态仍由句柄反映。任务和异步订阅者应响应自己的取消令牌，宿主释放后继续使用其他服务不受保证。纯 `Dispose` 发出取消并停止事件交付，正常关闭应先等待 `StopAsync`。

## 窗口通知

`WinUI.DFUI.Notifications` 提供每宿主独立的窗口通知。调用 `AddDfuiNotifications()` 注册服务，使用 Controls 时由 `AddDfuiControls()` 自动接入窗口登记、激活与关闭。通知在宿主启动后接受，停止后拒绝。后台代码不需要读取只允许 UI 访问的窗口集合。

```csharp
builder.Services.AddDfuiNotifications(options =>
{
    options.MaxVisible = 3;
    options.QueueCapacity = 32;
    options.HistoryCapacity = 100;
});
var result = notifications.Show(new DfuiNotification
{
    Title = "导出完成", Message = "报表已生成", Severity = DfuiNotificationSeverity.Success,
    Duration = TimeSpan.FromSeconds(8), CorrelationId = executionId,
    ActionLabel = "查看", Action = token => OpenReportAsync(token)
});
if (result.Status != DfuiNotificationStatus.Accepted)
    logger.LogInformation("未显示通知：{Status}", result.Status);
```

不指定窗口时仅选择最近激活且尚未停用的窗口，全部窗口失活时返回 `NoActiveWindow`。传入明确的 windowId 时可向仍登记但非活动的窗口投递，不存在或已关闭则返回 `WindowUnavailable`，不会转发到其他窗口。每窗口默认最多 3 条活动通知与 32 条排队通知，排队满返回 `QueueFull`。拒绝结果没有通知 ID。历史以全宿主的终态完成顺序保留最近 100 条，可设为零，不持久化。

排队通知进入 Visible 时才开始计算 Duration，null 表示一直保留到关闭。Duration 必须大于零且不超过 365 天。过期扫描默认每 100ms 一次，可配置范围为 1ms 至 1 分钟，按注入的 `TimeProvider.GetUtcNow()` 判断到期。关闭或过期会释放活动槽位并提升下一条排队通知。`GetSnapshots(windowId)` 可从任意线程读取不可变快照，Revision 随状态增加。

不使用 Controls 时，应用可通过 `AttachWindow(windowId, dispatcher)` 手动登记已附加的 UI Dispatcher，收到激活/失活时调用返回范围的 `SetActive(bool)`，关窗时 Dispose。范围仅允许关闭或执行自己窗口的通知；关闭范围后即使重新使用同一字符串 ID，旧范围也不能访问新窗口的通知。`Changed` 会合并高频刷新并在所属窗口的 Dispatcher 交付，订阅者错误记录日志，其余订阅者继续收到刷新。关闭范围会清空订阅、将未结束通知标成 WindowClosed，并请求取消操作。

`InvokeActionAsync` 在所属窗口的 UI 线程开始执行 Action，重复调用返回 NotAvailable。Action 收到调用方与窗口生命周期关联的取消令牌。尚未开始的操作可在调用取消或窗口关闭时结束等待，不依赖窗口继续调度；迟到的 UI 回调不会执行 Action。已开始的操作仍被跟踪到实际退出，忽略取消的操作可能超过宿主停止期限。操作期间暂停通知超时，不允许 Dismiss；退出后记录 ActionCompleted、ActionFailed 或 ActionCanceled，异常写入 Error 和日志，结果通过返回枚举报告。

宿主停止会拒绝新通知，关闭全部范围并将未结束通知标为 HostStopped，随后等待已开始操作与过期扫描结束，受停止令牌期限约束。HostStopped 描述通知所属宿主的关闭，不代表忽略取消的业务操作已完成。通知回调应响应取消令牌，正常退出应先等待 StopAsync，再释放宿主。

### Bounded diagnostic log capture

`services.AddDfuiLogBuffer(options => options.Capacity = 1000)` is opt-in and idempotent per service collection. It adds one `ILoggerProvider` and one host-local `IDfuiLogBuffer`; repeated configuration delegates compose. The existing logger factory filters apply before the buffer's `MinimumLevel` (default Information). This does not change rolling files or durable audit delivery. Scopes are not captured. Dispose stops future provider calls; an already running write may finish. The buffer remains readable for consumers until their DI scope is disposed.

`IDfuiLogBuffer.Write` accepts structured level/category/message/exception text/event ID from arbitrary producer threads; `Read` returns an immutable FIFO snapshot with monotonically increasing sequence IDs and revision, plus observable eviction/truncation counts. Capacity is 1..10000; each message/exception is bounded by `MaximumTextLength` (64..65536 UTF-16 code units, default 4096), categories by min(512, that limit). Truncation preserves surrogate pairs and adds an ellipsis. Oldest entries are intentionally evicted at capacity; this memory view is not a durable log sink. `Clear` atomically returns the cleared snapshot, advances revision, resets retention counters and keeps sequence IDs unique; writes arriving afterward belong to later snapshots. No callbacks run on producer threads. Poll snapshots at a bounded UI cadence; avoid per-record dispatcher work. Never log secrets; application redaction remains the producer's responsibility.

### Host-local alarm lifecycle

`AddDfuiAlarms(options => { options.Capacity = 1000; options.Definitions.Add(new("motor.overload", "Motor overload", "Line A")); })` registers one host-local `IDfuiAlarmService`. Repeated registrations compose configuration and share one service. Identical definitions coalesce; conflicting title/source/severity for the same ordinal key fail during service creation. Capacity is 1..10000; the catalog has at most 10000 definitions. Definitions are immutable (key/source 128, title 256 UTF-16 code units). Unknown keys return UnknownKey; normal signals still advance their registered key's watermark without creating history.

Producers call `SetActive(key, active, sourceRevision)` from any thread. Supply monotonically increasing nonnegative revisions per key for the host lifetime, including across adapter reconnects. Late/equal revisions return Stale; a higher revision repeating the current signal returns Unchanged without producing a new row. Recovery clears the active condition but does not acknowledge it. A subsequent rise gets a new occurrence GUID and sequence, with independent acknowledgment metadata. `Acknowledge(occurrenceId, actor)` requires a nonblank actor (max128), returns a distinct result for repeat/unknown requests and never recovers equipment. The exact occurrence ID prevents late commands acknowledging a later rise of the same key. Transition times clamp backwards wall-clock movement to the previous transition.

`Read` returns an immutable FIFO snapshot, monotonically increasing presentation revision, eviction count and rejected-new-occurrence count. Only recovered AND acknowledged occurrences may be evicted at capacity. If all rows are protected, new rises return CapacityExceeded, increment the observable rejection count, and do not advance that key's source revision: retry the same signal revision once space becomes eligible. Other signals and acknowledgments continue working. Source watermarks stay with the bounded registered catalog even after history eviction. There are no producer-thread UI callbacks.

This optional service is an in-memory application projection, not a persistent alarm journal or field-controller command endpoint. Applications own authorization, backend acknowledgment and audit persistence. For a remote backend, use an asynchronous application command, disable repeated submission while pending and call local Acknowledge only after backend success; failure/cancellation must leave the local occurrence unacknowledged. Reconcile the original occurrence ID on completion. Persist confirmation actions through the separate audit API when required. The Demo explicitly simulates local device signals; its logged-in/unlocked operator account is recorded on acknowledgment.

### Bounded trend snapshots and geometry

`AddDfuiTrends` registers one optional host-local `IDfuiTrendStore`. Configure up to32 immutable channel definitions (key128/title256/unit32 UTF-16 code units), capacity1..10000 per channel, retention greater than zero and at most7days (default1hour). Repeated configuration composes; identical definitions coalesce and conflicts fail during service creation. No UI callbacks run on producer threads.

`Write(key,timestamp,value)` accepts strictly increasing UTC instants per channel; equal/older instants return Stale, unknown channels return UnknownSeries. Nonfinite numeric values throw before mutation. Null is an explicit missing-data sample, consumes retention capacity and breaks line connectivity. Instants with different offsets normalize to UTC. Source event time determines ordering and retention: adapters own clock validation, reconnect ordering and future timestamp policy. Older samples before newest-minus-retention, or beyond capacity, are evicted with observable counts. This memory buffer does not replace SQLite retention or imply database commit.

`Read` returns immutable samples in an inclusive [from,to] window; unknown keys and nonpositive intervals fail explicitly. `ReadRecent` anchors its positive window (max7days) to the latest accepted sample, or to the clock for empty channels, clamping at DateTimeOffset.MinValue. Its snapshot reports full retained count separately from window samples. No interpolation at query boundaries is invented.

`DfuiTrendPlot.Build(snapshot,maximumPoints)` produces normalized finite geometry under a4..10000 vertex limit. Buckets retain first/min/max/last indices in time order. Statistics cover every finite sample in the window; reduced vertices do not replace raw samples. Any omitted null between retained vertices sets BreakBefore, preventing a line across missing data. With many gaps some short segments can be omitted; GapCount and OmittedValueCount make this visible. Constant and extreme finite ranges use stable normalization. X coordinates use elapsed time, not index spacing. This is a linear, single-channel projection; applications own historical queries and alternate interpolation policies.


### Device parameter contracts and UI-owned edit sessions

`WinUI.DFUI.Parameters` provides immutable bounded definitions/snapshots, typed numeric (decimal), boolean, choice and text transport values, explicit source revisions and operation identities. Numeric bounds and steps are mandatory; integer definitions reject fractions. Decimal steps are relative to the minimum, without overflowing for extreme decimal ranges. Keys/labels/units and choice catalogs are bounded; snapshots copy and validate every value. Units are fixed metadata; no implicit conversion is performed.

Applications implement `IDfuiParameterAdapter` and register it with their own DI composition. No default device writer or permissive authenticator is installed. The authoritative write endpoint must validate the current definition, read-only flags, identity, authorization and expected source revision atomically at the actual commit point. Source revisions are nonnegative monotonic integers per device, covering values AND schema changes. A network read followed by an unconditional write is not compare-and-swap.

`DfuiParameterEditSession(adapter, deviceId, canWrite, actor)` is created/used on the owning UI context; its awaits intentionally resume there. The adapter performs asynchronous I/O/offloading and never raises UI callbacks. Permission evaluation fails closed; call `RefreshAccess` on the UI dispatcher after session/lock/permission changes. Authorization is checked before dispatch, and adapters must enforce it again at commit. Actor identity is captured in the immutable request, not inferred from whoever is logged in when it completes.

Read first, edit `Rows`, then call `SaveAsync`. Only validated dirty fields are transmitted; known rejection retains retryable drafts. Applied requires a valid authoritative snapshot with a newer revision, including device normalization. Conflict retains the old baseline/draft and blocks writes until explicit readback. Exceptions, partial application, queued-but-not-confirmed outcomes and cancellation after dispatch are unconfirmed, never reported as rollback or successful application.

There is at most one request in flight. Cancel/deactivate invalidates late UI replies and requests cancellation, but an ignored cancellation keeps read/save blocked until that adapter call settles: a read that races ahead of an unfinished write cannot prove the device is synchronized. After settlement, explicit `ReadAsync(true)` discards the draft and reconciles; ordinary reads never silently discard dirty fields. Reset restores only the last confirmed baseline and does not clear an unconfirmed outcome. Do not use this gate as a device-side transaction guarantee; applications own operation settlement/status across process termination and devices with non-atomic protocols.

One session has one immutable device identity. Create a separate session for another device; `SetActive(false)` preserves drafts and cancels pending UI delivery. `Dispose` returns immediately, unsubscribes row events and rejects eventual UI replies while the original async operation observes exceptions and releases its cancellation source. It does not await a backend that ignores cancellation. Keep/observe asynchronous calls in the application lifetime.

```csharp
var session = new DfuiParameterEditSession(adapter, "line-a",
    () => authorization.IsAuthorized(DfuiRole.Engineer, "Parameters.Write"),
    () => auth.CurrentSession?.Account ?? "");
await session.ReadAsync();
// Bind an IndustrialParameterEditor.Session; the page owns activation/disposal.
```

No real PLC/network adapter or persistent parameter journal is implied by this contract. A local config save, audit enqueue and device application confirmation are different events.

An adapter task completing is not itself a device queue barrier. Reconciliation reads MUST fence previously submitted operations (for example via authoritative operation-status/sequence confirmation); if this cannot be established, ReadAsync must fail and leave the session unconfirmed. A plain current-value read racing a remote queue is insufficient. Policy/actor delegates should be pure local-state accessors. Same-revision values and semantic schema are immutable; Applied must retain submitted field kinds/units, otherwise the client treats the confirmation as unconfirmed.


窗口布局提供 `LaunchWindowAsync<TWindow>()`、按稳定 Key 的副窗恢复及关闭排空，复用配置原子更新并保持原同步启动行为。接入和验证范围见仓库 `docs/WINDOW_PLACEMENT.md`；窗口快捷键与阶段 A 完整门禁已验收，公开 API 已转正至 Shipped。

## Support export integration

The provider-neutral `IDfuiDiagnosticsSource` contract allows optional packages
to return a bounded, vetted JSON summary off the UI thread. Implementations must
be thread-safe and support cancellation; Core has no ZIP or SQLite dependency.
`DfuiFilePickerKind.SaveFilePath` selects a destination without creating a file,
for services that publish completed output atomically. Existing `SaveFile`
retains its StorageFile picker behavior.
