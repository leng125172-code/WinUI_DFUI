# 展厅与双模板：阶段 4 进行中

阶段 1～3 已验收，详见 [进度汇总](GALLERY_AND_TEMPLATES_PROGRESS.md) 和 [阶段 3 最终报告](GALLERY_STAGE3_ACCEPTANCE.md)。阶段 4 尚未验收，尚未合入 main。

## 本批发布候选

- README 增加独立 Gallery 的运行、真实 NuGet 发布方式、Demo 的业务边界及本地包双模板完整安装/生成/构建指引；模板矩阵说明更新为两模板八工程，不假定存在 NuGet.org 发布。
- 快速上手页头同时列出 `dfui-app` 与 `dfui-workbench`，修正只显示起步模板名的旧目录文案。不增加新的页面或控件实现。
- 将阶段 1 已实现的唯一兼容 API 增量 `IndustrialNotificationCenter.OnApplyTemplate()` 从 Unshipped 移到 Shipped；四个库的原始 2.0.0 Shipped 签名全部保留，其他签名无删改，Unshipped 仅含 nullable 头。
- 本地严格模型构建 0 警告 / 0 错误，68/68 通过。单独核对 API 集合为原始合同加该既有增量，没有借转正改变 CLR 签名。

## 仍需完成的门槛

1. 新候选的完整 Windows 构建、单元测试、真实包/双模板矩阵及 `verify_shipped_api=true`、原生 ARM64 双架构 CI。
2. 最终包的 Gallery 与 Demo 桌面回归和截图汇总。保留阶段 1 已接受的八类、扩展体验、高对比度/动态 DPI 与阶段 2 整机/副窗证据，对最终包与新增文案/交付路径补充针对性复验，不重做已有控件。
3. 明确区分脚本、外部 Cua 和各项系统矩阵的实际执行范围。`Verify-Gallery.ps1` 的基本检查不能独自代替登录/复核/小键盘/诊断及系统高对比度和 DPI 验收；不把 NotRun 项写成通过。
4. 汇总最终包来源、API、证据和版本文档，合入 main，再核对 main 双架构 CI、干净工作区及目标书五项停止条件。

目前桌面保留阶段 3 已验收的 Gallery 和原 Demo，新发布候选尚未替换它们；原始 2.0.0 交付不变。
