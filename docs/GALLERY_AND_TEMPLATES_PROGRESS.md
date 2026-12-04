# 独立展厅与模板增强进度

## 固定范围与状态

按 [展厅与模板目标书](WinUI.DFUI-gallery-and-templates-goal.md) 执行，基线为 main `9650d77` / 2.0.0，工作分支 `feature/gallery-and-templates`。原商业能力目标已经完成，本文件仅跟踪新的展厅与模板任务。

**阶段 1 进行中，阶段 2～4 未开始。** 当前批次只交付独立展厅的数据目录与代码着色解析底座，尚无可启动的 Gallery 应用外壳，不代表 Win11 桌面、包消费或双架构 CI 已通过。Demo 和两个模板不在此批次改动。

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

## 接续工作

1. 建立 `WinUI.DFUI.Gallery.csproj` 和标准 DfuiHost 生命周期、免登录 TitleBar/主页/搜索导航。
2. 将目录接入卡片墙与统一详情页；实现响应式属性调试、主题/语言原地切换，以及主题感知的代码着色显示与复制。
3. 完成阶段 1 全部实际预览/服务示例和真实包验证后，再依次迁出旧 Gallery 页面、精简 Demo、完善两个模板。
4. 最终 Windows 桌面、全矩阵模板、双架构 CI 和 main 合并通过前，五项停止条件均不宣布整体满足。

设计参考：[WinUI 3 Gallery](https://github.com/microsoft/WinUI-Gallery)、[HandyControl](https://github.com/HandyOrg/HandyControl)。借鉴信息架构和示例组织，不复制第三方控件实现。
