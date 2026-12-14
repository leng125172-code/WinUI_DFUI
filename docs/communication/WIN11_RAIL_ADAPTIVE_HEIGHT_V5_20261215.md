# 侧栏品牌区按内容测量复验（2026-12-15）

公开提交 `5a308a1e1cf45fa74f0f2040aced0ca3a70b5e87` 修正了前版 `73e4e7c` 在展开时菜单首项跳动 13 px 的问题。Demo 品牌区处于 `Auto` 行，SVG 只设最大宽高 40×40 DIP，不指定固定高度；两种文字呈现都留在测量行内，切换时用透明度控制。这样品牌区按 SVG 和文字的实际尺寸测量，同时不会因展开状态重新计算行高。

在 Win11 x64 交互桌面运行该提交的 Demo。源文件 SHA-256：`MainWindow.xaml` 为 `fc5259953297d6da87ecb4fe9bb97210520bce7b6f8ecbe1f30909e21f993095`，`MainWindow.xaml.cs` 为 `32d04396dca1641193dbac5251833572b429bdeaf93676efbeaed2085fc3e3b7`；运行 DLL 为 `723521af0ae0847e27bc15ac128493f78559504fb41657115b1d56b23a1b15b8`。从精确提交的源归档构建并启动，SSH 在编译后断开，故没有本机 `dotnet publish` 退出码 0 的收据；构建产物身份和实窗运行已确认。公开 PR #24 的[打包构建](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/49355510673)、[通讯 SDK x64/ARM64](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/49355510757)、[ABI](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/49355524132)检查均通过；工作流跳过的原生 ARM64 运行仍不计入验收。

Windows UI Automation 测得首个“生产总览”按钮的屏幕顶部位置如下，单位为像素。四张截图均来自实际窗口。

| 图形 | 收起 | 固定展开 | 截图 |
| --- | ---: | ---: | --- |
| 仓库方形 SVG，48×48 viewBox | 107 | 107 | [收起](evidence/2026-12-15-rail-adaptive-v5/square-compact.png)、[展开](evidence/2026-12-15-rail-adaptive-v5/square-expanded.png) |
| 临时宽版 SVG，96×32 viewBox | 93 | 93 | [收起](evidence/2026-12-15-rail-adaptive-v5/wide-compact.png)、[展开](evidence/2026-12-15-rail-adaptive-v5/wide-expanded.png) |

临时宽版 SVG 的 SHA-256 为 `93595b1f8944aa60ecec0ee606f33bc0190dc73064df9891788939c4c06cb936`；只替换虚拟机内测试副本的 `Assets/app-icon.svg`，运行 DLL 摘要相同。仓库方形 SVG 的 SHA-256 仍为 `87e6a21ec25264b1ceb03766cb24709289e648357e5f92cf9cdb60b19433f7e6`。两种图形均未遮挡标题栏；首项随图形高度变化，在各自的收起与展开状态保持同一位置。本轮只验收 Demo 侧栏布局，不代表 30 分钟交互、通讯负载或实体设备验收。
