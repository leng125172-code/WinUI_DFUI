# WinUI.DFUI.Communication — Host 配置首片

net10.0、无 WinForms/WinUI/Core/Controls/厂商 SDK 依赖。依赖独立 Abstractions 与标准 Microsoft.Extensions.Hosting，目前不可打包、API未冻结。

本批只实现标准 DI/Options 注册、启动校验与不可变配置目录，不含实际会话监管、连接/停止、重连、采集或队列。`EnableConnections` 默认false；当前显式设true会在启动校验报错，避免把空服务当已连接。没有添加空的通讯 IHostedService。

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WinUI.DFUI.Communication;

var builder = Host.CreateApplicationBuilder();
builder.Services.AddDfuiCommunication(); // empty configuration is valid; connects nothing
using var host = builder.Build();
await host.StartAsync();
var configuration = host.Services.GetRequiredService<CommunicationConfiguration>();
await host.StopAsync();
```

每次 `AddDfuiCommunication(configure)` 保留该次配置回调，核心注册保持一份；设备通过 `options.AddDevice(new CommunicationDeviceDefinition(...))` 累积。任何重复DeviceId（包括相同配置）均报错，不后注册覆盖。不同模块应各注册自己的唯一设备。默认256设备，配置上限4096；单设备参数最多64项/64KiB逻辑UTF-8，值不进入默认错误文本。

`AddDfuiCommunicationSessionFactory<TFactory>(capabilityId, role, transport)` 只登记不可变能力元数据和闭合具体工厂类型。完全相同登记去重，不同能力不互相覆盖；同能力ID但类型/角色/传输冲突会在启动校验拒绝。它不构造工厂、创建会话或打开端口。工厂默认Singleton；已有同类型注册遵循TryAdd保留。具体解析/Scope/会话所有权仍待真实监管实现验证，不能凭元数据声称驱动可运行。独立codec不能伪装成会话所有者。

## Options 与快照边界

- 配置回调必须确定性、无副作用、无IO。标准 `IOptions<T>`、`IOptionsMonitor<T>`、`IOptionsSnapshot<T>` 有不同缓存，允许重新执行配置；不承诺回调在所有缓存之间全局恰好一次。
- 默认启动校验使用monitor缓存；目录从同一缓存触发验证，不额外调用IOptions缓存。配置首次验证成功后，当前实例冻结，并在当前Host的状态对象中固定首个有效快照。启动或显式首次解析Options可触发校验，单纯注册/常规Build不触发连接。
- 即使外部清空monitor缓存并创建另一份Options，`CommunicationConfiguration`仍取原固定快照，包括目录第一次解析发生在缓存清空之后的情况。所有公开集合、设备定义、参数和能力元数据均只读；不共享可变静态目录。
- 当前是startup-only API，不提供自动IConfiguration绑定、配置热重载、命名配置或运行中endpoint替换。修改配置应重建Host；不能把monitor的新值当活动设备已经重配。

新增生命周期接口只定义未来契约：工厂Create必须返回未启动对象，Open显式启动；RequestAbort不等于完成停止，Stopped仅在在途调用/资源真正释放后成功完成。本批没有实现这些方法或证明具体驱动符合契约。

后续仍需实际监管/所有权、启动回滚、超时/取消、重连退避、有界采集/订阅、停止与资源释放、日志诊断，以及完整模拟器和真实包消费。模拟合同测试不计现场验收。

详见 [设备通讯设计](../../docs/architecture/device-communication.md)。
