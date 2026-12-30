# Win11 x64 · #734 登录语言保存与重启 / Sign-in language persistence

2026-12-30 UTC · [Windows #734](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/52638051966) · `8358d3a207f9fe03fd87bd982d4a93fd58199bf6` · [核对索引 / Evidence](WIN11_835_LANGUAGE_PERSISTENCE.json)

Demo 使用新的应用数据目录，首次启动没有语言设置。启动器未指定界面语言。全程在登录页操作，未改动 Windows 的显示语言。

The Demo started with a fresh data directory and no saved language. The launcher supplied no language override. All changes were made on the sign-in page. The Windows display language was unchanged.

| 启动 / Launch | 操作 / Action | 核对结果 / Observation |
| --- | --- | --- |
| 1 | 打开应用，选择英语 / Start the app and select English | 初始界面为中文。应用重启，登录页显示英文。 / The initial Chinese page reopened in English. |
| 2 | 关闭后再次启动，选择中文 / Close, launch again and select Chinese | 首屏为英文。切换后重启，登录页显示中文。 / The app opened in English and restarted in Chinese. |
| 3 | 关闭后再次启动 / Close and launch again | 首屏仍为中文。 / The sign-in page remained in Chinese. |

3 次直接启动和 2 次应用自行重启均有进程退出记录，5 个退出码均为 0。两次重启的 7 个模块分别与发布清单一致。索引保留语言设置文件摘要、7 对截图与界面树的摘要以及采集文件清单。

All three direct launches and both application restarts exited with code 0. Each restart matched seven modules against the publish manifest. The index includes preference hashes, the digests of seven screenshot and accessibility-tree pairs, and the capture manifest hash.

两次选择语言时，旧窗口销毁，自动化工具对原窗口的调用均返回失败。核验依据是保存的设置、新进程的登录页和下一次独立启动的语言。此轮结果不补填[前一轮](WIN11_835_SIGNIN_AUDIT.md)缺失的退出码，不涉及账号验证或现场设备。

Both selections closed the old window. The automation calls against those windows reported failure. The saved preference, replacement windows and subsequent cold launches establish the actual outcome. The missing exit code in the [earlier run](WIN11_835_SIGNIN_AUDIT.md) remains unknown. Account verification and field devices were outside this check.
