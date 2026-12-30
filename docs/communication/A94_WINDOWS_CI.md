# Windows CI · a94ec144

`a94ec14421914a61b522384af7d461a7b46f3b3f` · 2026-12-29 UTC · 两次均为首次运行 / Attempt 1 for both runs

**#732 的 x64 作业及 #733 的 x64、原生 ARM64 作业通过。** 只有 #733 在原生 ARM64 上打开了两个插桩通讯模板的首窗。两次工作流均只编译发布 x64 PackageSmoke，未运行 `DFUI_SMOKE_TRENDS`，无法据此确认窄窗趋势或标题修复的实窗效果。

**The x64 job in #732 and both x64 and native ARM64 jobs in #733 passed.** Only #733 opened two instrumented communication templates on native ARM64. Both workflows published the x64 PackageSmoke build. Neither ran `DFUI_SMOKE_TRENDS`. Verifying the narrow-window trend and title fixes requires separate desktop evidence.

## 构建身份 / Build identity

| 运行 / Run | 作业 / Job | 通讯预览包 / Communication preview | 短载 / Short load |
| --- | --- | --- | ---: |
| #732 · push · `52632496484` | x64 · `162874152212` | `0.0.0-sdkpreview.ga94ec1442191.nea2ca4c4` | 5.0596389 s |
| #733 · workflow_dispatch · `52632499747` | x64 · `162874169725` | `0.0.0-sdkpreview.ga94ec1442191.ne1979115` | 5.0523860 s |
| #733 · 同次运行 / same run | ARM64 · `162883697651` | `0.0.0-sdkpreview.ga94ec1442191.ndeae1bcb` | 5.0304991 s |

[脱敏索引](A94_WINDOWS_CI.json)按运行和架构保存归档、测试、包、程序集和首窗回执的 SHA-256。#732 的 7 份归档、217 个文件和 #733 的 13 份归档、1,731 个文件均通过运行归属、大小、摘要和逐文件核对。每个作业的测试与运行时摘录均匹配同一运行、提交、作业、批次及采集阶段记录的源日志摘要，30 行交叠内容逐字相同。复核时只持有脱敏摘录，未重算完整作业日志。

The [redacted index](A94_WINDOWS_CI.json) groups SHA-256 digests by run and architecture. All seven ZIPs and 217 files in #732 and all thirteen ZIPs and 1,731 files in #733 matched the run metadata, sizes, digests and extracted contents. Each pair of test and runtime excerpts agreed on run, commit, job, attempt and recorded source log digest. All 30 overlapping lines matched. Only redacted excerpts were available for review, so full job logs were not rehashed.

每次运行均生成 7 个 `2.2.0` 包及 5 个符号包。两次运行的 12 个同名归档摘要全部不同，包内 5 个 DLL 和 5 个 PDB 也全部不同。字体包与模板包的各成员字节相同。#733 两个平台共用本次的 `2.2.0` 包，各自打包通讯预览版。复核时按运行、架构、摘要选包。

Each run produced seven `2.2.0` packages and five symbol packages. All twelve same-name archives differed between runs, as did all five DLLs and five PDBs inside them. The font and template packages had identical member bytes. Both #733 jobs used the #733 stable feed and built their own previews. Select packages by run, architecture and digest.

## 测试与诊断 / Tests and diagnostics

| 每个成功作业 / Per successful job | Hosting | GalleryModel | Communication | DfuiBridge | 合计 / Total |
| --- | ---: | ---: | ---: | ---: | ---: |
| #732 x64 · #733 x64 · #733 ARM64 | 557 | 83 | 533 | 84 | 1,257 |
| 依据 / Evidence | TRX | 作业摘录 / Job excerpt | 作业摘录 / Job excerpt | TRX | 0 失败、0 跳过 / 0 failed, 0 skipped |

六份 TRX 的计数、逐例结果和标识唯一性均通过核对。打包时复跑的 533 项通讯测试只计一次。每次 x64 另运行 139 项 Python 检查。三个成功作业的工作流警告标注均为 0。每个 x64 作业的两条 `DFUISQL001` 错误标注来自第 35 步同一个预期失败的 SQLite 包冲突反例，必须同时出现非零退出码和此诊断。

Counts, individual outcomes and unique test identities matched across the six TRX files. The 533 communication tests repeated during packing count once. Each x64 job ran 139 additional Python checks. The three successful jobs had zero workflow warning annotations. In each x64 job two `DFUISQL001` annotations came from one deliberate SQLite conflict in step 35. The check requires both a nonzero exit and this diagnostic.

三个作业均记录系统与进程架构一致，任务、通知和 SQLCipher 4.5.2 检查通过。每次存储负载运行 12 轮，写入遥测 49,440 条、审计 192 条，遥测丢弃 0 条。测试触发器主动阻断审计写入并触发三次重试，ARM64 日志还保留了 1 条审计暂存及后续加密重放和去重通过的记录。

All jobs recorded matching OS and process architectures and passing task, notification and SQLCipher 4.5.2 checks. Each storage load ran twelve rounds with 49,440 telemetry writes, 192 audit rows and no telemetry drops. A test trigger blocked audit inserts, causing three retries. The ARM64 log recorded one deferred audit row followed by successful encrypted replay and deduplication checks.

## 包消费及窗口 / Package consumers and windows

- 每个作业以 SDK `11.0.101` 生成 5 个预览包和配套符号包。核对包身份、提交、DLL、PDB 和还原资产。四库程序实际加载自有包内 DLL，完成 3 次模拟写入并释放资源。桥接程序记录 2 个样本、1 个趋势缺口、1 条告警。Demo 与 Gallery 各还原 66 个包，项目引用为 0。发布的 EXE、DLL 摘要和 PE 架构相符。外部依赖按固定清单与还原记录核对，第三方归档未独立复算。

  Each job used SDK `11.0.101` to produce five preview packages and matching symbols. Verification covered package identity, commit, DLLs, PDBs and restore assets. The four-library consumer loaded the packaged DLLs, simulated three writes and released resources. The bridge consumer observed two samples, one trend gap and one alarm. Demo and Gallery each restored 66 packages with zero project references. Published EXE and DLL digests and PE architectures matched. External dependencies were checked against pinned manifests and restore records. Third-party archives were unavailable for independent hashing.

- 每次短载模拟 20 台设备、每台 100 点、名义周期 100 ms，确认 5 条命令。另做 20 轮双宿主启停，各创建并释放 800 个会话。830 条受理命令中 820 条已确认，10 条在停机时结果未定，全部计入核算。此处没有 8 小时长稳结论。

  Each short load simulated 20 devices × 100 points at a nominal 100 ms interval and acknowledged five commands. Twenty separate two-host cycles created and released 800 sessions per job. All 830 accepted commands were accounted for, including 820 acknowledged and ten indeterminate at shutdown. These runs provide no eight-hour qualification.

- 两次 x64 作业均构建 10 个 x64 模板变体、交叉构建 10 个 ARM64 变体。#733 的交叉发布归档另核对 10 对模板 EXE 和 DLL、4 个宿主程序、2 个数据库驱动。任务、存储和加密存储探针使用包内 DFUI 库，Hosting 测试使用项目引用。原生 ARM64 用自身预览包重建 10 个模板。三个作业各执行两个默认禁用通讯的模块，设备为 0。

  Both x64 jobs built ten variants per target. The #733 cross-publish archive supplied ten template EXE/DLL pairs, four app hosts and two database providers for PE and digest checks. Task, storage and encrypted storage probes matched the packaged DFUI libraries. Hosting tests used project references. Native ARM64 rebuilt ten templates with its own previews. Each job exercised both generated communication modules with communication disabled and no devices.

- #733 在 Windows 构建 `26200` 的交互桌面显示 `dfui-app` 与 `dfui-workbench` 带认证通讯变体，均为 1008 × 711。两组首窗与关闭回执逐对匹配，加载的五个库与包一致。根控件已加载，宿主启动后通讯为 `Disabled`，设备为 0，停止、释放后退出码均为 0。索引区分交叉构建、原生普通构建和实窗插桩应用 DLL。六个探针输入中两个匹配 Git 原始字节，另四个匹配对应 Git 文件的 CRLF 版本，保留原始 Git 摘要。

  On Windows build `26200`, both authentication-enabled communication variants appeared on the input desktop at 1008 × 711. Each ready/closed pair matched by run, process and window. Five loaded libraries matched the packages. Roots loaded, hosts started with communication `Disabled` and zero devices, then stopped and disposed with exit code 0. The index separates cross-built, native and instrumented application DLLs. Two probe inputs matched Git bytes directly and four matched their CRLF forms. The original Git hashes are retained.

## API 与范围 / API and limits

两次 x64 解决方案构建均通过 PublicAPI 检查。通讯专项核对四库 1,530 条未发布声明，仅在 Abstractions 上构建基线并拒绝 10 个反例。DfuiBridge 另有 127 条未发布声明。Core 10 条、Controls 7 条仍待归档，当前基线无法通过正式归档检查。两次运行均跳过版本标签、main 归属检查和 NuGet 发布，`ApiPromotionVerified=false`。

Both x64 solution builds passed PublicAPI analysis. The communication guard checked 1,530 draft declarations across four libraries and exercised the baseline and ten negative cases on Abstractions alone. DfuiBridge tracks another 127 drafts. Core has ten and Controls seven unshipped declarations, so the baseline would fail release promotion. Both runs skipped tag and main ancestry checks and NuGet publication, with `ApiPromotionVerified=false`.

这些工作流未验证 x64 模板首窗、免认证实窗、Demo 或 Gallery 交互、PackageSmoke 图形界面、现场读写或与历史发布包的二进制兼容性。

These workflows exclude x64 template windows, no-auth windows, Demo or Gallery interaction, PackageSmoke UI, field device operations and binary compatibility with earlier releases.
