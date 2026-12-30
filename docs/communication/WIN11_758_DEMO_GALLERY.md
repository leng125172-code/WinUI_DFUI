# Win11 x64 上的 Demo 与 Gallery / Demo and Gallery on Win11 x64

2026-12-30，公开构建 #741 的两个 Release 应用在 Windows 11 x64 桌面运行。Demo 离页返回后仍在原采集会话，手动重连和停止后再启动分别进入新会话。Gallery 的四次模拟断线均自动恢复，最后显示累计 4 条告警、8 次状态变化、当前 0 条。三个窗口所属进程退出码均为 0。

On 2026-12-30 the two Release apps from public build #741 ran on a Windows 11 x64 desktop. Demo returned to the same collection session after navigation. Reconnecting and starting again after a stop each opened a new session. Gallery recovered automatically from four simulated disconnects and ended with four recorded alarms, eight state changes and none active. All three window processes exited with code 0.

[机器摘要 / Machine-readable record](WIN11_758_DEMO_GALLERY.json) · `758c36757479dcc0d5fde3779b497e76cae42861` · Windows CI `52681566750` · `win-x64`

## 发布文件与进程 / Published files and processes

两应用均通过 `PackageReference` 还原 66 个包，包括相同的 5 个 DFUI 2.2.0 包和 4 个通讯预览包 `0.0.0-sdkpreview.g758c36757479.n188bfc4f`。逐项比对发布清单、已装载 DFUI 文件与包内程序集摘要。Demo 发布 123 个文件，含 11 个 XBF。Gallery 发布 134 个文件，含 26 个 XBF。

Each app restored 66 packages via `PackageReference`, including the same five DFUI 2.2.0 packages and four communication packages at `0.0.0-sdkpreview.g758c36757479.n188bfc4f`. The review matched published files, loaded DFUI modules and packaged assembly hashes. Demo published 123 files including 11 XBFs. Gallery published 134 including 26 XBFs.

| 应用与 PID / App and PID | 独立 UIA / PNG | 点击后观察 / Post-click records | 模块采样 / DFUI module snapshots |
| --- | ---: | ---: | --- |
| Gallery 9956 | 15 / 10 | 8 | 首窗已加载 10 个模块，含桥接、通讯运行时和模拟器。 / All ten were present at the initial window, including the bridge, runtime and simulator. |
| Demo 2984 | 2 / 1 | 1 | 中文登录页加载 6 个模块，未见通讯模块。 / The Chinese sign-in window loaded six, with no communication modules observed. |
| Demo 9860 | 19 / 13 | 11 | 英文登录页与总览各 6 个。未连接时为 8 个，新增抽象层和桥接。连接后及退出前为 10 个，新增通讯运行时和模拟器。 / Sign-in and overview each showed six. The disconnected page had eight after loading abstractions and the bridge. Connection and the last pre-exit sample showed ten including runtime and simulator. |

Demo 的中文登录页打开语言列表，列有中文和英文。选择英文后，2984 退出，随后在 9860 上看到英文登录页、扫码页、密码页和生产总览。启动器为首次进程指定了隔离数据目录。重启进程归在同一组记录中。切换时原窗口已关闭，未保存选择动作后的首次观察。记录未包含父 PID 和重启进程的环境变量，无法单独据此证明父子关系或目录继承。

Demo opened the Chinese and English choices on the Chinese sign-in screen. Following the English selection, 2984 exited. Process 9860 showed English sign-in, the QR view, password view and production overview. The launcher set an isolated data directory for the first process. The second process is recorded in the same run. The initial post-selection observation was lost when the original window closed. The records lack a parent PID and the second process's environment, so they cannot independently establish parentage or storage inheritance.

## Demo 连接与停止 / Demo connection and stop

| 采样 / Samples | 会话 / Session | 趋势点与样本 / Trend points and samples | 窗口状态 / Window state |
| --- | ---: | ---: | --- |
| d11–d13 | 0 → 1 | 0 / 0 | 初始只允许连接，启动中三个连接操作均禁用。 / Only Connect was initially available. All three controls were disabled during startup. |
| d14–d17 | 1 | 9 / 18 → 131 / 262 → 143 / 286 | d15 返回生产总览。重新进页后会话编号不变，读数继续增加。 / d15 shows the overview. On return the session number was unchanged and counts continued to increase. |
| d18–d19 | 2 | 0 / 0 → 28 / 56 | 重连时温度和循环数显示短横线，随后出现新读数。 / Reconnect cleared both readings to dashes before new values appeared. |
| d20–d21 | 2 | 0 / 0 | 两次采样均为已停止，只有连接可用。 / Both samples showed Stopped with only Connect available. |
| d22–d23 | 3 | 0 / 0 → 17 / 34 | 再次连接，退出前仍有采样。 / Collection resumed before the application exited. |

运行时参数页的读取可用、保存禁用。回到连接页时，点击后的观察先录得 258 个样本，随后独立 UIA 为 262。离页前后会话编号和递增读数支持采集延续，离页期间没有逐帧记录。

Read was enabled and Save disabled in the running parameter view. On return the click observation contained 258 samples and the separate UIA sample had 262. The session number and rising counters support continuity across navigation. The interval away from the page was not continuously recorded.

## Gallery 模拟断线 / Gallery simulated disconnects

告警三列数字依次为当前、累计记录、状态变化。成功读取次数取自点击后的 UIA 观察和自动恢复后的独立 UIA。画面与控件树分开采集，同一步可以捕获不同状态。

Alarm triples show active, recorded and state-change counts. Successful reads come from the post-click UIA observation and the separate UIA sample after automatic recovery. Images and control trees can show different instants of the same step.

| 点击与恢复 / Drop and recovery | 成功读取 / Successful reads | 点击后 UIA / Post-click UIA | 该步画面 / Image at this step | 恢复后 / Recovered |
| --- | ---: | ---: | ---: | ---: |
| g03 → g04 | 243 → 310 | 0 / 0 / 0 | 1 / 1 / 1 | 0 / 1 / 2 |
| g07 → g08 | 455 → 483 | 0 / 1 / 2 | 0 / 2 / 4 | 0 / 2 / 4 |
| g09 → g10 | 560 → 607 | 0 / 2 / 4 | 1 / 3 / 5 | 0 / 3 / 6 |
| g14 → g15 | 740 → 775 | 1 / 4 / 7 | 0 / 4 / 8 | 0 / 4 / 8 |

第 1、3 次的嵌入图显示重连中，第 4 次的 UIA 记录模拟设备离线。第 2 次没有截到活动告警，后续独立 UIA 为 456 次读取，温度仍在等待，告警已恢复。g16 切到状态徽标页，g17 返回时已有 957 次成功读取。Gallery 在进程 9956 内从中文切到英文，再切回中文。末次 UIA 显示 1,032 次成功读取、2,056 个样本、1,028 个趋势点，缺口和忽略计数均为 0。

Embedded images show reconnection on drops one and three. UIA shows a simulated offline alarm on drop four. The active alarm on drop two was not captured. Its next UIA sample showed 456 reads and a cleared alarm while temperature was still pending. After visiting Status badge at g16, the monitor showed 957 reads at g17. Gallery switched from Chinese to English and back in process 9956. The last UIA sample showed 1,032 reads, 2,056 samples, 1,028 trend points, zero gaps and zero ignored samples.

## 证据范围 / Evidence limits

归档含 10 份进程记录、36 份独立 UIA、24 张独立 PNG 和 20 份点击后观察。独立 PNG 共 22 个不同摘要，d11 与 d12、d20 与 d21 各为同一静态画面。观察另含 13 张嵌入图。其中 12 份观察与对应 UIA 使用同一快照，7 份另采，g03 只有观察。画面数字用离线文字识别核对。公开摘要保留计数、版本和摘要值，省略登录输入、原图、完整控件树和本机目录。

The archive contains ten process records, 36 separate UIA snapshots, 24 standalone PNGs and 20 click observations. The standalone PNGs have 22 distinct hashes. The two unchanged pairs are d11/d12 and d20/d21. Observations contain 13 additional embedded images. Twelve observations share the corresponding UIA snapshot, seven have separate samples and g03 has only the observation. Image counts were checked using offline OCR. The public summary omits sign-in details, images, full control trees and local directories.

两个应用均使用本机模拟数据，界面标明写入关闭。此处未测试现场设备、写入、30 分钟界面心跳、主题切换、实际 DPI 变化或 ARM64。退出码只证明进程正常退出，无法说明每个后台任务的释放时序。

Both apps used local simulated data with writes shown as disabled. This run did not test field devices, writes, a 30-minute UI heartbeat, theme changes, actual DPI changes or ARM64. Exit codes establish normal process exit without timing individual background task disposal.
