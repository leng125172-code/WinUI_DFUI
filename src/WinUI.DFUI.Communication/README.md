# WinUI.DFUI.Communication — Host 配置与单设备生命周期首片

net10.0、无 WinForms/WinUI/Core/Controls/厂商 SDK 依赖。依赖独立 Abstractions 与标准 Microsoft.Extensions.Hosting，目前不可打包、API未冻结。

Host部分实现标准 DI/Options 注册、启动校验与不可变配置目录，尚无Host级自动会话监管。`EnableConnections` 默认false；当前显式设true仍在启动校验报错。没有添加空的通讯 IHostedService。另有显式使用的`CommunicationSessionOwner`，执行单设备Create/Open/Stop/Stopped/Dispose生命周期，见下文；它不自动连接配置中的设备。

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

生命周期接口已有单设备所有者与受控夹具验证，但尚无具体协议驱动；不凭此声明SDK/硬件符合契约。

## 单设备所有者的已实现范围

`CommunicationSessionOwner`构造不调用工厂。显式Start只安排两个固定后台任务（生命周期与中断控制），不等待握手；Ready单独表示就绪。一个实例只启动一次，重复活动Start幂等，停止后禁止重新启动。全部驱动方法在状态锁外运行，Create/Open/Stop/Stopped按顺序实际等待；没有每条读写额外Task.Run。

- 工厂与Open分别计时，默认各10秒；停止宽限默认2秒，允许立即中断。成功返回也核对单调时钟，定时回调迟到不能吞掉已超预算的启动。完成必须早于截止点，恰到截止点视为超时。超时请求取消和Abort，不使原调用凭空完成。
- Start令牌只取消未完成的启动；Ready成功后解除注册，之后取消该令牌不能停止在线会话。Stop令牌只取消调用方的等待，实际收尾保留。尚未就绪时请求Stop会取消Ready等待，但不把Completion/ResourcesReleased提前完成。
- 真正的Open与Stop调用都已返回、Stopped成功、Abort实际调用和SDK取消回调都已结束，才尝试Dispose一次。若Stop/Abort报错但最终Stopped与Dispose均成功，资源释放可成功，生命周期错误仍保留并使Completion失败。
- Stopped信号失败或Dispose失败时，ResourcesReleased失败、所有权标志保留，不重复Dispose、不自动重试/重连。Completion结束或失败本身不等于资源释放；必须看ResourcesReleased.IsCompletedSuccessfully。
- 调用方提供冷工厂，所有者不拥有该工厂及其DI依赖。必须保留它们，直到Completion结算且ResourcesReleased成功。未知释放状态需保留会话/依赖并修复或隔离不可靠驱动，不能直接释放scope或启动替代连接。Dispose等待真实收尾，不能保证唤醒不合作的SDK。
- 快照只含身份、状态、生命周期/中断在途数、动作计数及分类错误。默认日志和对外异常不复制厂商异常消息/InnerException；日志提供者失败不能跳过物理回滚。

这不是Host设备注册表、endpoint租约或全局并发限制器；也没有读写队列、重连、订阅或采集。一个owner的独占不替代跨owner/Host的地址冲突保护。Host自动接线/工厂scope保活/全局预算仍须另行实现，所以EnableConnections的拒绝门禁继续保留。

后续仍需Host全局监管与启动回滚、endpoint租约/工厂scope保活、全局限流、重连退避、有界采集/订阅、写入调度、完整模拟器和真实包消费。模拟合同测试不计现场验收；手动时钟不作实时压力/长稳证据。

详见 [设备通讯设计](../../docs/architecture/device-communication.md)。
