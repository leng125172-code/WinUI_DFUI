# Windows CI · 8358d3a2

`8358d3a207f9fe03fd87bd982d4a93fd58199bf6` · 2026-12-29 – 2026-12-30 UTC · 首次运行 / Attempt 1

**#734 和 #735 均通过。** 三个成功作业各通过 1,257 项 .NET 测试。只有 #735 在原生 ARM64 上打开并关闭两个带认证的插桩通讯模板窗口。图形 PackageSmoke 在两次 x64 作业中仅完成编译。

**Both runs passed.** Each of the three successful jobs passed 1,257 .NET tests. Only #735 opened and closed two instrumented, authentication-enabled communication templates on native ARM64. Both x64 jobs compiled the graphical PackageSmoke consumer without running its UI.

| 运行 / Run | 平台 / Platform | 通讯预览版 / Communication preview | 归档数与文件数 / ZIPs and files |
| --- | --- | --- | --- |
| #734 · `52638051966` · push | x64 | `0.0.0-sdkpreview.g8358d3a207f9.n276e077e` | 7 · 217 |
| #735 · `52638053953` · workflow_dispatch | x64 | `0.0.0-sdkpreview.g8358d3a207f9.n2c83d1fe` | 13 · 1,731，含 ARM64 / includes ARM64 |
| #735 · 同次运行 / same run | ARM64 | `0.0.0-sdkpreview.g8358d3a207f9.n48ea5df4` | 已计入上行 / included above |

[脱敏索引](835_WINDOWS_CI.json)按运行和平台列出作业、日志行号和 SHA-256。20 份 ZIP 的运行、提交、大小和摘要均匹配，逐一比对了 1,948 个展开文件。对照采集时记录的完整日志摘要，核对两组摘录的行号和交集内容，三个作业分别有 11、11、8 行重合。离线复核未重新取得完整作业日志。

The [redacted index](835_WINDOWS_CI.json) lists jobs, line numbers and SHA-256 values by run and platform. All 20 ZIPs matched their run, commit, size and digest. All 1,948 extracted files matched archived bytes. The two extracts for each job agreed on the recorded full-log digest and on 11, 11 and 8 shared lines respectively. Full job logs were unavailable for independent rehashing.

## 短测和首次复核差异 / Short load and first review discrepancy

| 作业 / Job | 实测秒数 / Seconds | 受理 = 确认 = 唯一回执 / Accepted = acknowledged = unique receipts | 送达 / Delivered | 合并 / Coalesced | 丢弃 / Dropped |
| --- | ---: | ---: | ---: | ---: | ---: |
| #734 x64 | 5.0011814 | 4 | 116,000 | 80,000 | 104,000 |
| #735 x64 | 5.0450182 | 5 | 120,000 | 80,000 | 100,000 |
| #735 ARM64 | 5.056211 | 5 | 120,000 | 79,000 | 101,000 |

**首次离线复核在 #734 停止。** 复核工具误把请求的 5 秒当作固定 5 条回执。该提交的 `Verify-CommunicationPackages.py` 第 409–434 行要求达到请求时长，回执数大于零、标识唯一、逐条已确认，且与受理和确认数一致。按该规则重核原件，三组均匹配。索引保留了首次复核脚本和失败日志的摘要。两次 CI 均未重跑。

**The first offline review stopped at #734.** The local verifier assumed five receipts for a five-second run. Lines 409–434 of the pinned `Verify-CommunicationPackages.py` require the full duration, a positive count, unique IDs, acknowledged receipts and matching accepted and acknowledged totals. All three sets matched those criteria on the original inputs. The index preserves digests of the initial verifier and its failure log. Both CI runs remained on attempt 1.

每组模拟 20 台设备、每台 100 点，名义轮询周期 100 ms。每组 60 个订阅共收到 300,000 次投递，逐项核对送达、合并与丢弃，释放后缓冲为空。未读取的 20 个 FIFO 订阅每组合计丢弃 100,000 次。#734 快、慢订阅另各丢弃 2,000 次，#735 ARM64 慢订阅另丢弃 1,000 次。这些计数按订阅累加，同一样本可分发给多个订阅。

Each simulation used 20 devices with 100 points each and a nominal 100 ms poll interval. Across 60 subscriptions, all 300,000 offers per job reconciled with delivered, coalesced and dropped counts. Buffers were empty after disposal. The 20 unread FIFO subscriptions accounted for 100,000 drops in each job. Fast and slow subscriptions each dropped 2,000 more in #734. Slow subscriptions dropped 1,000 more on #735 ARM64. The same sample can contribute to several subscription totals.

每个作业另做 20 轮双宿主启停，创建和释放各 800 个会话。受理 830 条命令，确认 820 条，停机时 10 条结果未定。独立存储测试各完成 12 轮，写入 49,440 条遥测和 192 条审计，遥测丢弃为 0。三次短测均未达到 8 小时资格验收时长。

Each job also completed 20 two-host cycles and released all 800 sessions. Of 830 accepted commands, 820 were acknowledged and ten remained indeterminate at shutdown. The separate 12-round storage test wrote 49,440 telemetry records and 192 audit rows per job with zero telemetry drops. None of these short runs qualified for eight-hour acceptance.

## 测试与诊断 / Tests and diagnostics

| 每个成功作业 / Each successful job | Hosting | GalleryModel | Communication | DfuiBridge | 合计 / Total |
| --- | ---: | ---: | ---: | ---: | ---: |
| 通过 / Passed | 557 | 83 | 533 | 84 | 1,257 |
| 证据 / Evidence | TRX | 日志 / Log | 日志 / Log | TRX | 0 失败、0 跳过 / 0 failed, 0 skipped |

逐项核对六份 TRX，每份内的测试标识和名称均唯一。通讯测试在打包时复跑，计一次。两次 x64 作业另各通过 139 项 Python 检查。三个作业的操作系统和进程架构一致，任务与通知探针通过，工作流警告标注均为 0。

All six TRX files passed per-result checks with unique IDs and names in each file. Communication tests repeated during packaging count once. Each x64 job separately passed 139 Python checks. OS and process architectures matched in all three jobs. Task and notification probes passed with zero workflow warning annotations.

两个 x64 作业均在第 35 步故意混用冲突的 SQLite 包，要求构建失败并出现 `DFUISQL001`。各有两条错误标注，均位于第 2,247 和 2,251 行。SQLCipher 测试另以触发器阻断审计写入，每个作业重试三次。ARM64 日志记录暂存 1 条审计。三个作业的加密重放与去重检查均通过。

Step 35 of each x64 job deliberately combined conflicting SQLite packages and required the build to fail with `DFUISQL001`. Each job reported two error annotations at lines 2,247 and 2,251. A separate SQLCipher trigger blocked audit writes and caused three retries per job. The ARM64 log recorded one deferred audit row. All three jobs passed encrypted replay and deduplication checks.

## 包身份和消费 / Package identity and consumption

- 每次运行各有 7 个 `2.2.0` 包和 5 个符号包。两次运行的 12 个同名包摘要全部不同，包内 5 个 DLL 与 5 个 PDB 也不同。字体和模板包的成员字节相同。#735 的两个平台共用该次运行的稳定包，通讯预览包各自构建。复算需按运行、平台和摘要选包。

  Each run produced seven `2.2.0` packages and five symbol packages. All 12 same-name archive hashes differed across runs, as did five embedded DLLs and five PDBs. Font and template entries matched byte for byte. Both #735 jobs used the #735 stable feed and built their own communication previews. Select packages by run, platform and digest.

- 每个作业以 SDK `11.0.101` 生成 5 个预览包及对应符号包，核对提交、包标识、DLL、PDB 和还原记录。消费程序从应用目录载入的四个库与包内一致，完成 3 次模拟写入并释放资源。桥接消费程序记录 2 个样本、1 个趋势缺口和 1 条告警。Demo 和 Gallery 各还原 66 个包、0 个项目引用，发布的 EXE 与 DLL 摘要及 PE 架构均匹配。第三方依赖按清单和还原记录核对，未独立重算第三方原包。

  Each job built five previews with matching symbols using SDK `11.0.101`. Checks covered commit, identity, DLLs, PDBs and restore records. The consumer loaded four matching libraries from the application directory, simulated three writes and released resources. The bridge recorded two samples, one trend gap and one alarm. Demo and Gallery each restored 66 packages with zero project references. Published EXE and DLL hashes and PE architectures matched. Third-party checks used manifests and restore records without independently hashing external archives.

## 模板与原生首窗 / Templates and native windows

两个 x64 作业各构建 10 个 x64 变体，另交叉构建 10 个 ARM64 变体。#735 核对 10 对交叉构建的 ARM64 模板 EXE 与 DLL、4 个应用宿主和 2 个数据库驱动。任务、存储和加密存储探针使用包内 DFUI 库，Hosting 测试使用项目引用。原生 ARM64 另建 10 个模板。三个作业均执行两个通讯模块，起始状态为 `Disabled`，设备数为 0。

Each x64 job built ten x64 variants and cross-built ten ARM64 variants. #735 checked ten cross-built ARM64 template EXE and DLL pairs, four application hosts and two database providers. Task, storage and encrypted storage probes used packaged DFUI libraries. Hosting tests used project references. Native ARM64 built ten additional templates. All three jobs executed both communication modules with state `Disabled` and zero devices.

#735 在 Windows ARM64 构建 `26200` 的交互桌面显示 `dfui-app` 和 `dfui-workbench` 通讯首窗，尺寸均为 1008 × 711。按运行、进程和窗口配对启动与关闭回执，逐项匹配 5 个加载库。根控件已加载，宿主已启动，通讯禁用，设备数为 0。两个宿主均停止并释放资源，退出码为 0。索引分别列出交叉、原生和插桩构建的应用 DLL 摘要。6 个探针输入中 2 个与 Git 原字节相同，4 个与源码转成 CRLF 后的摘要相符。

On Windows ARM64 build `26200`, #735 displayed both `dfui-app` and `dfui-workbench` communication windows on the input desktop at 1008 × 711. Ready and closed receipts matched by run, process and window. Five loaded libraries matched their packages. Both roots loaded and both hosts started with communication disabled and zero devices, then stopped and released resources with exit code 0. The index separates cross-built, native and instrumented application DLL digests. Two probe inputs matched Git bytes directly. Four matched the CRLF form of their source files.

## PublicAPI 与范围 / PublicAPI and scope

两次 x64 构建均通过 PublicAPI 检查。通讯专项核对四库 1,530 条未发布声明，基线构建和 10 个拒绝反例仅覆盖 Abstractions。DfuiBridge 另有 127 条未发布声明。Core 和 Controls 尚有 10 条和 7 条待归档。两次运行均跳过版本标签及 main 归属检查和 NuGet 发布，`ApiPromotionVerified=false`。

Both x64 builds passed PublicAPI checks. The communication guard covered 1,530 unshipped declarations across four libraries. Only Abstractions underwent a baseline build and ten negative cases. DfuiBridge has another 127 unshipped declarations. Core and Controls have ten and seven awaiting promotion. Both runs skipped version-tag and main ancestry checks and NuGet publication, with `ApiPromotionVerified=false`.

这两次运行未验收 x64 或免认证模板首窗、登录界面布局、Demo 和 Gallery 版本显示、PackageSmoke 的语言切换与趋势图零宽恢复、现场设备读写及历史包二进制兼容性。

These runs leave x64 and no-auth template windows, sign-in layout, Demo and Gallery version displays, PackageSmoke language switching and zero-width plot recovery, field device operations and backward binary compatibility unverified.
