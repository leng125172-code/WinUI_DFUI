# 独立展厅与模板增强进度

## 固定范围与状态

按 [展厅与模板目标书](WinUI.DFUI-gallery-and-templates-goal.md) 执行，基线为 main `9650d77` / 2.0.0，工作分支 `feature/gallery-and-templates`。原商业能力目标已经完成，本文件仅跟踪新的展厅与模板任务。

**阶段 1 进行中，阶段 2～4 未开始。** 目录与解析底座之后，已建立可启动的 Gallery 项目、免登录外壳和统一详情页；Win11 真实 NuGet 构建与基础交互冒烟已通过。完整阶段 1 桌面矩阵与双架构 CI 尚未通过；Demo 精简与双模板尚未开始。

## 阶段 1 首批：目录、双语与代码解析

- 在 `src/WinUI.DFUI.Gallery` 建立独立目录模型、双语资源与代码解析模块，没有引用 Demo 程序集，没有复制框架控件实现。
- 38 个控件/服务/入门条目，按目标书指定的八类组织。子模板部件通过其所属示例检索；覆盖测试遍历现有公开控件及其继承链，避免手写数量掩盖遗漏。
- 按中文、英文类型、功能关键词检索；可按分类过滤，忽略首尾空格与文化相关大小写差异。目录只保存元数据，不持有 UI 或服务实例。
- C# 与 XAML 使用各自的轻量词法解析。支持关键字、类型、字符串、注释、数值、标记和属性；支持多行原始字符串、逐字字符串、转义及不完整片段。
- 词法解析仅服务显示，不编译或执行代码。所有 token 保存原文偏移与长度，测试要求重组后原文逐字一致，为后续一键复制保真；插值字符串暂作为完整字符串着色。
- 新增独立、跨平台的 `WinUI.DFUI.GalleryModelTests`，纳入解决方案，Windows CI 已添加 x64 与原生 ARM64 的执行步骤；当前未触发远端 CI。

## 本批实际验证

Linux .NET 10 本地执行：

```text
dotnet build tests/WinUI.DFUI.GalleryModelTests -c Release -warnaserror
Build succeeded. 0 Warning(s), 0 Error(s)

dotnet run --project tests/WinUI.DFUI.GalleryModelTests -c Release --no-build -- --progress off
Passed: 11; Failed: 0; Skipped: 0
```

覆盖截图中的 C#、XAML 标记/属性/值、原始与逐字字符串、中文/换行、不完整片段、5000 行解析，以及八类双语完整性、全部公开控件索引、中文/英文/别名搜索与土耳其文化回归。Core、Controls、Storage.Sqlite、Diagnostics 共八份 Shipped/Unshipped 文件与基线逐字节一致；没有修改框架公开合同。

## 阶段 1 第二批：可运行外壳与统一详情页

- 新增 `WinUI.DFUI.Gallery.csproj`，纳入解决方案。通过 `DfuiHostLifecycle` 管理独立 AppId、单实例、启动与窗口释放；使用标准主题/导航服务，直接打开首页，不通过业务登录门禁。
- 原生 WinUI TitleBar、常驻搜索/主题/五种主题色/语言工具条；首页卡片墙、八类折叠导航、统一详情页和响应式属性面板。导航异常显示错误提示，不把空白内容当作成功。
- XAML/C# 代码区使用可选择的 RichTextBlock 着色显示，浅/深色调色板在应用资源中定义。系统主题通知采用桌面窗口 ThemeSettings，不使用依赖旧 CoreWindow 的事件方案；高对比度分支使用系统前景色，实际系统矩阵仍待验收。
- 复制直接使用原始代码，保留复制反馈与键盘焦点。中英文切换保持当前详情和代码标签；调试面板当前提供状态、模拟角色与仪表数值。
- 使用现有 2.0.0 控件及预览配方，没有引用 Demo 程序集或复制框架控件实现。当前项目仅链接 Demo 中的配方、标签和模拟适配器源码；阶段 2 再物理迁出并更新旧测试链接，期间不制造两份配方。
- 初始真实启动暴露了两个不存在的资源键，已改用已发布主题的 `DfSurface` / `DfLine`；新增资源键与代码调色板测试以覆盖此类编译无法发现的问题。

### 本批实际验证

- Linux：`GalleryModelTests` **13/13**、0 跳过，Release `-warnaserror` 构建 **0 警告 / 0 错误**。
- Win11 x64：使用 `DfuiFromPackage=true`、正式 CI #269 的 2.0.0 本地包源发布 Gallery，最终 v6 返回 `BUILD_EXIT=0`，无编译警告/错误。首次在线还原遇到 EOF 后改用已存在的依赖缓存和本地正式包源，没有更改依赖版本或降低警告门禁。
- 最终 v6 外部 UIA：免登录首页、英文类名搜索至真实三行数据列表、C# 原始文本复制、中英文切换保留详情与 C# 标签、正常关闭通过。候选 v5 另保留浅/深色代码着色截图；完整最终主题/高对比度/DPI 矩阵尚未完成。
- 本地独立验证器核对：28 份源码快照、17 份 Gallery PDB 源文档（13 C# + 4 XAML）、五个真实包资产 SHA512、执行 DLL 与字体逐字节匹配。八份正式 PublicAPI 基线保持不变。
- 正常关闭后 0 个 Gallery 进程，结束本次 Cua 会话；未修改 OS 主题、DPI、执行策略或用户桌面快捷方式。尚未安装正式 Gallery 桌面入口。
- 测试工具一次将中文断言编码成 `???`，失败回执原样保留；后续使用实际剪贴板源文本和英文界面断言核实复制及语言切换，未把工具断言失败掩盖成产品通过。

封存证据：任务工作目录 `work/gallery-and-templates/evidence-verified-gallery-shell.zip`，SHA256 `a18a54598265d512c395659eb0bedcb1e054b2d964e4b64846273a192a35d39a`。包含实际回执、候选/最终截图、运行文件、资产与源码清单、独立验证器；不上传本机 QA 环境回执到公共仓库。源码快照匹配包含最后一轮 v6 构建的生产输入，后续本批提交只补充记录。

## 接续工作

1. 补齐阶段 1 全部示例交互：文件选择器、启动/登录体验、SQLite 与可写配置示例、入门命令生成器，以及每类控件更多实时属性；继续收敛标题栏工具布局、窄窗口和辅助功能。
2. 用实际 UI 逐项验证八大分类、状态与角色、属性/代码联动、资源释放、浅深/高对比度/多 DPI，完善 `Verify-Gallery.ps1`、真实 NuGet 和双架构 CI。
3. 阶段 1 验收完成后，依次迁出旧 Gallery 页面、精简 Demo、完善 `dfui-app` 与新增 `dfui-workbench`，不提前把尚未提供的模板显示为可安装。
4. 最终 Windows 桌面、全矩阵模板、双架构 CI 和 main 合并通过前，不宣布满足全部停止条件。

设计参考：[WinUI 3 Gallery](https://github.com/microsoft/WinUI-Gallery)、[HandyControl](https://github.com/HandyOrg/HandyControl)。借鉴信息架构和示例组织，不复制第三方控件实现。
