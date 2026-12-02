# 设置色块、SQL 前台响应与侧栏清理验收

日期：2026-12-02。固定商业能力基线仍为 preview.81 / a7e3ced。
本批产品修正 c96e465，测试可靠性修正 b01bdba；版本仍为未发布开发候选 2.0.0-preview.82，不代表阶段 A 或 2.0.0 GA 完成。

## 修改范围

- 设置色块使用独立 `DfAccentSwatchButton` 模板和固定预设资源。原生 Button 悬停/按下样式曾把预设填充替换为灰色；现在交互只改变边框，保留原生键盘焦点与禁用反馈。浅/深两主题各核对五个预设的 Normal、PointerOver、Pressed、Disabled 与键盘焦点。
- 删除侧栏“关于工序台”按钮、图标、标签、分隔线与对应弹窗；保留重播启动、锁屏和设置页独立的版本信息。更新现有侧栏布局检查。
- SQLite 压测原本已经通过 Task.Run 执行，不能将其正常路径归因为“同步 SQL 直接运行在 UI 线程”。此次将审计提交和同步失败日志也移到后台，加入运行状态、重复执行保护与过期统计显示保护。
- `DfuiSqliteBenchmarkResult.TotalElapsedMilliseconds` 包含初始化、临时库创建、事务、连接释放和清理；原有 ElapsedMilliseconds / RowsPerSecond 仍表示事务性能。设置页分别显示事务与全程，移除“零 UI 线程阻塞”的绝对描述。新增文案有中英文 RESW。

## 已运行门禁

[最终源码 b01bdba 的 GitHub Actions](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/46836284702)：

| 项目 | 实际结果 |
| --- | --- |
| Windows x64 单元测试 | 260/260，通过；主构建 0 警告 |
| 原生 Windows ARM64 单元测试 | 260/260，通过 |
| 双架构包消费、SQLCipher 与 PE 检查 | CI 两个 job 成功 |
| Win11 x64 实际 NuGet 弹窗/Busy 消费者 | 28/28，正常关闭退出码 0 |
| 设置页桌面回归 | 登录、About 删除、浅/深预设状态、键盘焦点、首次/重复压测、正常关闭均通过 |
| 实际鼠标悬停截图 | 青色色块中心像素保留协议青，驱动核对目标窗口 PID 与鼠标位置 |

新增单元测试在真实 Windows Dispatcher 上调用三轮 200,000 行写入，验证后台工作期间可处理心跳；另有预取消不会返回成功的回归。原事务测试补充全程计时不小于事务计时的检查。

## SQL 可见区域响应实测

使用实际设置页、实际按钮 AutomationPeer 和原始压测处理器。SQL 卡片经原生滚动操作进入可视区域后测量；16 ms DispatcherTimer 记录调度间隔，随后每次追加三轮 200,000 行真实临时数据库写入以获得可观察的重叠期。没有在 SQL 循环中加入延时。

| 测量 | 事务 | 诊断全程 | 按钮调用至完成 | 整轮最大 UI 心跳间隔 |
| --- | --- | --- | --- | --- |
| 首次压测 | 18.7 ms | 41.5 ms | 63.9 ms | 48.9 ms |
| 重复压测 | 7.5 ms | 23.0 ms | 25.6 ms | 49.0 ms |

两轮未出现超过 250 ms 的调度停顿。此结果表明本机上述场景仍有前台响应，不能等价为任意负载下完全无卡顿，也不能证明此前用户观察到的所有卡顿根因均已消除。首次压测是本次进程第一次调用该压测，应用托管存储此前已初始化，并非操作系统或 SQLite 首次装载基准。

真实 CI nupkg SHA512 与 NuGet assets 一致；Core、Controls、Diagnostics、Storage.Sqlite 的运行 DLL SHA256 与 CI 包逐字节一致。驱动源码及项目哈希与实际运行程序集记录一致。

## 保留给用户的普通 Demo

- 桌面快捷方式：`C:\Users\user\Desktop\WinUI DFUI Demo.lnk`
- 固定启动入口：`C:\Users\user\Apps\WinUI-DFUI\StartDemo.cmd`
- 当前独立交付目录：`C:\Users\user\Apps\WinUI-DFUI\2.0.0-preview.82-b01bdba-desktop`
- 通过实际快捷方式启动，核对其进程可执行路径和本进程原生窗口；正常留在交互会话供用户体验。

复核中发现首次普通版和验收版使用共享构建输出与硬链接，导致旧 `demo` 输出被验收编译覆盖。该输出不作为最终普通版交付。最终普通版改用独立 `ordinary-build` / `ordinary-demo`，禁用输出硬链接；DLL/PDB 关联有效，无两个验收 Observer 源文档，App/Settings/MainWindow 源校验与 b01bdba 一致，且其 DLL 哈希不同于验收版。安装清单与实际保留进程均核对为该独立普通版。后续构建必须维持此隔离。

完整 JSON、TRX、构建日志、截图、PDB 证明、安装及启动回执位于当前工作区 `work/settings-sql-fix/`；`SHA256SUMS` 对应该次开发候选的包，非 2.0.0 GA 产物。

## 尚未完成

A1.1 三个原生选择器的实际选取/取消及页面离开取消仍需交互验收。A1.2～A2、整个阶段 B、PublicAPI 转正、正式版及 main 合并均保持未完成。
