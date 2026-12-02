# 就地双人复核

`IDfuiReAuthService` 对一个已声明的动作验证另一位复核人。它不调用 `SignInAsync`、不替换当前操作员，也不导航离开页面；窗口使用已有弹窗 FIFO，与确认框、选择器和 Busy 排队。

## 注册与调用

`AddWinUiDfui()` 自动注册复核服务。应用仍须注册真实 `IDfuiAuthenticator`、权限策略和确认审计提交的 `IDfuiReAuthAuditSink`。可选 SQLite 审计模块自动提供后者，且重复注册不会增加第二个适配器：

```csharp
builder.AddDfuiSqlite();
builder.Services.AddDfuiSqliteAudit();
builder.Services.AddDfuiAuthenticator<CompanyAuthenticator>();
builder.Services.Configure<DfuiAuthorizationOptions>(options =>
    options.Grant(DfuiRole.Engineer, "Recipe.Edit"));
```

从页面原始根节点找到已有窗口上下文，并传入页面生命周期取消令牌：

```csharp
var window = DfuiDialogs.FindWindowContext(this)
    ?? throw new InvalidOperationException("No managed window context.");
var result = await reAuth.VerifyAsync(window.WindowId, new DfuiReAuthRequest
{
    Title = localizedTitle,
    Message = localizedExplanation,
    Action = "Recipe.Apply",
    Target = stationId,
    RequiredRole = DfuiRole.Engineer,
    RequiredPermission = "Recipe.Edit"
}, pageCancellation);

if (result.Status == DfuiReAuthStatus.Approved)
    await ApplyDeclaredRecipeAsync(pageCancellation);
```

`Approved` 表示此次复核通过，不是可缓存、跨动作复用的权限令牌。实际设备或后端仍负责其操作权限和事务检查。

## 验证与审计契约

- 当前操作员必须保持登录且未锁定。复核前捕获其会话，网络验证前后、原生弹窗关闭后、审计 IO 后均检查有效性；原窗口关闭或被同名新窗口替换时不返回批准。
- 必须是不同账号，按忽略大小写、去除首尾空白比较。复核人必须同时满足所需角色与命名权限，权限策略收到的是复核人会话。
- 密码由原生 `PasswordBox` 收集；默认按钮为取消，空输入不可提交，提交时清空密码框。验证与审计 IO 在后台执行；取消会等待活动验证结束再关闭原生界面和释放队列。
- 每次弹窗只提交一次凭证。失败后由用户发起新请求；认证器异常、策略异常、非法成功会话和伪造的 presenter 批准都不能放行。
- 内置鉴权服务实现 `IDfuiSessionRevision`，支持在 UI 通知尚未投递时使旧复核失效。自定义鉴权服务应同样提供该能力，并正确发布会话与锁定事件。
- `DfuiReAuthOptions` 默认每宿主连续拒绝 5 次后暂停复核验证 1 分钟；计数与暂停只影响复核端点，不替换或锁定操作员会话。并发窗口验证共用此限制；选项要求正数。
- 审计包含 `AttemptId`、UTC 时间、当前操作员、已验证复核人（若存在）、声明的账号、动作、目标与结果。声明账号不等于已验证身份；DTO 不含密码、验证码或认证器错误消息。
- 所有注册审计接收器都须确认完成。仅有普通日志不算提交证明；未注册确认接收器时返回 `AuditFailed`。SQLite 接收器同时检查入队返回值并等待 `FlushAsync`；数据库失败、审计死信和队列关闭不会变成批准。
- 已经形成的拒绝决定不会因页面离开取消而跳过审计。审计使用独立的 `AuditTimeout`（默认 30 秒），接收器须响应该期限令牌；调用方仍收到标准取消异常，审计失败会记录错误。
- 若审计 IO 期间身份失效或窗口关闭，同一 `AttemptId` 会追加失效决策，并返回失效状态。先前 `Approved` 审计表示凭证复核决策，不表示业务动作已经执行；业务动作应另行记录自己的成功或失败。

## 返回状态

| 状态 | 调用方处理 |
| --- | --- |
| `Approved` | 本次复核已通过且审计确认；可执行已声明动作 |
| `Denied` | 凭证、不同账号、角色或权限条件不满足 |
| `Dismissed` | 用户取消，动作不执行 |
| `LockedOut` | 复核端点暂时暂停，动作不执行 |
| `SessionChanged` | 操作员身份或锁定状态变化，重新建立有效操作员会话后再发起复核 |
| `QueueFull` / `WindowClosed` | 排队或原窗口不可用，动作不执行 |
| `Unavailable` | 认证器、权限策略或窗口 presenter 不能完成复核 |
| `AuditFailed` | 缺少确认审计接收器，或审计入队/提交失败，动作不执行 |

调用方令牌取消按 .NET 异步约定抛出 `OperationCanceledException`，不返回批准。窗口 presenter 是可选扩展能力；旧 presenter 仍可显示普通确认框，无法复核时返回 `Unavailable`。

## 当前验收范围

新增 21 项复核逻辑、2 项真实 SQLite 集成回归，并在既有鉴权策略测试中覆盖定时锁定/过期的会话代际。最终开发源在 Win11 x64 解决方案构建 0 警告/0 错误、Windows 全集 `283/283` 通过；纯逻辑辅助 `47/47`（含原有 26 项队列测试）通过。

本地新打包的真实 NuGet 原生消费者 `35/35` 通过，退出码 0，含 5 项新复核检查：原生密码框、取消默认与即时浅/深主题，双身份批准审计，错误凭证/同人拒绝，共享队列及验证期间取消。测试准确定位 ContentDialog 自己的模板按钮，避免误触内层 InfoBar 的同名关闭按钮。

最终 Windows 全量首次遇到既有 `FatalAppDomainErrorReachesDisk` 子进程 10 秒超时，随后该用例单独 `1/1` 及全集 `283/283` 重跑均通过；没有跳过或删除该用例，失败 TRX 与重跑记录均留档。此前原生测试的定位失败也未计作通过。

真实包消费者新增原生密码框、危险默认取消、即时主题、双人批准/拒绝、混合队列和验证期间取消检查。Demo 在已有窗口交互页加入“高危模拟操作 · 双人复核”，复用该页面，未重复实现基线控件。

最终源 `dc5866d` 已通过双架构 CI：Windows x64 与原生 ARM64 各 `283/283`。同一 CI 的真实 NuGet 原生消费者 `35/35`、验收 Demo 与独立普通 Demo 的复核交互均通过；两种 Demo 的六次决策均以只读 SQLite 连接核对实际持久化双身份审计。详见 [`COMMERCIAL_REAUTH_ACCEPTANCE.md`](COMMERCIAL_REAUTH_ACCEPTANCE.md)。阶段 A 全量高对比度/DPI 门禁尚待完成；本记录不是阶段 A 或 `2.0.0` GA 完成声明。
