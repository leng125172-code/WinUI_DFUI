# Win11 x64 应用包复核 / Application packages · ff41c9b

2026-12-30（UTC+8），提交 `ff41c9bdefd48c3ed0fb2ae1a5ac2691b93fde11`，Windows 构建 `52579955556`。三个应用均由 NuGet 包还原并发布，项目引用为 0。**PackageSmoke 三次实窗检查均通过，Gallery 有加载记录，Demo 本次只核到发布。**

All three x64 projects restored from packages without project references. PackageSmoke passed three window runs. The evidence also confirms the modules loaded by Gallery. Demo coverage here ends at publish.

## 构建来源 / Build identity

稳定包为 `2.2.0`，通讯预览包为 `0.0.0-sdkpreview.gff41c9bdefd4.n16beb2a3`。逐字节核对源码归档中的 318 份文件与 Git 提交，以及离线源中的 12 份 DFUI 包与 CI 原件。发布目标为 Release、`win-x64`。

| 应用 / App | NuGet 库 / Libraries | 其中 DFUI / DFUI | 缓存归档 / Archives | 发布文件 / Files | 其中 XBF / XBF |
| --- | ---: | ---: | ---: | ---: | ---: |
| Demo | 66 | 9 | 67 | 123 | 11 |
| Gallery | 66 | 9 | 67 | 134 | 26 |
| PackageSmoke | 61 | 4 | 62 | 100 | 2 |

每个缓存多出的一份归档是框架下载项 `Microsoft.Windows.SDK.NET.Ref 10.0.26100.57`。三份资产图均只声明这一项。按资产图摘要关联补充回执，核对外部源、版本、归档 SHA-256、原始 SHA-512 和 NuGet 内容摘要。SDK 与其他外部依赖的缓存文件未随本批归档，复核依据是缓存回执、包清单及 CI 记录。

Demo 和 Gallery 的 `libraries`、`targets` 和直接依赖组与各自的 CI 记录一致。两者均从 9 份 DFUI 包取得 8 个 DLL 和一份字体。CI 记录的 .NET SDK 为 11.0.101，Win11 发布脚本限定 10.0.402。两个应用各自的 PRI、运行时配置摘要与 CI 一致，EXE、应用 DLL 和 `.deps.json` 摘要不同。实窗记录只对照 Win11 发布清单。

Each cache included one SDK reference download outside the library count. Its cache receipt matched the declared dependency and package manifest. External archives were unavailable for direct rehashing. CI and desktop dependency graphs matched for Demo and Gallery. Their application binaries differed, so the desktop module checks use the corresponding desktop manifests.

**SDK 原件补核 / SDK archive follow-up**　从 Win11 全局缓存另取同版引用包。原包共 13,193,759 字节，包名、版本、SHA-256 和原始 SHA-512 与三份应用缓存回执相符。97 个 ZIP 条目通过 CRC 检查。额外的模板试跑回执未计入这三个应用。见[通讯页实窗复核](WIN11_FF41_PACKAGE_UI_LOAD.md)及其摘要。此项未复核其他外部包，也未验证证书链。

A separate copy from the desktop cache matched the three application receipts by SDK package ID, version and both raw archive hashes. All 97 ZIP entries passed CRC checks. This check did not cover other external archives or certificate trust.

## 实窗记录 / Window checks

PackageSmoke 使用稳定版 Core、Controls、Diagnostics 和 Storage.Sqlite。三次进程记录中的 EXE、应用 DLL 和这四个 DLL 均匹配同一发布清单。每次按顺序完成资源初始化、启动任务、页面导航、导航释放、系统强调色、控件模板与本地化、写就绪报告七个阶段。逐次核对主窗口、阶段顺序、语言、关闭请求和进程退出码。

| 语言设置 / Language | 控件预期 / Expected text | 就绪 / ms | 关闭至退出 / ms | 退出码 / Exit |
| --- | --- | ---: | ---: | ---: |
| en-US | 英文 / English | 24,255 | 741 | 0 |
| zh-CN | 中文 / Chinese | 9,507 | 804 | 0 |
| fr-FR | 英文回退 / English fallback | 9,281 | 796 | 0 |

[控件检查](../../tests/WinUI.DFUI.PackageSmoke/App.xaml.cs)在密码页、扫码页和返回后的密码页，分别核对切换按钮的读屏名称与提示，并检查账号占位符和支持文字。法语设置走英文预期，不能据此声称已提供法语翻译。权限与绑定检查期间主动关闭依赖动画，故三份回执的 `AccessDependentAnimations` 均为 `false`。

Gallery 的 EXE、应用 DLL 及 8 个 DFUI 库与 Win11 清单逐项一致，包含通讯宿主、抽象层、模拟器和桥接库。归档没有独立关闭回执，未判定正常退出。此处未复核 Demo 交互、持续负载、现场设备通信或写入。

All three PackageSmoke runs completed seven phases and exited with code 0. The French locale exercised English fallback. The access test deliberately disabled dependent animations. Gallery matched ten loaded files, with no independent exit receipt. Demo interaction, endurance and field I/O remain outside this review.

## 证据索引 / Evidence index

[脱敏索引](FF41_APP_PACKAGES.json)按应用分开保存资产图、包清单及发布摘要。用 `win11StartupSha256` 和 `dfuiPackages` 核对进程记录，`ciStartupSha256` 只标识 CI 产物。`assetSha256` 指包内 DLL 或字体。时间单位为毫秒。没有桌面端完整发布目录，无法重新计算全部已发布文件的摘要。

The index retains SHA-256 digests of source archives, package receipts, publish manifests and process observations. The complete desktop publish directories were unavailable for a second file-by-file check.
