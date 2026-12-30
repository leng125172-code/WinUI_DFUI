# Win11 x64 · #736 模板 R3 实窗核对 / Template runtime review

2026-12-30 UTC · CI `52641871125` · `f173b38376d59d7d25b49aedd66f5528ade26ece`
`WinUI.DFUI.Templates 2.2.0` · `0.0.0-sdkpreview.gf173b38376d5.n63275b47` · [发布清单 / Publish review](WIN11_F173_TEMPLATE_PUBLISH_R3.md) · [运行索引 / Runtime index](WIN11_F173_TEMPLATE_RUNTIME.json)

**7 个进程均有窗口记录，退出码均为 0。两条示例任务完成后，中文和英文界面都保留了运行中的说明。**

**All seven processes had a recorded window and exited with code 0. Both completed sample tasks retained a running message, one in Chinese and one in English.**

| 模板 / Variant | 截图对 / Pairs | 实载匹配 / Matched | 可核对的操作 / Observations |
| --- | ---: | ---: | --- |
| `workbench-default` | 8 | 4 | 未勾选协议时受阻。验证码方式提交后提示需接入鉴权服务。 / Agreement required. Code sign-in prompted for an authentication service. |
| `workbench-noauth` | 3 | 4 | 直接进入总览，启动示例任务并查看中文任务状态。 / Overview opened directly. The sample task and its Chinese status were captured. |
| `workbench-communication` | 2 | 6 | 登录标题完整显示，切换至扫码或工卡页。未验证扫码登录。 / Full sign-in heading and QR or badge view. No scan result. |
| `workbench-noauth-communication` | 11 | 6 | 窗口通知，中文切英文，英文任务页，切回中文。 / Window notification, switch to English, task view, return to Chinese. |
| `app-default` | 2 | 4 | 仅记录未勾选协议时的拦截。 / Only the missing agreement was tested. |
| `app-demo-auth` | 6 | 4 | 合成数据登录，进入总览，退出后返回登录页。 / Sample sign-in with synthetic data, overview, then sign-out back to the form. |
| `app-communication` | 1 | 6 | 登录页。 / Sign-in screen only. |

## 状态与语言 / Status and language

`ft-02-monitor` 和 `ft-04-en-monitor` 的任务标识各自匹配完成日志。状态分别为“已完成”和“Succeeded”，进度说明仍为“正在运行示例任务”和“Running sample task”。取消与重试均已禁用。切换到英文后，先前的中文通知保留原文，状态为 `Expired`。未测试英文新通知或重启后的语言设置。

Each monitor capture matched the task identifier to its completion log. The status showed success while the detail still indicated a running task. Cancel and retry were disabled. The earlier Chinese notification retained its text with an `Expired` status after switching to English. New English notifications and language persistence after restart were not tested.

33 对截图与 UI Automation 文件中，32 份界面树有内容。`ft-06-signin.md` 只有换行，该帧仅能核对登录页截图。另有总览及退出后登录页的截图和界面树。登出后合成标识仍保留，密码框恢复占位提示。未验证生产鉴权。

Of 33 screenshot and UI Automation pairs, 32 contained a populated tree. The sign-in tree named above contains only a line break. Separate captures and trees show the overview and the return to sign-in. The synthetic identifier remained on the form and the password placeholder returned. Production authentication was outside scope.

## 模块与证据 / Modules and evidence

`ft-run.tar` 的 88 个文件、`f-proof.tar` 的 36 个文件与展开件逐项一致。7 份加载记录均与 R3 发布清单相符，共 14 项应用 EXE 和 DLL、20 项 DFUI 库。应用文件按启动器记录核对。启动器源码已复算摘要，其 EXE 仅核对运行索引和采集方摘要。原件不随报告发布。

All 88 runtime files and 36 publish evidence files matched their archives. Seven load receipts matched the R3 manifests, covering 14 application EXE and DLL entries and 20 DFUI library entries. Application hashes come from launcher records. The launcher source was rehashed. Its executable digest was compared between the runtime index and the collector. Raw captures are excluded.

3 个通讯模板均部署了 `DfuiBridge`。首窗采样观察到 `Communication` 和 `Communication.Abstractions`，均未观察到桥接库。启动器在必需模块齐全后停止枚举。后续加载、现场通讯和设备写入均未验证。

All three communication variants deployed the bridge. Initial module samples included both communication libraries and showed no bridge load. Enumeration ended once all required modules appeared. Later loads, field communication and device writes remain unverified.

## 后续修订 / Subsequent change

提交 `1c79f4a239a9cbcad51509aa73112444b38c992a` 将两个模板的任务说明改为已完成步数。Linux x64 上从本地模板包生成应用和工作台，使用两份示例任务代码、对应资源和 #736 的 Core 包单独核对。两种语言下，完成时均为 10/10，第一步后取消均停在 1/10。模板包 SHA-256 为 `f7c43c6261e5b6bd6090b24260999d4790d3a7afa2b30f64d76faf866748e026`。本项只验证任务和资源，保留上面 #736 的界面问题。

The subsequent commit changed both templates to report completed steps. A separate Linux x64 check ran both generated task sources and resources with the #736 Core package. Both languages showed 10 of 10 on completion and 1 of 10 on cancellation after the first step. This check covered task behavior and resources only. The original #736 window observations stand.
