# Win11 x64 · #734 英文登录与审计 / English sign-in and audit

CI `52638051966` · `8358d3a207f9fe03fd87bd982d4a93fd58199bf6` · [核对索引 / Evidence index](WIN11_835_SIGNIN_AUDIT.json)

## 窄窗与语言重启 / Narrow sign-in and language restarts

620 × 793 像素的英文登录截图中，`Code sign-in`、`Password sign-in` 和扫码标题均完整显示在一行内。UI Automation 提供了较长的登录方式名称，账号页和扫码页都有语言选择器。没有用截图推断悬停提示的行为。

The English 620 × 793 pixel captures showed both sign-in tabs and the scan heading in full on one line. UI Automation exposed longer names for the tabs and a language selector in both modes. Hover behavior was not recorded.

英语、中文、英语对应三个不同的进程，重启前后关系与语言界面一致。各有 7 个模块匹配 Win11 重发清单。三个进程都观测到关闭，退出码依次为 **0、未记录、0**。中文进程的关闭观察晚于新英语进程的启动记录，不能据此推断切换期间两个进程是否重叠。

The English → Chinese → English sequence used three distinct processes linked by their restart records. Each matched seven modules against the Windows republish. All three were observed closed. Exit codes were **0, unrecorded, 0**. The Chinese closure observation followed the new English launch timestamp. That observation alone cannot establish the exact overlap.

## 独立英文会话 / Separate English session

另一次英语启动匹配 7 个模块，连接模拟设备后匹配 10 个，退出码 0。设置页的三次检查各通过 4 项。宽窗实测 1,184 DIP，显示原生标题。窄窗及返回设置页均为 618 DIP，显示窄窗标题。每次只显示一个工作台标题。`About` 内容区仍在。

A separate English launch matched seven modules initially and ten after connecting to the simulator, then exited with code 0. Four title checks passed at each of three observations. The 1,184 DIP view used the native title. Both the narrow view and the return to settings measured 618 DIP and used the compact title. Each showed one workbench title. The About section remained available.

| 操作 / Step | 模拟采集 / Simulator | 可操作按钮 / Enabled actions |
| --- | --- | --- |
| 初始 / Initial | 未启用 / Disabled | 连接 / Connect |
| 连接 / Connect | 运行 / Running | 断开、重连 / Disconnect, reconnect |
| 重连 / Reconnect | 新会话运行 / Running in a new session | 断开、重连 / Disconnect, reconnect |
| 断开 / Disconnect | 停止 / Stopped | 连接 / Connect |

## 审计与诊断 / Audit and diagnostics

三份界面树中的预览是同一组 5 行。断开和重连各有一对请求与完成记录，首次连接只显示完成记录。导出时 SQLite 以独立查询统计到 7 行。审计模块已注册，完整性检查关闭，校验 0 行，有效性未判定。

Three UI trees showed the same five preview rows. Disconnect and reconnect each had matching request and completion records. Only the completion of the initial connection was visible. Independent SQLite queries counted seven rows at export. The audit module was registered. Integrity checks were disabled, with zero rows verified and no validity verdict.

界面显示导出 6 项。ZIP 内有一份清单及 5 个文件，大小和 SHA-256 均匹配清单。配置只含框架字段，15 条日志只含元数据。未见账号标识、自定义配置值、自由文本日志或原始审计行。导出时模拟采集已停，现场连接和写入均关闭。此结论限于所核对的 ZIP，不涵盖原始截图和界面树。

The UI reported six exported entries. The five payload files matched the manifest by size and SHA-256. Configuration contained framework fields only, and all 15 log entries contained metadata only. No account identifiers, custom setting values, free-form log text or raw audit rows were found in the ZIP. Simulated collection had stopped. Field connections and writes were off. These data-handling observations apply only to the reviewed ZIP, excluding raw screenshots and UI trees.
