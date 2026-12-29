# Windows 双架构 CI / Windows CI · be8cc975

[Windows #721](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/52596901877) · 2026-12-29 UTC · `be8cc9758af9d7bcdf3481f7ba67f536a3bf474b` · `workflow_dispatch` · attempt 1

x64 与原生 ARM64 作业通过。只有 ARM64 运行了两个通讯模板的首窗。NuGet 发布作业已跳过。[脱敏索引](BE8_WINDOWS_CI.json)列出包、程序集和归档的 SHA-256。

Both jobs passed. Only native ARM64 opened the two generated communication apps. NuGet publication was skipped. The [redacted index](BE8_WINDOWS_CI.json) lists package, assembly and artifact SHA-256 digests.

## 测试结果 / Tests

| 测试项目 / Suite | x64 通过 / Passed | ARM64 通过 / Passed | 原始记录 / Evidence |
| --- | ---: | ---: | --- |
| HostingTests | 557 | 557 | TRX |
| GalleryModelTests | 81 | 81 | 步骤日志 / Step counts |
| CommunicationTests | 533 | 533 | 步骤日志和包消费报告 / Step counts and consumer reports |
| Communication.DfuiBridgeTests | 84 | 84 | TRX |

每架构共 1,255 项，失败、跳过均为 0。四份 TRX 已逐项核对。打包时复跑的 533 项通讯测试只计一次。

Each architecture passed 1,255 tests with zero failures or skips. All four TRX files were checked per result. The second contract run during packaging adds no cases to the count.

## 包与执行范围 / Packages and execution

| 产物 / Artifacts | 版本 / Version | 已核对 / Verified |
| --- | --- | --- |
| DFUI | `2.2.0` | 7 nupkg + 5 snupkg |
| 通讯与桥接 / Communication and bridge · x64 | `0.0.0-sdkpreview.gbe8cc9758af9.nbbc6e10b` | 5 nupkg + 5 snupkg |
| 通讯与桥接 / Communication and bridge · ARM64 | `0.0.0-sdkpreview.gbe8cc9758af9.na0d45bb5` | 5 nupkg + 5 snupkg |

- **通讯 / Communication**　两端用 SDK 11.0.101 打包，分别核对包内 DLL、还原清单和实际加载摘要。桥接消费程序各记录 2 个样本、1 个趋势缺口、1 条告警。每端模拟 20 台设备、每台 100 点、周期 100 ms，约 5 秒内确认 5 条命令。另做 20 轮双宿主启停，各创建并释放 800 个会话。830 条受理命令中，820 条确认，10 条在停机时结果未定，均已入账。

  Both jobs packed with SDK 11.0.101. Package DLLs matched the corresponding restore and load records. Each bridge consumer observed two samples, one trend gap and one alarm. Each five-second simulation polled 20 × 100 points every 100 ms and acknowledged five commands. A separate 20-cycle test with two hosts per cycle released all 800 sessions on each architecture. Of 830 accepted commands, 820 were acknowledged and 10 remained indeterminate at shutdown.
- **模板 / Templates**　x64 构建 10 个 x64 变体并交叉构建 10 个 ARM64 变体。原生 ARM64 用自己的预览包重新构建 10 个。两端均运行两个模板的通讯模块。ARM64 另在 Windows 版本 26200 的交互桌面打开 `dfui-app` 和 `dfui-workbench` 的带认证通讯变体。两份首窗与关闭回执逐对匹配，根控件已加载，Host 启动后通讯为 `Disabled`，设备数为 0，停止、释放后退出码均为 0。

  x64 built ten variants per target. Native ARM64 rebuilt ten using its own previews. Both jobs ran the two generated communication modules. On Windows build 26200, native ARM64 also displayed both authentication-enabled communication variants. Each matching ready/closed pair confirms a loaded root, a started host with communication disabled and zero devices, clean disposal and exit code 0.
- **应用 / Applications**　两端的 Demo、Gallery 各核对 66 个包、0 个项目引用及应用 EXE、DLL。CI 只构建发布这两款应用，x64 也只编译发布 PackageSmoke。没有这三款应用的实窗结果，无法确认本提交新增的徽标圆点和文字垂直居中检查。免认证模板也只构建。

  Demo and Gallery each had 66 verified packages, no project references and matching application EXE/DLL hashes on both targets. These builds and the x64 PackageSmoke build provide no desktop result for the three apps, including the new badge alignment assertion. The no-auth variants were build-only.

- **运行时与存储 / Runtime and storage**　两端均运行任务、加密存储和存储负载检查。每端 12 轮，遥测写入 49,440 条，审计 192 条，遥测丢弃 0 条。

  Both architectures ran task, encrypted storage and storage load checks. Each recorded 49,440 telemetry writes, 192 audit rows and zero telemetry drops over 12 rounds.

## API 与发布 / API and release

x64 解决方案按 [PublicAPI 规则](../../Directory.Build.targets)构建。[通讯专项检查](../../tools/Verify-CommunicationApi.py)核对 Abstractions、Communication、Simulator、TestKit 共 1,530 条未发布声明，仅在 Abstractions 上重建基线并拒绝 10 个反例。DfuiBridge 的 127 条未发布声明随项目构建检查。此次未执行[正式 API 归档检查](../../tools/Verify-ReleasePackages.ps1)，`ApiPromotionVerified=false`。Core 仍有 10 条、Controls 仍有 7 条未归档，正式检查会拒绝当前基线。版本标签及其在 main 上的归属检查也已跳过。此处没有与历史发布包逐项比较二进制兼容性。

The x64 solution built with PublicAPI analysis. The communication guard counted 1,530 draft declarations across four libraries. It rebuilt the baseline and rejected ten changes on Abstractions alone. The bridge tracks 127 drafts in its project build. Release promotion was disabled. Core has ten and Controls seven unshipped declarations, so the current baseline would fail the release check. Tag and main ancestry checks were skipped. This run includes no binary compatibility comparison with earlier releases.

## 复核边界 / Evidence limits

13 份归档中，12 份已复算摘要并逐文件比对。未取得 `windows-arm64-probes`，无法独立复算该归档中的交叉发布二进制。ARM64 运行结果来自单独归档，含原生进程记录、TRX、模板和存储回执。此处未验证现场设备、8 小时长稳或正式分发。

Twelve of thirteen artifact ZIPs matched their digests and extracted files. The cross-published binaries in `windows-arm64-probes` were unavailable for independent hashing. Separate archives supplied the native ARM64 process logs, TRX, template and storage receipts. This review covers no field hardware, eight-hour qualification or distribution approval.
