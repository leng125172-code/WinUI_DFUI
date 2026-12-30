# f173 原生 ARM64 模板首窗与退出 / Native ARM64 template startup and shutdown

**Windows #738 的两个插桩通讯模板均通过首窗和正常退出检查。** 本文只复核这次手动运行，保留 #737 原有的未验收结论。独立索引见 [F173_TEMPLATE_WINDOWS.json](F173_TEMPLATE_WINDOWS.json)。

**Both instrumented communication templates passed the first-window and shutdown checks in Windows run #738.** This review covers that dispatch alone. The earlier #737 assessment remains unchanged. The linked index contains the digests and per-window receipts.

| 依据 / Evidence | 本次运行 / This run |
| --- | --- |
| 提交 / Commit | `f173b38376d59d7d25b49aedd66f5528ade26ece` |
| 运行与作业 / Run and native job | 2026-12-30 UTC · `52662147455` · `162981309114` |
| 实窗开关 / Window opt-in | Step 18 · line 607 · `DFUI_REQUIRE_TEMPLATE_WINDOWS: true` |
| 框架与预览 / Framework and preview | `2.2.0` · `0.0.0-sdkpreview.gf173b38376d5.nfde3bc8e` |
| 原生模板归档 / Native template artifact | `18204539694` · 74 项 / files |
| ZIP SHA-256 | `fd3ed5183dcc1f4c71ab5a624e521b541b1f22eb7bfdc4afd5adb30013ecc42a` |
| `native-windows.json` SHA-256 | `68e5f2d3997fdbbc32a0c07632403f111fc76f7974e7350354510b86a32d110c` |

## 窗口回执 / Window receipts

| 模板 / Template | 系统与进程 / OS and process | 根元素 / Root (DIP) | 输入桌面 / Input desktop | 关闭与退出码 / Shutdown and exit |
| --- | --- | ---: | --- | --- |
| `dfui-app` | Arm64 · build 26200 | 1008 × 711 | 可见，未最小化 / Visible, not minimized | 四项完成 / 4 checks passed · 0 |
| `dfui-workbench` | Arm64 · build 26200 | 1008 × 711 | 可见，未最小化 / Visible, not minimized | 四项完成 / 4 checks passed · 0 |

原生矩阵共生成 10 个项目。其中两个启用通讯的项目先由无窗程序验证模块，`native-template.json` 记录 `winuiLaunched=false`。实窗步骤从同一模板包重新生成这两个项目，只为验收构建链接观察器和加入观察调用的 `App.xaml.cs`、`MainWindow.xaml.cs` 副本。两个项目均保留登录流程，未启用示例账号。

The native matrix generated ten projects. A console check first exercised the two communication modules with `winuiLaunched=false`. The window step regenerated these two projects from the same template package. Only the acceptance build linked the probe and instrumented copies of the two source files. Both projects retained authentication with demo sign-in disabled.

每个窗口均记录根元素加载、宿主启动和通讯主管就绪。父进程通过输入桌面枚举核对窗口归属和可见性。通讯主管为 `Disabled`，设备数为 0，连接、轮询、写入、发布、消息和查询均关闭。桥接程序集仅核对加载身份。逐窗核对运行标识、进程和句柄后，关闭回执确认宿主停止、服务容器释放、主管任务结束、主管资源归还。

Each root loaded, the host started and the supervisor became ready. The parent checked ownership and visibility on the input desktop. Both supervisors reported `Disabled` with zero devices. Connections, polling, writes, publishing, messages and queries were off. The bridge was loaded for identity only. Matched run, process and window identifiers tied each shutdown to host stop, service-provider disposal, supervisor completion and resource release.

## 离线复核范围 / Offline review scope

核对 13 个 ZIP 和 1,731 个展开文件。每个实窗的 55 个依赖与原生矩阵一致，加载记录中 5 个 DFUI 库的摘要与本批原包一致。由模板包复算了两个项目文件、通讯模块及插桩前后的主窗源码。6 个观察器输入中，2 个与 Git 原文相同，4 个仅换行不同。作业日志按节选里的来源摘要和交叠行核对。x64 作业两条 `DFUISQL001` 来自预期的 SQLite 包冲突测试，原生作业无错误标注。未执行 NuGet 发布。

The review matched 13 ZIPs and 1,731 extracted files. Each window’s 55 package identities matched the native matrix, and the five loaded DFUI library hashes matched this run’s packages. Both project files, communication modules and original and instrumented main-window sources were reconstructed from the template package. Two of six probe inputs matched Git byte for byte. Four differed only by line endings. Job excerpts were checked using recorded source digests and shared lines. The x64 job’s two `DFUISQL001` annotations came from its expected SQLite conflict test. The native job had none. NuGet publication was skipped.

插桩应用的发布目录、带随机 AppId 的源码副本和该次还原资产未归档，相应摘要仅来自回执。未重新运行 Windows，也未覆盖无插桩启动、x64 模板首窗、登录操作、画面质量、DPI 切换、长稳或现场设备。

The instrumented publish folders, randomized AppId source copies and corresponding restore assets were absent from the archive. Their hashes are receipt-only. This offline review did not rerun Windows or establish uninstrumented startup, x64 template startup, sign-in interaction, visual quality, DPI changes, endurance or field-device behavior.
