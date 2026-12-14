# b5ff592 侧栏品牌区 Win11 检查

2026-12-14，在 Win11 x64 交互桌面从公开 `b5ff592b99cc6ef38355b499df34f4e792d31df5` 源归档发布 Demo。DFUI 包来自 PR [Windows CI #49273165244](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/49273165244) 的实际包源：九个还原包的归档摘要与包源一致，连接模拟通讯页后八个已装载 DLL 与还原包相符。见[发布收据](evidence/b5ff592-win11-rail/publish-evidence.json)、[包摘要](evidence/b5ff592-win11-rail/package-identity.json)和[模块摘要](evidence/b5ff592-win11-rail/loaded-modules.json)。CI 的通讯预览包版本带 PR 合并提交标识；此处没有把它标成独立 `b5ff592` 包。非 DFUI 依赖复用前次来宾缓存，DFUI 九包则从本次包源还原。

真实窗口的[固定展开](evidence/b5ff592-win11-rail/pinned.png)和[收起](evidence/b5ff592-win11-rail/compact.png)截图显示，Logo、品牌文字与首个菜单项之间没有原先的大段空白；展开时菜单项仍按工作区宽度排布，收起时图标和字标均在侧栏内。该截图使用仓库当前的方形 SVG。

通用 `IndustrialNavigationRail.Brand` 在模板中占 `Auto` 行。Demo 的 `RailBrandIcon` 不设固定宽高，只设最大 40×40 DIP 并保持等比缩放；换成宽高比不同的 SVG 时，图形不会突破该上限，品牌行按实际内容重新测量。包消费烟测把品牌内容从 28 DIP 增至 58 DIP，并检查菜单起点随之下移；[同头 Windows CI](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/49273165244)已通过。不同 SVG 文件本身尚未逐个在 Win11 上目视验收。

本次只检查布局和模拟连接，没有执行 HSL 或现场操作；[a5f5a7f 的 30 分钟负载](WIN11_A5_PACKAGE_UI_LOAD.md)不转记到 `b5ff592`。
