# A1.2 双人复核验收记录

本记录对应产品源 `dc5866da1ddf0d15126e9c3011505c44ec52785b`，版本为未发布开发候选 `2.0.0-preview.82`。后续窗口几何基础算法提交不在本批包中。阶段 A 的完整高对比度/DPI 门禁及后续能力仍待完成。

## 双架构与同源包

[GitHub Actions 46874484046](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/46874484046) 在相同源提交完成：

- Windows x64、原生 Windows ARM64 的 HostingTests 各 **283/283**，无失败、跳过或未执行用例。
- 解决方案与 PublicAPI 构建、默认五包、可选 SQLCipher 包、真实 NuGet 消费者、ARM64 交叉发布、原生 ARM64 运行时任务及加密存储检查通过。
- ARM64 运行时证明同时检查原生架构、实际消费、PE Machine 和文件哈希；没有宣称 ARM64 物理交互桌面验收。

官方 NuGet artifact ZIP 的摘要为 `eb676e7c274594010ad9a1f0bb2f26fec8ec6c90858428a3489735d8c94b4bd0`。
五个默认包在新建包缓存中恢复，`project.assets.json` 均为 `package` 依赖，SHA512 与 CI 包字节一致。实际运行库 SHA256：

| 运行库 | SHA256 |
| --- | --- |
| Core | `43db46374271f69a13c95162134f727666e1caff63e954c76d542d2fabf9e23f` |
| Controls | `95801093905a17a854ca49ac4c6b92d9071de7296faa31d8a6ba8f62ab7a3730` |
| Diagnostics | `b11cdfe28dc1b537ee4f76f57d441aa187e3defc0ef5d763deeb034e57bceada` |
| Storage.Sqlite | `af98344a632f44b10664b06403d36bb8159e336f165a266b31b6bdbe06b65046` |

## Win11 x64 原生消费者与 Demo

真实 CI 包消费者通过 **35/35** 原生检查，退出码 0。新增复核检查涵盖掩码密码框、安全默认取消、即时主题、批准/拒绝、共享 FIFO 及异步验证期间取消。运行环境为缩放 100%、系统高对比度关闭。

随后在当前 Win11 交互会话分别运行验收 Demo 和独立普通 Demo。两者均通过 6 项主检查并正常退出，实际输入及操作顺序为：

1. 操作员 `OP-01` 登录，打开已有窗口交互页，空复核取消。
2. 工程师错误测试凭证被拒绝，不产生已验证复核人身份。
3. 使用原操作员本人凭证复核被拒绝。
4. 工程师 `ENG-02` 复核通过，原操作员保持登录。
5. 切换到设置页核对真实会话仍为 `OP-01`，切换深色后返回缓存页面；管理员 `ADM-01` 复核通过。
6. 已填凭证取消，返回设置页再次确认原操作员身份，正常关闭。

仅使用 Demo 已声明的演示凭证。截图记录浅色/深色原生弹窗、掩码输入、拒绝和成功状态，没有读取密码框明文。自动化始终限制在自己启动的进程和原始 HWND；验证按钮定位到 ContentDialog 自己的模板按钮。

普通 Demo 使用独立 `--artifacts-path`、普通构建开关和关闭输出硬链接的设置。普通 DLL SHA256 为 `cc012792af810f3117be482b9032a1dab993e5fa921eef285263f020ee3b5451`。独立元数据读取确认 DLL/PDB 关联、无验收观察成员，并将 PDB 中 **71 项实际源文件**的 SHA256 与 `git show dc5866d` 逐一比对。生成代码文档未独立重建。普通与验收构建的应用 PRI 哈希相同，四个运行库均与上述 CI 包一致。

最初普通构建使用安静输出，归档构建日志为空，不能用该空日志证明零警告。随后使用正常详细级别重新发布并保留输出，退出码 0、无警告/错误，普通 DLL 字节保持相同。

## SQLite 实际落库核对

每种 Demo 正常关闭后，以 **只读 SQLite 连接**查询各自隔离的演示数据库。两次核对均为 PASS，六条复核记录依次为 `Dismissed / Denied / Denied / Approved / Approved / Dismissed`。

- 所有记录的当前操作员为 `OP-01 / Operator`，目标动作 `Recipe.Apply`、目标 `ST-01`，具有各自唯一 AttemptId 和 UTC 时间。
- 已验证复核人依次为无、无、OP-01、ENG-02、ADM-01、无；本人复核虽验证身份成功，仍被不同账号规则拒绝。
- 普通登录、登出记录仍为 OP-01，复核人未变为登录会话。
- 存储的复核审计及日志不存在密码字段或错误测试凭证。

本批桌面回读未额外宣称审计链验证；审计链与提交失败覆盖由真实 SQLite 集成单元测试提供。

## 失败记录与验收边界

- 开发源旧故障子进程用例首次超时、独立及全量重跑通过的原记录继续保留，未删测。
- 第一次普通 Demo 自动化使用 apphost 启动测试驱动，驱动为子进程选择了错误运行时目录，未到登录页即失败。改为使用安装的 dotnet 启动测试驱动 DLL 后完成全流程；失败未计作通过，产品未为此改变运行时策略。
- 更换旧体验版前，精确核对旧进程路径、原 HWND 与登录页后发出普通关闭。关闭探针在退出后读取未提前持有句柄的进程 ExitCode 时出错；旧进程确已退出，但该探针不提供其退出码证明，也没有强制终止进程。
- Windows 阻止执行未签名的安装脚本，本批未调整或绕过执行策略。普通新版交互验收成功独立于安装；固定桌面入口的更新须以单独安装回执为准。

本批无需修改系统主题或 DPI。阶段 A 完整浅/深/高对比度/DPI 矩阵、窗口快捷键、诊断包与 A2/B 仍须按目标书继续完成。

## 留档

任务工作区 `work/commercial-a-reauth-ci/` 保留 CI TRX、ARM64 运行时证明、下载的官方包、源与 PDB/包验证脚本、截图及原始成功/失败记录。Win11 对应工作目录为 `C:\Users\user\source\WinUI_DFUI-commercialA-reauth-ci-dc5866d`。

| 证据 ZIP | SHA256 |
| --- | --- |
| `review-evidence.zip`（验收 Demo） | `b80d3dda49d230be3eab0bffc1abca23eee92c7e4e4a0d708666f210ed1dd3ae` |
| `package-evidence.zip` | `0bf7dcd28683df8b10e3b88645e0ce32f675d53ef79ce32ef2cc387c07a7c75d` |
| `ordinary-review-evidence.zip`（普通 Demo） | `80d0c7e099640872cc62e97ef6564b186e8a7ba7274d0123e65f041d3223cd62` |
| `ordinary-proof.zip` | `e41107ccf4c3c5316dd124dc2dfe61f3154531f26d49a5ec2bcce4487dd26b7d` |
| `ordinary-startup-failed-evidence.zip` | `303251af04062321c5f452064e158c2c370cf7f18d56d98e6b319f65bcf5fbbe` |

以上工作区留档不属于发布包；没有将普通构建混入验收观察代码，也没有发布 preview.82 或 2.0.0。

## 后续普通版入口交付

2026-12-03，用户批准正常文件复制更新入口。包含本复核能力及后续窗口/快捷键修复的普通版 `7ee7101` 重新通过 6 项复核主检查与六条双身份审计读回后，已复制到永久版本目录并更新固定桌面入口；原有旧窗口和旧目录保留，执行策略未变。安装与启动回执见 [`COMMERCIAL_ORDINARY_DEMO_HANDOFF.md`](COMMERCIAL_ORDINARY_DEMO_HANDOFF.md)。上述首次安装脚本失败为历史记录，不再表示当前入口未更新。
