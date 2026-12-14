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

## 整窗登录、加载与侧栏顶格布局

登录和启动加载现在占满主窗口的客户区，标题栏所在的顶部 48 DIP 也由当前页面绘制。原生最小化、最大化、关闭按钮仍可用，工作台标题和导航按钮只在工作台显示。锁屏后同样显示整窗登录页，工作台在背后退出布局；重新加载时登录页和工作台一起退出布局。

工作台的侧栏从窗口顶端开始，标题栏叠在其上。页面正文从标题栏下方开始。侧栏收起或固定展开时保持透明；鼠标悬浮展开时，带圆角的实色面板从顶端覆盖页面，离开后收回。品牌图标留在标题栏下方，避免与导航按钮和窗口标题重叠。布局参考了[寻空的 NavigationView 与标题栏层叠方式](https://github.com/xunkong/xunkong/blob/d018f6078aa6558d305b65bdeabf1f3ecc196066/Desktop/App/Pages/MainPage.xaml)，未复制其代码。

Windows 11 x64 虚拟机中，将本次修改的 Controls 打为 `2.2.1-material11` 独立 NuGet 包，再由 Demo 通过 NuGet 还原和发布，`-warnaserror` 通过；发布目录按文件名检查没有 HSL 厂商文件。以下为该发布目录的实窗截图：

| 整窗登录 | 整窗加载 |
| --- | --- |
| ![整窗登录](../images/readme/demo-shell-full-login.png) | ![整窗加载](../images/readme/demo-shell-full-startup.png) |

| 侧栏收起 | 悬浮展开 | 固定展开 |
| --- | --- | --- |
| ![侧栏收起](../images/readme/demo-shell-rail-compact.png) | ![悬浮展开](../images/readme/demo-shell-rail-hover.png) | ![固定展开](../images/readme/demo-shell-rail-pinned.png) |

深色云母下也复查了[悬浮侧栏](../images/readme/demo-shell-rail-hover-mica-dark.png)和[锁屏登录](../images/readme/demo-shell-full-login-mica-dark.png)：侧栏面板保持实色，登录页盖住工作台及其标题栏。

这些截图验证了本次标题栏与侧栏的层级关系和登录、加载的覆盖范围。Windows 10、系统透明效果关闭及高对比度模式的实窗表现仍待单独验收。

## 侧栏与正文的接缝

在 Win11 x64 虚拟机安装并运行寻空商店版 1.5.0.0。点击左上头像收起侧栏后，窄栏右侧的分界线从标题栏下沿开始，正文左上角是圆角接缝。寻空通过点击开合导航；DFUI 当前仍保留鼠标悬浮展开，这次只对齐接缝位置和形状。

DFUI 的侧栏分界线现在可设置顶部留空；Demo 设置为 48 DIP，与标题栏高度对应，其他控件调用方默认仍从顶端绘制。正文顶部补了一条带圆角的细边，底色沿用当前窗口背景；Mica 或 Acrylic 开启时继续透出材质。没有改动现有侧栏开合方式。

修改后的 Controls 用独立 NuGet 包 `2.2.1-material12` 在同一 Win11 虚拟机重新发布 Demo，`-warnaserror` 通过；实窗分别核对收起、悬浮展开、固定展开。对照图中的 DFUI 分界线从标题栏下方起笔：

| 收起 | 悬浮展开 | 固定展开 |
| --- | --- | --- |
| ![收起后的正文接缝](../images/readme/demo-shell-border-compact.png) | ![悬浮展开后的正文接缝](../images/readme/demo-shell-border-hover.png) | ![固定展开后的正文接缝](../images/readme/demo-shell-border-pinned.png) |

## 窄窗导航与品牌图标

窗口宽度低于 640 DIP 时，Demo 收起整条侧栏，正文使用完整窗口宽度。标题栏保留导航按钮、SVG 图标和“工序台”；点击导航按钮打开覆盖式侧栏，点击侧栏外部或选中页面后关闭。宽度恢复后，继续使用原先保存的固定展开状态。640 DIP 及以上仍保留收起、悬浮展开和固定展开三种交互。

品牌区按内容测量高度。展开时使用 40×40 DIP 图标和“工序台 / 装配线 A”两行文字；收起时显示图标与 DFUI 短标识。图标按比例缩放，品牌区不设固定高度。首个导航按钮紧接品牌区下方，保留 20 DIP 间距。换用不同比例的 SVG 不会撑大图标区域；品牌内容若变高，菜单区会缩小并滚动。Demo 的动态换色使用 SVG 中的 `#FFF044` 作为主题色槽，换图时需保留这个色值或调整应用层换色逻辑。

Demo 和 Gallery 的界面图标来自各自的 `Assets/app-icon.svg`。主题服务变化时，程序重新将 SVG 载入内存中的 `SvgImageSource`。在 Windows 11 x64 虚拟机中，Demo 将主题色从橙色切到青色再切回橙色，标题栏与侧栏图标中心色随之变化；Gallery 从黄色切到青色再切回黄色，标题栏图标也同步变化。Windows 任务栏仍由静态 ICO 提供图标。

本轮将 Controls 打为独立 NuGet 包 `2.2.1-material13`，Demo 和 Gallery 均通过 NuGet 消费该包后发布，`-warnaserror` 通过，发布目录未发现 HSL 厂商文件。以下截图取自该版本的真实 Win11 x64 窗口：

| 固定展开 | 收起 | 505 DIP：整栏隐藏 | 505 DIP：覆盖展开 |
| --- | --- | --- | --- |
| ![品牌区自适应高度，固定展开](../images/readme/demo-shell-brand-expanded-svg.png) | ![品牌区自适应高度，收起](../images/readme/demo-shell-brand-compact-svg.png) | ![窄窗整栏隐藏](../images/readme/demo-shell-minimal-closed.png) | ![窄窗覆盖展开](../images/readme/demo-shell-minimal-open.png) |

| Demo：青色主题 | Gallery：青色主题 |
| --- | --- |
| ![Demo SVG 图标随主题色变化](../images/readme/demo-shell-svg-accent-cyan.png) | ![Gallery SVG 图标随主题色变化](../images/readme/gallery-svg-accent-cyan.png) |

Windows 10、高对比度与关闭系统透明效果后的实际界面仍按前述范围另行验收。
