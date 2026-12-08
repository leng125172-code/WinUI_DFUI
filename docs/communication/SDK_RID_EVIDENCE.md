# P0：SDK/RID 来源证据

固定来源 HSL 13.0.4，SHA256 以来源清单为准。本表是静态事实与后续验证门槛，不是运行支持声明；不改变用户已确认的源码二改许可或私有保管要求。

| 模块 | 已见事实 | 当前结论与后续验证 |
| --- | --- | --- |
| S7Plus / OpenSSL | `Core/Security/OpenSslNative.cs:9–25` 使用 `#if true` 的 UInt64 size_t 和 `libcrypto-3-x64.dll` / `libssl-3-x64.dll`；导入 Cdecl；S7Plus 调用 OpenSslConnect | 不是 RID 自适应加载；固定归档未附 OpenSSL DLL。保留协议，核对 OpenSSL 来源/许可、x64/ARM64 资源、ABI 和生命周期后再做具体适配，不能假设 ARM64 可直接加载 x64 DLL |
| TwinCAT ADS 插件 | net462 / AnyCPU，依赖 `Beckhoff.TwinCAT.Ads` 4.4.78 的 `lib/net462/TwinCAT.Ads.dll`；SDK DLL 未附在归档 | 需要恢复依赖并评估当前 API/目标框架、运行环境及分发条款。AnyCPU 不证明原生依赖可在任意架构运行，也不意味着核心 HSL 的其他 ADS 实现一并不可用 |
| OPC UA 插件 | net462，附 Opc.Ua.Core、Client、ClientControls、Configuration、OpcUaHelper 五 DLL；引用包含旧程序集版本，无现代 RID 组织 | 文件存在不等于 net10 或无 UI 运行兼容。先核对所需 API/引用图和许可，不把 UI ClientControls 混进无界面运行层；保留能力，评估无 UI 依赖或兼容方案 |
| Modbus 插件 | MyModbus 主要提供构帧/解析入口，无自身连接所有权 | 目录项应登记 CodecPlugin / HostProvidedTransport，不误当独立可连接客户端；底层 transport 由宿主管理 |
| 通用标准内核 | 原工程 net45/netstandard2.0/netstandard2.1，声明 Newtonsoft.Json 13.0.1 与标准目标下的 System.IO.Ports 6.0.0 | 尚未构建/装载厂商库；标准目标/托管代码不证明串口运行依赖覆盖全部 RID。后续核查实际包资产/设备/关闭唤醒 |

固定归档共有六份动态库：上述 OPC UA 五 DLL 及旧 Demo 的 zxing.dll；未发现 OpenSSL 或 TwinCAT SDK DLL。此结论仅针对本次固定归档，不能推断用户整台虚拟机没有其他安装。

用户许可允许二改但禁止开源，厂商内容和依赖评估产物保持在私有伴生仓库；不得删除授权校验、用空实现跳过 SDK、或删协议来过验收。派生 NuGet 如发布仍须满足 [发布门禁](HSL_NUGET_RELEASE_REQUIREMENTS.md)。

这些约束属于具体驱动/插件集成门槛，不是独立 BCL 合同、Generic Host 运行时和模拟器必须引用的依赖。独立底座可先验证，但 P0/P2/P3 不得因此整体标记通过。

## 2026-12-08 Win11 只读位置探针（有限范围）

额外检查了预设OpenSSL/Beckhoff/TwinCAT/Git安装位置、Tools及匹配NuGet缓存目录；本次实际存在并枚举的根只有`C:\Tools`，未找到目标SDK DLL，扫描错误0，未截断。该探针只按目标文件名筛选，并在命中时读取PE/版本/摘要；不执行SDK、不读取授权内容、不改安装或DMS设置。原归档内的OPC UA附件事实不变，归档不因未解压到本次已扫根就消失。

这是有限路径核对，不是整台虚拟机的穷举或缺失证明。前两次无效探针（过滤未生效/解析错误）不计入证据；有效范围/结果保存在私有本地产物中。OpenSSL原生资产、ADS依赖恢复、OPC UA引用图及各自分发许可仍需进一步核实，不能标记SDK运行支持通过。

## 2026-12-08 二进制声明依赖核查

新增自主、无UI的静态PE元数据读取工具，在摘要/大小/路径校验后读取归档内6个DLL；不装载程序集、不执行目标代码或原生模块。已确认OPC UA附带helper本身及Configuration都声明WinForms/绘图引用，helper还引用ClientControls；因此单独删除ClientControls不足以证明无UI依赖。所需无UI替代链、旧附件许可和运行兼容仍待验证，不删除OPC UA能力。

另从官方NuGet恢复[Beckhoff.TwinCAT.Ads 4.4.78](https://www.nuget.org/packages/Beckhoff.TwinCAT.Ads/4.4.78)，仅用于静态审查，不改变原归档“未附ADS DLL”的事实。包SHA512与NuGet HTTPS blob元数据一致，尚未做包签名验证。nuspec声明MIT，但不能推导独立TwinCAT安装/路由器原生组件也已获分发权。恢复的旧SDK同样声明WinForms引用与路由器原生导入，不接受为未经修改的net10/无UI/原生ARM64运行依赖。下一步应保留插件操作能力并验证合适的无UI SDK迁移。

[OpenSSL官方Windows构建说明](https://raw.githubusercontent.com/openssl/openssl/openssl-3.5/NOTES-WINDOWS.md)提供x64和ARM64构建目标，[官方来源页](https://openssl-library.org/source/)说明3+系列采用Apache 2.0；本轮没有构建/供应OpenSSL资产或验证现有PInvoke ABI，不能据此标记S7Plus运行通过。当前上游OPC SDK的许可信息也不能自动套用到旧的、不透明的附件。

工具只输出声明引用/PE/CLR标志与PInvoke模块名，不证明CLR绑定、原生依赖闭包、强名称签名或实际架构执行；无托管元数据的PE显式拒绝，输出不允许覆盖输入或manifest。详细二进制元数据、来源/摘要回执及35项本地检查（全部通过，无跳过）保存在私有伴生仓库。任何声明UI引用均保留为迁移门槛，不混入公开无UI包。厂商编译/合同/报文/硬件仍NotRun，P0整体未完成。

## 无UI迁移候选接续（尚未选用）

已固定并静态检查官方[ADS 7.0.453](https://www.nuget.org/packages/Beckhoff.TwinCAT.Ads/7.0.453)与[OPC UA Client 2.0.3](https://www.nuget.org/packages/OPCFoundation.NetStandard.Opc.Ua.Client/2.0.3)包，存来源/SHA512及精确net10资产。两个选定DLL均未发现已知直接Forms/绘图引用；尚未检查完整依赖闭包、编译或执行SDK，不据此声明整链无UI/原生ARM64支持。

ADS候选在客户端类型、句柄类型、异步结果和数组/字符串参数方面需要显式迁移；不能仅替换DLL。OPC候选的精确net10组声明Microsoft.Extensions 11依赖，当前框架受测基线为10.0.15，必须做兼容性验证或寻找适当替代，未自动升级/降级依赖。两包许可声明与acceptance要求已单独记录，不扩展到旧附件或独立原生组件。

新增离线候选包审核器检查固定摘要、ID/版本、ZIP路径/大小/数量、license及精确TFM，分别记录lib/ref资产和原始依赖范围，不运行包targets或解析成“闭包已通过”。47项本地工具/目录检查通过，无跳过；两个真实候选包在该有限静态范围通过，生产选用与运行/协议验收均仍为否。详情仅留私有目录，不覆盖原13.0.4固定输入。

## ADS 真实包编译与依赖接续（2026-12-08）

私有伴生仓库新增独立、无入口的编译探针，使用实际官方 ADS 7.0.453 与 Host 10.0.15 包，不引用本地厂商工程/DLL。隔离缓存首次还原后，35包锁定还原与Release严格编译通过，0警告/错误；涵盖连接/关闭、uint句柄、同步数组/字符串及带取消参数的异步结果形状。异步Value可能为空已在探针返回类型中明确，没有压制编译警告。它没有被调用、没有构造客户端/启动Host/连接设备，不是已完成的HSL适配器，也不证明全部类型/维度/取消/写阶段语义。

逐包区分原始nupkg SHA512与NuGet签名包contentHash；使用可信.NET SDK附带的NuGet接口验证全部35包的CMS数学签名和签名ZIP完整性，再匹配锁文件、缓存元数据及所选载荷。真实签名包的单字节篡改被明确拒绝且未生成通过回执。此结果**不等于证书信任链、撤销/有效期或分发权限已独立接受**；也不追溯扩大到OPC候选/旧附件。五个选中的微软构建导入先审查后编译，常规微软构建工具/分析器可能执行，SDK客户端代码没有执行。

NuGet资产文件声明的38个编译/运行/RID托管DLL均已静态核对，已知直接UI引用0；但ADS的Abstractions仍声明`TcAmsServer.dll`与`kernel32.dll`，Host所带日志/Windows系统服务资产也有Windows系统原生导入。**未选出native包载荷，不代表没有原生供应要求**。这些动态路径、路由器/ABI、x64/原生ARM64和分发仍待核实；没有将I386托管PE头误作实际架构运行证明。审计不独立重建NuGet选择规则或验证CLR动态绑定。

63项私有工具/目录/完整性检查通过，0失败/跳过。源码、锁文件、专用探针和详细回执仅存私有仓库；原13.0.4输入及原厂授权未修改，未发布通讯包。P0仍未整体关闭，SDK生产选用/协议/设备状态均不提升；原48799bf八小时软件观察继续原进程，不计为本批SDK或新版源码长稳。

## ADS通道澄清与OPC维护版编译接续（2026-12-08）

ADS的`TcAmsServer.dll`声明不能直接解释为所有调用都必然加载原生DLL。固定XML与[官方ChannelPortType文档](https://infosys.beckhoff.com/content/1033/tc3_ads.net/21454555275.html)分别列出TCP loopback、Unix socket和PInvoke通道；[官方.NET路由器文档](https://infosys.beckhoff.com/content/1033/tc3_ads.net/9409008395.html)提供独立路由器选项。尚未部署路由器、执行SDK或证明指定通道不加载原生模块，不能把文档选项记为Windows/native ARM64运行通过；需要原生模式时仍须核对其供应/架构/分发。

新增独立候选[OPC UA Client 1.5.378.196](https://www.nuget.org/packages/OPCFoundation.NetStandard.Opc.Ua.Client/1.5.378.196)，保留原2.0.3候选及其未接受的11系列依赖证据，不替换生产依赖。真实官方包在隔离缓存还原并锁定35包，OPC系列统一1.5.378.196、Microsoft.Extensions统一10.0.15；严格Release编译两次0警告/错误。该本地编译图解决了先前候选的Host系列不一致，不证明运行、设备或完整协议适配。探针没有入口，未调用任何SDK客户端方法。

全部35包签名ZIP完整性/CMS数学签名、原始摘要/内容哈希及所选载荷一致；37个托管资产的已知直接UI引用0。OPC Core仍声明Windows证书API `CRYPT32.dll`，无native包载荷不等于无原生路径。包内MIT通知及接受要求已核对，证书信任/撤销、旧附件与组合分发、原生平台均未独立接受。

私有工具回归65项通过，0失败/跳过；ADS原编译图复验通过，新增两种SDK的根/依赖族独立门禁。旧OPC插件88个公开方法的类型、读写/异步/连接及实际释放要求已保留在私有迁移清单，编译探针不冒充这些行为全部完成。P0仍未关闭，无HSL改造/构建/装载、现场操作、发布或main合并；八小时原进程继续，不回填SDK长稳。

## OpenSSL固定源声明审查（2026-12-08，未构建SDK）

以[官方来源页](https://openssl-library.org/source/)所列3.5 LTS的3.5.10为供应候选，通过GitHub连接器核对[固定发布提交](https://github.com/openssl/openssl/commit/938b2b47eb2a7c2d12fd0f23aa14b560249883ca)，按不可变提交取得并哈希8份许可/构建说明/头文件/导出声明。该SDK源声明Apache-2.0，实际通知及组合交付仍需发布前复核；不是HSL或旧附件的许可替代。完整归档首次下载被截断（44,148,352字节，官方53,337,293字节），gzip EOF且SHA256不一致，已拒绝并保留失败件，未解压/运行。随后按官方长度/ETag限定补取，完整归档53,337,293字节与官方SHA256一致；归档模式审查通过，8份选定文件与固定提交的长度/摘要全部相同，32项导入与9项发现一致。保留首次失败件，未落盘解压或执行SDK代码；此处仅接受字节完整性与选定源输入对应，不等同PGP、原生构建或完整SDK供应验收。

对固定HSL的32项原生导入形成私有逐项审查，发现3项名称在所选官方头文件中为宏、没有对应同名函数导出声明，以及4个声明中6处Windows C long/unsigned long与托管64位类型的宽度差异。[Microsoft类型表](https://learn.microsoft.com/en-us/cpp/cpp/data-type-ranges?view=msvc-170)明确Windows C long为32位。此结果不是实际DLL导出/全部ABI或设备失败证明；后续必须修正绑定或核实兼容shim，并验证目标DLL、分配器/回调/资源与x64/native ARM64，不能只更换DLL名。未修改HSL绑定、未运行OpenSSL构建脚本或原生代码。

Win11只读查询成功；有限的本地C路径和3个预设工具位置未找到相关编译工具，不等于整机穷举缺失。未安装工具、改变PATH/注册表或影响DMS及桌面入口。供应环境和原生构建继续待完成。88项私有工具/目录回归通过，0失败/跳过；结果与SDK运行、协议、现场及长稳状态分开。

## 串口与JSON依赖真实包编译接续（2026-12-08）

原固定工程的JSON13.0.1和标准目标串口6.0.0声明保持不变；另建无入口、无厂商工程引用的独立编译探针，以实际官方[System.IO.Ports10.0.15](https://www.nuget.org/packages/System.IO.Ports/10.0.15)、[Newtonsoft.Json13.0.4](https://www.nuget.org/packages/Newtonsoft.Json/13.0.4)和Host10.0.15验证候选组合，不是生产升级或修改原库。隔离缓存初次还原47包后锁定还原成功，Release严格编译两次0警告/错误；配置/事件/同步字节IO/流异步签名/生命周期及JSON形状均只是未调用的方法，未构造或打开任何串口。

47包摘要、签名ZIP完整性和CMS数学签名与锁文件/缓存/所选载荷一致，5份微软构建导入沿用已审核摘要。34个托管资产已知直接UI引用0；串口的Windows实现声明kernel32导入，Unix实现声明自身原生库。16个原生RID候选资产分别核对摘要、ELF/Mach-O文件头与RID名称的架构对应；没有加载、运行或证明OS依赖/ABI兼容。可移植资产图列出的RID不是本项目通过的平台，AnyCPU/IL PE也不等于ARM64实测。

包内MIT声明及通知要求单独记录；证书信任/撤销、组合分发及SDK实际平台仍未接受。串口同步占用预算、关闭唤醒、事件/流/端口实际释放，以及全源编译和JSON行为兼容仍是后续门槛；有CancellationToken参数不能证明原有同步/Task.Run路径可以取消。厂商源和加密授权未改，原八小时软件观测不计为本批SDK长稳，P0整体继续未完成。本批工具回归结果见[执行进度](COMMUNICATION_PROGRESS.md)。

## Windows SDK 未打开对象运行证据（2026-12-08，有限范围）

新增[自主独立探针](../../tools/communication-sdk-smoke/README.md)，只引用官方 Ports10.0.15、Newtonsoft.Json13.0.4、Host10.0.15，无HSL、DFUI产品库或私有目录依赖。公开源码提交`070d43a2d812b7e38ffd0823739cf6bd9642380c`，8项源码/配置/锁/验证器输入指纹`1105b18defae7669e559da0162011be140258107b4366e4e6ff03e7cd618d903`。本节更新的是新自主SDK实验的执行状态，前批未调用编译探针及厂商协议状态不变。

[SDK CI 48096157693](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/48096157693)两个作业均success：x64 `147582715072`、原生Windows ARM64 `147582715611`。每个作业实际隔离/锁定还原47包、严格publish、执行同源探针及7项证据拒绝测试；OS与进程架构必须同时匹配，错误架构请求退出非零且不写通过报告。两份产物下载后独立复核源码指纹、3个官方签名ZIP固定摘要及实际装载DLL摘要、真实还原源和运行计数，均通过。该结果不是原框架全量双架构验收的替代。

Win11 x64虚拟机（10.0.26300）同源源码ZIP核对后直接使用现有.NET/PowerShell完成锁定还原、严格publish和执行；未安装Python、未更改执行策略。复用了本次首次官方还原建立的隔离缓存，3个根包重新哈希，不冒称再次全新下载；CI两架构使用各自新缓存。返回的8项源码摘要、实际DLL/包摘要和JSON已由Linux验证器独立核对。报告分别保存在`artifacts/communication-sdk-ci-48096157693-{x64,arm64}/`和`artifacts/communication-sdk-vm-1105b18defae/`。

三处运行均证明：注册/Host启动未构造串口；32个未打开串口对象创建32/释放32，96次未打开状态检查通过，事件计数0；两种文化下4项合成JSON检查和坏JSON拒绝通过；选定6个kernel32导出仅解析地址，未调用这些导出。没有端口枚举、Open、Read、Write、BaseStream、监听或设备连接。OS加载器本身正常工作，不表述为整个进程完全没有原生代码执行。

来源校验固定3份已核对官方签名ZIP的完整SHA256，避免将签名包contentHash误当原始ZIP SHA512；缓存旁车和可修改元数据相互一致不足以代替完整字节核对。7项回归包含同时替换ZIP/缓存载荷/旁车的拒绝、错误源、旧指纹、仿真架构、资源计数异常及扩大验收声明。证书信任/撤销未独立接受，托管Windows载荷相同不等于RID原生载荷运行或完整ABI通过。

首轮CI `48095097051`在还原来源门禁被拒绝，未执行SDK；原失败日志保留。检查SDK targets发现隐式工作负载缓存可加入源，现仅在独立探针禁用隐式library-packs/旧fallback，并在验证前保存实际assets图；不放宽源名单，新两架构实际源均只有NuGet.org。虚拟机准备阶段的退出码读取/输入传输失败另留记录，改用直接dotnet调用及带摘要的分块传输，最终正常/错误架构退出码明确核对，失败尝试不计通过。

**未接受范围**：真正串口收发、关闭唤醒、回调drain、原生DLL ABI/支持矩阵、HSL或旧JSON行为兼容、ADS/OPC运行、OpenSSL供应、组合分发与完整驱动。没有修改、构建或执行厂商源码；没有改变生产依赖、Gallery/Demo入口或DMS。P0整体与后续P2～P5继续待完成，不能把此未打开对象实验标为全协议或现场通过。

## OpenSSL原生诊断构建与实际导出复核（2026-12-09）

新增[独立OpenSSL诊断入口](../../tools/openssl-native-smoke/README.md)，只从官方固定3.5.10归档构建SDK，不读取厂商代码/绑定列表。完整归档53,337,293字节及原固定SHA256保持；实际检查并解压6085个成员、131,483,207展开字节，许可摘要通过，无链接或越界条目。源码包解压不是原生运行证据，PGP/组合分发仍未接受。

原生矩阵使用Windows x64和原生Windows ARM64，验证编译器/nmake/dumpbin的实际PE架构，再配置`VC-WIN64A`/`VC-WIN64-ARM`。候选为`shared no-asm no-makedepend`，官方将no-asm定位为诊断选项，本项目不据此选择生产配置。两处实际运行均核对SDK版本3.5.10、C long为4字节及size_t/指针为8字节，执行32轮本地SSL/内存BIO对象与分配释放调用。CI探针核对实际装载模块路径/字节；本机独立复核其认证产物、报告和导出摘要，不声称本机重新装载DLL。无SDK系统安装、持久环境改变或设备连接；不测试握手、证书、完整ABI、泄漏/回调排空或协议。

首轮[CI48101050200](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/48101050200)两架构的检查和Configure通过，已实际核对到原生MSVC工具；随后在原生编译开始前因Windows CreateProcess未按传入子环境PATH寻找裸`nmake.exe`而失败。实际失败日志/配置/工具链回执保留。修正为显式选择核对过的工具绝对路径，并补回归；不降低编译或证据要求。

公开源码`58d20698ef7f3a16d2d9a3625da7c189cf89d3b5`的[原生CI48101868083](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/48101868083)两个作业现均success，x64 `147603052662`、原生ARM64 `147603053491`。各自7项公开测试通过，原生DLL构建、实际装载和有限内存运行报告成功。常规状态缓存曾滞后，已用不缓存的认证API核对终态、源码提交及两个原始ZIP摘要；每个提取文件也与ZIP原字节相同。摘要为x64 `74d5ed1df679f6c1cfe19efebc8953361b7f9cc1b4db0d764983187a3dea5f3f`、ARM64 `c8cb29c48a2df7cb87f8f91b57ca55461e837fa569a760b054068359371ff294`，日志/回执保存在`artifacts/openssl-native-ci-48101868083-*`。

私有实际比对已覆盖每架构全部32条固定导入：均为29条在声明库中存在、3条缺失；两个SDK的libcrypto/libssl分别有5872/603个实际导出。缺失项未删除或假造成功，前批宏/宽度整改义务继续保留。首次解析拒绝了MSVC同名`@ILT`注释，现显式支持并保留其原始注释/名称/序号/RVA，异名、转发器、重复与截断仍拒绝；真实导出文件篡改也退出1且没有通过报告。9项核对测试和全量私有工具111项回归通过，0失败/跳过，严格编码警告作为错误；不据符号存在提升厂商ABI或协议状态。

**编译警告保留**：原始SDK按上游`/W3`配置构建，x64有2348条、ARM64有2382条MSVC警告，MSVC错误0；自主探针另以`/W4 /WX`严格编译，警告/错误均0。SDK警告包含窄化、指针及移位诊断，本批记录计数/类别和日志摘要，没有抑制或改成零警告通过。该结果是诊断候选构建与有限运行证据，不是完整上游测试、零警告SDK发布或生产选择验收。

原614份厂商源码摘要及原8份API字节保持不变；厂商实现和详细符号/来源核对仅留私有仓库。本批未发布SDK或派生二进制，CI只保存自主报告/日志/导出表/SDK许可，不上传DLL/源码；原Gallery/Demo与DMS不变。P0完整配置/依赖闭包、原生/分发及后续阶段门槛继续保留。
