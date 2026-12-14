# Demo 窗口背景

设置页的“窗口背景”可在默认、Mica 云母、Acrylic 亚克力之间切换，选择保存在 Demo 的本机配置中。这里改的是 Demo 主窗口；框架控件和公开 API 没有增加背景依赖。

选择云母时，程序先检查 Windows 11 和系统支持情况。不支持云母时改用亚克力；亚克力也不可用时回到默认背景。高对比度开启时显示默认背景。Windows 的透明效果设置仍可让云母或亚克力显示为纯色。

## 本次核对

- Windows 11 x64 虚拟机：从独立 NuGet 包还原并生成 Demo、Gallery，均为 0 警告、0 错误；Demo 发布目录没有 HSL 文件。
- 在实际 Demo 窗口中切换默认、云母、亚克力，设置页立即显示当前选择；选择亚克力后退出重开，仍显示亚克力。
- 浅色和深色主题分别检查卡片、窗口背景与标题栏。背景下拉框及状态文字与上方主题下拉框右对齐。首次深色检查发现背景仍为浅色，已将背景服务接入时间移到窗口加载后，复拍通过。
- 跨平台规则测试覆盖 Windows 10 请求云母时改用亚克力、材料均不可用时回默认、Windows 11 云母可用时使用云母，以及高对比度回默认。

实际窗口截图：

| 默认背景，深色主题 | 云母，浅色主题 | 亚克力，浅色主题 |
| --- | --- | --- |
| ![默认背景，深色主题](../images/readme/demo-backdrop-default-dark.png) | ![云母，浅色主题](../images/readme/demo-backdrop-mica.png) | ![亚克力，浅色主题](../images/readme/demo-backdrop-acrylic.png) |

没有 Windows 10 实机截图；Windows 10 的自动降级目前由平台条件判断和规则测试覆盖，仍需在本项目最低支持的 Windows 10 2004（Build 19041）或更新版本上做界面验收。系统关闭透明效果及高对比度的实际界面切换也尚未在本轮复测。

## 控件表面与窗口边界复核（2026-12-14）

同一个窗口背景选项也作用于登录页和加载页。登录显示时，工作台控件从布局中隐藏；加载显示时，登录页与工作台一起隐藏。登录页的主背景透出窗体材质，表单使用浅透明表面；加载页覆盖一层深色半透明底，保证白色进度文字可读。工作台标题栏、收起侧栏和固定展开侧栏都透出窗体材质。侧栏悬浮展开会盖住页面，此时才改为实色。切回默认背景后恢复原有画刷。

在 Windows 11 x64 虚拟机中，从独立 NuGet 包还原并发布 Demo（`-warnaserror` 通过，发布目录 HSL 文件数为 0）。实际切换了云母浅色、云母深色、亚克力深色和默认背景，深色与浅色主题来回切换后进程保持运行。检查了登录、锁屏、加载重播，以及侧栏收起、固定展开、悬浮展开和鼠标离开后的收回。以下图片来自修复后的同一版发布目录。

| 云母浅色：侧栏收起 | 云母浅色：侧栏固定展开 | 亚克力深色：侧栏悬浮展开 |
| --- | --- | --- |
| ![侧栏收起](../images/readme/demo-material-rail-compact-mica-light.png) | ![固定展开](../images/readme/demo-material-rail-pinned-mica-light.png) | ![悬浮展开](../images/readme/demo-material-rail-hover-acrylic-dark.png) |

| 云母浅色：锁屏登录 | 亚克力深色：登录 | 亚克力深色：加载 |
| --- | --- | --- |
| ![云母登录](../images/readme/demo-material-login-mica-light.png) | ![亚克力登录](../images/readme/demo-material-login-acrylic-dark.png) | ![亚克力加载](../images/readme/demo-material-startup-acrylic-dark.png) |

[云母深色、侧栏固定展开截图](../images/readme/demo-material-rail-pinned-mica-dark.png)；[默认背景恢复截图](../images/readme/demo-material-settings-default-light.png)。窗口图标选用 [01 工位框](../design/app-icon-options/README.md)，显示在标题栏、侧栏、登录页和 Windows 窗口图标中。

本轮没有在 Windows 10 或物理设备上复测，也没有验证系统透明效果开关与高对比度的实际界面。

Gallery 也接入同一图标。Windows 11 x64 上从独立 NuGet 包发布并启动 Gallery，标题栏图标可见，发布目录 HSL 文件数为 0：[Gallery 实窗截图](../images/readme/gallery-app-icon.png)。
