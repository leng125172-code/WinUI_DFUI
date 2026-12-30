# Windows 与通讯 SDK 验收 / Windows and communication SDK verification

2026-12-30 UTC · `a61425aeb81c5ab5920e15824981cd40e8db6955` · [机器索引 / Evidence index](A614_WINDOWS_CI.json)

**三次运行均在首次尝试成功。仅 #740 记录了两个插桩通讯模板在原生 ARM64 上打开和关闭首窗。** #739 跳过原生 ARM64 作业。两次 Windows 运行均跳过 NuGet 发布。#308 单独验证通讯 SDK。

**All three runs passed on their first attempt. Only #740 recorded first-window startup and shutdown for two instrumented communication templates on native ARM64.** #739 skipped the native ARM64 job. Both Windows runs skipped NuGet publication. #308 covered the communication SDK separately.

| 工作流与运行 / Workflow and run | 架构 / Arch | 作业 / Job | 通讯预览版 / Communication preview |
| --- | --- | --- | --- |
| Windows #739 · push · `52675005603` | x64 | `163015090129` | `0.0.0-sdkpreview.ga61425aeb81c.nb3aa2bf0` |
| Windows #740 · workflow_dispatch · `52675008867` | x64 | `163015106665` | `0.0.0-sdkpreview.ga61425aeb81c.n7b5eb8ec` |
| Windows #740 | ARM64 | `163021259784` | `0.0.0-sdkpreview.ga61425aeb81c.n44be72d7` |
| SDK #308 · push · `52675005646` | x64 | `163015091575` | `0.0.0-sdkpreview.ga61425aeb81c.n39a182b5` |
| SDK #308 | ARM64 | `163015091916` | `0.0.0-sdkpreview.ga61425aeb81c.n2386a93a` |

离线复核两遍，索引逐字节一致。按运行、提交、归档 ID、大小及 SHA-256 核对 #739 的 7 份 ZIP、217 个文件，#740 的 13 份、1,731 个文件，#308 的 2 份、88 个文件。全部 2,036 个展开文件与 22 份归档对应条目一致。作业日志采用脱敏摘录，核对行号与采集时记录的原日志摘要。未独立重算完整日志，未在复核机执行产物。

Two offline passes produced identical indexes. Run, commit, artifact ID, size and SHA-256 matched for 7 ZIPs with 217 files in #739, 13 with 1,731 in #740 and 2 with 88 in #308. All 2,036 extracted files matched their entries across 22 ZIPs. The review checked redacted log excerpts against line numbers and recorded source-log digests. It did not rehash full logs or execute binaries.

## 首窗与模板 / First windows and templates

两个 x64 作业各构建 10 个 x64 变体并交叉构建 10 个 ARM64 变体。#740 在原生 ARM64 上再构建 10 个变体并核对 10 对交叉构建的 EXE 与 DLL。每组 8 个启用认证，2 个免认证。两个模板包的主窗 XAML 与代码隐藏文件均匹配提交源码经 CRLF 转换后的字节。三个 Windows 作业各运行两个通讯模块，控制台记录为 `winuiLaunched=false`、`Disabled`、0 台设备，资源已释放。

Each x64 job built ten x64 and ten cross-targeted ARM64 variants. #740 also built ten on native ARM64 and checked ten cross-built EXE and DLL pairs. Each set had eight variants with authentication and two without. Packaged main-window XAML and code-behind matched the pinned sources with CRLF endings. Each Windows job ran two console module probes with `winuiLaunched=false`, `Disabled`, zero devices and resources released.

#740 原生 ARM64 作业第 18 步第 607 行记录 `DFUI_REQUIRE_TEMPLATE_WINDOWS: true`。独立首窗检查重新生成并插桩 `dfui-app`、`dfui-workbench` 的通讯变体，启用认证且关闭演示认证。归档 `18210886494` 的 74 个文件包含 `native-windows.json` 和两组就绪、关闭回执。

In #740 native ARM64 step 18, line 607 recorded `DFUI_REQUIRE_TEMPLATE_WINDOWS: true`. A separate window probe regenerated and instrumented the communication variants of `dfui-app` and `dfui-workbench` with authentication enabled and demo authentication off. The 74 files in artifact `18210886494` include `native-windows.json` and two pairs of ready and closed receipts.

- 两个进程与系统均为 ARM64，Windows 内部版本 26200。两窗在输入桌面可见且未最小化，根元素已加载，尺寸均为 1008 × 711 DIP。宿主已启动，六个开关关闭，通讯禁用，设备数为 0。关闭后宿主停止并释放，监督任务完成，进程退出码均为 0。
- Both processes and their OS were ARM64 on Windows build 26200. Both windows were visible and unminimized on the input desktop. Loaded roots measured 1008 × 711 DIP. Hosts started with all six switches off, communication disabled and zero devices. Both hosts stopped and disposed, supervision completed, and both processes exited with code 0.
- 每个变体的报告核对了 55 个包及 5 个 DFUI 库的加载身份。复核重建项目、主窗插桩前后源码和通讯模块的摘要。插桩发布目录、独立还原图和带随机标识的 `App.xaml.cs` 未归档，相关摘要仅来自回执。
- Each variant reported 55 checked packages and five loaded DFUI libraries. The review reconstructed hashes for the project, original and instrumented main-window sources and communication module. The instrumented publish folders, separate restore graphs and `App.xaml.cs` with generated IDs were unavailable. Their digests rely on receipts.

首窗证据不覆盖 x64、未插桩启动、截图或 DPI 布局、登录和锁定操作。认证配置不证明授权成功。

First-window evidence excludes x64, uninstrumented startup, screenshots, DPI layout, sign-in and locking. Authentication settings do not establish successful authorization.

## 测试与预期反例 / Tests and expected failures

| 每个成功作业 / Per successful job | .NET | Python | 警告标注 / Warnings | 错误标注 / Errors |
| --- | ---: | ---: | ---: | ---: |
| Windows x64 · #739、#740 | 1,257 | 153 | 0 | 2 × `DFUISQL001` |
| Windows ARM64 · #740 | 1,257 | — | 0 | 0 |
| SDK x64、ARM64 · #308 | 533 | 65 | 0 | 0 |

三个 Windows 作业各通过 Hosting 557、DfuiBridge 84、GalleryModel 83、Communication 533 项，失败和跳过均为 0。前两组逐条核对 6 份 TRX，后两组取自日志汇总。SDK 消费验证重复执行的 533 项契约测试单列，不重复计数。Windows x64 的 Python 分组为 12、15、25、42、24、24、11，第 14 步的 24 项包括模板测试。#308 每个平台 Python 分组为 12、53。

Each Windows job passed 557 Hosting, 84 DfuiBridge, 83 GalleryModel and 533 Communication tests with zero failures and skips. The first two counts came from individual results in six TRX files, the other two from job summaries. The consumer rerun of 533 SDK contracts is recorded separately. Windows x64 Python groups ran 12, 15, 25, 42, 24, 24 and 11 tests, including 24 template checks in step 14. Each #308 platform ran Python groups of 12 and 53.

两个 Windows x64 作业的第 35 步故意同时引用互斥的 SQLite 包。各自第 2278、2282 行的 `DFUISQL001` 正是预期冲突。三个 Windows 作业的 SQLCipher 4.5.2 community 测试均记录 4 次 `fixture unavailable` 和 3 次重试，DPAPI 重放及去重通过。ARM64 日志另有 1 条未送达审计行落盘。各自 12 轮存储验证写入 49,440 条遥测、192 条审计，遥测丢弃为 0。

Both Windows x64 jobs deliberately referenced mutually exclusive SQLite packages in step 35. Lines 2278 and 2282 in each log carry the expected `DFUISQL001` conflict. All three Windows SQLCipher 4.5.2 community probes recorded four `fixture unavailable` events and three retries. DPAPI replay and deduplication passed. The ARM64 log also recorded one persisted undelivered audit row. Each 12-round storage probe wrote 49,440 telemetry and 192 audit rows with zero telemetry drops.

## 包、符号与 API / Packages, symbols and API

两个 x64 框架归档 `18210143010`、`18209793886` 均为 `2.2.0`，各有 7 个 NuGet 包和 5 个符号包。**12 对包文件的 SHA-256 全部不同。** 字体包和模板包的对应条目内容相同。5 组程序集各自的 DLL、PDB、MVID、Portable PDB 标识均不同。按运行和作业成套使用。

Framework artifacts `18210143010` and `18209793886` each contain seven NuGet packages and five symbol packages for `2.2.0`. **All twelve package-file SHA-256 values differ between runs.** Corresponding font and template entries have identical contents. For all five assemblies, DLL bytes, PDB bytes, MVID and Portable PDB ID differ. Keep each run and job together.

两个 x64 作业均由 `Verify-ReleasePackages.ps1` 调用 `ReleaseSymbolIdentity.cs`，工作流另调用 `Test-ReleaseSymbolPairs.ps1`。第 24 步第 938 行均记录包验证通过。第 939、940 行分别确认两种同名 `WinUI.DFUI.Storage.Sqlite.dll` 接受自身符号并拒绝另一种符号。独立读取 10 对框架、20 对可移植 SDK 和 3 对 DfuiBridge 的 PE 调试目录及 Portable PDB。33 对均满足 CodeView age 为 1，GUID 与时间戳组合匹配 `#Pdb` 标识。另将 #739 的两种 SQLite DLL 分别与 #740 同种符号及 #739 另一种符号交叉核对，4 次均因调试标识不符被拒绝。五组 SDK 消费验证的 PDB 源码报告每组覆盖 159 份文档，反例均报 `CommittedSourceChecksumMismatch`。三个 Windows 作业另各覆盖 24 份桥接文档。未测试调试器或在线源码服务。

Both x64 jobs used `ReleaseSymbolIdentity.cs` through `Verify-ReleasePackages.ps1` and ran `Test-ReleaseSymbolPairs.ps1`. Step 24 line 938 recorded package verification. Lines 939 and 940 confirmed that each `WinUI.DFUI.Storage.Sqlite.dll` accepted its own symbols and rejected its namesake's symbols. Independent inspection of PE debug directories and Portable PDBs covered ten framework, twenty portable SDK and three DfuiBridge pairs. All 33 had CodeView age 1 and a GUID plus stamp matching the `#Pdb` ID. Each #739 SQLite DLL was independently paired with its #740 counterpart’s symbols and the other #739 provider’s symbols. All four debug IDs mismatched. Each SDK source report covered 159 documents and recorded `CommittedSourceChecksumMismatch` for its negative control. Each Windows job additionally covered 24 bridge documents. Debuggers and online source services were outside scope.

源码 PublicAPI 清单有 2,372 条已发布声明。草案共 1,674 条，含框架 17 条、四个可移植库 1,530 条和 DfuiBridge 127 条。Abstractions 的 3 个 API 反例和 7 个预览打包反例均被拒绝。两个框架报告均为 `ApiPromotionVerified=false`，未验收转入已发布清单。

Source PublicAPI lists contain 2,372 shipped declarations and 1,674 drafts across the framework (17), four portable libraries (1,530) and DfuiBridge (127). Abstractions rejected three API and seven preview-packaging negative controls. Both framework reports recorded `ApiPromotionVerified=false`. Promotion to the shipped list remains unverified.

## 包消费与短时负载 / Package consumption and short loads

五组通讯消费报告的 SDK 版本均为 `11.0.101`，短时负载运行时均为 `10.0.16`。库与消费端的源码指纹分别一致，预览版本各异。各作业中 4 个包内 DLL 的 SHA-256、MVID 和版本均匹配从应用目录加载的回执。系统和进程架构一致，均记录第 2 代、3 次模拟写入和资源释放。#308 两份归档 `18209326754`、`18209009790` 缺少消费端发布目录和还原图，运行依据为 `runtime-report.json`。

All five communication consumers reported SDK `11.0.101`, and short loads reported runtime `10.0.16`. Library and consumer source fingerprints matched across distinct previews. Each job's four packaged DLLs matched the application-directory load receipts by SHA-256, MVID and version. OS and process architectures agreed. Every probe reported generation 2, three simulated writes and resource release. SDK #308 artifacts `18209326754` and `18209009790` omit the consumer publish folders and restore graphs. Runtime evidence comes from `runtime-report.json`.

三个 Windows 作业另核对消费端还原图、依赖清单和发布字节。Gallery、Demo 每个目标各核对 66 个包、0 个项目引用及 EXE、DLL，未作桌面操作验收。桥接模拟每次观测 2 条样本、趋势接收 2 条、记录 1 个缺口、应用 1 条告警。

The three Windows jobs also provided restore graphs, dependency manifests and published bytes. Gallery and Demo each verified 66 packages, zero project references and the EXE and DLL per target. Desktop interaction was outside scope. Each bridge simulation observed two samples, accepted both into the trend, recorded one gap and applied one alarm.

| 模拟负载 / Simulation | 实际秒数 / Seconds | 提供 / Offered | 交付 / Delivered | 合并 / Coalesced | 丢弃 / Dropped | 其中 FIFO 丢弃 / FIFO drops |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| #739 x64 | 5.0161427 | 300,000 | 118,100 | 80,000 | 101,900 | 100,000 |
| #740 x64 | 5.0798722 | 306,000 | 120,000 | 80,000 | 106,000 | 102,000 |
| #740 ARM64 | 5.1021866 | 306,000 | 120,000 | 80,000 | 106,000 | 102,000 |
| #308 x64 | 5.1063682 | 306,000 | 120,000 | 80,000 | 106,000 | 102,000 |
| #308 ARM64 | 5.0813401 | 306,000 | 120,000 | 80,000 | 106,000 | 102,000 |

每组请求运行 5 秒，20 台模拟设备各 100 点，标称轮询 100 ms，5 条命令全部确认。上表按 60 个订阅计数，含重复分发，须与存储遥测分开。独立生命周期探针每组执行 20 轮，每轮 2 个宿主，其中 10 轮保持写入未完成。共创建并释放 800 个会话，830 条已接收命令中 820 条已确认、10 条结果不确定。未验收 8 小时稳定性、真实设备或现场写入。

Each five-second run used 20 simulated devices with 100 points each and a nominal 100 ms poll interval. All five commands were acknowledged. The table counts deliveries across 60 subscriptions, including fan-out, separately from storage telemetry. Each lifecycle probe ran 20 two-host cycles with writes held in ten cycles. All 800 sessions were disposed. Of 830 accepted commands, 820 were acknowledged and ten remained indeterminate. Eight-hour stability, physical devices and field writes were outside scope.
