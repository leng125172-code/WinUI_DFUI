# Win11 x64 · #734 控件展厅与包启动检查 / Gallery and PackageSmoke

CI `52638051966` · `8358d3a207f9fe03fd87bd982d4a93fd58199bf6` · [核对索引 / Evidence index](WIN11_835_GALLERY.json)

## 模拟断线与恢复 / Simulator disconnects and recovery

首页和通讯模拟页在同一进程中各记录了 10 个模块，逐个匹配 Win11 本次发布清单，退出码为 0。四轮都留下了温度恢复记录。数据来自本机模拟器，现场连接和写入均关闭。

Home and the simulator page ran in one Gallery process. All ten recorded modules in each view matched the Windows republish manifest. The process exited with code 0. All four rounds captured temperature readings after recovery. The simulator ran locally with field access and writes disabled.

| 轮次 / Round | 断线阶段留存 / Disconnect evidence | 恢复时成功读取次数，界面树与截图 / Reads on recovery, UIA and image | 恢复时活动、记录、状态变化 / Active, recorded, changes on recovery |
| --- | --- | --- | --- |
| 1 · 中文 | 操作时仅在终端见到请求，归档无该帧 / Request reported in the live terminal only. No archived request capture. | 157 · 158 | 0 · 1 · 2 |
| 2 · 中文 | 仅界面树有请求，等待数据，按钮禁用 / UIA only. Disconnect requested, waiting for data, button disabled. | 185 · 186 | 0 · 2 · 4 |
| 3 · 中文 | 界面树显示已请求断开，截图显示正在重连和一条离线告警 / UIA shows the request. The image shows reconnection and one offline alarm. | 212 · 213 | 0 · 3 · 6 |
| 4 · English | 界面树与截图均显示正在重连，活动告警 1 条，累计 4 条，状态变化 7 次 / Both show reconnection with one active alarm, four records and seven state changes. | 311 · 312 | 0 · 4 · 8 |

界面树和截图分别采集。第三轮两份记录的成功读取次数都是 206，告警计数却分别为 0、2、4 和 1、3、5。返回中文模拟页时，界面树显示成功读取 517 次、趋势点 513 个、活动告警 0 条。以上记录无法精确测量重连时长。

UI Automation (UIA) trees and screenshots were captured separately. In round three both show 206 reads, but the alarm counts differ, with 0, 2, 4 in UIA and 1, 3, 5 in the image. The Chinese simulator view on return showed 517 reads, 513 trend points and no active alarms in UIA. The captures do not establish reconnection latency.

## 英文窄窗 / Narrow English window

438 × 835 像素的截图显示搜索框位于标题栏下方。滚动后可见 8 行温度、无活动告警的提示及模拟断线按钮。另有导航菜单展开、收起和首页截图。5 份窄窗界面树各有 13 个编号节点，仅覆盖标题栏、导航按钮、搜索框和系统控件。正文和菜单项仅经截图核对，辅助功能访问仍待验证。

At 438 × 835 pixels, search appeared below the title bar. The scrolled image showed eight temperature rows, the empty alarm message and the disconnect button. Other images show the navigation pane open and closed and the Home page. Each of the five narrow UIA trees contained 13 indexed nodes covering the title bar, navigation buttons, search and system controls. Page content and menu items were visible in images only. Their accessibility remains unverified.

## PackageSmoke

三种语言均有独立的 7 阶段进度记录与就绪报告，每次 6 个模块均与对应发布清单一致。三次均为 `PASS`，关窗后进程已停止，退出码均为 0。原报告均保留 `AccessDependentAnimations=false`。法语覆盖限于 PackageSmoke。

Each language produced a seven-stage log and a readiness report. All six recorded modules per run matched the PackageSmoke publish manifest. All runs reported `PASS`, closed and stopped with exit code 0. Each report recorded `AccessDependentAnimations=false`. French coverage is limited to PackageSmoke.

| 语言 / Locale | 就绪 / Ready (ms) | 停止 / Stop (ms) |
| --- | ---: | ---: |
| zh-CN | 10,923 | 772 |
| en-US | 10,708 | 747 |
| fr-FR | 10,951 | 728 |
