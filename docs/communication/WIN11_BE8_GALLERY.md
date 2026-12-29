# Win11 x64 Gallery 通讯模拟 / Gallery simulation · be8cc975

**英文窄窗出现列表空白。** 第三次模拟断线时，趋势和告警正文同时消失。下一张截图已提示重连成功，两处仍为空白。再下一张才重新显示。不能由这三张截图推算连续空白时长。

At the third simulated interruption, both lists went blank in the narrow English window. They were still blank in the first recovery image and visible again in the next sample. The captures do not establish how long the lists remained blank.

## 窗口记录 / Window evidence

2026-12-29 UTC · [Windows #721](BE8_WINDOWS_CI.md) · `be8cc9758af9d7bcdf3481f7ba67f536a3bf474b` · `2.2.0` · `0.0.0-sdkpreview.gbe8cc9758af9.nbbc6e10b`

中文宽窗中，读取次数从 64 增至 119 时显示正在重连，恢复后为 134。日志在 20:57:54、20:59:18 和 20:59:43 各记录一次模拟传输中断。下表取自 438 × 835 像素英文截图，写入时间截到毫秒。告警三项依次为当前、累计记录、状态变化次数。

The wide Chinese view showed 64 successful reads, 119 while reconnecting and 134 after recovery. Three transient transport warnings were logged. The table uses write times truncated to milliseconds for the 438 × 835 English images. Alarm counts are active, recorded and state changes.

| UTC | 成功读取 / Reads | 告警 / Alarms | 趋势与告警正文 / List contents | 非白像素，趋势和告警 / Nonwhite pixels |
| --- | ---: | --- | --- | ---: |
| 20:59:28.335 | 302 | 0 / 2 / 4 | 第二次恢复，8 行及无活动告警提示 / Eight rows and empty-state text | 3,729 / 1,222 |
| 20:59:45.102 | 334 | 1 / 3 / 5 | 重连中，两处空白 / Reconnecting, both blank | 0 / 0 |
| 20:59:46.171 | 336 | 0 / 3 / 6 | 已恢复，两处仍空白 / Recovered, both blank | 0 / 0 |
| 20:59:47.175 | 339 | 0 / 3 / 6 | 8 行及无活动告警提示再次可见 / Eight rows and empty-state text visible again | 3,736 / 1,222 |

以图像左上角为原点。两处均取 `33 ≤ x < 400`，趋势取 `260 ≤ y < 482`，告警取 `563 ≤ y < 615`。两张异常截图的选区内全部为不透明白色。`be8cc975` 的 `GalleryCommunicationSimulationPage.Refresh` 每次重设两个列表的 `ItemsSource`，定时刷新间隔为 500 ms。截图无法单独确认渲染原因。

Both regions use `x = [33, 400)` from the top left. The trend uses `y = [260, 482)` and alarms use `y = [563, 615)`. Both regions were solid opaque white in the two affected samples. This revision replaced both item sources on refresh with a 500 ms timer. The images alone cannot identify the rendering cause.

8 份窄窗 UI 自动化树完全相同，只有 13 个编号项，缺少正文。5 份宽窗树各有 73 项。恢复到 1194 × 825 后，英文和中文的树中分别读到 384、452 次，均含 8 行趋势和无活动告警提示。控件树与截图分别采样，读数可能不同。

英文窗口标题为 `DFUI Control Gallery`，页面标题为 `Device simulator`，搜索提示也已切到英文。9 份英文树中，`PART_BackButton` 的辅助名称仍为“返回”，`PART_PaneToggleButton` 仍为“切换导航”。

All eight narrow UI Automation snapshots had the same 13 indexed elements and omitted the content area. The five wide trees had 73 each. After widening, English and Chinese trees both exposed the eight rows and the empty-state text. Trees and images were sampled separately. The window title, page heading and search prompt switched to English. In all nine English trees the accessible names of the back and navigation toggle buttons remained Chinese.

## 后续复测 / Retest for `6d0…`

1. 新包单独记录提交、发布清单、加载模块与退出码。中文宽窗打开“通讯模拟”，模拟断线一次，等温度恢复。 / Record the new build and loaded modules separately. Open the Chinese simulation in a wide window, disconnect once and wait for readings to resume.
2. 切至英文并收窄到 438 × 835 像素。滚动整页，直到两份列表和 `Simulate disconnect` 同屏。再操作两次，每次等恢复后才继续。 / Switch to English, narrow the window and scroll the page to show both lists and the button together. Trigger two more interruptions, waiting for each recovery.
3. 断线前至恢复后至少两轮刷新，连续采集画面并另存控件树。核对已有趋势行持续可见，活动告警有正文，恢复后显示无告警提示。另核窄窗控件能否访问、按钮名称是否随语言切换，最后放宽窗口并切回中文。 / Record continuously through at least two refreshes after recovery. Check trend rows, active alarm text and the recovered empty state. Verify narrow accessibility and button languages separately, then widen and return to Chinese.

## 证据范围 / Evidence limits

318 个输入文件与该提交相符，66 个 NuGet 库、0 个项目引用。9 个 DFUI 包摘要与 CI 一致，8 个库摘要与桌面发布清单相符。桌面 EXE 和应用 DLL 与 CI 构建摘要均不同，归档缺少进程模块回执。21:01:23 进程退出码为 0。未验证后续修复、其他 DPI、高对比度或 ARM64 窗口。仅本机模拟，未连接现场或执行写入。

All 318 input files matched this commit. The restore used 66 packages and no project references. Nine DFUI package hashes matched CI and eight library hashes matched the desktop publish manifest. Both desktop application binaries differed from CI. No loaded-module receipt was available. Exit code was zero. Later fixes, other DPI settings, high contrast and ARM64 windows remain unverified here. Local simulation only, with no field connection or writes.

| SHA-256 | 摘要 / Digest |
| --- | --- |
| 输入清单 / Input manifest | `778892f1541a4d31a350caae539f9d011739c13a10dc161780db796790ec6bb7` |
| 桌面发布 / Desktop publish manifest | `7d511c69ac952bbb1dfaff967ef4ab5a6c93fffd32373149a59e601d41f466e2` |
| 运行归档，6 个文件 / Session archive, 6 files | `79ccc87907fd37feb5e6f4a8b5df0eafe1e2358442d0d53fd0295b883d506a3b` |
| 界面归档，127 个文件中复核 Gallery 11 图、13 树 / Capture archive, 11 Gallery images and 13 trees reviewed | `3868dfe5f8a6796fe8f74a2721e9b0e701ff1e11d81b3a5f4b58bcfa3423f45f` |
| 退出回执 / Exit receipt | `3445fc56aa1acab9e6ef0c8ce9903cb2ae61bcbb8814d78ad8d46e1cad24ddf7` |
