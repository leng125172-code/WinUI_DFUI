# Windows CI · e94f24a2

`e94f24a2b39222664271848410f8614e515ba9ea` · 2026-12-29 UTC · 两次均为首次运行 / Attempt 1 for both runs

两次 Windows 工作流均通过。**只有 #729 在原生 ARM64 上打开了两个插桩通讯模板的首窗。** [脱敏索引](E94_WINDOWS_CI.json)按运行和架构列出作业编号、测试记录及归档、包、程序集和窗口回执的 SHA-256。作业行号来自脱敏日志摘录。

Both workflows passed. **Only #729 opened the two instrumented communication templates on native ARM64.** The [redacted index](E94_WINDOWS_CI.json) groups job IDs, test evidence and SHA-256 digests by run and architecture. Job line numbers refer to redacted log extracts.

| 运行 / Run | 作业平台 / Job platform | 通讯预览包 / Communication preview | 归档及文件 / ZIPs and files |
| --- | --- | --- | --- |
| #728 · `52616699839` · push | x64 | `0.0.0-sdkpreview.ge94f24a2b392.nabc5838b` | 7 ZIP · 217 |
| #729 · `52616701890` · workflow_dispatch | x64 | `0.0.0-sdkpreview.ge94f24a2b392.n1e6d57d4` | 13 ZIP · 1,731，含 ARM64 / includes ARM64 |
| #729 · 同次运行 / same run | ARM64 | `0.0.0-sdkpreview.ge94f24a2b392.n6c1de763` | 已计入上行 / included above |

逐份核对归档所属运行、提交、大小、SHA-256 和解压文件，20 份归档、1,948 个文件均匹配。每次运行各有 7 个 `2.2.0` 包和 5 个符号包。两次运行的 12 个同名归档摘要全部不同，包内 5 个 DLL 和 5 个 PDB 也不同。字体包、模板包的各成员字节相同。#729 两个平台共用本次的 `2.2.0` 包，分别打包通讯预览版。复核时按运行、架构和摘要选包。

All 20 archives matched their run, commit, size and SHA-256 records. All 1,948 extracted files matched the archived bytes. Each run produced seven `2.2.0` packages and five symbol packages. Every same-name archive differed between runs, including all five embedded DLLs and five PDBs. Individual font and template package entries were byte-identical. Both #729 jobs used the #729 stable feed and built separate communication previews. Select artifacts by run, architecture and digest.

## 测试与诊断 / Tests and diagnostics

| 各作业通过数 / Passed per job | Hosting | GalleryModel | Communication | DfuiBridge | 合计 / Total |
| --- | ---: | ---: | ---: | ---: | ---: |
| #728 x64 · #729 x64 · #729 ARM64 | 557 | 83 | 533 | 84 | 1,257 |
| 证据 / Evidence | TRX | 作业日志 / Job log | 作业日志 / Job log | TRX | 0 失败、0 跳过 / 0 failed, 0 skipped |

六份 TRX 逐项核对通过，测试标识和名称在各份内均唯一。打包复跑的 533 项通讯测试只计一次。两次 x64 作业还各运行 139 项 Python 检查，单独计数。三个成功作业均无工作流警告标注。每个 x64 作业的两条 `DFUISQL001` 错误标注来自同一次 SQLite 包冲突反例，第 35 步要求构建失败且出现此诊断。

All six TRX files passed per-result checks with unique IDs and names within each file. The 533 communication tests repeated during packing count once. Each x64 job ran 139 Python checks separately. The three successful jobs recorded zero workflow warning annotations. Each x64 job emitted two `DFUISQL001` error annotations for one SQLite package conflict. Step 35 requires a failed build with that diagnostic.

三个作业都记录了系统与进程架构一致、任务与通知检查通过。存储各运行 12 轮，写入 49,440 条遥测、192 条审计，遥测丢弃 0 条。SQLCipher 测试通过触发器故意阻断审计写入，产生三次重试。ARM64 原始日志还记录了 1 条暂存审计及后续加密重放和去重检查通过。上述运行时日志与工作流警告分开计。

All three jobs recorded matching OS and process architectures and passing task and notification checks. Each storage run completed 12 rounds with 49,440 telemetry writes, 192 audit rows and zero telemetry drops. A SQLCipher fixture blocked audit inserts and caused three retries. The ARM64 log records one deferred audit row and passing encrypted replay and deduplication checks. These runtime messages are separate from workflow annotations.

## 包消费与首窗 / Package consumers and first windows

- 三个作业均以 SDK `11.0.101` 生成 5 个预览包及配套符号包。核对包身份、提交、DLL、PDB 和还原清单。四库消费程序加载的 DLL 与包内一致，模拟写入 3 次后释放资源。桥接消费程序记录 2 个样本、1 个趋势缺口、1 条告警。Demo 和 Gallery 各还原 66 个包、0 个项目引用，发布的 EXE 和 DLL 摘要及 PE 架构均匹配。外部依赖按固定清单与还原记录检查，未取得第三方包原件独立复算。

  Each job packed five previews and matching symbols using SDK `11.0.101`. Checks covered package identity, commit, DLLs, PDBs and restore assets. The four-library consumer loaded the packaged DLLs, simulated three writes and released resources. The bridge consumer recorded two samples, one trend gap and one alarm. Demo and Gallery each restored 66 packages with zero project references. Published EXE and DLL hashes and PE architectures matched. External dependencies were checked against the pinned manifest and restore records. Third-party package archives were unavailable for independent hashing.

- 每次模拟 20 台设备、每台 100 点，名义周期 100 ms，约 5 秒内确认 5 条命令。另做 20 轮双宿主启停，各创建并释放 800 个会话。830 条受理命令中，820 条已确认，10 条停机时结果未定。此处未做 8 小时长稳验收。

  Each simulation used 20 devices × 100 points at a nominal 100 ms interval and acknowledged five commands in about five seconds. Twenty separate two-host cycles created and released 800 sessions per job. Of 830 accepted commands, 820 were acknowledged and ten remained indeterminate at shutdown. Eight-hour qualification is outside these runs.

- 两次 x64 均构建 10 个 x64 变体并交叉构建 10 个 ARM64 变体。#729 另核对交叉发布的 10 对 ARM64 模板 EXE 与 DLL、4 个宿主程序及 2 个数据库驱动。任务、存储和加密存储探针使用本次包内的 DFUI 库。Hosting 测试使用项目引用。原生 ARM64 使用自己的通讯预览包另建 10 个模板。三个作业均执行两个通讯模块，初始禁用，设备数为 0。

  Both x64 jobs built ten variants per target. For #729, PE and digest checks covered ten cross-built ARM64 template EXE/DLL pairs, four app hosts and two database providers. Task, storage and encrypted storage probes matched the packaged DFUI libraries. Hosting tests used project references. The native ARM64 job rebuilt ten templates with its own previews. All three jobs ran both communication modules with communication disabled and no devices.

- #729 原生 ARM64 在 Windows 构建 `26200` 的交互桌面显示 `dfui-app`、`dfui-workbench` 带认证通讯变体，窗口均为 1008 × 711。逐对核对运行、进程、窗口及加载的 5 个库。根控件已加载，宿主已启动，通讯为 `Disabled`，设备数为 0，停止并释放后退出码为 0。首窗使用插桩重编应用，索引分列交叉构建、原生普通构建、插桩构建的应用 DLL 摘要。六个探针输入中两个与 Git 原字节相同，另四个与对应源码改用 CRLF 换行后的摘要一致，索引保留这四份 Git 原始摘要。

  On Windows build `26200`, native ARM64 showed the authentication-enabled `dfui-app` and `dfui-workbench` communication variants on the input desktop at 1008 × 711. Each ready/closed pair matched by run, process and window. Five loaded libraries matched their packages. Both roots loaded, hosts started with communication `Disabled` and zero devices, then stopped and disposed with exit code 0. The index separates cross-built, native and instrumented application DLL hashes. Two probe inputs matched Git bytes directly. Four matched the CRLF form of their Git sources. The index preserves those four original Git hashes.

## API 与范围 / API and limits

两次 x64 解决方案构建均通过 PublicAPI 检查。通讯专项核对四库 1,530 条未发布声明，仅对 Abstractions 执行基线构建和 10 个拒绝反例。DfuiBridge 另有 127 条未发布声明。Core 10 条、Controls 7 条仍待归档，当前基线无法通过正式归档检查。两次运行均跳过版本标签与 main 归属检查及 NuGet 发布，`ApiPromotionVerified=false`。

Both x64 solutions passed PublicAPI analysis. The communication guard checked 1,530 draft declarations in four libraries and exercised the baseline and ten negative cases on Abstractions alone. DfuiBridge tracks 127 further drafts. Core has ten and Controls seven unshipped declarations, so the baseline would fail release promotion. Both runs skipped tag and main ancestry checks and NuGet publication. Both reported `ApiPromotionVerified=false`.

这些运行未验证 x64 模板首窗、免认证实窗、Demo 或 Gallery 交互、PackageSmoke 图形界面、现场读写及历史发布包的二进制兼容性。

These runs exclude x64 template windows, no-auth windows, Demo and Gallery interaction, PackageSmoke UI, field device operations and binary compatibility with earlier releases.
