# WinUI.DFUI 公开 API、包兼容与发布检查 / Public API, package compatibility and release checks

2026-12-30 · `f173b38376d59d7d25b49aedd66f5528ade26ece`

**旧包到候选包的 20 对托管 API 比较均通过。当前源码仍不满足正式发布条件。** 两组 2.1.0 历史 CI 原包分别与两组 2.2.0 候选比较，每组五个代码包。没有替换已部署应用的 DLL 或运行历史消费程序。两个模板启用本批通讯预览时，不能将 Core 精确指定为 2.1.0。

**All 20 forward managed API comparisons passed. The candidate still fails the source release conditions.** Each of two original 2.1.0 CI bundles was compared with each of two 2.2.0 candidate bundles across five code packages. No deployed DLLs were replaced and no historical application ran. Both templates have incompatible Core constraints when this communication preview is combined with a 2.1.0 override.

## 版本和依据 / Inputs and provenance

| 对象 / Input | 提交 / Commit | 来源 / Evidence |
| --- | --- | --- |
| 2.1.0 源码 / Source | `823571c2dd3721697213e7ceb188ad7aaa66959e` | 构建属性和公开名单 / Build properties and API lists |
| main 快照 / Snapshot | `9ba725614808da2bab4cd756d89481b59946d6e4` | 调度方核对的 main，构建属性已为 2.2.0 / Supplied main snapshot, version 2.2.0 |
| 2.1.0 CI `47834710299` | `319cdc3cab0c2806fc60b7dfd062013b08173ede` | 归档 / Artifact `16065999210` |
| 2.1.0 CI `47844951267` | `b5423c70360ce13e53cbbfa97567ce31e086d0fc` | 归档 / Artifact `16071052442` |
| 2.2.0 CI #736 · `52641871125` | `f173b38376d59d7d25b49aedd66f5528ade26ece` | 归档 / Artifact `18196109953` |
| 2.2.0 CI #737 · `52641873340` | `f173b38376d59d7d25b49aedd66f5528ade26ece` | 归档 / Artifact `18197020881` |

两份历史原包各自保留真实提交。两次历史提交和 2.1.0 源码的 `src` 树均为 `709ea2a9b25b232e603bbcd59c280c10b708905e`。每份 ZIP 校验 SHA-256、14 个成员和双清单，核对 7 个 nupkg、5 个 snupkg 的包身份、版本、源码提交及内含 DLL 或 PDB。历史包均记录 `ApiPromotionVerified=true`，候选两次均为 `false`。未从 NuGet 服务核对线上已发布包或标签归属。相同版本的两次构建均保留独立身份。

The two historical artifacts retain their actual commits. Their `src` trees match the 2.1.0 source tree above. Each ZIP was checked against its SHA-256, 14 members and both manifests. Checks covered package identity, version, commit and DLL or PDB bytes for seven nupkg and five snupkg files. Both historical runs recorded `ApiPromotionVerified=true` and both candidates recorded `false`. Public NuGet distribution and remote tag identity were not checked. The runs remain distinct even at the same package version.

## 仅源码比较 / Source comparison only

| 项目 / Project | 三版稳定 Shipped / Stable shipped | f173 Unshipped | 范围 / Scope |
| --- | ---: | ---: | --- |
| Core | 1,069 | 10 | 框架 / Framework |
| Controls | 1,100 | 7 | 框架 / Framework |
| Storage.Sqlite | 154 | 0 | 普通和 SQLCipher 共用 / Shared by both providers |
| Diagnostics | 49 | 0 | 框架 / Framework |
| Communication.Abstractions | 新增 / New | 267 | 预览 / Preview |
| Communication | 新增 / New | 1,010 | 预览 / Preview |
| Communication.Simulator | 新增 / New | 120 | 预览 / Preview |
| Communication.TestKit | 新增 / New | 133 | 预览 / Preview |
| Communication.DfuiBridge | 新增 / New | 127 | Windows 桥接预览 / Windows bridge preview |
| 合计 / Totals | 2,372 | 1,674 | 17 + 1,530 + 127 |

三版框架四库的 Shipped 文件逐字节一致。2.1.0 和 main 的四库 Unshipped 均为零。f173 新增的 10 条 Core 声明涉及 `DfuiLanguage`、`IDfuiLanguageService`、`AddDfuiLanguageResources`。Controls 新增导航栏的两个依赖属性字段、三个访问器及两个方法。未见重复、已移除标记或 Shipped 与 Unshipped 重叠。五个通讯项目的 Shipped 均为零。完整名单保留原文件行号，计数涵盖类型、字段、事件与访问器。

All four framework Shipped files are byte-identical across the three source snapshots. The 2.1.0 source and main have zero unshipped framework declarations. The ten Core entries cover the language type, interface and registration extension. Controls adds two dependency property fields, three accessors and two navigation methods. No duplicates, removal markers or overlap were found. All five communication projects have empty Shipped declarations. The inventory includes type, field, event and accessor lines with original line numbers.

## 既有包实测 / Checks on real packages

在 Linux 独立网络命名空间使用 .NET SDK `10.0.402` 的 `ValidatePackageTask` 对比托管程序集，启用参数名规则，未提供额外引用程序集。五个代码包分别为 Core、Controls、Diagnostics、Storage.Sqlite、Storage.Sqlite.SqlCipher。两个数据库包内程序集同名，按包 ID 分开检查。四组配对每组 5 项，均为 0 警告、0 错误。直接依赖清单中仅四个依赖 Core 的包将其版本从 2.1.0 提升到 2.2.0。

The Linux offline checks used .NET SDK `10.0.402` and `ValidatePackageTask` with parameter-name checks enabled and no additional reference assemblies. Five code packages were compared per pair. The SQLite variants share an assembly name, so they were selected by package ID. Each of the four pairings passed all five checks with zero warnings and errors. The only direct dependency changes were Core version increases from 2.1.0 to 2.2.0 in four packages.

- 四次运行中的 20 对 DLL 和 PDB 身份逐一匹配。比较了 PE 内的 RSDS GUID 加时间戳与对应便携 PDB 中 `#Pdb` 流的前 20 字节。同版本的两次构建之间，五个包的调试标识全部不同。调试符号必须与其构建配对。 / All 20 DLL and PDB pairs matched by RSDS GUID plus stamp and the first 20 bytes of the portable `#Pdb` stream. At each version the five IDs differed across builds. Keep symbols paired with their originating build.
- 两份历史归档的五个代码包和模板包标记为 `AGPL-3.0-only`，两份候选归档标记为 `MIT`。字体包都指向 `assets/NotoSansSC-OFL.txt`。此处只记录包元数据。 / The five code packages and the template package declare `AGPL-3.0-only` in both historical builds and `MIT` in both candidates. Every font package references `assets/NotoSansSC-OFL.txt`. This records package metadata only.
- 两组 f173 同版包互为对照，5 对通过。故意将 Diagnostics 与 Storage.Sqlite 错配，得到 `CP0004` 和 `CP0001`。 / All five comparisons between candidate builds passed. Deliberately mismatching Diagnostics and Storage.Sqlite produced `CP0004` and `CP0001`.
- 将 #736 反向对照 `47844951267`，五个包均报告降版 `CP0003`。Core 另缺两个类型和一个扩展方法，Controls 另缺 7 个成员。最初的复核工具漏计了仅有版本降低的反向失败，修正后逐项保留。 / Reversing #736 against `47844951267` produced `CP0003` for every assembly downgrade, plus two missing types and one method in Core and seven missing members in Controls. The initial control check overlooked version-only failures. The corrected result retains all five.
- 以上覆盖默认公开托管 API 规则及参数名。未验证原生 ABI、完整引用解析、XAML 或主题资源、序列化、历史应用实际加载和行为一致性。 / Scope covers the default managed public API rules and parameter names. Native ABI, full reference resolution, XAML and theme resources, serialization and runtime behavior of historical apps remain unverified.

## 发布条件与漏项 / Release conditions and coverage gaps

1. `Directory.Build.targets` 第 33–52 行为可打包的程序集项目要求两份 API 文件，启用 API 分析器并将 RS0016、RS0017 和 RS0024 视为错误。WinUI 条件下排除 RS0041，四库中仍有 12 条以 `~` 开头的签名。该检查对照当前提交的名单，未锁定历史 Shipped 内容，也未比对历史 nupkg。\
   Lines 33–52 require both API files for packable assembly projects and enforce analyzer diagnostics RS0016, RS0017 and RS0024. The WinUI condition suppresses RS0041. Twelve shipped signatures start with `~`. The analyzer checks the current lists, leaving historical Shipped drift and package comparisons to separate checks.

2. `tools/Verify-ReleasePackages.ps1` 第 56–72 行限定 7 个框架包和 5 个符号包。`-RequireShippedApi` 只检查 Core、Controls、Storage.Sqlite、Diagnostics。每份 Unshipped 的非空行必须只剩 `#nullable enable`，Shipped 要有同样的首行和额外条目。按原条件推导，f173 会先停在 Core，Controls 也不满足。两个 SQL 包共用同一源码基线。字体和模板没有 CLR 输出。该 PowerShell 检查本次只做源码推导。\
   Lines 56–72 allow seven framework packages and five symbol packages. The promotion switch checks the four framework projects only. Unshipped must contain just the nullable header after blank lines are ignored. Shipped requires that header and further entries. Modeling the script identifies Core as the first failure and Controls as another. Both SQLite packages share one source baseline. Fonts and templates have no CLR output. The PowerShell gate itself was not run here.

3. `tools/Verify-CommunicationApi.py` 第 35–36、93–100、123–144 行要求四个可移植通讯库的 Shipped 为零且 Unshipped 非空。仅对 Abstractions 跑一次基线和 10 个拒绝用例，其中 3 个检查 API 声明及文件，7 个检查预览打包约束。DfuiBridge 的项目第 41–42 行在常规构建导入 `CommunicationApi.targets`，预览打包改走 `CommunicationBridgePreview.props` 与可打包项目规则。桥接库未纳入这四库的草稿计数和反例。不要将通讯的 1,657 条草稿随框架 17 条一起归档。\
   The four portable communication libraries must keep Shipped empty and Unshipped nonempty. Only Abstractions receives a baseline build and ten negative cases, three for API tracking and seven for preview packaging. DfuiBridge imports the communication analyzer targets for normal builds and the bridge preview properties plus packable-project rules for packaging. It is outside the dedicated four-library count and mutation checks. Keep the 1,657 preview entries separate from the 17 framework entries.

4. `.github/workflows/windows.yml` 第 83–93、164–172、325–328、484–539 行要求正式 Release 标签精确为 `v2.2.0`、提交为 main 祖先、API 已归档、x64 和原生 ARM64 作业均成功。下载同次运行的包并核对版本、提交和 12 个摘要后方可发布。本文 main 快照是 f173 的祖先，反向不成立。手动验收可选 `verify_native_arm64` 和 `verify_shipped_api`，交互式模板首窗另由 `verify_arm64_template_windows` 控制，见第 437–462 行。通讯预览包不在发布白名单。\
   Release checks require an exact version tag, a commit reachable from main, promoted APIs and successful x64 and native ARM64 jobs. Publication validates the same run’s packages, version, commit and 12 digests. The supplied main snapshot precedes f173. Manual API and native checks have separate inputs. Interactive template windows require an additional opt-in. Communication preview packages are outside the public release list.

5. 发布脚本第 91–137 行校验许可、源码提交、DFUI 依赖范围和符号包中唯一的 PDB 文件名与 `BSJB` 头，未直接核对 PE 调试目录和 PDB 身份是否对应，也未锁定与历史包的兼容关系。可将上述历史包正向检查加入发布前验收，原件需固定提交和摘要。\
   The release script checks license data, source commit, DFUI dependency ranges, one expected PDB name and a `BSJB` header. It does not match the PE debug record to the PDB identity or compare historical package APIs. The forward package check above can supplement release validation with pinned baselines.

## 模板版本约束 / Template constraints

`tools/Verify-Templates.ps1` 第 263–293、333–364、453–466 行检查两个模板的版本与选项、8 种基本组合、2 种可选通讯组合和生成后的布局。框架与通讯版本覆盖分别用 `9.8.7` 检查生成的引用，未还原两种版本混用的项目。两个模板的项目文件第 49–57 行固定各包版本。第 65–68 行的 `DFUI1001` 检查通讯版本格式，未核对桥接包的 Core 依赖。

The template verifier checks two templates, eight base variants, two optional communication variants and generated layout. Separate override probes inspect generated references using `9.8.7`. They omit a mixed-version restore. Both projects pin package versions at lines 49–57. The `DFUI1001` target at lines 65–68 checks preview syntax without matching the bridge’s Core dependency.

实测取 #736 的模板包、通讯预览 `0.0.0-sdkpreview.gf173b38376d5.n63275b47` 及历史运行 `47844951267` 的 2.1.0 包。两个模板均启用 SQLite。加通讯时，DfuiBridge 的真实 nuspec 精确引用 Core `[2.2.0]`。显式选 `--dfui-version 2.1.0` 后直接引用为 `[2.1.0]`。两项目均能生成并通过版本格式目标。首次只提供 DFUI 包时，六项还原均缺相同的 12 个外部包，只有两项混版还额外触发 `NU1605`。独立复跑复现这一差异。

The tests used the #736 template, its exact preview and the 2.1.0 package set from run `47844951267`. SQLite was enabled throughout. DfuiBridge pins Core to `[2.2.0]` while the explicit 2.1.0 override pins it to `[2.1.0]`. Both generated projects passed the format target. In two trials with DFUI feeds alone, all six restores lacked the same 12 third-party packages. Only the mixed cases also produced `NU1605`.

## 完整包源冷还原 / Cold restores with all local feeds

补齐 60 个外部包和 2 个 SDK 包后，使用六份独立空缓存，再次还原相同的项目。只使用本机源，关闭回退目录和并行还原，将警告视为错误。目标为 `win-x64`、Windows SDK `10.0.26100.57`，未编译、发布或启动这些项目。

With 60 external packages and two SDK packages available, each project was restored using its own empty cache. The checks used local feeds only, disabled fallback folders and parallel restore, and treated warnings as errors. The target was `win-x64` with Windows SDK `10.0.26100.57`. No project was built, published or started.

| 框架和通讯 / Framework and communication | dfui-app | dfui-workbench | 每项解析包数 / Packages per restore |
| --- | --- | --- | ---: |
| 2.1.0，关闭通讯 / Communication off | 成功 / Pass | 成功 / Pass | 60 |
| 2.1.0，#736 预览 / Preview | `NU1605` | `NU1605` | 63 |
| 默认 2.2.0，#736 预览 / Default and preview | 成功 / Pass | 成功 / Pass | 63 |

两个混版项目的唯一诊断代码为 `NU1605`，原文为 `Detected package downgrade: WinUI.DFUI.Core from 2.2.0 to 2.1.0.`。四个对照项目退出码均为 0，未见警告或错误。解析到的 372 个包实例均与来源归档的 SHA-256 及 SHA-512 一致，本机缓存内的旁置 SHA-512 也一致。每份资产文件的内容哈希均与 NuGet 包元数据匹配。首次补齐包源后，检查工具把内容哈希与原始归档摘要直接比较并中止。每份缓存有 57 项两者不同，改为分别核对后六项复核完成。保留了初次中止记录。

Both mixed projects reported only `NU1605` with the quoted downgrade. Four controls exited with zero warnings and errors. All 372 package instances matched their source archive SHA-256 and SHA-512 values and cached SHA-512 sidecars. The assets content hashes matched NuGet metadata throughout. The first full-feed verifier stopped because it equated content hashes with raw archive digests. Those values differ for 57 packages per cache. The original failure was retained and both checks were repeated separately for all six projects.

### 提示和测试建议 / Guidance and regression checks

- 在 `src/WinUI.DFUI.Templates/PACKAGE.md` 第 27–49 行及两个模板的 `.template.config/template.json` 选项说明中明确版本约束。启用通讯时，`--dfui-version` 需要与所选 DfuiBridge 依赖的 Core 版本一致。本批预览要求 2.2.0。旧版本示例应注明是否启用通讯。 / Document the Core constraint in the package readme and option help for both templates. When communication is enabled, `--dfui-version` must match the Core version required by the selected DfuiBridge. This preview requires 2.2.0. Clarify which older-version examples omit communication.
- `docs/TEMPLATES.md` 第 5–9、21、36–38 行仍列 `2.0.0-preview.82`、全部 DFUI 包统一覆盖和较早的矩阵。更新时区分框架、预览和模板本身的版本，涵盖两套模板。 / The guide names `2.0.0-preview.82`, a single override for all DFUI packages and an older matrix. Distinguish the framework, preview and template versions for both templates.
- 在 `tools/Verify-Templates.ps1` 第 453–466 行附近用实包增加上述两项对照和一项反例。依据所选桥接包实际依赖核对，避免把此批次的 2.2.0 固定成今后所有预览的要求。两个生成项目的第 65–68 行可在提示中区分格式错误和不兼容。包源就绪时，可在还原前读取所选桥接包的清单。 / Add two controls and the incompatible restore beside the override probes. Read the selected bridge manifest when the feed is available. Guard against assuming every future preview requires 2.2.0. At lines 65–68 of the generated projects, distinguish syntax errors from dependency conflicts in guidance.
- Windows 工作流第 119–120 行显式运行 `test_template_runtime.py`，未显式运行 `test_template_communication_version.py` 和 `test_template_windows.py`。可将后两组拒绝测试纳入工作流。此处仅核对步骤声明，未把 Python 测试计作实窗启动。 / The workflow explicitly runs the runtime test file. Add the communication-version and template-window test files to its explicit checks. This is a workflow source observation. Python checks alone cannot validate a running window.

## 复核边界 / Evidence boundaries

本报告的 API、符号和还原检查读取现有 CI 原件。框架发布条件、模板脚本与工作流覆盖来自固定源码。独立目录保留 `F173_API_EVIDENCE.json` 摘要索引、`F173_UNSHIPPED.json` 逐条声明、`REPRODUCE.md` 命令、原始日志和首次失败记录，均未回写源码仓库。未执行正式发布、版本升级、设备访问或 Windows 会话。

API, symbol and restore checks used existing CI packages. Release conditions, template script coverage and workflow scope were reviewed from pinned source. The independent review contains the digest index, declaration inventory, reproduction commands, original logs and initial failures. No repository edits, release, version upgrade, device access or Windows session were performed.
