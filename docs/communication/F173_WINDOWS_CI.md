# Windows CI · f173b383

`f173b38376d59d7d25b49aedd66f5528ade26ece` · 2026-12-30 UTC · 首次运行 / Attempt 1

**#736、#737 均通过。#737 在原生 ARM64 上运行了通讯模块，未启用模板首窗检查。** 此提交的模板覆盖范围包括包内源码、生成后的 XAML 结构、构建和模块启停。启动画面、登录与锁定时的实际显示仍需实窗证据。

**Both workflows passed. #737 ran communication modules on native ARM64 with the optional template window check disabled.** The template checks covered packaged sources, generated XAML structure, builds and module lifecycle. Startup, sign-in and lock screens still require visual evidence.

| 运行 / Run | 平台 / Platform | 通讯预览版 / Communication preview | 归档数与文件数 / ZIPs and files |
| --- | --- | --- | --- |
| #736 · `52641871125` · push | x64 | `0.0.0-sdkpreview.gf173b38376d5.n63275b47` | 7 · 217 |
| #737 · `52641873340` · workflow_dispatch | x64 | `0.0.0-sdkpreview.gf173b38376d5.nf856d22f` | 13 · 1,720，含 ARM64 / includes ARM64 |
| #737 · 同次运行 / same run | ARM64 | `0.0.0-sdkpreview.gf173b38376d5.n0b70763a` | 已计入上行 / included above |

[脱敏索引](F173_WINDOWS_CI.json)分列运行、作业、架构、测试行号及 SHA-256。核对 20 份 ZIP 对应的运行、提交、大小和摘要，逐一比较 1,937 个展开文件。三个成功作业的测试及运行时日志摘录各有 11、11、8 行重合，逐行匹配，采集时记录的原日志摘要一致。复核使用摘录，未重算完整作业日志。

The [redacted index](F173_WINDOWS_CI.json) lists run and job IDs, architectures, test lines and SHA-256 values. All 20 ZIPs matched their run, commit, size and digest. The 1,937 extracted files matched the archived bytes. Test and runtime extracts agreed on the recorded source log digest and on 11, 11 and 8 shared lines respectively. Full job logs were unavailable for independent rehashing.

## 模板与首窗范围 / Templates and window coverage

两个模板包中，`dfui-app` 和 `dfui-workbench` 的 `MainWindow.xaml` 及相应代码隐藏文件均与 Git 源码改用 CRLF 后的字节一致。索引保留两种摘要。该提交的 `Verify-Templates.ps1` 第 333–356 行检查生成的 XAML，包括初始标题为空、工作区收起且禁用、启动层跨两行、认证变体的登录层跨两行，以及工作台菜单按钮和会话标签初始隐藏。

In both packages, the `MainWindow.xaml` files and their code-behind for `dfui-app` and `dfui-workbench` matched Git sources after conversion to CRLF. The index preserves both digests. Lines 333–356 of the pinned `Verify-Templates.ps1` check generated XAML for an empty initial title, a collapsed and disabled workspace, two-row startup and sign-in layers where applicable, and a hidden initial workbench menu button and session label.

两个 x64 作业各构建 10 个 x64 变体，另交叉构建 10 个 ARM64 变体。#737 原生 ARM64 再建 10 个变体。每组均有 8 个认证变体和 2 个免认证变体。三个成功作业分别执行两个通讯模块，状态为 `Disabled`，设备数为 0，退出后资源已释放。#737 另核对 10 对交叉构建的 ARM64 模板 EXE 与 DLL、4 个应用宿主和 2 个数据库驱动。

Both x64 jobs built ten x64 variants and cross-built ten ARM64 variants. #737 built another ten on native ARM64. Each set included eight variants with authentication and two without it. All three jobs ran two communication modules with state `Disabled`, zero devices and successful cleanup. #737 also checked ten cross-built ARM64 template EXE and DLL pairs, four application hosts and two database providers.

据调度记录，#737 启用 `verify_native_arm64=true`，设置 `verify_shipped_api=false`，省略了默认关闭的 `verify_arm64_template_windows`。原生作业第 18 步第 607 行记录 `DFUI_REQUIRE_TEMPLATE_WINDOWS: false`。该摘录与测试、运行时摘录的原日志摘要相同。原生模板归档共 63 个文件，控制台模块记录 `winuiLaunched=false`，无 `native-windows.json` 或启动、关闭回执。首次离线复核要求首窗报告，因缺少该文件停止。索引保留该次工具与失败日志摘要，首窗仍标为未验收。

The reported #737 dispatch enabled `verify_native_arm64=true`, set `verify_shipped_api=false` and omitted `verify_arm64_template_windows`, which defaults to false. Native job step 18, line 607 recorded `DFUI_REQUIRE_TEMPLATE_WINDOWS: false`. Its source log digest matches both other extracts. The 63-file native template artifact records `winuiLaunched=false` for the console modules. It contains no `native-windows.json` or ready and closed receipts. The first offline verifier required a window report and stopped when it was absent. The index preserves the verifier and failure-log digests and leaves window acceptance open.

## 测试与诊断 / Tests and diagnostics

| 每个成功作业 / Each successful job | Hosting | GalleryModel | Communication | DfuiBridge | 合计 / Total |
| --- | ---: | ---: | ---: | ---: | ---: |
| 通过 / Passed | 557 | 83 | 533 | 84 | 1,257 |
| 证据 / Evidence | TRX | 日志 / Log | 日志 / Log | TRX | 0 失败、0 跳过 / 0 failed, 0 skipped |

逐项核对六份 TRX，每份内的测试标识和名称均唯一。打包复跑的通讯测试只计一次。两次 x64 作业另各通过 139 项 Python 检查。三个作业的操作系统和进程架构一致，任务与通知探针通过，工作流警告标注均为 0。

Each of the six TRX files passed per-result checks with unique test IDs and names. The communication suite repeated during packing counts once. Both x64 jobs separately passed 139 Python checks each. All three jobs recorded matching OS and process architectures, passing task and notification probes and zero workflow warning annotations.

两个 x64 作业均在第 35 步构造 SQLite 包冲突，要求构建失败并报告 `DFUISQL001`。#736 的两条错误标注在第 2,247、2,251 行，#737 在第 2,263、2,267 行。SQLCipher 测试另以触发器阻断审计写入，每个作业重试三次。ARM64 日志记录暂存 1 条审计，三个作业的加密重放与去重检查均通过。

Step 35 of both x64 jobs deliberately combined conflicting SQLite packages and required a failed build with `DFUISQL001`. The two error annotations appeared at lines 2,247 and 2,251 in #736 and 2,263 and 2,267 in #737. A separate SQLCipher trigger blocked audit writes, causing three retries per job. The ARM64 log recorded one deferred audit row. All three jobs passed encrypted replay and deduplication checks.

## 实际包消费 / Package consumers

每次运行各有 7 个 `2.2.0` 包和 5 个符号包。两次运行的 12 个同名包摘要均不同，包内 5 个 DLL 和 5 个 PDB 也不同。模板和字体包各成员的字节相同。#737 两个平台共用该次稳定包，各自生成通讯预览版。复算需按运行、平台和摘要选包。

Each run produced seven `2.2.0` packages and five symbol packages. All 12 same-name archive hashes differed across runs, along with five embedded DLLs and five PDBs. Template and font entries matched byte for byte. The two #737 jobs used the same stable feed and built separate communication previews. Select artifacts by run, platform and digest.

每个作业以 SDK `11.0.101` 生成 5 个预览包及对应符号包，核对提交、包标识、DLL、PDB 和还原记录。消费程序从应用目录加载四个与包内匹配的库，完成 3 次模拟写入并释放资源。桥接程序记录 2 个样本、1 个趋势缺口和 1 条告警。Demo 和 Gallery 各还原 66 个包、0 个项目引用，发布的 EXE 和 DLL 摘要及 PE 架构均匹配。ARM64 任务、存储和加密存储探针附带的 DFUI 库与包内一致，Hosting 测试使用项目引用。第三方依赖按固定清单和还原记录核对，未独立重算外部原包。

Each job built five previews and matching symbols using SDK `11.0.101`. Checks covered commit, package identity, DLLs, PDBs and restore records. The consumer loaded four matching libraries from its application directory, simulated three writes and released resources. The bridge recorded two samples, one trend gap and one alarm. Demo and Gallery each restored 66 packages with zero project references. Published EXE and DLL hashes and PE architectures matched. DFUI libraries bundled with the ARM64 task, storage and encrypted storage probes matched their packages. Hosting tests used project references. External checks used manifests and restore records without independently hashing third-party archives.

## 模拟负载与存储 / Simulated load and storage

| 作业 / Job | 实测秒数 / Seconds | 已确认命令 / Acknowledged commands | 投递 / Offered | 送达 / Delivered | 合并 / Coalesced | 丢弃 / Dropped |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| #736 x64 | 5.0907014 | 5 | 306,000 | 120,000 | 80,000 | 106,000 |
| #737 x64 | 5.0527333 | 5 | 301,200 | 120,000 | 80,000 | 101,200 |
| #737 ARM64 | 5.0941792 | 5 | 306,000 | 120,000 | 80,000 | 106,000 |

每次模拟 20 台设备、每台 100 点，名义轮询周期 100 ms。逐条核对命令标识唯一，受理、确认、回执总数一致。每组 60 个订阅的送达、合并和丢弃计数平衡，释放后缓冲为空。按表中顺序，未读取的 20 个 FIFO 订阅分别丢弃 102,000、100,400、102,000 次。快、慢两组各另丢弃 2,000、400、2,000 次。这些是订阅计数，同一样本可分发给多个订阅。

Each simulation used 20 devices with 100 points each and a nominal 100 ms polling interval. Command IDs were unique. Accepted, acknowledged and recorded totals matched. The 60 subscriptions per job reconciled with empty buffers after disposal. In table order the 20 unread FIFO subscriptions accounted for 102,000, 100,400 and 102,000 drops. The fast and slow groups each dropped another 2,000, 400 and 2,000 respectively. The same sample may contribute to several subscription counts.

每个作业另做 20 轮双宿主启停，创建和释放各 800 个会话。受理 830 条命令，确认 820 条，停机时 10 条结果未定。独立存储测试各完成 12 轮，写入 49,440 条遥测和 192 条审计，遥测丢弃为 0。三次短测均未达到 8 小时资格验收时长。

Each job also completed 20 two-host cycles and released all 800 sessions. Of 830 accepted commands, 820 were acknowledged and ten remained indeterminate at shutdown. Each 12-round storage test wrote 49,440 telemetry records and 192 audit rows with zero telemetry drops. None of these short runs qualified for eight-hour acceptance.

## PublicAPI 与范围 / PublicAPI and scope

两次 x64 构建均通过 PublicAPI 检查。通讯专项核对四库 1,530 条未发布声明，基线构建和 10 个拒绝反例仅覆盖 Abstractions。DfuiBridge 另有 127 条未发布声明。Core、Controls 分别有 10 条、7 条待归档。两次运行均跳过版本标签及 main 归属检查和 NuGet 发布，`ApiPromotionVerified=false`。

Both x64 builds passed PublicAPI checks. The communication guard covered 1,530 unshipped declarations across four libraries. Only Abstractions underwent a baseline build and ten negative cases. DfuiBridge has another 127 unshipped declarations. Core and Controls have ten and seven awaiting promotion. Both runs skipped version-tag and main ancestry checks and NuGet publication, with `ApiPromotionVerified=false`.

本组未验收任何模板实窗、Demo 或 Gallery 交互、现场读写和历史包二进制兼容性。图形 PackageSmoke 在两次 x64 作业中均只完成编译。

These runs leave all template windows, Demo and Gallery interaction, field operations and backward binary compatibility unverified. Both x64 jobs compiled the graphical PackageSmoke consumer without running its UI.
