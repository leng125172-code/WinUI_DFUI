# A2.4 IO 灯矩阵验收

本批仅交付 IO 点位矩阵，不代表 A2.4、阶段 A 或 2.0.0 GA 整体完成。功能源为 `e643e948a1ee07ae1efc5da17992614fd4db6743`，最终集成源为 `f3f541dda77b0a19352bde7549f061c91b211198`，版本仍为未发布的 `2.0.0-preview.82`，PublicAPI 保持 Unshipped，AGPL-3.0-only 保持不变。

## 功能与本地门禁

- 新增可继承的 `IndustrialLedMatrix`、`IndustrialLedCell`，复用 `IndustrialDataList` 合约和原生 `GridView` / `ItemsWrapGrid`。原有列表仍为原生 `ListView` / `ItemsStackPanel`。
- `IndustrialIoPoint` 保留点位身份，五种状态原位更新；后台展示通过附着的 `IDfuiDispatcher`，不采集/写入设备，不创建逐点闪烁定时器。
- Win11 x64 完整构建：**0 警告、0 错误**；HostingTests：**451/451，0 失败、0 跳过**，包含新增 18 项点位边界、通知、身份和线程回归。
- 真实 NuGet 包消费者编译通过。矩阵原生 **9 组**检查通过，包括 10,000 点位、有限视口下少于 250 个容器、远端滚动/回收、五态及空/禁用显示、后台投递、双向选择、单次激活、换模板和卸载重载。
- 外部桌面控制器 **6 项主检查**通过，包含上面的真实包结果、实际 Right/Left 选择、原生状态按钮、512 点位末端滚动及正常退出。最终进程 PID `4644`，HWND `8389106`，退出码 0。
- 普通 Demo **5 项主检查**通过：登录、实际方向键/Enter、批量更新、跨页深色主题与保留选择、窄窗口布局、正常退出。PID `5264`，HWND `7930354`，退出码 0。
- 原有数据列表回归 **23 项**、页面布局 **6 项**通过；10,000 行初始仅生成 8 个容器，PID `8872`，正常退出码 0。

普通 Demo 保持非验收构建。独立 DLL/PDB 验证关联正确、无 acceptance/observer 成员，80 份仓库源文档校验一致；113 份生成文档未独立重建。冻结源包的 313 份 src/tests 文件与产品提交一致。原生消费者与控制器的 DLL/PDB 同样关联正确，31 份消费者源文档及全部 9 份驱动 C# 文档校验一致。两种消费者的 16 份库/PRI 资产通过包 SHA512、独立缓存及运行库哈希核对；普通 Demo 共 346 个文件，DLL SHA256 为 `6bdd400fa80dc6afa990586315f78fce9a0097bde687007e82bd7e590de66d54`。

本地消费者使用 Win11 开发机打包的真实 NuGet 包，不宣称其字节来自 GitHub CI。包来源及缓存证据明确记录在 `package-runtime-proof.json`。

## 双架构 CI

[功能源工作流 47078583052](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/47078583052) 已通过 x64 与原生 ARM64。随后仅修正单测的线程归属，避免线程池可能复用构造线程造成用例偶发失败；[最终集成源工作流 47080275231](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/47080275231) 已完整通过，下载的 x64 与原生 ARM64 TRX 均为 **451/451，0 失败、0 跳过**。构建和 PublicAPI 校验为 0 警告、0 错误；真实 NuGet 消费、SQLCipher 与 ARM64 运行/PE/哈希校验通过。两次提交均使用 `[skip ci]` 后各手动运行一次，不包含 push 与手动重复触发。

## 体验版入口

Win11 桌面 `WinUI DFUI Demo.lnk` 仍通过 `C:\Users\user\Apps\WinUI-DFUI\StartDemo.cmd` 启动，目标已更新为 `2.0.0-preview.82-f3f541d-desktop`。346 个复制文件逐一验证，旧版本目录保留，执行策略不变。实际快捷方式命令的登录页连续 10 次采样通过，PID `11424`、HWND `4325564`，随后正常退出。入口为普通体验版，不含验收观察器，也不是 2.0.0 正式版。

## 证据与范围

本批持久化证据位于任务工作区 `work/commercial-a-led-matrix/`。最终原生消费者为 `native-consumer-dev7`，普通 Demo 为 `ordinary-demo-dev1`，桌面控制器为 `driver-dev2`。最终证据 ZIP 的 SHA256 为 `a2c4886a42d41f08baf9918bf18edc245a0b77ccbbf6592bb6cb1867e1a2bfb8`；本批创建的 9 个计划任务已全部清理，没有遗留测试进程。前序失败记录保留：验收脚本已修正原生浮点容差、异步 Unloaded 时序、回收池未分配元素、Invoke 影响选择及测试基线状态，失败运行不计入通过结果。

实际桌面缩放为 **100%（1.0）**、系统高对比度关闭；320 DIP 与窄窗口只证明逻辑视口，不替代实际多 DPI。浅/深主题、键盘与布局通过，本批没有改变系统主题/DPI。新增控件的完整高对比度、多 DPI 和阶段 A 全量专项仍待后续执行；ARM64 无物理桌面时按目标书采用原生 CI、真实包与 PE/哈希的最高可验证标准。

下一项为 `IndustrialStepIndicator`，其后是工作区、阶段 A 全量门禁、阶段 B 与 GA 收尾。
