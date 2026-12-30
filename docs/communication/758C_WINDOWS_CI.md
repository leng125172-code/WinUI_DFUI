# Windows 模板任务与通讯 SDK 复核 / Windows template tasks and communication SDK review

2026-12-30 UTC · `758c36757479dcc0d5fde3779b497e76cae42861` · [脱敏索引 / Redacted index](758C_WINDOWS_CI.json)

**三次 CI 运行均成功。模板包已包含完成步数修订。** 两种模板的生成日志均可追溯到本次包。#742 的交叉构建镜像可直接核对任务方法和中英文资源。CI 没有提供操作生成应用任务页的证据，中途取消时显示的步数仍需实窗验收。

**All three CI runs passed. The template packages include the completed-step change.** Generation logs for both templates trace back to the packages built in their own runs. The #742 cross-built images allow direct inspection of the task methods and bilingual resources. CI supplied no evidence of interaction with the generated apps' task pages. The count shown after mid-task cancellation still needs a window test.

| 工作流与运行 / Workflow and run | 架构 / Arch | 作业 / Job | 通讯预览版 / Communication preview |
| --- | --- | --- | --- |
| Windows #741 · push · `52681566750` | x64 | `163036636637` | `0.0.0-sdkpreview.g758c36757479.n188bfc4f` |
| Windows #742 · workflow_dispatch · `52681577172` | x64 | `163036677897` | `0.0.0-sdkpreview.g758c36757479.n9b6735e4` |
| Windows #742 · workflow_dispatch · `52681577172` | ARM64 | `163042317157` | `0.0.0-sdkpreview.g758c36757479.nded6b707` |
| SDK #309 · push · `52681566802` | x64 | `163036636680` | `0.0.0-sdkpreview.g758c36757479.nb8086d82` |
| SDK #309 · push · `52681566802` | ARM64 | `163036636996` | `0.0.0-sdkpreview.g758c36757479.n3a13477d` |

三次 CI 运行均为首次尝试。离线复核脚本修正了对命名空间占位符数量及 TRX 文件名大小写的假设，随后两遍完整复核的索引逐字节一致。按运行、提交、大小和 SHA-256 核对 22 份 ZIP，逐条比较 2,036 个展开文件。每次运行的归档数和文件数依次为 #741 7 / 217、#742 13 / 1,731、#309 2 / 88。日志摘录按作业编号、行号和采集时的整份日志摘要配对。复核机未重算完整作业日志，未执行受检程序。

All CI runs succeeded on attempt one. The offline reviewer corrected assumptions about the number of namespace placeholders and TRX filename casing. Two complete passes then produced identical indexes. The review verified 22 ZIPs by run, commit, size and SHA-256 and checked all 2,036 extracted files. ZIP and file counts were 7 / 217 for #741, 13 / 1,731 for #742 and 2 / 88 for #309. Excerpts were matched by job, line number and recorded full-log digest. The review did not independently rehash full job logs or execute the inspected programs.

## 示例任务从源码到应用 / Sample tasks from source to application

修订 `1c79f4a239a9cbcad51509aa73112444b38c992a` 与本次提交的两份任务代码、两份注册文件、两份资源读取类和四份中英文资源逐字节相同。两个包中的这 10 项均匹配对应 Git 文件转成 CRLF 后的内容。两套应用均注册 `sample.task`。源码先报告 0 步，再对每步等待 200 ms，检查取消后报告已完成步数，目标为 10 步。格式分别为 `已完成 {0} / {1} 步` 和 `{0} of {1} steps complete`。

The task change in `1c79f4a` and this commit have identical bytes for two task sources, two registration files, two text helpers and four localized catalogs. All ten files in each package matched the corresponding Git blobs after CRLF conversion. Both apps register `sample.task`. The source reports zero initially, waits 200 ms for each step and checks cancellation before reporting a completed step. The target is ten steps.

| 同版模板包 / Template package `2.2.0` | NuGet 归档 / Artifact | `WinUI.DFUI.Templates.2.2.0.nupkg` SHA-256 |
| --- | --- | --- |
| #741 | `18213420647` | `3c43f94ed0fca4627d1d94d6ef4e187599e944df9acb99bdb99edef72f2bfee3` |
| #742 | `18212407107` | `0dfbb5c5131981e3ed1745177e6307da3b84e0a18c4a29f25c88959cae48b9d1` |

两个 Windows 运行的 x64 作业各生成 10 个 x64 和 10 个交叉 ARM64 变体。#742 另在原生 ARM64 下生成 10 个。每组包括两种模板各 5 个变体。逐项核对 50 份生成、还原、构建和发布记录。索引 `taskEvidence.generatedBuilds` 将每个变体对应到包、日志、还原图及应用 DLL 摘要。任务源码摘要按命名空间替换重建，CI 未逐个归档生成后的源码。

Each Windows x64 job generated ten x64 and ten cross-targeted ARM64 variants. #742 built ten additional variants on native ARM64. Each set contains five variants per template. Generation, restore, build and publish records were checked for all 50 builds. The index links each variant to its package, logs, restore graph and application DLL digest. Per-variant task source hashes were reconstructed by namespace substitution. Generated source files were unavailable for direct comparison.

#742 的 `windows-arm64-probes` 保留了交叉构建的 10 对 EXE 和 DLL。逐个核对 PE 架构、应用名称及 SHA-256，并静态读取任务异步状态机中的延时、取消检查、`TaskProgress`、格式化、进度上报和完成日志指令。10 个 DLL 各自内嵌的两份语言资源共 20 份，与对应模板包条目逐字节相同。其余 40 份构建的应用 DLL 身份取自报告。静态检查无法证明任务在窗口中的运行顺序。

The #742 `windows-arm64-probes` artifact includes ten cross-built EXE and DLL pairs. Each was checked for PE architecture, app identity and SHA-256. Static inspection located the delay, cancellation check, `TaskProgress` lookup, formatting, progress reporting and completion log in the task state machines. All twenty embedded catalogs matched their package entries byte for byte. Application DLL identities for the other 40 builds rely on reports. Static inspection cannot establish the execution sequence in a live window.

源码中，首页显示完成或停止的结果标题。`dfui-app` 的 `ActivityPage` 和 `dfui-workbench` 的 `MonitorPage` 通过任务面板显示进度。任务卡将进度条绑定到 `Snapshot.Progress`，文字绑定到 `Snapshot.Message`。任务服务收到取消请求后拒绝后续进度上报，终结逻辑保留上次接受的消息。若首次上报前即取消，可能还没有步数消息。

In the source, each home page shows an outcome title. The task panel is on `ActivityPage` in `dfui-app` and `MonitorPage` in `dfui-workbench`. The task card binds the bar to `Snapshot.Progress` and text to `Snapshot.Message`. The service rejects new progress after cancellation is requested and retains the last accepted message on completion. A task canceled before its first progress report may have no count yet.

三个 Windows 作业的 Hosting TRX 均包含两个通过的任务用例。测试项目链接 `dfui-app/SampleTask.cs`，成功用例检查进度 1、当前界面语言的 10/10 文案和相同执行编号的日志。取消用例入队后立即请求取消，只检查 `Canceled` 和进度小于 1。TRX 未标明语言。#742 的 ARM64 宿主测试 DLL 包含两份模板的四个语言资源，但仅有一份引用 `AppText.Get` 的示例任务。这些测试未验收生成应用的双语实窗、中途取消后的步数保留或工作台任务操作。

All three Windows Hosting TRX files contain two passing task cases. The fixture links `dfui-app/SampleTask.cs`. The success case checks progress 1, a localized ten-of-ten message and the log for the same execution ID. The other case requests immediate cancellation and checks `Canceled` and progress below 1. The TRX files omit locale. The #742 ARM64 host test DLL embeds four catalogs from both templates but contains only one sample task, using `AppText.Get`. These tests do not verify both languages on screen, retained counts after mid-task cancellation or interactive workbench tasks.

| Hosting 用例时长 / Whole test duration | 正常完成 / Completion | 立即取消 / Immediate cancellation |
| --- | --- | --- |
| #741 x64 | 00:00:02.0284390 | 00:00:00.0033921 |
| #742 x64 | 00:00:02.0192161 | 00:00:00.0037820 |
| #742 ARM64 | 00:00:02.0684502 | 00:00:00.0048795 |

## 原生首窗 / Native first windows

#741 跳过原生 ARM64。三个成功的 Windows 作业各执行两个通讯模块，控制台记录 `winuiLaunched=false`。#742 原生 ARM64 作业第 18 步第 607 行另记 `DFUI_REQUIRE_TEMPLATE_WINDOWS: true`。归档 `18213383890` 的 74 个文件包含 `native-windows.json` 及两组成对的就绪和关闭回执。

#741 skipped native ARM64. Each successful Windows job ran two communication modules with console receipts recording `winuiLaunched=false`. Separately, #742 native ARM64 step 18 line 607 recorded `DFUI_REQUIRE_TEMPLATE_WINDOWS: true`. The 74 files in artifact `18213383890` include `native-windows.json` and two ready and closed receipt pairs.

两套通讯模板由探针重新生成并插桩。系统和进程均为 ARM64，Windows 内部版本 26200。两窗在输入桌面可见且未最小化，根元素均为 1008 × 711 DIP。各核对 55 个包和 5 个 DFUI 库的加载身份。宿主已启动，通讯禁用，设备为 0，六个开关关闭。两次均已停止、释放资源，退出码为 0。插桩发布目录和独立还原图未归档。首窗结果不覆盖 x64、未插桩启动、任务操作、登录、锁定或不同 DPI 下的显示。

The probe regenerated and instrumented both communication templates. OS and processes were ARM64 on Windows build 26200. Both windows were visible and unminimized on the input desktop with 1008 × 711 DIP roots. Each receipt covers 55 packages and five loaded DFUI library identities. Hosts started with communication disabled, zero devices and six switches off. Both stopped, released resources and exited with code 0. Instrumented publish folders and separate restore graphs were unavailable. Window evidence excludes x64, uninstrumented startup, task interaction, sign-in, locking and other DPI settings.

## 包身份与符号 / Package and symbol identities

两份框架归档各含 7 个 NuGet 包和 5 个符号包，均为 `2.2.0`。12 对包文件 SHA-256 不同。模板和字体包内对应条目的原始字节相同。各组 DLL、PDB、MVID 和 Portable PDB 标识均不同，必须保留运行和作业身份。两个 Windows 运行均跳过发布。

Both framework archives contain seven NuGet packages and five symbol packages for `2.2.0`. SHA-256 values differ for 12 package pairs. Corresponding entries inside the template and font packages have identical contents. All five DLLs, PDBs, MVIDs and Portable PDB IDs differ between runs. Keep the run and job identities attached. Both Windows runs skipped publication.

两个 Windows x64 作业第 24 步执行 `Verify-ReleasePackages.ps1` 和 `Test-ReleaseSymbolPairs.ps1`。第 938–940 行记录包验证成功、两种同名 SQLite 程序集接受各自符号且拒绝对方符号。另直接读取 10 对框架、20 对 SDK 和 3 对 DfuiBridge 的 PE 和 Portable PDB。33 对的 CodeView age 均为 1，GUID 与时间戳匹配 `#Pdb` 标识。跨构建或跨 SQLite 提供程序的 4 次直接标识比对均不匹配。

Both Windows x64 jobs ran `Verify-ReleasePackages.ps1` and `Test-ReleaseSymbolPairs.ps1` in step 24. Lines 938–940 recorded successful verification and reciprocal rejection of mismatched symbols for the two identically named SQLite assemblies. Direct inspection of ten framework, twenty SDK and three DfuiBridge pairs confirmed CodeView age 1 and GUID plus stamp matching each Portable PDB ID. Four direct cross-build or cross-provider comparisons all mismatched.

五项 SDK 消费记录各覆盖 159 份 PDB 源文档，反例均报 `CommittedSourceChecksumMismatch`。Windows 作业另各覆盖 24 份桥接文档。PublicAPI 源码清单有 2,372 条已发布声明、1,674 条草案，含框架 17 条、四个可移植库 1,530 条、桥接 127 条。Abstractions 的 3 个 API 和 7 个预览打包反例均被拒绝。两份打包报告均为 `ApiPromotionVerified=false`。

Each SDK consumer covered 159 PDB source documents and recorded `CommittedSourceChecksumMismatch` for the expected negative control. Each Windows job covered 24 more bridge documents. Source PublicAPI lists contain 2,372 shipped declarations and 1,674 drafts across the framework (17), four portable libraries (1,530) and bridge (127). Abstractions rejected three API and seven preview-packaging controls. Both package reports recorded `ApiPromotionVerified=false`.

## 测试、包消费与负载 / Tests, package consumption and loads

Windows 每个成功作业通过 1,257 项 .NET 测试，失败、跳过均为 0。Hosting 557、DfuiBridge 84 逐条核对 TRX。GalleryModel 83、Communication 533 来自作业汇总。SDK 消费端重复执行的 533 项契约测试单列。两个 x64 作业各另通过 153 项 Python 测试。#309 双架构各通过 533 项契约及 65 项 Python 测试。

Each successful Windows job passed 1,257 .NET tests with no failures or skips. Individual TRX results verified 557 Hosting and 84 DfuiBridge cases. Job summaries covered 83 GalleryModel and 533 Communication cases. Consumer reruns of 533 SDK contracts are counted separately. Each Windows x64 job also passed 153 Python tests. Each #309 platform passed 533 contracts and 65 Python tests.

五个成功作业均无工作流警告。两个 Windows x64 作业第 35 步各故意引用互斥 SQLite 包，第 2278、2282 行各一条 `DFUISQL001`，均符合预期。三个 Windows 作业的 SQLCipher 4.5.2 community 探针均记录四次模拟不可用和三次重试，DPAPI 重放和去重通过。每次 12 轮存储检查写入 49,440 条遥测和 192 条审计，遥测丢弃 0。

All five successful jobs had zero workflow warnings. Both Windows x64 jobs intentionally referenced conflicting SQLite packages in step 35. Lines 2278 and 2282 recorded the expected `DFUISQL001` annotations. Each Windows SQLCipher 4.5.2 community probe recorded four simulated unavailability events and three retries. DPAPI replay and deduplication passed. Each 12-round storage check wrote 49,440 telemetry and 192 audit records with zero telemetry drops.

五组消费报告均为 SDK `11.0.101`，短测运行时为 `10.0.16`。各组 4 个 SDK 包内 DLL 的 SHA-256、MVID 和版本均与加载回执匹配，系统和进程架构一致，记录第 2 代、3 次模拟写入和资源释放。#309 缺消费端发布目录和还原图，运行身份依据 `runtime-report.json`。三个 Windows 作业另有消费端还原图和发布字节。Gallery 和 Demo 每个目标各核对 66 个包及零项目引用。桥接模拟各观察 2 条样本、接收 2 条趋势样本、记录 1 个趋势缺口、应用 1 条告警。

All consumer reports identify SDK `11.0.101`, with runtime `10.0.16` for the short loads. The four SDK package DLLs per job matched load receipts by SHA-256, MVID and version. OS and process architectures matched. Receipts show generation 2, three simulated writes and resource release. #309 lacks consumer publish folders and restore graphs. Runtime identity relies on `runtime-report.json`. All three Windows jobs supplied consumer restore graphs and published bytes. Gallery and Demo each verified 66 packages and zero project references per target. Each bridge simulation observed two samples, accepted both into the trend, recorded one gap and applied one alarm.

| 作业 / Job | 确认命令 / Ack | 实际秒数 / Seconds | 提供 / Offered | 交付 / Delivered | 合并 / Coalesced | 丢弃 / Dropped | 其中 FIFO / FIFO drops |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| #741 x64 | 5 | 5.0194356 | 300,000 | 120,000 | 80,000 | 100,000 | 100,000 |
| #742 x64 | 5 | 5.0223231 | 300,000 | 120,000 | 79,000 | 101,000 | 100,000 |
| #742 ARM64 | 5 | 5.0019903 | 300,000 | 116,000 | 80,000 | 104,000 | 100,000 |
| #309 x64 | 5 | 5.0085293 | 300,000 | 116,000 | 80,000 | 104,000 | 100,000 |
| #309 ARM64 | 5 | 5.0711751 | 300,000 | 120,000 | 79,500 | 100,500 | 100,000 |

各组请求运行 5 秒，20 台模拟设备、每台 100 点，标称轮询 100 ms。上表按 60 个订阅统计，含重复分发，与独立的存储遥测统计分开。各生命周期探针另执行 20 轮双宿主测试，10 轮保持写入未完成，创建和释放 800 个会话。830 条接收命令中 820 条已确认，10 条结果不确定。本次未验收 8 小时稳定性、现场设备、授权或真实写入。

Each five-second simulation used 20 devices with 100 points each and a nominal 100 ms interval. Counts include fan-out across 60 subscriptions, separately from storage telemetry. Each lifecycle probe ran 20 dual-host cycles, holding writes in ten cycles. All 800 sessions were released. Of 830 accepted commands, 820 were acknowledged and ten remained indeterminate. Eight-hour stability, physical devices, authorization and field writes were outside scope.
