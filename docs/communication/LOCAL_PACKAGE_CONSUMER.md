# 通讯本地验证包与独立 Console 消费者

本入口验证**真正的本地NuGet包还原、发布和运行**，不是ProjectReference冒烟。它只使用自主Abstractions/Runtime/Simulator/TestKit，不含厂商源码或程序集；不是正式通讯包发布、API冻结、P1整阶段、现场或压力/长稳验收。

四个生产通讯工程继续IsPackable=false，原正式打包/API门禁没有修改。独立metadata-only封包工程只作为本地测试容器：装入本次严格构建的真实DLL/PDB，声明精确依赖，不另外编译替代实现。验证feed与正式七包feed完全分开；脚本没有push入口。版本为`0.0.0-local.g{commit}.n{nonce}`，每次不同，不会复用同版本缓存或伪装任何已交付稳定版本。

新增[实际 SDK 预览模式](SDK_PREVIEW_BUILD.md)：加 `--sdk-preview` 后从四个真实 csproj 直接生成 nupkg/snupkg，默认打包状态不变。此模式要求干净提交，拒绝工作区内容与 SourceLink 来源不符；不手写/改写 nuspec。报告明确区分 `actual_sdk_project_pack` 与早期 `metadata_only_validation_wrapper`，两种验证都不算正式发布。

## 执行

在仓库根目录、安装.NET 10和Python后运行：

```text
python tools/Verify-CommunicationPackages.py --platform x64
python -X warn_default_encoding -W error::EncodingWarning -m unittest discover -s tools/tests -p test_communication_packages.py -v
```

ARM64机器使用`--platform ARM64`。脚本运行发布后的Console并要求实际ProcessArchitecture匹配；在x64上交叉发布并不能通过ARM64执行检查。Console使用[官方支持的可移植框架依赖DLL模式](https://learn.microsoft.com/en-us/dotnet/core/deploying/#cross-platform-dll-deployment)，明确SelfContained=false、UseAppHost=false，并由各平台已安装的原生.NET执行。不捆绑框架运行时，不把此项当原生协议SDK/RID验收。当前本地证据为Linux x64；Windows x64与原生Windows ARM64由各自CI独立核对，不能把本地结果写成Win11交互验收。

可指定`--output artifacts/communication-package-my-run`，目录必须不存在；默认使用带时间/随机后缀的仓库artifacts目录。保留失败日志，不覆盖上轮证据。该目录中的consumer工程写入自己的Directory.Build.props/targets/Directory.Packages.props，阻断父级WinUI和中央版本配置继承，只含PackageReference，可以查看实际生成工程与assets证据。

## 证据链

1. 使用新建`--artifacts-path`严格构建四个通讯工程及合同测试，按项目各取唯一DLL，不使用历史src/bin。确认生产工程仍不可打包及库依赖图无UI/厂商。
2. SDK pack生成四个真实nupkg，只白名单对应DLL/PDB、元数据和本地验证README。核对ID/版本、MIT 自主代码许可、RepositoryCommit、net10.0及精确依赖集合。DLL和便携PDB均逐字节比对同次严格构建产物，附SHA256及nupkg SHA512。
3. 独立NuGet.config清空隐式源，自己的四包映射到唯一local feed，上游Hosting及标准依赖来自nuget.org。每次使用新的NUGET_PACKAGES目录，消费者重新还原；不借用默认全局包目录或旧obj。
4. project.assets.json必须只有指定包缓存、无project类型引用，自己的包集合精确为这四个。逐项比较assets content hash、cache sha512 sidecar和实际缓存nupkg字节摘要，避免只信侧文件。
5. 独立Console严格publish，deps中四库仍为package。实际加载的四个程序集须来自发布目录，其SHA256与包/严格构建一致，InformationalVersion包含相同源码commit；记录MVID、实际进程架构。
6. 输出`report.json`与`runtime-report.json`、各阶段日志及生成工程。保存sourceCommitBaseline、worktreeDirty、库源码/项目/根构建/API清单/分析器配置指纹、global.json摘要和实际SDK版本；dirty时不是干净提交快照，不隐瞒本地修改。分析器是私有构建依赖，消费端 assets 若出现 PublicApiAnalyzers 会失败；详见[API清单门禁](API_TRACKING.md)。

## 实际执行的合同

消费者从三个显式PackageReference（Runtime/Simulator/TestKit）得到Abstractions传递依赖，实际装载四库。通过真正Generic Host/DI运行：

- Build/注册不打开模拟设备；另一个默认禁用Host保持Disabled、OpenCalls=0。
- Required模拟设备采集，Optional模拟许可拒绝安全离线，根状态Degraded但Required写入仍可用。此拒绝仅为自主模拟输入，不运行HSL授权实现。
- 写ACK后等独立模拟读取看到实际新值；不把ACK映射为DFUI Applied。
- 第二次写实际改值后断线，结果Indeterminate；原调用与资源收尾后新Generation/ConnectionId，写调用数不因恢复增加，旧Session和改指向新Session的旧OperationId均拒绝。
- 新订阅读到跨重连保留的模拟值，新操作可继续；旧订阅结束。
- Stop后实际IO/命令容量/租约/stream/订阅/预留缓冲全部归零，模拟设备占用解除，根Host完成异步Dispose。

十六项证据测试会拒绝：DLL/PDB非本次构建、额外包文件、错误源码/依赖元数据、ProjectReference或错误缓存、缓存内容被改但sidecar未改、进程架构错误、发布/加载DLL不同、从发布目录外装载、资源未归零及错误源码修订。新增五项覆盖短负载的虚假时长/长稳声明、错误架构、资源/订阅账目、缺失/重复命令回执与资源行；直接核对实际 JSONL，不只信报告中的 PASS。它们是校验器的单测，不替代实际包运行。

可选 `--load-seconds 2..120` 使用同次发布物运行真实时钟的 20 设备/2000 点/60 订阅软件负载。CI 两个平台现各执行 SDK 预览模式和 5 秒短负载，保留包/符号/来源证据；旧 metadata-only 模式仍可回归。详细负载、八小时入口与判定限制见[资源观测说明](LOAD_OBSERVATION.md)。短测不算长稳通过。

## 范围和未完成项

本地最终入口通过：四包真实还原/发布/执行PASS，X64进程，恢复至Generation=2，三次实际模拟写调用，六类停止计数均0；同时全量408项合同通过。严格源构建和消费者构建无警告/错误。CI为两个平台各自从当前源码重新封包/消费，不宣称两个不同构建的包已证明逐字节可重现。

仍需正式可发布API/包设计、完整P1验收、完整资源/压力/8h/26h报告、WinUI真实包交互、P0 SDK/分发权限、厂商闭源内核/全部协议与DFUI桥接。现有Controls/Core默认依赖没有增加通讯层，虚拟机Gallery/Demo入口没有被本工具替换。

最后一次RID定向复验在额外.NET/ASP.NET运行时包下载阶段300秒超时，未计通过、失败目录保留；此处只需BCL层包消费者，改为上述明确的portable DLL配置，并检查assets没有平台框架运行时下载、runtimeconfig确为框架依赖。未关闭NuGet审计或降低警告，厂商SDK/原生RID门禁不受影响。
