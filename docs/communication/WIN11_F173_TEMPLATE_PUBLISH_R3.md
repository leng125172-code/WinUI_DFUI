# Win11 x64 · #736 模板 R3 发布复核 / Template publish review

**7 个生成项目均有还原、构建和发布记录。7 份构建日志均为 0 警告、0 错误。23 项 DFUI 库的发布清单摘要与对应包内 DLL 一致。此处未验证进程实际加载或窗口行为。**

**All seven generated projects have restore, build and publish records. All seven build logs show zero warnings and errors. The 23 DFUI library entries in the publish manifests match the DLLs inside their packages. Process loading and window behavior remain outside this review.**

2026-12-30 UTC · Windows CI #736 · `52641871125` · `f173b38376d59d7d25b49aedd66f5528ade26ece`
`WinUI.DFUI.Templates 2.2.0` · `0.0.0-sdkpreview.gf173b38376d5.n63275b47` · `templates-03`

R3 使用 .NET SDK `10.0.402`，目标为 `Release win-x64`、框架依赖部署。按[机器索引](WIN11_F173_TEMPLATE_PUBLISH_R3.json)可从每个项目定位源码、日志、包和原始清单。`f-proof.tar` 包含 36 个文件，SHA-256 为 `5618354dd02add5f5bff2b2162aafb502a6698ca55a9730bc530e20ca37c61af`。离线计算与采集方提供的源端摘要一致。

R3 used .NET SDK `10.0.402` for framework-dependent `Release win-x64` applications. The [index](WIN11_F173_TEMPLATE_PUBLISH_R3.json) identifies each project’s source files, logs, packages and receipts. The local archive digest above matches the source digest supplied by the collector. All 36 files matched their archived bytes.

| 项目 / Variant | 源文件 / Source files | 还原库 / Libraries | 清单文件 / Published entries | DFUI DLL 匹配 / Matches |
| --- | ---: | ---: | ---: | ---: |
| `workbench-default` | 18 | 52 | 378 | 2/2 |
| `workbench-noauth` | 17 | 52 | 378 | 2/2 |
| `workbench-communication` | 19 | 55 | 381 | 5/5 |
| `workbench-noauth-communication` | 18 | 55 | 381 | 5/5 |
| `app-default` | 16 | 52 | 377 | 2/2 |
| `app-demo-auth` | 17 | 52 | 377 | 2/2 |
| `app-communication` | 17 | 55 | 380 | 5/5 |
| 合计 / Total | 122 | 373 | 2,652 | 23/23 |

## 核对方法 / Checks

- 逐项比对 #736 的 7 份 ZIP 和 217 个文件。`feed.zip` 内的 7 个框架包、4 个可移植通讯包和 1 个桥接包均与上游原件逐字节一致。核对 nuspec 的包名、版本、提交，记录 10 个包内 DLL 的模块名、MVID 和 SHA-256。依据模板选项和归档中的随机 AppId 重建预期源码，`windows-sources.zip` 内 122 项全部匹配。
- The seven CI ZIPs matched 217 files. All seven framework packages, four portable communication previews and one bridge in `feed.zip` matched their upstream bytes. Checks covered NuGet IDs, versions and commits, plus module names, MVIDs and SHA-256 for ten DLLs. Reconstructing the template outputs with the recorded options and generated AppIds matched all 122 source files.

- 各项目有独立缓存路径。`proof/<variant>/assets.json` 的 `libraries`、`targets` 和 `projectFileDependencyGroups` 与 `windows-template-verification/x64/<reference>-assets.json` 一致，均无项目引用。免登录通讯组参照 `workbench-communication`，示例登录组参照 `app-default`，其余同名。还原设置保留差异，R3 与 CI 的 SDK 分析级别分别为 `10.0.400`、`11.0.100`，NuGet 审计分别开启、关闭。
- Each variant has its own cache path. The three graph sections above matched the x64 CI reference, with no project references. The no-auth communication case used `workbench-communication` and demo sign-in used `app-default`. Other references used matching names. The SDK analysis levels differ between R3 and CI, and NuGet auditing was enabled in R3 and disabled in CI.

- 每项共用 50 个外部库。其来源、归档 SHA-256 与 SHA-512 对照上游 60 项清单，内容哈希另对照还原图。`Microsoft.Windows.SDK.NET.Ref 10.0.26100.57` 是额外下载依赖，不计入库数。未收到这些外部归档或 R3 缓存，不能重新计算其文件摘要。`restore.log`、`build.log`、`publish.log` 的项目及输出路径已核对，未保留各阶段单独退出码。
- Each case used the same 50 external libraries. Recorded origins and archive digests matched the 60-entry CI catalog. NuGet content hashes were checked separately against the graph. The separate SDK reference download is excluded from library counts. External package files and R3 caches were unavailable for independent rehashing. The three stage logs matched the expected project and destinations. Separate stage exit codes were absent.

- `proof/<variant>/published.json` 记录了 `templates-03/out/<variant>` 的文件摘要。7 个应用 DLL 的清单值均不同于各自的 CI 参考构建。3 个通讯组均列出桥接 DLL。归档未包含发布目录，应用 EXE、DLL 和 PRI 仅按清单记录，不能据此判断加载、登录、通讯、设备或正式发布结果。
- The seven application DLL hashes recorded in the publish manifests differ from the corresponding CI builds. All three communication variants list the bridge DLL. Complete publish trees were absent. Application EXE, DLL and PRI values come from the manifests alone. No conclusion follows about runtime loading, sign-in, communication, devices or release.

## 后续核验原件 / Follow-up with original bytes

前述独立复核只拿到了清单。7 个进程退出后，采集方在 Win11 逐个比对文件，再将完整输出传回 Linux。按相对路径逐项计算 SHA-256，核对文件类型，拒绝缺项、重复及清单外文件。7 个目录内 2,652 个文件全部匹配，合计 1,185,827,410 字节。压缩归档 `ft-publish.tar.gz` 共 457,290,163 字节，SHA-256 为 `c582558013faf280195439ec2e6daec6e58c137b940f11b999b169f0d130461b`。

After all seven processes exited, the collector verified each file on Windows, then transferred the complete output for a second check on Linux. The review compared relative paths, file types and SHA-256, rejecting missing, duplicate and unexpected files. All 2,652 files in seven directories matched. The byte counts and digest above refer to the unpacked files and the compressed archive respectively.

另从本次使用的两个源读取 60 个外部包和 12 个 CI 包，复算 SHA-256 和 SHA-512。7 份还原图共 373 个包条目，对应 55 个不同的包标识与版本组合，其中 5 个属于 DFUI。SDK 引用包按额外下载项单独核对。72 项源包索引摘要为 `3c3e96686497280ba144e8b64eeb11106ef305b81d5b4edf1cfeedcdad182149`。未重新取得 R3 的临时缓存。

The two source feeds supplied 60 external archives and 12 CI packages for SHA-256 and SHA-512 checks. All 373 restored entries matched, representing 55 distinct package versions, including five DFUI entries. The SDK reference download was checked separately. The digest above identifies the 72-entry feed index. Temporary R3 restore caches were unavailable.

R1 完成前三个项目后，客机剩余空间触发保护，退出码 88。R2 还原缓存目录变化导致来源核验失败，保留失败文件摘要 `fc1e045bf734097bc908c29f1235a2dc60ab86e7edc3e3a1fe0a4aba911f5ab4`。R3 校正缓存路径，使用全新目录重新还原全部项目。发布脚本摘要为 `bd90012122b56de9958e059479f5569599df26e789b6bff395623d61af2a7e08`。实窗操作及模块采样另见[运行复核](WIN11_F173_TEMPLATE_RUNTIME.md)。

The guest disk guard stopped R1 after three projects with exit code 88. R2 failed source validation after a cache directory change. R3 corrected the expected path and restored every project to fresh locations. The hashes above identify the R2 failure record and R3 script. See the [runtime review](WIN11_F173_TEMPLATE_RUNTIME.md) for actual windows and module samples.
