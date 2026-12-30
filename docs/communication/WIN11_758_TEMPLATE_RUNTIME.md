# Win11 x64 · #741 模板实窗复核 / Template runtime review

**七个模板均显示窗口并正常退出。九项示例任务完成时都显示 10/10，三项取消后分别停在 9/10、8/10、8/10。九项完成消息均可在对应的文件日志摘录中查到，界面日志列表中可核对七项。**

**All seven template applications opened a window and exited with code 0. Nine sample tasks finished at 10/10. Three canceled tasks stopped at 9/10, 8/10 and 8/10. The per-process log extracts matched all nine completions. The captured UI log lists matched seven.**

2026-12-30 UTC · Windows 11 x64 `10.0.26300.0` · SDK `10.0.402` · `Release win-x64` · `templates-01`

[Windows CI #741](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/52681566750) · `758c36757479dcc0d5fde3779b497e76cae42861` · `WinUI.DFUI.Templates 2.2.0` · `0.0.0-sdkpreview.g758c36757479.n188bfc4f`

[发布核对 / Publish review](WIN11_758_TEMPLATE_PUBLISH.md) · [运行索引 / Runtime index](WIN11_758_TEMPLATE_RUNTIME.json) · [#736 原始问题 / Prior observations](WIN11_F173_TEMPLATE_RUNTIME.md)

## 窗口与操作 / Window observations

以下为使用 #741 包在独立 Win11 桌面运行的未插桩模板。每组按模板名、窗口标题与文件时间关联。截图与 UI Automation 树的归档时间差不超过一秒，均落在相应进程的装载记录与退出记录之间。界面树不含 PID，秒级时间也无法还原点击时刻。

These uninstrumented applications ran on a separate Win11 desktop using the #741 packages. Each pair was associated by variant, window title and archive times. The PNG and UI Automation tree were recorded at most one second apart, between the matching load and exit receipts. Trees have no PID. Second-resolution file times cannot identify click times.

| 组 / Group | 模板 / Variant | 采集对 / Pairs | 模块 / Modules | 观察 / Observed |
| --- | --- | ---: | ---: | --- |
| 01 | `workbench-default` | 3 | 4 | 从登录表单切至扫码或工卡页，再返回原表单。 / Sign-in form, QR or badge view, then the original form. |
| 02 | `workbench-noauth` | 18 | 4 | 进入总览。中文和英文均有取消记录，英文重试完成。 / Overview, cancellations in both languages and a successful English retry. |
| 03 | `workbench-communication` | 4 | 6 | 由 1186 × 793 缩至 624 × 793 像素，在窄窗切至扫码页，恢复宽度后仍在扫码页。 / Resized from 1186 × 793 to 624 × 793 px, switched to the QR view and retained it after resizing back. |
| 04 | `workbench-noauth-communication` | 8 | 6 | 同一进程中，中文和英文任务都有从第 7 步到完成的记录。 / The same process showed steps 7 and 10 for separate Chinese and English tasks. |
| 05 | `app-default` | 2 | 4 | 提交后提示需先勾选协议。 / Submitting the form prompted for agreement. |
| 06 | `app-demo-auth` | 12 | 4 | 示例登录后进入总览，执行、取消和重试任务，切换深色后退出并返回登录页。 / Sample sign-in, overview, task completion, cancellation and retry, then dark theme and sign-out back to the form. |
| 07 | `app-communication` | 2 | 6 | 由普通登录表单切换到验证码表单，未测试发码或验码。 / Switched to the verification-code form. Code delivery and validation were outside scope. |

共 49 对记录，按文件摘要去重后有 36 份界面树、41 张截图和 41 种配对。当前界面语言按页标题或登录控件判断，中文 40 对、英文 9 对。02、04 的英文任务页仍保留旧任务的中文进度说明，新建英文任务显示英文步数。06 的总览切换主题前后界面树相同，截图亮像素占比从 98.62% 降到 0.51%，退出后登录页仍为深色。

The 49 pairs contain 36 distinct trees, 41 distinct images and 41 distinct pairs by digest. Headings or sign-in controls identify 40 Chinese and nine English captures. In 02 and 04, earlier progress captions remained in Chinese on the English task page. New English tasks showed English step counts. In 06, the overview tree stayed the same while the fraction of bright pixels fell from 98.62% to 0.51%. The sign-in screen remained dark after sign-out.

## 任务与完成消息 / Tasks and completion records

[#736](WIN11_F173_TEMPLATE_RUNTIME.md) 曾在完成状态下保留运行中的提示。两个模板自 `1c79f4a` 起按已完成步数报告进度。本次 20 对任务页记录共出现 62 行任务。按执行编号去重后有 12 项，其中 6 项同时看到了运行中和完成两种状态。9 项完成记录的进度说明均为 10/10，取消和重试按钮均禁用。取消的 3 项只允许重试。两次重试均取得新编号，保留了原取消编号的关联。

In [#736](WIN11_F173_TEMPLATE_RUNTIME.md), completed tasks retained a running message. Since `1c79f4a`, both templates report completed steps. The 20 task-page pairs contain 62 observations of 12 distinct executions. Six executions were seen both running and completed. All nine successful tasks showed ten of ten steps with cancel and retry disabled. Only retry was enabled on canceled tasks. Both retries used new IDs linked to the canceled executions.

| 组 / Group | 成功 / Succeeded | 取消 / Canceled | 重试 / Retry | 界面完成消息 / UI matches | 文件完成消息 / File matches |
| --- | --- | --- | --- | ---: | ---: |
| 02 | T01–T04、T07 | T05 9/10、T06 8/10 | T06 → T07 | 3 | 5 |
| 04 | T08、T09 | — | — | 2 | 2 |
| 06 | T10、T12 | T11 8/10 | T11 → T12 | 2 | 2 |

**T04 和 T07 的完成消息只在文件摘录中匹配。** 02 组的 `02-en-complete`、`02-log`、`02-logs-bottom` 三次采集内容完全相同，日志列表均有 8 个条目，只能匹配 T01、T02、T03。操作记录写明滚动到底部未成功，无法判断 T04 和 T07 能否在界面中翻到。02 组早期取消控件定位失败，有一次点击时任务已完成。04 组一次语言选项定位失败。后续状态分别有取消、重试和英文界面记录，未将早期操作计为成功。

**Only the file extracts matched the completion messages for T04 and T07.** The three 02 captures named above are identical. Each tree contains eight log items, matching only T01, T02 and T03. The reported scroll to the bottom failed. Whether scrolling would expose T04 and T07 remains unverified. The operator also reported missed cancel controls in 02, one click after completion and a missed language item in 04. Later captures separately show cancellation, retry and English UI. Earlier attempts remain unconfirmed.

退出后，采集端按模板与进程号选取三个隔离目录下的应用日志。从每条示例任务完成消息提取执行编号，将小写、带连字符的 D 格式按 UTF-8 计算 SHA-256。复核时按模板、进程号与 `loaded.json` 摘要匹配，逐项核对编号及出现次数。九个成功编号各出现一次，三个取消编号均未出现。原日志摘要来自采集端，复核使用脱敏摘录。原始日志、执行编号、截图与界面树均不随报告发布。

After exit, the collector selected the application logs in three isolated directories by variant and PID. Each sample completion contributed the SHA-256 of its lowercase, hyphenated D-format execution ID encoded in UTF-8. Review matched each extract to the variant, PID and `loaded.json` digest, then checked each ID and its occurrence count. Each success appeared once. No canceled ID appeared. The collector supplied the raw log hashes. Review used sanitized extracts. Raw logs, execution IDs, screenshots and UI trees remain private.

## 装载与归档 / Loaded modules and archives

逐一复算 2,652 个发布文件。7 份装载记录共匹配 14 项应用 EXE 和 DLL、20 项 DFUI 模块。03、04、07 组均发布了 `DfuiBridge`，启动采样观察到 `Communication` 和 `Communication.Abstractions`，未观察到桥接模块。启动器每 300 ms 检查一次，必需模块齐全后结束采样。已核对启动器文件摘要、x64 PE 头及七份清单摘要，未重建启动器。

All 2,652 published files were rehashed. Seven load receipts matched 14 application EXE and DLL entries and 20 DFUI module entries. Groups 03, 04 and 07 deployed `DfuiBridge`. Startup samples showed both communication libraries without a bridge observation. The launcher polls every 300 ms until required modules are present. Its digests, x64 PE header and seven embedded manifest hashes were checked. The launcher was not rebuilt.

| 输入 / Input | SHA-256 |
| --- | --- |
| `ft-run.tar` · 112 项与索引 / entries plus index | `16de9a5a8fdbadc92c80fb88caee23bb0dc066b5f0e53722367741cd4a50b9a6` |
| `tasklogs-741.json` · 3 份摘录 / extracts | `20e293d837188b5cedddc73e0f44ab7339ee21315c4f2c46ba3add2cb3c21335` |
| `Launch741.exe` | `d0d083f5cd2b5b04460d77526678bae0a11bf286b3ab5ffe670b08ffdc496a5e` |
| [发布索引 / Publish index](WIN11_758_TEMPLATE_PUBLISH.json) | `8b41b05de466e8a14d67a17d6635594dbd46f0a0b1f1e39541c632484120361f` |

运行索引中的 `completionLog` 只指界面树中可核对的完成消息，`diskCompletionLog` 只指文件摘录。此次未覆盖后续模块装载、生产鉴权、扫码或工卡验证、通讯读写、实际设备、异常停机后的日志恢复、其他平台或长时间界面响应。

In the runtime index, `completionLog` means a completion in a captured UI list and `diskCompletionLog` means a match in the file extract. Later module loads, production authentication, QR or badge verification, communication reads and writes, physical devices, log recovery after abnormal shutdown, other platforms and long-duration UI response were outside scope.
