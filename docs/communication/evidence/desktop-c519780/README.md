# Win11 桌面入口与回退 / Windows 11 desktop shortcuts and rollback

2027-01-01 UTC · Windows 11 Pro 26300 x64 · Release · [Windows CI #745](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/53131719910) · [发布及启动摘要 / Build and launch digests](launches.json)

Demo 和 Gallery 都从 `c519780c64396e489d7c72961e64a4ef4f285a5b` 构建。框架版本为 `2.2.0`，通讯包为 `0.0.0-sdkpreview.g3d807e7b31d4.n857e8882`。每个项目实还原 66 个包。两次构建均以警告作错误，日志未见警告或错误。

Both apps were built from the revision above with 66 restored packages each. Restore and publish treated warnings as errors. Neither log contained diagnostics. [Gallery verification](../gallery-c519780/README.md) covers the layout and interaction checks.

Demo 开启 `DfuiDemoCommunication`，关闭 `DfuiDemoAcceptance`。窗口显示的是本机模拟数据。30 分钟心跳用的是[另一份显式打开验收开关的程序](../3d807e7-win11/README.md)，没有把它装到桌面。

The desktop Demo includes the simulated communication page. The [30-minute heartbeat check](../3d807e7-win11/README.md) used a separate build with acceptance mode enabled. Neither application connected to equipment.

| 应用 / App | 发布文件、XBF / Files, XBF | 换入前 PID / Staged | 桌面 PID / Desktop |
| --- | ---: | ---: | ---: |
| Demo | 123, 11 | 3724 | 8048 |
| Gallery | 134, 26 | 2768 | 1432 |

- Demo 在连接后从 8 个样本增加至 204 个。设备修订为 0，已配置点数为 2，“保存”不可用。断开后状态为“模拟采集已停止”，趋势和样本归零。桌面重开后停留在登录页。第一次核对了 10 个模块，第二次登录前只加载了其中 6 个。
- The Demo sample count rose from 8 to 204. The read-only panel showed revision 0 and two configured points with Save disabled. Disconnect cleared the trend and samples. Ten modules were verified in the first process and six at sign-in in the second.
- Gallery 两次均打开“通讯模拟”，两次采样分别显示 130 和 146 个样本，缺口和忽略数均为 0。两次均显示写入已关闭，均核对了 10 个模块。
- Both Gallery launches reached the simulation page and loaded ten verified modules. The two separate processes showed 130 and 146 samples respectively, zero gaps, zero ignored samples and writes disabled.

## 切换版本 / Switching versions

已核对两个桌面入口的原始摘要，依次换入新版、切回旧版，再换入新版并复查。原版 `319cdc3` 应用和启动脚本保留。两个新版分别有独立的数据目录。共留存八组窗口树和 PNG，原件及脚本仅在验收环境保管。

Both desktop links were checked before replacement, switched to the new pair, restored to the previous pair and switched back. Version `319cdc3` and its launch scripts remain available. Each new app has a separate data directory. Eight matching window trees and screenshots and the switcher stay in the lab.

退出两个应用后，核对各应用版本目录中的 `previous.lnk` 与清单中的 `previousLinkSha256`，将链接复制回原桌面名称即可回退。恢复本版使用 `current.lnk` 和 `currentLinkSha256`。发现摘要变化时保留现有入口，先查明版本。

Close both apps. Match each version directory's `previous.lnk` against `previousLinkSha256` before copying it to the desktop under its original name. Use `current.lnk` and `currentLinkSha256` to return to this build. Investigate any changed digest before replacing a shortcut.

| 目录（相对用户配置文件） / Directory relative to the user profile | 桌面名称 / Desktop name |
| --- | --- |
| `Apps/WinUI-DFUI/c519780` | `WinUI DFUI Demo.lnk` |
| `Apps/WinUI-DFUI-Gallery/c519780` | `WinUI DFUI Gallery.lnk` |
