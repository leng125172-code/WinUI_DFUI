# 从控制台读取第一个计数值

[完整示例](../../samples/Communication.ReadConsole/Program.cs)每 250 ms 读取一次内存计数器 `count`。收到五条有效读数后，程序退订、停止 Host，等待通讯资源释放，最后打印 `Released`。示例不打开串口或网络连接，不需要 WinUI 和厂商 SDK。

## 运行示例

准备 .NET 10 SDK 和 Python 3.11 或更高版本。在干净的 Git 检出目录执行下面两条命令。第一次打包需要能还原 .NET 依赖。Windows 上可以把 `python3` 换成 `python`，原生 ARM64 环境把 `--platform x64` 换成 `--platform ARM64`，并使用相同架构的 .NET SDK。

```shell
python3 tools/Verify-CommunicationPackages.py --platform x64 --sdk-preview --load-seconds 5 --lifecycle-cycles 20 --output artifacts/counter-sdk
python3 tools/Run-CommunicationReadExample.py --receipt artifacts/counter-sdk --output artifacts/counter-run.json
```

第一条命令从当前提交打出四个预览包，运行合同测试、短时负载和重复启停。第二条命令把[控制台工程](../../samples/Communication.ReadConsole/Communication.ReadConsole.csproj)和源码复制到仓库外的临时目录，只从本地包源还原。它核对 NuGet 还原图、包摘要、发布 DLL、运行架构和读数。再次执行时请换用新的输出路径，保留前一批的记录。

正常输出的第一行是 `Simulator X64` 或 `Simulator ARM64`。接下来的五行依次显示接收时间、点位名、质量、数值和会话内的序号。第一条读数的序号可以是 0，晚订阅时也可能大于 0。后续序号须递增。若缺少 `Released`，先查标准错误和退出码。

## 在自己的服务中接入

控制台只用三个包。可以复制示例目录到仓库外，在还原和构建时把 `DfuiSdkVersion` 设为 `report.json` 中的完整包版本。包源需要同时提供 `feed` 里的本次预览包和它们的外部依赖。不要只复制 DLL，或把预览版本号改成框架的发行版号。

| 包 | 示例中的用途 |
| --- | --- |
| `WinUI.DFUI.Communication.Abstractions` | 描述设备、物理资源、会话、点位值、质量与时间 |
| `WinUI.DFUI.Communication` | 注册 Generic Host 服务，管理连接、轮询、订阅和停机 |
| `WinUI.DFUI.Communication.Simulator` | 提供内存点位、读取计划和会话工厂 |

1. **注册会话工厂。** 用 `AddDfuiCommunicationSessionFactory` 登记能力、角色、传输和实际 I/O 模型。示例每个 Host 使用独立的 `SimulatorCatalog`。接设备时换成项目获准使用的驱动和设备配置，同一物理端口应当使用相同的资源标识。
2. **启用采集。** 在 `AddDfuiCommunication` 内设置 `EnableConnections` 和 `EnablePolling`，分别调用 `AddDevice` 和 `AddPolling`。默认不建立连接。示例没有开启写入或自动重连。
3. **确认就绪。** `StartAsync` 返回后再等 `CommunicationSupervisor.Ready`。从快照取得当前会话，调用 `TrySubscribe`。连接重建后重新取得会话，丢弃旧会话的回调。可选设备可能仍离线，显示前要检查各自的状态。
4. **处理读数。** 检查会话、序号、点位名、质量和接收时间。页面可以保留最后一次正常值并注明已过期，不能把断线或坏质量显示成 0。订阅的用途是显示最新数据，逐条留档需要独立的记录路径。
5. **停机。** 页面离开时释放本页订阅。Host 由应用统一停止，单独给停机留出超时时间，再等 `ResourcesReleased`。若仍在等待底层调用结束，应报告停机超时，避免立即争用同一端口。

遇到启动失败先查设备 ID、能力注册及资源冲突。连接中断后按[重连策略](HOST_RECONNECT.md)处理，必需设备与可选设备的差异见[设备策略](HOST_DEVICE_POLICY.md)。模拟器可按[点位与故障配置](POINT_SIMULATOR.md)复现读取超时和掉线。

## 接到 WinUI 页面

[可选 DFUI 桥](../../src/WinUI.DFUI.Communication.DfuiBridge/README.md)负责设置、权限和审计。无界面进程无需引用该包。Demo 每次建立连接前根据区分大小写的设备 ID 读取采集周期与超时。缺省值分别为 500 ms 和 2 s。运行中保存新值后，断开再连接才会生效。更改采集周期不会开放写入权限。

- [Gallery](../../src/WinUI.DFUI.Gallery/Pages/GalleryCommunicationSimulationPage.xaml)用于观察模拟值、趋势、断线及恢复。
- [Demo](../../src/WinUI.DFUI.Demo/Pages/CommunicationPage.xaml)展示应用如何管理连接、切换页面和释放订阅。
- [预览包说明](SDK_PREVIEW_BUILD.md)列出了版本、来源提交和 API 检查。这里的三个包只用于本地或 CI 验证。协议驱动与厂商授权材料由使用单位另行管理。

软件回环能核对程序收到的报文和状态。设备型号、固件、地址、接线和可写范围仍由现场逐项确认。验收结果按版本记录在[通讯进度](COMMUNICATION_PROGRESS.md)中。
