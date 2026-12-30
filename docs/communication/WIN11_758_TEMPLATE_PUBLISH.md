# Win11 x64 · #741 模板发布复核 / Template publish review

**七个未插桩项目的 21 个阶段退出码均为 0，所有发布文件与清单相符。** 七对应用 DLL 与 PDB 的调试标识匹配。PDB 记录的 55 个 C# 和 32 个 XAML 输入均与生成源码一致。这里核对构建与发布结果，未观察进程加载或窗口行为。

**All 21 stages across seven uninstrumented projects returned zero. Every published file matched its manifest.** The seven application DLLs matched their PDB identities. All 55 C# and 32 XAML inputs in the PDB records matched the generated sources. The review covers build and publish outputs. Process loading and window behavior were outside scope.

2026-12-30 UTC · Windows CI #741 · `52681566750` · `758c36757479dcc0d5fde3779b497e76cae42861`

`WinUI.DFUI.Templates 2.2.0` · `0.0.0-sdkpreview.g758c36757479.n188bfc4f` · `templates-01`

| 项目 / Variant | 生成文件 / Sources | PDB 匹配的 C# 与 XAML / PDB matches | 还原库 / Libraries | 发布文件 / Files | DFUI DLL |
| --- | ---: | ---: | ---: | ---: | ---: |
| `workbench-default` | 18 | 13 | 52 | 378 | 2 |
| `workbench-noauth` | 17 | 12 | 52 | 378 | 2 |
| `workbench-communication` | 19 | 14 | 55 | 381 | 5 |
| `workbench-noauth-communication` | 18 | 13 | 55 | 381 | 5 |
| `app-default` | 16 | 11 | 52 | 377 | 2 |
| `app-demo-auth` | 17 | 12 | 52 | 377 | 2 |
| `app-communication` | 17 | 12 | 55 | 380 | 5 |
| 合计 / Total | 122 | 87 | 373 | 2,652 | 23 |

## 阶段记录 / Stage receipts

脚本 `Publish-Workbenches-741.ps1` 要求 SDK `10.0.402`、每项目独立的新缓存、`Release win-x64` 及框架依赖部署。实际应用宿主与托管程序的 PE 头均为 x64，运行时配置引用 `Microsoft.NETCore.App 10.0.0`。原始回执从首次还原完成的 05:18:31 UTC 至末次发布完成的 05:28:00 UTC。最后一份发布清单生成于 05:28:20 UTC。

The script requires SDK `10.0.402`, fresh per-project caches and framework-dependent `Release win-x64` publishing. The application hosts and assemblies have x64 PE headers. Runtime configuration refers to `Microsoft.NETCore.App 10.0.0`. The first restore receipt was at 05:18:31 UTC and the final publish receipt at 05:28:00 UTC. The last manifest was recorded at 05:28:20 UTC.

逐项读取 `proof/<variant>/exit-codes.jsonl`，按项目、阶段、UTC 时间与原始 UTF-16 日志的 SHA-256 核对 `restore.log`、`build.log`、`publish.log`。七份构建日志各记录 0 个警告、0 个错误。三个通讯项目还原时各输出一条 `ExplainDfuiBridgeDependency` 双语提示，其中提到 `NU1605`。逐条比对项目文件中的 `Message` 与实际日志，三条均为版本提示，未出现降级诊断。

Each `exit-codes.jsonl` entry matched its variant, phase, UTC order and the SHA-256 of the original UTF-16 log. Every build log explicitly recorded zero warnings and zero errors. The three communication restores each printed one bilingual `NU1605` advisory from `ExplainDfuiBridgeDependency`. The text matched the project’s `Message` element. No downgrade diagnostic occurred.

## 包与还原 / Packages and restore

- 对照 #741 的 7 份归档与 217 个文件。`feed.zip` 内 7 个框架包、4 个可移植通讯包和 1 个桥接包均与本次 CI 原件逐字节相同，核对了包标识、版本、提交及 10 个包内 DLL 的 MVID 和 SHA-256。按模板选项及本次随机应用标识重建 `windows-sources.zip` 内的 122 个文件，全部匹配。`source.zip` 中另核对 319 个应用工程输入，不计入模板文件数。
- Seven #741 CI archives matched 217 files. The seven framework packages, four portable previews and one bridge in `feed.zip` matched the original CI packages byte for byte. Checks covered package IDs, versions, commits and the MVID and SHA-256 of ten packaged DLLs. Template options and generated application IDs reproduced all 122 files in `windows-sources.zip`. Another 319 application inputs in `source.zip` were checked separately.

- 对 12 个 CI 包及 60 个外部包重算原始 SHA-256 和 SHA-512。七份还原图共 373 项，对应 55 个不同的包及版本组合，其中 5 个为 DFUI。每个项目的 50 个外部包均分别核对归档哈希与 NuGet 内容哈希，两种哈希值不同。`Microsoft.Windows.SDK.NET.Ref 10.0.26100.57` 为单独下载项，不计入 373 项。临时还原缓存已由发布脚本清理。
- Raw SHA-256 and SHA-512 were recomputed for all twelve CI and sixty external packages. The 373 restore entries represent 55 distinct package versions, including five DFUI packages. Each project's fifty external packages have different raw archive and NuGet content hashes. Both were checked against their own references. The separate SDK reference download is excluded from the 373 entries. The publish script removed temporary restore caches.

- `assets.json` 中的 `libraries`、`targets` 和 `projectFileDependencyGroups` 均与 #741 对应的 x64 还原图一致，项目引用为 0。免登录通讯组参照 `workbench-communication`，示例认证组参照 `app-default`，其余同名。Win11 与 CI 的 SDK 分析级别分别为 `10.0.400`、`11.0.100`，NuGet 审计分别开启和关闭。
- All three graph sections matched their #741 x64 references with zero project references. The no-auth communication case used `workbench-communication`, demo sign-in used `app-default` and other names matched directly. The Win11 and CI SDK analysis levels were `10.0.400` and `11.0.100` respectively. NuGet auditing was enabled on Win11 and disabled in CI.

## 发布原件 / Published files

按相对路径及文件类型核对 7 个目录下的 2,652 个文件，共 1,185,828,882 字节，无缺项、重名或额外文件。23 份 DFUI DLL 全部与本次还原包内的字节匹配。三个通讯项目都带有 DfuiBridge。七个应用 DLL 的摘要均不同于各自的 CI 参考构建。`.deps.json` 与还原图的共同条目逐项核对。两端独有的条目见[机器索引](WIN11_758_TEMPLATE_PUBLISH.json)。

The seven publish trees contain 2,652 files totaling 1,185,828,882 bytes. Relative paths and file types matched with no missing, duplicate or extra files. All 23 DFUI DLLs matched package bytes. The three communication applications include DfuiBridge. Each application DLL differs from its CI reference build. The [index](WIN11_758_TEMPLATE_PUBLISH.json) lists the differences between dependency manifests and restore graphs. All shared entries matched.

每个应用均核对 EXE 对应的 DLL 名称、CodeView GUID 和时间戳、Portable PDB 文档校验和及两个内嵌语言资源。首次复核时，按变体名匹配路径同时选中了 NuGet 缓存中的源码。按父目录分开后，另将 14 条 Windows App SDK 初始化源码记录核对至 `Microsoft.WindowsAppSDK.Foundation 2.7.0` 包。两遍完整复核生成相同索引。任务方法中可定位取消检查、步数格式化、进度上报与完成日志。此处没有执行任务、操作登录页、连接设备或向外部源发布包。

Each application passed checks of the EXE’s DLL name, CodeView GUID and stamp, Portable PDB document hashes and two embedded language catalogs. The first path match also selected NuGet cache sources because they shared the variant name. After separating parent directories, the review matched 14 additional initializer entries to `Microsoft.WindowsAppSDK.Foundation 2.7.0`. Two complete reviews produced identical indexes. Static task methods contain cancellation checks, step formatting, progress reporting and completion logging. No tasks, login screens, device connections or external package releases were exercised here.

| 原件 / Artifact | SHA-256 |
| --- | --- |
| `f-proof.tar` · 43 个文件 / files | `8cf02e079ed234561baa6e680f17f625599aa9b18cdb4f68f24c88db6a3392bd` |
| `ft-publish.tar.gz` · 457,289,672 字节 / bytes | `7cec4bb9164ad0d5071dc2a3cb4d9a6fac5fe0fbbcdfd515d7690c9e3a7c98cd` |
| `WinUI.DFUI.Templates.2.2.0.nupkg` | `3c43f94ed0fca4627d1d94d6ef4e187599e944df9acb99bdb99edef72f2bfee3` |
| `windows-sources.zip` | `184389c1c106532cb4ddab3287fcff6e1a687fb005168ba0c2ff2a84c181c6a6` |
| `Publish-Workbenches-741.ps1` | `261a5ed24fe107f98605ed785485dd2fd36281fa08a8fd39dd4979d95aba1550` |
| 72 个源包的索引 / Source package index | `8c90e97a41e3d7092a8e80c79e77841dae52cf15a6d9b6fefd81f31d69dc4038` |
