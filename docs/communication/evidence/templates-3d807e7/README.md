# 七个模板实例的 Win11 首屏 / Seven template projects on Windows 11

2027-01-01 · [Windows CI #745](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/53131719910) · `3d807e7b31d470fe307971678e240d809849c995`

七个生成工程在 Windows 11 x64 完成还原、Release 构建与发布。构建日志各为 0 警告、0 错误。启动发布目录的原始应用后，五个窗口进入登录页，两个关闭登录的工作台直接进入首页。七个进程均已退出，退出码为 0。

All seven generated projects restored, built and published on Windows 11 x64. Each Release build logged zero warnings and zero errors. Five published applications opened a sign-in screen. The two workbenches with sign-in disabled opened directly to the home page. All seven processes exited with code zero.

| 工程 / Variant | 通讯 / Module | 还原库数 / Libraries | 发布文件 / Files | PID | 首屏 / First view | 应用 DLL SHA-256 前缀 / Prefix |
| --- | --- | ---: | ---: | ---: | --- | --- |
| `app-default` | 关 / Off | 52 | 377 | 7768 | 登录 / Login | `69f50b5a50bb` |
| `app-demo-auth` | 关 / Off | 52 | 377 | 1608 | 登录 / Login | `73820db9a71e` |
| `app-communication` | 开 / On | 55 | 380 | 5384 | 登录 / Login | `b84e527765e2` |
| `workbench-default` | 关 / Off | 52 | 378 | 3428 | 登录 / Login | `fcff03c63b58` |
| `workbench-noauth` | 关 / Off | 52 | 378 | 7856 | 工作台 / Home | `d4369cdec561` |
| `workbench-communication` | 开 / On | 55 | 381 | 5004 | 登录 / Login | `e8a34c1b86f6` |
| `workbench-noauth-communication` | 开 / On | 55 | 381 | 2116 | 工作台 / Home | `99d2b6bdc196` |

## 模板和依赖 / Templates and dependencies

- Linux x64 使用 .NET SDK 10.0.402 和各自独立的模板目录执行 `dotnet new install` 与 `dotnet new`。模板包为 `WinUI.DFUI.Templates.2.2.0.nupkg`。七套命令回执分别对应 `dfui-app` 或 `dfui-workbench`，共 122 个交接文件、7 个不同的应用标识。
- Windows x64 使用相同 SDK 版本和 v2 发布脚本。每套工程有 13 份记录。首次 v1 脚本为发布命令和发布清单分配了同一个文件名，未计为合格结果。v2 分别写入 `publish.json` 和 `publish-files.json`。核对了 373 条库记录、7 条 Windows SDK 下载记录和 2,652 个发布文件。计数按工程累加。
- 依赖图对照 #745 的 x64 原件，分别核对 `libraries`、`targets`、`projectFileDependencyGroups`。示例认证应用对照默认应用，关闭登录的通讯工作台对照启用登录的通讯工作台，其余同名核对。每个实例保留独立发布清单、主程序集摘要及启动记录。

Seven isolated SDK 10.0.402 template installations and generation commands on Linux x64 produced 122 transferred files and seven distinct application IDs. Windows x64 used the same SDK version. The first script had a duplicate output name. Only v2 records qualify. Each project retained 13 build records. Checks covered 373 library entries, seven Windows SDK downloads and 2,652 files across the seven publication directories.

The three dependency graph sections match the x64 CI results. The demo authenticator uses the default app graph. The direct workbench with communication uses the communication workbench graph. The other five references have matching names. The binaries and launch records were checked separately for every instance.

## 发布与实际加载 / Published and loaded modules

三个启用 `--with-communication` 的工程引用 `0.0.0-sdkpreview.g3d807e7b31d4.n857e8882`。生成代码把连接、轮询、写入全部设为关闭。发布目录含通讯运行时、Abstractions 和 DfuiBridge。首屏取样时只见前两个通讯 DLL 已加载。四个未启用通讯的工程既未发布也未加载这三个文件。每个进程都加载了对应的应用 EXE、应用 DLL、Core 和 Controls。

登录页的 UI Automation 树有 25 个元素，含账号、密码、协议复选框和提交按钮。工作台的树有 23 个元素，含首页、监控、设置入口和示例任务。七份 PNG 的尺寸和各自窗口一致。单次进程采样时均有响应，所记 TCP 和 UDP 计数均为零。未输入账号，未验证登录结果、桥接调用、持续联网行为或任何现场读写。

The opt-in projects reference the preview above. Connections, polling and writes default to disabled. Three communication assemblies were published. The startup samples showed the runtime and Abstractions loaded. DfuiBridge appeared only in the publication manifests. The other four projects omitted all three. Every process loaded its own executable, application DLL, Core and Controls.

The five sign-in trees exposed 25 elements including the account, password, agreement and submit controls. The two workbench trees exposed 23 elements including navigation and sample tasks. All seven PNGs matched their window sizes. Each process responded when sampled and reported zero TCP and UDP entries at that instant. The checks did not test sign-in, bridge calls, continuous network activity or field I/O.

## 复核 / Verification

[脱敏摘要 / Summary](windows.json) · [字段和所需原件 / Fields and lab inputs](windows.json.md)

前两条命令在公开仓库根目录即可执行。第三条需要原始实验室文件，只读复核，不会重新构建或启动应用。

Run the first two commands at the public repository root. The last command requires the original lab files and reads them without rebuilding or launching an application.

```sh
python3 -IB tools/Verify-TemplateCommunicationWindows.py
python3 -IB -m unittest discover -s tools/tests -p test_template_communication_windows.py
python3 -IB tools/Verify-TemplateCommunicationWindows.py --lab "$TEMPLATE_LAB"
```
