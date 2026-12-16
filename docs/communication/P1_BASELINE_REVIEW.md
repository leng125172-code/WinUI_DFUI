# P1 独立底座综合复核与阶段接续

状态：**无厂商代码的 P1 软件基线已具备接续条件；P0 未整体关闭，按目标书顺序仍不宣布 P1/P2 整阶段完成。** 本记录接受下表的当前行为语义供后续适配使用，不发布通讯包、不把 Unshipped 移入 Shipped，也不接受任何具体协议/SDK。

## 对账依据与门槛归属

目标书的 P1 要求是独立 Abstractions、Generic Host/DI/Options/ILogger/TimeProvider、确定性模拟器和 TestKit，以及注册、采集/命令/订阅、资源预算、故障重连、真实停止的合同测试。8h、授权26h及30分钟 WinUI 心跳属于完整计划8.3/8.4和P5，继续单独验收；它们不阻止独立底座的软件复核。P0许可/SDK门禁继续限制厂商实现和分发，不能用本记录绕过。

| P1 要求 | 已实现/接受的当前边界 | 证据入口 |
| --- | --- | --- |
| 无UI、无厂商合同与实现 | 四个net10程序集；不引用Core/Controls/WindowsDesktop/Forms/WinUI/HSL，默认不启用连接/采集/写入/重连 | 严格源构建、SDK消费者依赖图；四工程独立IsPackable=false默认配置 |
| 多模块/多Host注册 | 注册幂等、累积配置、冲突ID失败；每Host预算/租约、每设备尝试scope；构造/Create冷，不能用SDK构造偷偷执行DNS/定时器 | Registration、Supervisor测试；[Host注册与配置进度](COMMUNICATION_PROGRESS.md) |
| 生命周期 | Factory/Open/Stop等待超时不代表实际调用完成；drain→真实Stop→Stopped成功→Dispose成功→scope→lease；未知释放不伪造成功或重试部分释放 | SessionOwner、Supervisor、OwnedCommand测试；[生命周期语义](LIFETIME_CONTRACT.md) |
| 数据/采集/订阅 | 有界读取计划、类型/质量/世代/序列校验；固定延迟调度；慢消费者有合并/丢弃/容量账目，释放必须真实完成 | Polling、HostPolling、Subscriptions、Simulator测试；20设备×100点包负载 |
| 写入 | 串行、有界、Host总预算；Sent围栏、部分ACK/不确定；ACK不是Applied/权威读回，未知非幂等写不自动重放；票据/容量等待原任务及回调退出 | Write、OwnedCommand、HostCommand、Simulator及Reconnect测试；[循环验收](LIFECYCLE_CYCLES.md) |
| 重连/设备策略 | 显式启用、分类/指数退避/抖动/上限；安全释放后新世代；Required当前就绪控制接单，Optional安全隔离，不屏蔽危险收尾 | Reconnect、HostReconnect、DevicePolicy测试 |
| 模拟器/TestKit | 自主受控故障/延迟/取消/ACK脚本，无端口/SDK；虚拟时间用于确定性合同，真实时钟用于独立负载 | Simulator、SimulatorHost测试及包消费者；模拟不算报文/现场 |

上表为软件合同接受，不声明公共接口能够覆盖所有未来协议。消息/服务器/codec按实际角色新增可选能力，不能强制套入寄存器读写；无界面旧SDK替代、原生/串口关闭唤醒及协议地址/报文验证仍分别属于P0/P2/P3。

## 本轮重新执行与已有同源证据

- 本轮重新严格构建独立通讯测试：0警告/0错误；408项通过、0失败/0跳过，报告在本地`artifacts/communication-p1-exit/`。只构建自主代码，未编译/装载HSL或SDK。
- 运行时源码基线`536a0d548425114cfa0a9de6700af22520fe6f4b`的[CI48052036721](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/48052036721)已x64/原生ARM64两作业success，各408合同、实际SDK四包四符号、新缓存Console消费、5秒负载及20轮双Host循环完成。x64既有Hosting556通过。源码/API/包/装载/PDB和资源证据各按原报告范围保留。
- 本地同一干净提交的实际四包/四符号、fresh408、新缓存Console、5秒及20轮双Host报告已保存；实际800创建/800销毁，830接受=820ACK+10不确定，资源账目归零。未把5秒当8h。
- 本页新增前公开变更仅为文档，src/tools/tests自536a0d5未变化；原八份PublicAPI与main823571c/2.1.0逐字节一致。1214条新通讯声明仍Unshipped，API分析器及负面变更门禁继续执行。

## API、版本与依赖接续政策

1. 本次接受生命周期、调用所有权、故障分类、质量/世代、容量和写阶段语义。后续变更这些语义必须记录影响、补合同回归；新增协议角色优先新增可选接口/类型。不能通过修改已发布的必实现成员破坏原框架兼容。
2. 源码中的Draft和Unshipped表示通讯API尚未发布；不需要为进入后续开发而把1214条批量转正。正式发布前完成最终API表面/兼容检查，按实际首发范围转入Shipped；P1软件复核与正式发行冻结分别记录。
3. 当前`0.0.0-sdkpreview.g...`仅为隔离验证版本，不作为生产依赖。新通讯包拟随框架下一minor发行线（当前拟2.2.0）对齐；最终版本以P5实际交付范围确定。默认2.1.0及原包门禁不改，未开始发布。
4. 当前受测运行线为net10和Microsoft.Extensions 10.0.15系列；SDK的最低依赖范围不等于接受任意未来major。正式包需给直接依赖明确兼容范围，并核对实际还原图/原生运行；不能无审查地把新SDK需要的Microsoft.Extensions 11提升到现有框架。
5. 具体SDK/运行平台/许可的支持只能由各自证据接受；未通过的SDK不影响独立P1合同回归，也不能因P1通过而自动进入生产包。

## 尚未关闭的项目

P0完整角色/配置接受、独立构建身份和SDK/分发范围仍待核实，因此保留顺序阶段门禁。P2/P3内核与全协议、P4桥接/应用/模板、P5真实WinUI/原生SDK/串口/长稳和双仓main收口未完成。原48799bf八小时观测继续按其准确源码记录，不更换发布物、不将其扩大为当前全部代码/协议的验收。

## 机器化 P1 软件基线门（2026-12-10）

新增闭集profile与独立验证器，将97项受控源码/测试/依赖与包规则、公开边界、许可随包输入、验证器自身、负面测试和CI工作流绑定为SHA256 `4d072698578a3a32a9581a22d8087ea660717fb81f4e26fed607f7cb7a08c717`。门禁要求精确发现并执行408项合同测试，0失败、0跳过；18个关键生命周期/注册/多Host/命令/采集/订阅/重连/模拟器案例不得替换、增删或隐藏。

公开边界门同步加强：Git索引、未跟踪及被忽略的物理文件均受检查；大小写变体、嵌套私有目录、生成目录改名源码、已知来源摘要和任意C#全限定厂商标识均有负面回归。生成目录全部文件至少流式比对已知来源摘要，不把`.gitignore`或本地exclude当安全边界；仅允许忽略目录中的工作区关联文件。

本机Linux x64干净提交`1342e49866561e0909f6c3c9591d0015ce9a18cd`完整门通过：fresh严格构建、408/408、四个真实SDK预览包及符号、独立缓存消费者、5秒负载、20轮双Host生命周期均通过。CI [48348488105](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/48348488105) 在Windows x64与原生Windows ARM64均success；两端普通与SDK预览构建均为408总计、408成功、0失败、0跳过，且各自原生进程架构匹配。x64总报告SHA256为`623b072abc57bb7d8801c286c98811642ef57701e4f5225d67689141882c904d`，ARM64为`6a1436d0f8059659503afad643c43ce26314695a399dc12049b860ba7b1bb9af`。

首次CI [48347789006](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/48347789006) 因路径排序依赖宿主平台而在双架构拒绝，保留为失败证据；改为按统一仓库相对路径排序后才得到上述成功运行。新工作流不使用路径过滤，对每次push、pull request及手动触发都执行x64/原生ARM64矩阵；仓库规则集仍需在最终main合并前单独确认该检查为必需且禁止绕过。

该门只接受`vendor_independent_p1_software_baseline_only`。profile强制P0完成、P1整阶段完成、进入P2、生产发布、稳定API、协议、厂商代码执行、现场、长稳和WinUI接受全部为false；通讯项目继续默认不可打包，1214条API继续Unshipped。它不是正式NuGet、协议/设备、P0分发、8h当前代码、26h授权或P4/P5验收。
