# Gallery 与双模板：阶段 4 最终候选验收

基线 main `9650d77` / 2.0.0，最终实现 `319cdc3cab0c2806fc60b7dfd062013b08173ede`。阶段 1～3、最终包双应用桌面回归和入口交付已验收；**main 合并与 main 严格双架构 CI 仍待完成，不提前宣布目标结束。**

## 交付与验证

Gallery 已纳入解决方案，提供免登录首页、实时搜索、八类导航、统一预览/属性/代码区、XAML 格式化和 XAML/C# 高亮复制。Demo 已迁出混杂的展厅页，回归工业整机样板。双模板提供轻量起步和完整工作台，工作台默认启用鉴权、未接入身份源时拒绝登录。

四个库保留完整 2.0.0 Shipped 合同。唯一既有增量 `IndustrialNotificationCenter.OnApplyTemplate()` 转入 Shipped，没有改变 CLR 签名；Unshipped 只含 nullable 头，没有重复实现已有控件。2.1.0 以配套本地包交付，未宣称上传 NuGet.org；框架为 AGPL-3.0-only，可选 Noto 字体保留 OFL。

| 检查 | 实际结果 |
| --- | --- |
| 严格 CI | [47834710299](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/47834710299)，源码 `319cdc3`，x64 与原生 ARM64 全绿，显式启用 `verify_native_arm64=true` 和 `verify_shipped_api=true` |
| 构建及测试 | 严格解决方案/模板构建通过；两架构宿主各 556/556，0 失败/跳过，模型 68/68。本地再次严格构建 0 警告/错误、68/68 |
| 模板与包 | 两架构各八工程真实安装、生成、还原、严格构建/发布、独立 AppId、版本覆盖、SHA512/运行库核对通过；七包版本/提交/许可/摘要匹配，`ApiPromotionVerified=true` |
| Win11 包消费 | Gallery 和普通 Demo 均 `DfuiFromPackage=true`、`-warnaserror` 发布，退出码 0；每应用五包 SHA512、四份运行库内容匹配最终 CI 包 |
| 源码身份 | 543 份快照输入匹配；PE/PDB 正确关联，Gallery / Demo 各匹配 102 / 31 份仓库源文档；普通 Demo 未启用验收观察器 |
| Gallery 实窗 | 免登录首页、双模板页头、模块/登录选项、中英文命令复制逐字匹配，换语言保持模板参数，最后恢复中文浅色 |
| Demo 实窗 | 演示操作员正常登录，前后业务禁用/启用正确；副窗心跳 #0191 → #0232，关闭副窗后主窗正常工作并退出 |
| 桌面交付 | Gallery 409 文件、Demo 397 文件逐项 SHA256 匹配；两桌面快捷方式实际启动 `319cdc3`，进程路径/会话/界面匹配。旧目录、启动器/快捷方式备份、七包及说明保留 |
| 收尾 | QA 正常退出、Cua 会话结束；仅新版用户 Gallery 留在首页运行，Demo 入口可用；OS 主题、DPI、脚本执行策略未改动 |

## 完整验收范围与证据复用

本轮短回归不冒充完整系统矩阵。全量验收由以下已接受记录和本轮最终包回归共同组成：

- [阶段 1](GALLERY_STAGE1_ACCEPTANCE.md)：八类、搜索、属性、代码消费、登录/启动体验、复核、小键盘、诊断、通知/任务、浅深/五色/双语、系统夜空高对比度、实际 100% → 125% → 100% DPI 交互和截图。
- [阶段 2](GALLERY_STAGE2_PROGRESS.md)：整机业务/角色、导航、任务、锁屏、设置重启恢复、副窗与主题的普通 Demo 回归。
- [阶段 3](GALLERY_STAGE3_ACCEPTANCE.md)：最终模板包生成程序启动、默认鉴权拒绝、跨页任务、设置重启、双语弹窗、命令真实消费与宽窄窗。

Git 比较确认相对阶段 1 `f211ed8`、阶段 2 `7928165` 的四库实现均未改变，只有既有 API 文本转正；Demo 源码相对 `7928165` 完全不变。Gallery 后续六文件差异集中于已复验的目录、模板生成器、入门页和双语资源。旧证据归档摘要本轮重新校验一致。

`Verify-Gallery.ps1` 已存在并通过 AST 检查，但 Restricted 策略下直接运行仍为 **NotRun**；桌面交互由 Cua 完成，未修改执行策略。`PASS_BASIC` 不替代扩展体验/系统矩阵。SSH 跨会话 `GetDpiForWindow` 返回 0，不是 DPI 测量；本轮不将其记为通过，实际 DPI 证据来自已接受矩阵。

## 证据与交付

本机证据 `work/gallery-and-templates/stage4/evidence-stage4-candidate.zip`，SHA256 `95a176b1d4a630d5de9c4d74481df1f54519a1b6882412dba5e2bad982ab0616`，验证器返回 `PASS_STAGE4_CANDIDATE`。包含严格 CI、矩阵、原生 TRX、包/PDB/源码核对、退出码、UIA、截图、剪贴板及文件/入口校验。QA 原件不上传公共仓库。

虚拟机桌面 `WinUI DFUI Gallery` 指向 `C:\Users\user\Apps\WinUI-DFUI-Gallery\319cdc3`；`WinUI DFUI Demo` 指向 `C:\Users\user\Apps\WinUI-DFUI\319cdc3`；配套七包及安装说明位于 `C:\Users\user\Apps\WinUI-DFUI-Templates\2.1.0-319cdc3`。没有删除旧版。

中间连接超时后先查已完成副作用，再沿用同一 Win11 主机正常连接；一个不支持的 Cua 启动参数未执行，修正后正常启动；只读 PowerShell 字符串元数据输出过大后改为纯文本读取。失败回执保留，没有冒充通过或重复覆盖交付。

## main 最终门槛

合入 main 后显式运行严格 API 和原生 ARM64 门禁，记录 main 双架构 CI 通过和干净工作区，才能满足目标书第三节全部五条停止条件。
