# HslCommunication 精简与 DFUI Host 集成计划

日期：2026-12-08。状态：**实施中，不是已完成集成**。当前已完成无厂商P1软件基线及相互隔离的私有Modbus TCP、UDP、RTU-over-TCP与ASCII-over-TCP寄存器适配合同批次；在fake-client合同门之外，已用固定派生内核和独立受控peer完成4项本机回环读写与MBAP/CRC/LRC帧证据，并通过4项延迟读取正控制和80项阻塞读取生命周期用例验证受控本机中断、排空、停止及stream释放边界；另以4项延迟写正控制和80项阻塞写用例验证发送后的Indeterminate、真实close/dispose先于Stopped及500ms有界无重放窗口；读写UDP路径均在同步Stopped边界以非复用socket重新绑定peer捕获的真实客户端端点。私有CI还已测量并固定Windows x64/原生ARM64的.NET 10.0.402工具链字节，但未接收或加载厂商内核。这仍不是实机、多点/非寄存器写入、连接中断、长稳、Windows厂商运行、授权、生产RID、分发或发布验收。仍不修改同步目录、不自动连接或写入现场设备。

## 用户补充授权与公私分库约束（2026-12-08，优先于原草案的公开交付假设）

用户已确认购买官方完整源码及二次修改授权，但禁止开源发布。研发可在该范围内推进，保留原厂授权机制；不再要求用户提供“允许公开 HSL 源码”的许可，因为该路径已明确不允许。厂商源码/派生内核/适配器/专用夹具进入独立私有伴生仓库，公开仓库只保留自主通用合同、Host、模拟器和无厂商实现的桥接；两部分分别合入自己的 main。公开 CI/NuGet/release 不携带厂商实现，私有部分独立验证/交付。派生二进制与第三方 SDK 分发范围仍在发布前复核，不扩大用户确认范围。见 [私有仓库关联](communication/PRIVATE_WORKSPACE.md)。截图里的组织信息/标识不写入仓库。

用户另补充派生 NuGet 的发布要求：如发布二进制包，必须说明实际修改、指向 HSL、保留原 HSL 加密授权，并声明授权通过 HSL 官方获取。详见 [派生 NuGet 发布门禁](communication/HSL_NUGET_RELEASE_REQUIREMENTS.md)。这一条件性私有构建发布路径不允许开源源码，不等同于已执行发布；公开框架默认包/CI仍不混入厂商实现。

## 2026-12-11 执行范围修订

当前是购买方内部开发上位机：WinUI 通用框架与 UI 保持开源，hsll 源码及二次封装通讯库保持闭源，原密钥授权机制保留，二次开发软件的自研部分以购买商业使用权的一方署名。hsll 的真实 NuGet 验收通过受控私有/本地包源进行；不二次销售、不发布公开 hsll NuGet、不向其他法人交付独立通讯库。公开 UI 引入其他开源组件时逐项核查许可证、通知和包内容。用户随后要求框架从 AGPL-3.0 改为 MIT；该独立许可变更已合入公开 main（`fcaaa9871f38c8812764502e17df8ad33848b49b`），拟议的 2.2.0 新包采用 MIT，正式版尚未发布；历史 2.0.0/2.1.0 许可保持原样，后续仍审查 MIT 声明、第三方依赖通知和实际组合包。P0 的具体购买授权、第三方 SDK、授权运行及生产资产门禁不因许可切换自动通过。以 [目标书的最新边界](WinUI.DFUI-communication-integration-goal.md) 为准。

## 1. 审查对象、结论和范围

- DFUI 基线：main `823571c2dd3721697213e7ceb188ad7aaa66959e`，版本 2.1.0，保留既有 2.0.0 / 2.1.0 PublicAPI 合同。此前 Gallery/双模板目标已经完成，本工作是独立后续范围。
- 用户指定来源：虚拟机 `C:\Tools\DmsSyncClient\DownloadFiles\HslCommunication`，由实时同步客户端下载。这里只读，不在同步目录直接二次开发。
- 本地 .NET 归档共 72 个，按版本选择当前同步目录最高的 `HslCommunication-v13.0.4-源代码.zip`；不把它表述为已核实官方最新版。
- 归档 12,722,807 字节，SHA256 `757dd69432b13dcd82873e99d45ad3f854f0ef06aab728947ddf873d960fa489`，3,443 个 ZIP 条目、29 个 C# 工程。只读副本在本机任务目录 `work/communication-review`，不提交厂商源码到公共仓库。
- NetStandard 工程显式链接 588 份 Net45 源文件，全部路径解析成功；Net45 工程显式编译 605 份源文件。另有三个协议插件。清单见 [能力保全表](communication/HSL_13_0_4_PROTOCOL_INVENTORY.md) 和 [路径/摘要清单](communication/HSL_13_0_4_SOURCE_INVENTORY.json)。64 个文件组是盘点分组，**不是 64 个协议**。
- 审查深度：全量项目/编译输入/依赖枚举，深入阅读 TCP/串口公共生命周期、读写、超时、日志和 Modbus/S7/FINS/MC 代表路径；未逐协议实测，也未证明原包可直接构建或运行。

**建议采用“保全协议内核 + 独立 Generic Host 运行时 + 可选 DFUI 桥接”**。精简的是 UI、旧工程壳和重复基础设施，不以精简为名删掉用户要求保留的协议。用户已确认：**先保留全部协议，分批验收**。

## 2. 源码发现与对应改造

以下路径相对归档内 `hslcommunication/`；行号来自此次固定快照。

| 发现 | 源码依据 | 改造要求 |
| --- | --- | --- |
| 旧库本体有 WinForms 依赖，不仅是 Demo | `HslCommunication_Net45/HslCommunication_Net45.csproj:50–60,73–84`，目标 net451，Forms/Drawing/Management/Web，含授权/弹出窗 | 生产包不引入旧项目；表单/设计器/演示应用隔离，逐个检查功能依赖后再移除 |
| 已有无 Forms 项目的基础 | `HslCommunication_NetStandard/HslCommunication_NetStandard.csproj:4,47–640`，net45/netstandard2.0/2.1、588 链接源；SoftBasic 的 Forms 使用有条件编译 | 以显式输入清单建立独立内核工程；不直接复制整个旧解决方案；不能仅凭 `using` 认定残留 UI 运行依赖 |
| NetStandard 不等于协议全集 | Net45 的 SiemensS7Plus、S7PlusHelper/S7Object、OpenSslConnect 未进入标准项目；`Core/Security/OpenSslNative.cs` 也要随依赖闭包核对 | S7Plus 单列迁移，保留功能；不能用标准项目构建成功冒充全协议覆盖 |
| 存在原生依赖 | `Core/Security/OpenSslNative.cs:21–25` 命名 libssl/libcrypto 3 的 DLL；S7Plus 使用 TLS；三个插件另依赖 TwinCAT/OpcUaHelper/OPC UA | 按 RID/位数隔离，可选加载；核对供应来源、再分发、ARM64 二进制、加载和生命周期，缺失时报明确能力不可用 |
| 原工程不能保证直接重建 | Net45/NetStandard 开启签名，引用 HslCommunication.pfx，归档未找到该密钥 | 不索取/复制厂商私钥、不冒充厂商签名；在许可允许后使用独立 fork 身份与自己的构建/签名方式 |
| 缺少 Host 生命周期合同 | 本次核心项目检索未发现 Microsoft.Extensions DI / IHostedService 注册 | 添加独立注册、工厂、会话监管；构造/DI 注册不得连接设备，Start/Stop 明确管理连接和资源 |
| TCP 有实际异步路径，但缺少 token | `Core/Net/NetSupport.cs:251–292,435–560`，`Core/Pipe/PipeTcpNet.cs:387–412`；API 无 CancellationToken | 不称所有 async 都是假的；补取消、超时和旧世代隔离，明确 socket abort 后必须等待调用收尾 |
| 串口/部分回退 async 占用线程 | `Core/Pipe/PipeSerialPort.cs:369–377` 为 Task.Run 包同步调用；`DeviceCommunication.cs:525–527` 有同步回退，Modbus 广播也有同步分支 | 有界工作队列、并发预算与串口专门测试；不能在 UI 调用同步 API，也不能无限创建 Task.Run |
| 连接/断开/Dispose 存在时序约束 | `DeviceTcpNet.cs:174–235`，`DeviceCommunication.cs:752–773`，`CommunicationPipe.cs:977–1001` | 每会话单一所有者；先停派发，再停止/中断在途 I/O、join，最后释放锁/句柄；不能只 WaitAsync 超时就宣称底层结束 |
| 原库锁不能代替应用命令秩序 | `BinaryCommunication.cs:276–330,378–435`，每 pipe 串行收发；地址和协议属性在连接前设置 | 设备 actor/串行调度器统一轮询、写入、连接、重连；连接配置变更采用新世代，不在连接中并发改属性 |
| 写返回成功通常只是协议响应 | `DeviceCommunication.cs:182–193,522–532`，`BinaryCommunication.cs:438–463` | 区分排队、发出、ACK、权威读回；发送后掉线可能已经执行，禁止自动重放非幂等写入 |
| 日志可能包含报文/业务值 | `BinaryCommunication.cs:164–185,488–515`；ILogNet 与 DFUI 日志体系平行 | 适配 ILogger，默认屏蔽原始报文、密码、授权码及工艺值；诊断只导出明确允许的摘要 |
| 进程静态状态和重复注册 | `Core/Types/HslHelper.cs:29–43` 的全局锁配置，Authorization 全局状态 | 不假装可按设备独立切换；统一启动配置、冲突检测、多 Host 测试，禁止后一次注册覆盖前一次 |
| DFUI 根构建属性会污染无 UI 工程 | `Directory.Build.props` 默认 UseWinUI=true、Windows TFM；Core 本身依赖 WinUI | 通讯 Abstractions/Runtime/驱动必须显式隔离这些属性与 SDK 引用，DFUI 专用桥接放独立 Windows 项目 |

### 2.1 许可与来源的前置条件

根 `LICENSE` / README 标注 LGPL 3，而 `Authorization.cs:193–198` 描述未激活后的 24 小时限制，`:341` 另有修改/商业用途限制声明；项目元数据、旧 README 年份也不一致。这些是**可复核的材料冲突，不是本次已作出的法律判断**。

在修改厂商代码、公开源码或分发派生包前，核对用户取得源码的授权文件及权利人确认：允许的修改、二次分发、部署范围、商业使用、原生/插件再分发、命名/签名与升级权。DFUI 的 AGPL 不会自动覆盖这份依赖的授权；不得因为同步程序下载了源码就推断可以公开分发。

保留授权校验和厂商通知，不修改授权算法、不移除期限限制；接入正当授权来源，启动/到期错误需可观测，凭据不进 appsettings 明文、日志、诊断和仓库。缺少明确许可时可继续完成不含厂商代码的抽象/模拟器设计，但**停止厂商代码改造与发布**，不得假报完成。若只允许二进制使用，另列“官方库 + Host 适配”替代路径供用户决定，不擅自替代已请求的二次开发。

官方 [NuGet 13.0.4 元数据](https://www.nuget.org/packages/HslCommunication/13.0.4) 亦列出 netstandard2.0/2.1、Newtonsoft.Json 和 System.IO.Ports；这里只用于版本/依赖交叉核对，不能消除上述授权冲突。

## 3. 集成结构

```mermaid
flowchart TD
    UI[DFUI Gallery / Demo / 业务应用] --> Bridge[Communication.DfuiBridge]
    App[无界面 Generic Host / Console] --> Runtime[Communication Runtime]
    Bridge --> Runtime
    Runtime --> A[Communication.Abstractions]
    Runtime --> Drivers[可选 Drivers.Hsl 适配器]
    Drivers --> Kernel[独立 HSL 协议内核]
    Drivers --> Optional[可选串口 / SDK / 原生适配]
    Sim[Simulator / TestKit] --> A
```

| 交付项目/包（状态以执行进度为准） | 职责和依赖边界 |
| --- | --- |
| `WinUI.DFUI.Communication.Abstractions` | BCL 合同、设备/点位/消息/结果/能力；无 Hsl、WinUI、DI、厂商 SDK 类型泄漏 |
| `WinUI.DFUI.Communication` | Generic Host/DI/Options/ILogger/TimeProvider，设备监管、采集、限流、状态/诊断；不引用 Core/Controls |
| `WinUI.DFUI.Communication.HslKernel`（名称待许可确认） | 最少且完整的协议依赖闭包，来自许可允许的固定 HSL 快照；独立来源、补丁和许可清单，不冒充官方 HslCommunication 包 |
| `WinUI.DFUI.Communication.Drivers.Hsl` | 既有协议类型的工厂/配置/能力映射；Hsl OperateResult 不出适配层。首个私有Modbus寄存器批次已分别保留TCP/UDP物理传输与MBAP/RTU/ASCII帧模式并完成受控合同门，但真实厂商运行和其余目录仍待验收 |
| 可选 `Serial` / `Native` / `Plugins` 模块 | 串口、S7Plus/OpenSSL、TwinCAT ADS、OPC UA 等独立依赖/RID；客户端与服务器能力均登记，不默认开放监听端口 |
| `WinUI.DFUI.Communication.DfuiBridge` | 唯一引用现有 Core 的桥；参数/授权/审计/告警/趋势/诊断/消息/UI 调度，不复制已有框架能力 |
| `Simulator` / `TestKit` | 确定性协议会话/故障注入和本地回环，明确不等同实际 PLC |

无 UI 项目建议 Runtime/Abstractions 使用 net10.0；内核先评估保留 netstandard2.1 的条件编译行为，S7Plus 等另外适配。最终 TFM 在可重建探针后确定，不通过伪造预处理符号掩盖缺失依赖。严格检查生成的 project.assets.json、运行目录和引用图，不得含 WindowsDesktop/Forms/WinUI/XAML 依赖；System.Drawing.Primitives 与 GDI 绘图要分开判断。

默认使用 DFUI 2.x 的增量可选包，不改现有包的默认依赖；建议下一兼容小版本的预览包开始，实际版本在实施时确定。只安装 Controls 或 Core 的应用不得自动获得设备连接、协议监听或同步更新行为。

## 4. 原库的保留、精简和更新

1. **保留全集**：以 Net45 与 NetStandard 显式编译输入并集、额外协议实现、三个插件为基线。PLC、仪表、电表、CNC、机器人、SECS、MQTT、WebSocket、Redis、HTTP/FTP、自有 TCP/UDP/文件/推送/DTU、客户端与服务端均登记。保留原协议算法、地址规则、字节序、拆包/握手/状态机，不能只保留四个示例协议。
2. **精简应用壳**：Forms/Designer、独立旧 Demo、测试执行器、升级/许可服务器应用、Web/移动端 Demo 不进入生产通讯包。它们包含的独立协议代码先找到归属；不能直接按目录名删除服务器通讯能力。HslCppExtension 还引用 12.9.2，先列为单独兼容扩展，不混入 13.0.4 同版本假设。
3. **替换重复设施**：协议无关日志接 ILogger；配置用 Options/校验与现有可写配置桥；UI 改用已有 DFUI 控件。旧绘图、动画、邮件、数据库工具如非协议闭包可隔离或去除，但必须有引用闭包/构建/协议测试证据。
4. **插件逐一迁移**：OPC UA、ADS SDK 和 OpenSSL 查清版本、运行平台/位数、附带 DLL 的来源/许可；迁移到无界面依赖，或在用户明确接受后使用独立无 UI 兼容进程。没有替代方案时标为阻塞，不把“源码还在”当作运行可用。
5. **升级方式**：同步目录仅为输入；固定归档版本+摘要，导入只读上游快照，维护独立补丁集/来源映射。DMS 更新不得热覆盖运行库或自动改动本地 fork；先做新旧协议/依赖/API 差异、再合并补丁并跑矩阵。

## 5. Host 与通讯合同

下面名称是设计草案，不能在实施前当作已发布 API。

- 注册：`AddDfuiCommunication`、驱动/会话工厂、可选 DFUI bridge 分开；重复调用幂等，不丢不同模块配置。设备 ID 重复且配置冲突须启动前报错，不能后注册覆盖。不同 Host 各自持有会话，原厂静态限制显式检测。
- 启动：Options 校验后，Host Start 只安排后台监管；必需/可选设备的启动就绪条件分开，UI 不等待无限网络握手。默认模拟/无设备配置不连接现场，实连接由应用明确配置启用。
- 生命周期：每 endpoint 一所有者、一监管循环、一个有界命令序列。TCP/UDP/串口等各自暴露能力；MQTT/发布订阅、协议服务器不能硬塞进寄存器读写接口。
- 取消/停止：停止接单→取消轮询/退避→等待在途 I/O 宽限期→必要时由所有者中断 transport→等待原调用确实结束→断开/Dispose 一次。若驱动无法可靠释放，必须实现可验证的隔离策略或标记阻塞，不能丢下后台任务却报告停止成功。
- 会话：稳定 ID、连接世代、状态/原因/时间；拒绝旧回调污染新连接。状态区分 Offline/Connecting/Online/Degraded/Reconnecting/Stopping/Faulted，名称最终冻结时定。
- 数据：类型、单位、源/接收时间、质量、新鲜度、序列/世代；坏质量不得用 0 伪装。轮询合并要尊重连续地址、站号、最大 PDU 和字节序，不跨设备随意合批。
- 订阅：固定容量、慢消费者策略、合并/丢弃/滞后计数、可取消且可释放；遥测可按点位合并，命令/告警/审计不能用丢最旧的遥测队列。
- 写入：独立操作 ID、授权、提交阶段、超时和不确定性。排队成功不等于设备成功；发出后超时/掉线不能显示“未执行”，也不能自动重放脉冲/运动等非幂等命令。
- 重连：指数退避+抖动+上限，错误分类（配置/授权错误不做快速重连风暴）；重连只恢复会话与采集，不盲目重发写入。

## 6. 与现有框架的桥接

- 复用 `IDfuiParameterAdapter` 的 Revision / ExpectedRevision / OperationId / Actor，以及 Applied / Conflict / Rejected / Indeterminate。**库的 ACK 不能直接映射 Applied**；必须有权威读回，并解决先前在途写入的先后栅栏。
- 本地 revision 不能冒充 PLC 的原子 CAS；无设备侧条件写/事务能力时明确暴露“不支持”，不能用本地锁保证外部系统不会改值。部分写入和读回失败必须保持可核对状态。
- 现有授权策略在实际执行前再次判断，默认写禁用；授权配置按设备/点位/操作控制。高风险现场写须用户明确选择设备/地址/测试窗口，规划本身不授权生产写入。
- 审计记录发起人、目标标识、操作 ID、阶段和结果；记录写失败也可追踪，默认不记录敏感工艺值。SQLite 接收在后台有界管道，不能拖住通讯收包/UI。
- 告警做质量/离线/超时分类与去抖，趋势能展示缺口，不将坏质量补成平直正常曲线；通知/任务/消息总线只发布有界低频应用事件，不逐样本广播到所有页面。
- UI 在独立节奏批量发布快照，经 `IDfuiDispatcher` 更新；页面卸载注销订阅，但应用级采集继续。复用状态、表格、参数、趋势、告警和任务控件，不再造一套通讯 UI 库。
- 诊断提供驱动版本/许可状态（不含授权码）、连接世代、最后错误、队列/丢弃/重试/延迟统计；原始 endpoint/报文/点位缓存默认不导出。

## 7. 分阶段交付与验收

| 阶段 | 交付物 | 进入下一阶段的门槛 |
| --- | --- | --- |
| P0 来源与许可 | 固定归档、输入清单、许可/再分发/签名/SDK 权限记录、完整能力分级表 | 厂商代码修改/公开分发权限有证据；未确认时只做无厂商代码抽象/模拟器，不能越过发布门禁 |
| P1 抽象与 Host 底座 | 无 UI 合同/运行时、DI/Options/工厂/状态、确定性模拟器 | 无 WinUI/Forms 依赖；幂等注册、多 Host、启动就绪、停止、旧世代和配置错误测试通过 |
| P2 协议内核二次精简 | 自有工程/来源映射、全部协议保全、无 UI 内核、ILogger/授权接入 | 全输入归属闭合，未静默遗漏；独立 Console Host 真实包消费；合法授权和可重建问题已解决 |
| P3 全协议分批适配 | 全目录配置 Schema/工厂/操作能力；串口/SDK/原生可选模块 | 每项有编译/配置/生命周期/结果合同测试及平台状态；不能只做 Modbus 后宣布全协议支持 |
| P4 DFUI 桥接与应用 | 参数/审计/告警/趋势/诊断/通知桥、Gallery 模拟页、Demo 可选连接页、模板选项 | 两应用真实包交互通过；无现场配置不自动连接，原业务和 UI 心跳不受阻 |
| P5 全矩阵与交付 | 真实包消费者、双架构 CI、长稳/资源/停止报告、分协议现场记录、手册/补丁与更新流程 | 第 8 节软件验收全部通过；现场未测与 SDK/架构阻塞独立列明，不能改名当通过 |

P3 内部建议次序（不缩小保留范围）：①Modbus TCP/UDP、S7、MC、FINS 的通用生命周期基准；②全部其他 PLC、仪表/CNC/机器人；③串口 RTU/ASCII/站号/端口仲裁；④MQTT/SECS/北向与协议服务器；⑤S7Plus/OpenSSL、ADS/OPC UA 及兼容扩展。输入清单中的其他品牌都必须归入其中并验收，次序不代表可删除。

### 7.1 工作量估计

以一名熟悉 .NET/工业协议的开发者为参考：许可确认耗时不可预估；合同/Host 5–8 人日，内核/依赖精简 4–7 人日，完整协议目录与分批适配 10–20 人日，DFUI 桥/演示/模板 4–6 人日，矩阵/文档/回归 4–6 人日，约 **27–47 人日** 的初始工程估算。不是逐协议现场验收的承诺；SDK 迁移、设备/固件差异、授权反馈和现场排期另计。完成 P1/P2 后依据实际失败量重估，不能承诺 1–2 天完成全集。

## 8. 验收矩阵与量化门槛

### 8.1 源码与依赖

- 对 588/605 输入并集及三个插件形成逐项去向表，源输入覆盖 100%；合法移除的非协议 UI/设施必须列原因、依赖替代及测试证据。盘点不能只依赖标准项目。
- 所有新无 UI 项目/消费图不得引用 Forms、WPF、WinUI、WindowsDesktop；桥接/UI 项目另行允许 WinUI。生产包不得携带原 Demo、PFX/私钥、明文授权码、DMS 凭据或无来源 SDK。
- 既有 DFUI Shipped API 不删不改；新增 API 单独兼容检查。解决方案和独立消费工程严格构建 0 警告/0 错误，不全局降低警告级别来过验收。

### 8.2 单元/合同/协议测试

- 必测：重复注册、不同模块注册、多 Host 隔离、重复设备 ID；Host Start/Stop/失败回滚；读中停止、写中停止、重连退避取消、释放一次、停止后无回调；配置变更新世代、乱序/旧世代、慢消费者、队列满、坏质量/过期数据。
- 写必测：授权拒绝、提交前修订冲突、ACK 后读回、发送后断线、部分成功、取消早于/晚于发送、非幂等不重放、读回失败不能 Applied、审计失败不丢失；不能只测成功返回值。
- 串口必须验证同步占用预算、关闭唤醒、地址/站号/串口互斥和释放；不可由纯 TCP 模拟器代替。
- 协议逐项登记五级证据：源码保全 / 编译 / 适配合同 / 报文或回环 / 实机。所有纳入本次运行支持范围的能力至少通过前三层；代表族及有修改的编解码路径必须有确定报文夹具/回环回归。未读/未测不得写支持已验证。

### 8.3 性能和长稳（固定基准，不是所有设备的额定能力）

- 标准基准：模拟 20 个设备 × 100 点，10 Hz 生成，UI 最多 10 Hz 批量刷新；遥测有界，慢订阅者不拖死采集/命令，合并/丢弃数量可核对。
- 30 分钟交互压测：UI Dispatcher 50 ms 心跳，延迟 p99 ≤100 ms、最大 ≤500 ms；记录机器/构建/主题/采样方式，超限修复或经用户明确调整基准，不能只凭“看起来不卡”。
- 8 小时无界面模拟长稳：首小时预热后内存增长 ≤20% 且无持续单调增长，稳定期不积累线程/句柄/订阅；审计与命令无静默丢失。资源数需报告首尾、峰值与反复创建/销毁结果。
- 每设备工作队列固定上限；每类驱动记录超时/停止预算，标准 TCP 基准全 Host Stop ≤10 秒且资源/在途任务归零；故意不响应设备也要验证。遗留原生/串口无法做到则阻塞或采用已验证隔离方案，不能谎报取消成功。
- 合法有效授权下另做 ≥26 小时低频长稳，覆盖跨过原库注释提及的 24 小时窗口；授权到期/拒绝场景用受控测试输入验证错误状态，不改动授权校验实现。

### 8.4 发布与现场

- 独立 Console Generic Host + WinUI 应用从本地真实 NuGet 安装、还原、严格构建/发布、运行；核对包 SHA512、运行 DLL、RepositoryCommit、来源和许可；不能只用 ProjectReference。
- GitHub Actions x64 + 原生 ARM64：框架既有测试、无 UI 新测试、消费者与协议/模板矩阵；串口/native/SDK 按实际 RID 验证。无 ARM64 原生 SDK 时不能把 x64 仿真算 ARM64 通过，必须解决或取得用户明确接受的支持边界。
- Win11 x64：Gallery 明确“模拟数据”，Demo 设备连接、断开、重连、点位/趋势/参数/审计/诊断、切页持续采集、页面释放、明暗/高对比度/实际 DPI/中英交互；保留桌面入口、旧版回退，测试后恢复 OS 设置。
- 现场表按设备型号、固件、协议/角色/传输、只读/写入范围、测试时间和证据记录。没有设备时记“未实机验证”，不阻塞可以完成的软件测试，也不宣布现场验收完成。没有用户明确安排的窗口不进行实际设备写操作。

## 9. 本轮交付与下一步

本轮交付：本计划、[可执行目标书](WinUI.DFUI-communication-integration-goal.md)、协议保全表及机器清单。实现、构建运行验证、实际设备通讯、包发布都尚未开始；不恢复或重开已结束的 Gallery 目标，不自动开启新的目标模式。

下一步首先完成 P0 的许可/构建身份/SDK 资料确认，再按阶段启动实施。后续目标中的“完成”只指有证据的软件集成和明确的支持矩阵，不暗指全部品牌/固件在现场都已验证。
