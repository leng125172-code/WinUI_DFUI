# 侧栏品牌图标尺寸检查

代码：`fd2686a`。2026-12-14 在 Win11 x64（系统版本 10.0.26300.0、.NET SDK 10.0.404）执行。

侧栏模板的品牌区仍为 `Auto` 行。Demo 给图标留 40 DIP 的横向位置，图像只设最大宽、高各 40 DIP；图标和字标分别占 `Auto` 行。换 SVG 后，图像按宽高比缩放，菜单从品牌内容的实际底部开始排列。

从已核对的本地包源还原 `WinUI.DFUI.Controls 2.2.0`（包 SHA256 `9602265c6fd37d97f8152995dbee92f06858546e983e9a9574983306bb6ed367`），发布 Demo 与 `PackageSmoke`。包消费测试在同一窗口中将 SVG 从 160×32 改为 32×160，检查图像始终不超过 40×40 DIP、宽图高度低于 12 DIP、竖图高度高于 30 DIP，且首个菜单项随品牌行下移至少 20 DIP。[原始测试结果](evidence/brand-svg-auto-win11/result.json)为 `PASS`、`ShellTemplates=true`。

第一次 Demo 发布误用了全局 NuGet 缓存，XAML 编译因旧 `Controls 2.2.0` 缺少 `PaneDividerTopInset` 而失败；改用上面包源对应的隔离缓存后，Demo 和测试程序均发布成功。此检查覆盖布局和软件包消费；宽版、竖版 SVG 未逐个在 Demo 窗口截图核对，也不计入通讯现场验收。
