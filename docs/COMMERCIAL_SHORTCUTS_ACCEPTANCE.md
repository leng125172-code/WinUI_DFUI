# 商业能力 A1.3：窗口与页面快捷键桌面验收

## 源码、包与结果归属

产品实现为 `65f1ded47cd9343556ba1188c63f98e6f30a8fd3`，版本保持 `2.0.0-preview.82`，没有转正 PublicAPI、创建正式版本或合入 main。本批补充消费者测试与现有 Demo 集成，没有重复实现基线控件。

完整 [CI 46908061199](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/46908061199) 对该产品提交验证：

| 门禁 | 实际结果 |
| --- | --- |
| Windows x64 HostingTests | 342/342，无失败、无跳过 |
| 原生 Windows ARM64 HostingTests | 342/342，无失败、无跳过 |
| 解决方案与 PublicAPI | 0 警告、0 错误 |
| 真实包消费者、SQLCipher、运行期任务 | CI 步骤成功，原始报告保留 |

本批 Demo 修改后的完整 Windows 解决方案也以 0 警告、0 错误构建。消费者与 Demo 使用该 CI 的 `.nupkg`，经独立产品包缓存恢复；`project.assets.json` 中 DFUI 均为 `package`，包 SHA512、所有托管运行库 SHA256 与 Demo 字体文件 SHA256 均与 CI 包内容一致。不是 ProjectReference 冒充包消费。新增消费者/Demo 源码的集成提交 `7ee7101` 已通过独立完整 [CI 46914058079](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/46914058079)，Windows x64 与原生 ARM64 实际 TRX 各 342/342，无失败、无跳过。

## Win11 x64 真实输入

由交互会话中的专用 UI Automation 驱动操作本次启动的进程，逐次验证所属 PID、可见焦点和原生前台 HWND，再投递实际按键。未构造 `KeyRoutedEventArgs` 或直接调用命令来代替键盘证明。测试后只关闭自己的程序和删除自己的计划任务。

| 原生消费者检查组 | 可观察结果 |
| --- | --- |
| Ctrl+F9 与 CanExecute | 首次执行，禁用后计数不变，再启用恢复 |
| 编辑器保护 | 默认 Ctrl+F9 不执行；显式允许 Ctrl+F7 执行一次；Ctrl+A 仍选中原生文本、应用计数为 0 |
| 缓存页生命周期 | 同一 Ctrl+F8：A=1 → B=1 → A=2，A 加载两次、B 一次，没有重复执行 |
| 复用 NativeTabNavigation | Ctrl+Tab、Ctrl+Shift+Tab 切换；Ctrl+F4 只关闭一项，窗口级抢键计数为 0 |
| 框架模态 | 打开后 Ctrl+F9 计数不变；Escape 真实关闭后恢复执行 |
| 多窗口 | 相同 Ctrl+F9 仅增加所属副窗计数；原生关窗后上下文从服务中移除，主窗继续执行 |

原生消费者最终快照：`Window=4;OptIn=1;Protected=0;TabStolen=0;A=2;B=1;ALoads=2;BLoads=1;TabIndex=0;TabCount=2;TabClosed=1;Child=1;ChildRemoved=True;Enabled=True;Modal=Dismissed;Error=`。正常退出码 0。

现有 Demo 的交互页通过五项主检查（含登录、正常关闭）：Ctrl+F8 打开原有危险操作确认框，关闭后没有可见重复弹窗；只读结果框保留编辑器输入保护；离开页面后无弹窗，返回后恢复该操作。Demo 观察不单独证明模态路由内部计数或注册数量，这些由上述消费者计数和单元回归覆盖。上述首轮 Demo 使用隔离实例的验收构建；后续普通版桌面入口交付另见末节。

## 原始证据与边界

工作目录 `work/commercial-a-shortcuts/` 保留源清单、原始 CI 快照、两架构 TRX、包哈希与桌面证据；`evidence-native-dev4.zip` SHA256：

```text
95d6d4b5bef544f36030eb4284d4765be00dddd12109130c9234f115e8b02930
```

已核对 273 项产品/测试源文件与受测快照一致。两版驱动的源文件、项目、程序集与 PDB 均留档；PDB 文档 SHA256 进一步核对实际参与编译的 `Program.cs` 和 `ShortcutDesktopChecks.cs`，避免仅凭复制出来的源码推断运行身份。`package-runtime-receipt-dev4.json`、补充字体回执、`desktop-verification.json` 和 `pdb-verification.json` 保存独立核对结果。

首轮原始测试直接向原生 Frame 导航代码页而未走框架注册路径，在导航时退出；原失败回执保留，没有计作通过。最终消费者复用既有 `AddDfuiPage` 与 `IDfuiNavigationServiceFactory`，以 singleton 页面验证真实缓存页离开/返回。测试驱动首次构建误继承源码目录的 WinUI 设置，已移入独立目录并以 0 警告、0 错误重新构建。

桌面实际 `RasterizationScale=1`、系统高对比度关闭。没有声称已验证实际拔屏或完成浅/深/高对比度/多 DPI 全矩阵。阶段 A 整体仍进行中，A1.4、A2 与阶段 B 后续交付均未完成。

## 普通版桌面入口更新

2026-12-03，用户批准文件复制方案后，普通版 `7ee7101` 已重新通过快捷键 5 项、双人复核 6 项、窗口布局 6 项主检查和 6 条持久化复核审计读回，随后更新固定桌面入口。342 个复制文件逐一 SHA256 校验，已按快捷方式中的启动命令验证永久目录程序稳定到达原生登录页、正常退出，并保留原先打开的旧窗口。详见 [`COMMERCIAL_ORDINARY_DEMO_HANDOFF.md`](COMMERCIAL_ORDINARY_DEMO_HANDOFF.md)。
