# 启用通讯模块的模板首窗 / Template startup · ff41c9b

2026-12-30（UTC+8），提交 `ff41c9bdefd48c3ed0fb2ae1a5ac2691b93fde11`。Win11 x64 独立桌面通过 3 项，原生 Windows ARM64 构建机通过 2 项。**关闭认证的工作台仅有 x64 实窗记录。**

Both generated projects opened their first window and shut down cleanly on x64 and native ARM64. The workbench without authentication ran on x64 only.

| 系统 / Build | 项目 / Project | 根元素 / DIP | 就绪 / ms | 退出 / ms |
| --- | --- | ---: | ---: | ---: |
| x64 26300 | a2 · dfui-app | 1084 × 751 | 19,324 | 1,347 |
| x64 26300 | b2 · dfui-workbench | 1184 × 791 | 19,279 | 1,079 |
| x64 26300 | c2 · dfui-workbench，关闭认证 / no auth | 1184 × 791 | 18,859 | 992 |
| ARM64 26200 | dfui-app | 1008 × 711 | — | — |
| ARM64 26200 | dfui-workbench | 1008 × 711 | — | — |

x64 从启动进程计至桌面可见性检查结束，再计至进程退出。表中取整到毫秒。ARM64 回执未记录这两项耗时。

五次均确认主窗口在输入桌面可见、根元素已加载、Generic Host 已启动。通讯服务处于 `Disabled`，设备数为 0，连接、轮询、写入、发布、消息接收和查询全部关闭。逐对核对 `ready.json` 和 `closed.json` 中的运行标识、进程和窗口。宿主停止，服务容器已释放，通讯服务完成退出并释放资源，进程退出码均为 0。

All five observations paired the same process and window at startup and shutdown. The Host started with no devices and all six communication switches off. Each process released its resources and exited with code 0. ARM64 recorded no timings.

## 包和探针 / Packages and probes

Windows 构建 `52579955556` 使用同一份 `WinUI.DFUI.Templates.2.2.0.nupkg`，SHA-256 为 `0f9bd0cdc4283468ba3d83a5357d8e4f3de44910f86791663c6324ddad715377`。按架构分别核对 Core、Controls、Abstractions、Communication 和 DfuiBridge 五个包内的 DLL 与进程加载摘要。应用自身的 DLL 则对照发布清单核对。

| 架构 / Architecture | 通讯包版本 / Preview | Host DLL SHA-256 |
| --- | --- | --- |
| x64 | `0.0.0-sdkpreview.gff41c9bdefd4.n16beb2a3` | `f91ea790ae10f5f5dc78b92e455986186058bf0356c9a34dd4a9a75fe10144c5` |
| ARM64 | `0.0.0-sdkpreview.gff41c9bdefd4.n3b1716dd` | `daeef564627694e241d91b341099c7c1d8887b62c556f289bce8cf91e9f2a7e9` |

- x64 的 CI 只运行通讯模块。独立桌面使用 .NET SDK 10.0.402 重新安装模板、生成项目并发布。除随机应用标识外，a2、b2、c2 的 17、19、18 个源文件逐项匹配同包生成结果。c2 未生成工作台认证器。用[首窗校验工具](../../tools/Verify-TemplateWindows.py)从各自源文件重建的四个验收编译项与归档一致。
- ARM64 的两次实窗来自 `native-windows.json` 及单独的起停记录。六份探针输入中，两份与 Git 原文一致，另外四份按 Windows 的 CRLF 换行复算后匹配。两个项目的通讯模块源码与对应 x64 项目一致。

The x64 CI run covered modules only. The x64 windows were launched separately from fresh template installations. ARM64 CI retained both window receipts. The template package was common to both platforms. Each platform used its own communication packages and Host binary.

## 首次拒收与复核范围 / Rejected attempt and scope

x64 首轮 a1 在还原后报 `cache composition`，未计入实窗。初版校验器只统计了 `libraries` 的 55 项，漏计框架通过 `downloadDependencies` 单独下载的 `Microsoft.Windows.SDK.NET.Ref 10.0.26100.57`。后续三次保留全部 55 项检查，另核对唯一的 SDK 下载项及其归档和缓存元数据摘要。

[脱敏摘要](FF41_TEMPLATE_WINDOWS.json)记录两份 x64 归档、CI 产物、包、探针及逐窗回执的 SHA-256。`allFive` 仅收录五次共有的检查结果。`preparedOnly` 仅标识本地打包的 x64 校验工具。本次离线复核未取得桌面端运行器、发布目录和 NuGet 缓存实物，这部分只能核对回执中的摘要。桥接只核对程序集身份。本次未检验登录流程、设备通信、现场写入或长稳负载。

Attempt a1 stopped at the cache check before launch. Later attempts verified all 55 libraries plus the single SDK reference download. The JSON is a derived summary. Desktop runner, publish and cache files were unavailable for a second direct check. Bridge coverage was limited to assembly identity. Sign-in, equipment I/O and endurance were outside this check.
