# 窗口交互与按钮密度桌面验收

源提交：`d5e8ef86cb25560af44ea01993115f875fed92fc`。版本 `2.0.0-preview.82` 为未发布开发候选。
本记录补齐 A1.1 的选择器、加载遮罩与页面生命周期功能验收；阶段 A 的全量高对比度、DPI 门禁仍待统一完成。

## 构建与真实包消费

- [GitHub Actions 46844787588](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/46844787588) 的源 SHA 与上述提交一致；Windows x64、原生 Windows ARM64 单元测试各 `260/260`，两个作业均成功。
- Win11 x64 的 PackageSmoke、验收 Demo、普通 Demo 均从该运行产出的 NuGet 包构建。
- 普通 Demo 使用独立 `--artifacts-path`，关闭输出和发布硬链接；其 DLL 与验收 Demo 不同，防止测试构建覆盖普通构建。
- `project.assets.json` 中四个运行时子包均为 `type=package`；包 SHA512 与下载产物一致，运行时 DLL SHA256 与包内 DLL 一致。
- 普通 Demo 的 DLL/PDB 关联通过，PDB 中 71 个受版本控制的源码校验值与该提交一致；不包含验收 Observer 或 `AcceptancePendingAction` 成员。
- 普通与验收 Demo 的应用 PRI 均为 `WinUI.DFUI.Demo.pri`，SHA256 `6be0323d34239a2add74af70a3126696b759095c46281f5890737db85945ec4b`。库资源合并进应用 PRI，不以独立库 PRI 文件是否存在判定发布有效。

| 运行时 DLL | SHA256 |
| --- | --- |
| Core | `72adc90e62d069da0c48d83100772ef57fdfb996ddb62ccf9b7dd6ff8cabed96` |
| Controls | `f3d00f8058210ad4777f6cd261ccd146a352ed60d30d449644e203b9d70e4b14` |
| Diagnostics | `17923f7000bea36ae80c01e705ccbce3fd68217faf3928a90f956e02da4b37d2` |
| Storage.Sqlite | `ca380639ef9e5c35e177f75866b31979051d13b4d4562af6a953cdffb09a769e` |

## Win11 x64 实际执行

测试在交互式桌面会话中运行，仅操作测试进程及具有其 HWND 所有者链的原生选择器。

| 执行对象 | 结果 | 覆盖 |
| --- | --- | --- |
| 独立 NuGet PackageSmoke | 30/30，退出码 0 | 既有弹层、危险默认取消、文本/数值校验、普通弹窗与 Busy 共用队列、后台取消、故障传播；新增紧凑按钮实际布局、原生 Invoke 和焦点 |
| 验收 Demo | 18 项主检查通过，退出码 0 | 三种选择器归属、实际取消/选取、混合 FIFO、加载成功/失败/取消、浅深主题与缓存页返回 |
| 页面生命周期观察 | 9/9 | Busy 开启时真实 Frame 离页并返回同一页面实例；旧操作 Task 确实结束、旧作用域取消、新作用域可用、旧结果不覆盖新页；随后新任务成功 |
| 设置布局观察 | 7/7 | About 已移除；标题栏通知/重播均高 32 DIP；五个色块实际为 30×30 DIP |
| 无验收辅助代码的普通 Demo | 15 项主检查通过，退出码 0 | 再次执行实际文件保存/打开/目录选取与取消、Busy 成功/失败/取消、混合 FIFO、浅深主题切换和缓存页返回；核对标题栏实际边界等高 |

选择器通过真实输入导航到独立测试目录，然后核对当前目录和名称，最后检查服务返回的实际完整路径；没有用预期字符串替代原生返回值。
测试辅助脚本修正了 UIA 将模态窗口放在应用根节点后代的识别问题，并等待输入控件焦点稳定。
首次脚本失败记录保留；不把这些失败记录计算为通过，也未据此修改产品的窗口绑定逻辑。

本批运行缩放为 100%，系统高对比度关闭；测试只切换独立测试配置中的浅/深主题，未更改系统主题或 DPI。
上述结果不覆盖阶段 A 尚未实现的新服务和控件，也不替代最终高对比度、多 DPI 和 ARM64 包完整性门禁。

## 证据留档与体验版

原始报告、截图、选择器所有者链、冻结的辅助脚本、CI TRX、包及构建证明保存在任务工作目录 `work/commercial-a-compact/`。

| 证据归档 | SHA256 |
| --- | --- |
| `package-evidence.zip` | `1b90353a7d31cce65a0359494fe68e3713398c1667d83f1c6cf81ba409e5ee73` |
| `interactions-focus-evidence.zip` | `2e685f75014926d4bf3a818cbf232207b6bf186bc0f3c42377727e1511957709` |
| `interactions-ordinary-evidence.zip` | `7d8227371fe8ce7f2a6d76146e6d3429e30024c7b313262b11a2573db42aca4f` |

普通体验版独立保存在 Win11 的 `C:\Users\user\Apps\WinUI-DFUI\2.0.0-preview.82-d5e8ef8-desktop`。
桌面 `WinUI DFUI Demo` 快捷方式仍使用固定 `StartDemo.cmd` 入口；旧版目录保留。此候选不代表阶段 A 完成、NuGet 正式发布或 `2.0.0` GA。

下一项按目标书执行 A1.2 就地双人复核，复用已有鉴权、权限策略、弹窗 FIFO 和审计存储；随后继续 A1.3、A1.4、A2，再进入阶段 B。
