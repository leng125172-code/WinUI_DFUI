# Win11 x64 · #732 工作台模板与趋势测试 / Workbench templates and trend checks

**四个工作台都显示了窗口并以 0 退出。两个通讯模板未满足原模块探针要求。#732 原版趋势测试失败，只有改过测试程序的 `trend04` 完成 22 项检查。**

**All four workbenches displayed a window and exited with code 0. Both communication variants missed a required module observation. The original #732 trend test failed. Only the modified `trend04` consumer completed all 22 checks.**

本次复核 Windows 11 x64 存档。CI #732，运行号 `52632496484`，提交 `a94ec14421914a61b522384af7d461a7b46f3b3f`。已核对 12 个项目包、60 个外部包和 6 份归档。[机器摘要](WIN11_A94_TEMPLATE_TREND.json)列出各批来源、发布清单和归档的 SHA-256。结果不计入 #734、ARM64 实窗或现场验收。

This review covers archived Windows 11 x64 sessions for CI #732, run `52632496484`, at the commit above. The review checked 12 project packages, 60 external packages and six archives. The [machine-readable summary](WIN11_A94_TEMPLATE_TREND.json) records the revisions and SHA-256 digests of manifests and archives. These observations do not cover #734, ARM64 windows or field operation.

## 工作台 / Workbenches

`WinUI.DFUI.Templates 2.2.0` 生成了四个未经修改的 `dfui-workbench` 工程，共 72 个文件。通讯包版本为 `0.0.0-sdkpreview.ga94ec1442191.nea2ca4c4`。每个工程使用独立空缓存，以 .NET SDK 10.0.402 还原、编译并发布为框架依赖的 Release `win-x64` 应用。构建日志均为零警告、零错误。

`WinUI.DFUI.Templates 2.2.0` generated four unchanged `dfui-workbench` projects with 72 files in total. The communication packages used `0.0.0-sdkpreview.ga94ec1442191.nea2ca4c4`. Each used a separate cold cache and .NET SDK 10.0.402 for restore, build and framework-dependent Release publish for `win-x64`. All four builds recorded zero warnings and errors.

| 配置 / Variant | 还原包 / Packages | 发布文件 / Files | 观察到的窗口 / Views | 模块匹配 / Matched | 探针记录 / Elapsed (ms) | 应用退出 / App exit |
| --- | ---: | ---: | --- | ---: | ---: | ---: |
| `workbench-default` | 52 | 378 | 登录 / Sign-in | 4/4 | 15,163 | 0 |
| `workbench-noauth` | 52 | 378 | 总览、监控与任务 / Overview, monitoring and tasks | 4/4 | 15,524 | 0 |
| `workbench-communication` | 55 | 381 | 登录 / Sign-in | 6/7 | 60,332 | 0 |
| `workbench-noauth-communication` | 55 | 381 | 总览、监控与任务 / Overview, monitoring and tasks | 6/7 | 60,382 | 0 |

- 还原包数量按 NuGet 库计，另有 SDK 下载依赖 `Microsoft.Windows.SDK.NET.Ref 10.0.26100.57`。每份还原图的 `libraries` 和 `targets` 与 x64 CI 参考图一致，无项目引用。免登录通讯组使用 `workbench-communication` 的参考图。启动器按清单校验文件数和哈希。归档保存清单与回执，未保存整套发布文件，离线复核只能对包内 DLL 重算哈希。表中用时为模块采样时间。
- Package counts exclude the separate SDK download dependency `Microsoft.Windows.SDK.NET.Ref 10.0.26100.57`. Each restore graph matched the x64 CI reference for both `libraries` and `targets`, with no project references. The no-auth communication variant used the communication variant’s reference graph. The launcher checked file counts and hashes. The archives retain manifests and receipts, so this review could rehash package DLLs but lacked the full publish trees. Elapsed time measures module sampling.
- 两个通讯组均已还原并发布 `WinUI.DFUI.Communication.DfuiBridge.dll`，发布哈希与包内 DLL 一致。原探针在 60 秒内均未观察到它加载。其余六项为应用 EXE 和 DLL、Core、Controls、Communication 和 Abstractions。默认启动只调用 `AddTemplateCommunication()`，连接、轮询和写入均关闭，未调用单独的 `AddTemplateCommunicationObservability(...)`。保留原 7 项要求。归档记录的是应用退出码，未单列启动器退出码。
- Both communication projects restored and published the bridge DLL with the expected package hash. The probe did not observe it in either process during the 60-second window. It matched the application EXE and DLL, Core, Controls, Communication and Abstractions. Startup called only `AddTemplateCommunication()`, with connections, polling and writes disabled. It did not call the separate `AddTemplateCommunicationObservability(...)` extension. All seven required modules remain in the probe criteria. The recorded exit codes belong to the applications. No separate launcher exit code was archived.
- 六组中文截图（1186 × 793 像素）与 UIA 树按文件名和窗口标题对应，图像没有独立进程标识。两种登录页标题均在一行内显示完整。登录层后方的主页操作和路由在树中禁用，标题栏菜单仍有调用模式。免登录组显示模拟数据、未连接设备和日志页。未核验登录、菜单点击效果、设备连接或另一组 `dfui-app` 的实窗。
- Six Chinese screenshots (1186 × 793 pixels) match UI Automation trees by filename and window title. The images have no independent process identifiers. Both sign-in titles fit on one line. Underlying home actions and routes were disabled in the tree, while the title-bar menu exposed an Invoke pattern. The no-auth views showed simulated data, a disconnected state and logs. Sign-in, menu behavior, device connections and separate `dfui-app` windows remain unverified.

## 趋势 / Trends-100

| 批次 / Batch | 消费者提交 / Consumer | 已记录检查 / Checks | 结果 / Observation |
| --- | --- | ---: | --- |
| 原版 / Original | `a94ec1442191` | 3 | 失败。读取 `Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride` 抛出异常。 / Failed while reading the language override. |
| `trend02` | `8fa14588bea0` | — | 导出遗漏 21 个链接文件，无发布或运行回执。 / Export omitted 21 linked files. No publish or run receipt. |
| `trend03` | `8fa14588bea0` | 18 | 补齐文件并改用 `Microsoft.Windows.Globalization` 后失败。第 149 行包含零宽与恢复布局两次等待，不能区分哪一次超时。 / With links restored and the language API changed, a wait failed. Line 149 covers both collapse and restoration. |
| `trend04` | `8358d3a207f9` | 22 | 通过。分开检查零宽与恢复，显式恢复自动宽度，并检查折线边界。 / Passed after separating the waits, restoring Auto width explicitly and checking plot bounds. |

三个有发布记录的程序共用 #732 的 61 包校验表，含四个 DFUI 2.2.0 包。对比 100 个发布文件的摘要，只有 PackageSmoke 的 DLL 和 PDB 发生变化。完整诊断输入与原版对应文件仅 `App.TrendChecks.cs` 不同。两次失败各有一组截图和 UIA 树，均显示 `TRENDS FAILED`。两份进度记录依次对应最后一次试验的前 3 项和前 18 项。这两批有关闭日志，缺模块核对与进程退出码。

The three published consumers shared an identical 61-package verification record, including four DFUI 2.2.0 packages from #732. Only the PackageSmoke DLL and PDB differed across 100 published hashes. In the complete diagnostic exports, only `App.TrendChecks.cs` differed from the original inputs. Both failures have screenshots and UIA trees showing `TRENDS FAILED`. Their progress records match the first three and first 18 checks of the final diagnostic run, respectively. Both logged shutdown but lack module checks and process exit codes.

仅 `trend04` 有 6 项进程模块匹配与关闭回执。缩放 100%，高对比度关闭，10,000 条样本首次生成 3 个列表容器。检查含中英文标签、深浅主题、缺口和禁用状态。就绪 17,007 ms，停机 753 ms，退出码 0。没有这一批的截图或 UIA 树，也未覆盖 125% 或高对比度。

Only `trend04` has six matching process modules and a close receipt. At 100% scale with high contrast off, the list initially realized three containers for 10,000 samples. Checks covered Chinese and English labels, light and dark themes, data gaps and disabled states. Ready time was 17,007 ms and shutdown took 753 ms, with exit code 0. No screenshot or UIA tree was archived for this batch. It did not cover 125% scale or high contrast.
