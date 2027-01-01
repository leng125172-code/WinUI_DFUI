# Win11 上的 Gallery 通讯模拟页 / Gallery communication simulation on Win11

2027-01-01 · Windows 11 x64 26300 · 96 DPI · Release `win-x64`

在 438 像素宽的窗口清空搜索框，切换语言，再放大到 1,266 像素。修订 `c519780` 的 73 组截图和自动化记录中都能读到采集次数。其中 35 组的搜索框为空，建议列表均已关闭。四次模拟断线后，界面显示当前告警 0 条、历史记录 4 条、状态变化 8 次。

After clearing the search box at 438 px, changing language and widening the window to 1,266 px, the communication page still showed the running simulation. All 73 matched observations on `c519780` exposed the read count. None of the 35 frames with an empty search box exposed suggestions. Four simulated interruptions left no active alarm, four records and eight state changes.

## 编译与进程 / Builds and processes

[Windows CI #745](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/53131719910) 提供基线包。五版应用均引用该批次的四个通讯包 `0.0.0-sdkpreview.g3d807e7b31d4.n857e8882` 和五个框架包 `2.2.0`。每版核对 319 个 Git 输入与传输包、66 个实际还原项、134 项发布清单（含 26 个 XBF）。每个进程单独核对已加载的应用程序、Gallery DLL 和八个框架 DLL。还原及发布日志没有警告或错误。

The five app revisions used the same four communication preview packages, five stable framework packages and 57 external packages from the baseline restore. The lab check compares each of 319 Git blobs with the transferred source, inspects all 66 restore entries and counts 134 published files including 26 XBFs. The executable, Gallery DLL and eight loaded framework DLLs match the publication manifest for each process. The four later Gallery revisions were built on the Windows VM.

| 应用 / App | PID | Gallery DLL SHA-256 前缀 / Prefix | 配对帧 / Pairs | 有读数 / Read count present | 空搜索仍有建议 / Suggestions on empty | 结果 / Observation |
| --- | ---: | --- | ---: | ---: | ---: | --- |
| `3d807e7` | 4804 | `0b034e6e7b29` | 12 | 9 | 0 | 窄窗控件缺项 / Narrow UIA tree missing controls |
| `27aadd7` | 11108 | `0aa8cd83f00e` | 12 | 11 | 0 | 窗格模式变更时崩溃 / Crash during pane mode change |
| `d1e4a93` | 3464 | `8c96802f900c` | 28 | 22 | 7 | 切换语言后放大时崩溃 / Crash on resize after language change |
| `1cd6d1e` | 9912 | `d4e6d3d47f99` | 28 | 28 | 7 | 同一路径再现 / Crash reproduced |
| `1cd6d1e` | 6932 | `d4e6d3d47f99` | 74 | 74 | 41 | 分步复测未见崩溃，建议列表残留 / No crash in split tests, suggestions persisted |
| `c519780` | 4956 | `3adfba1b4ffc` | 73 | 73 | 0 | 中英文均恢复采集 / Reads resumed in both languages |

基线在英文 438、700 像素和中文 438 像素时，UI Automation（UIA）只有 13 个元素。无法据此判定后台停采。三个崩溃进程各有 `Microsoft.UI.Xaml.dll` 事件，异常码为 `0xc000027b`。11108 的托管记录指向 `PaneDisplayMode` 和 `0x80004005`。9912 的附录也有该 COM 异常码。3464 缺少同等托管记录。6932 和 9912 用同一组二进制文件，分别保留两次结果。

The baseline exposed just 13 automation elements at 438 and 700 px in English and 438 px in Chinese. These omissions do not establish that background polling stopped. All three application errors named `Microsoft.UI.Xaml.dll` and code `0xc000027b`. The managed event for 11108 mentions `PaneDisplayMode` and `0x80004005`. The excerpt for 9912 also contains that COM error. No equivalent managed detail was available for 3464. Both runs of `1cd6d1e` remain in the record.

## 最后一次复测 / Final run

| 语言 / Language | 请求断线时的读取次数 / At request | 下一帧自动重连 / On recovery | 累计记录 / Alarm records | 状态变化 / Transitions |
| --- | ---: | ---: | ---: | ---: |
| English | 98 | 100 | 1 | 2 |
| 中文 | 329 | 332 | 2 | 4 |
| English | 692 | 694 | 3 | 6 |
| 中文 | 1,016 | 1,019 | 4 | 8 |

- 配对帧中，读数从 71 增至 1,032。20 帧中搜索建议处于展开状态，合计覆盖 438、700、721、722、800、901、902、1,101、1,102、1,266 像素。两种语言的宽度集合有差异。窗口宽 1,101 像素时 UIA 中没有通讯导航项，1,102 像素时可见。后续独立检查中，客户区宽 1,264 和 436 像素时读数分别为 1,551 和 1,581。
- 该进程排除三份记录。首页树不完整，另一次采集复用了文件名，最后一次 722 像素记录对应的图片实际宽 800 像素。其余三组宽 722 像素的记录可用。
- 仅核对本机模拟器的界面状态。未连接设备，未执行现场写入。帧间计数增加不能证明采样无间断。UIA 和 PNG 核对不能代替逐像素目检、屏幕阅读器测试或心跳长稳。

Across the matched frames the count rose from 71 to 1,032. The 20 frames with open suggestions covered ten widths across the two languages. The UIA tree exposed the communication navigation item at 1,102 px and omitted it at 1,101 px. Later independent control checks read 1,551 and 1,581 at client widths of 1,264 and 436 px respectively.

Three records from this process were excluded for an incomplete home tree, a reused file name and an 800 px screenshot paired with a 722 px window. Three other 722 px pairs were valid. The test used the local simulator only. It did not exercise field hardware or writes. Discrete readings and screenshot checks cannot establish uninterrupted sampling, visual correctness, screen reader behavior or heartbeat stability.

## 复核 / Verification

[脱敏摘要 / Public summary](windows.json) · [字段和原件要求 / Fields and archive inputs](windows.json.md)

在仓库根目录执行。最后一条命令需要完整 Git 历史和受控目录中的原始文件。公开摘要只复核已提取的数值与哈希。原始图片、系统日志和本机路径保留在实验室。

Run from the repository root. The final command requires the historical Git objects and private lab archive. Without those inputs the verifier checks only the recorded values and digest. Screenshots, event messages and machine paths stay in the lab.

```sh
python3 -IB tools/Verify-GalleryCommunicationWindows.py
python3 -IB -m unittest discover -s tools/tests -p test_gallery_communication_windows.py
python3 -IB tools/Verify-GalleryCommunicationWindows.py --lab "$GALLERY_LAB"
```
