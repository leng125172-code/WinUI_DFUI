# 侧栏品牌区高度检查（2026-12-15）

在 Win11 x64（10.0.26300.0）交互桌面发布并运行 Demo。最终 Demo DLL 的 SHA-256 为 `546e3ae128b52bc2ed09869f0be04f43f1f23ea8965aafec4278953eb6e86c5f`。源文件 SHA-256：`MainWindow.xaml` 为 `1f7cf3fcf2b909d408ab08a7a14d9cfd8d2548892bc83336ae5c149568237990`，`MainWindow.xaml.cs` 为 `ac29490088728ef61d3a702592a821018cb4b289cf49d0ff2075a8db8599b51a`。`dotnet publish -c Release -r win-x64 -p:Platform=x64` 成功。

`IndustrialNavigationRail.Brand` 仍由模板的 `Auto` 行测量。Demo 把品牌图形和两行文字放在同一测量行中：收起时仅隐藏文字，展开时仅隐藏图形下方的 `DFUI` 字标。图形在 40 DIP 宽的对齐槽内等比缩放，最大宽高为 40×40 DIP；品牌区不指定固定高度。起点按实际标题栏高度加 10 DIP 计算，品牌区与菜单相隔 4 DIP。下表坐标来自 Windows UI Automation，单位为屏幕像素。

| SVG | 收起首项顶部 | 固定展开首项顶部 | 截图 |
| --- | ---: | ---: | --- |
| 仓库方形图，48×48 viewBox | 115 | 115 | [收起](evidence/2026-12-15-rail-adaptive/square-compact.png)、[展开](evidence/2026-12-15-rail-adaptive/square-expanded.png) |
| 临时宽图，96×32 viewBox，SHA-256 `93595b1f8944aa60ecec0ee606f33bc0190dc73064df9891788939c4c06cb936` | 101 | 101 | [收起](evidence/2026-12-15-rail-adaptive/wide-compact.png)、[展开](evidence/2026-12-15-rail-adaptive/wide-expanded.png) |

两种图形都没有压到标题栏，菜单起点在展开时没有跳动。宽图只用于虚拟机内的替换检查；仓库仍使用原方形 SVG，SHA-256 `87e6a21ec25264b1ceb03766cb24709289e648357e5f92cf9cdb60b19433f7e6`。本次是 Demo 布局检查，没有重做通讯负载或现场验收。
