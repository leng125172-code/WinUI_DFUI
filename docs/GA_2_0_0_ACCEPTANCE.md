# 2.0.0 GA 最终验收与交付

验收日期：2026-12-04。目标书 [第三节五项停止条件](WinUI.DFUI-commercial-capability-goal.md#三最终停止条件stop-condition) 已全部满足。阶段 A、B 已完成并合入 `main`，不再保留待执行的商业能力交付项。

## 源码与最终门禁

- 固定起点：`a7e3ced` / `2.0.0-preview.81`。基线控件继续复用，阶段 A 的新增交互服务、安全/HMI 控件与工作区见 [阶段 A 汇总](COMMERCIAL_STAGE_A_ACCEPTANCE.md)。
- 正式包及最后一次生产源码：`12efceefe468411d0998c6026cf8a2e724798b2f`。构建/消费时的 435 项源码快照文件与该验收源逐项一致；其后 main 提交仅补充文档与项目状态，生产源码、构建和打包输入保持不变。`241e85f` 已将该源及先前验收记录快进合入并推送 `main`，本报告与校验清单随最终文档提交进入同一分支。
- [最终 CI #269](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/47247466947)：开启原生 ARM64 和 Shipped API 门禁，Windows x64 与原生 Windows ARM64 **各 544/544**，0 失败、0 跳过、0 警告、0 错误。发布构建将警告视为错误。
- 七个 NuGet 包与五个符号包均为 `2.0.0`，仓库提交核验通过。123 份生产 PDB 源文件、14 个 ARM64 PE/哈希、八个独立模板生成应用均已复核。模板覆盖默认、SQLite、HMI、完整四组合，每架构分别安装模板、生成并构建。
- Core、Controls、Storage.Sqlite、Diagnostics 的公开合同全部转入 `PublicAPI.Shipped.txt`，四份 Unshipped 只保留 nullable 头。SQLCipher 使用 SQLite 同一公开合同；字体与模板没有 CLR API。许可证保持基线原样：代码 `AGPL-3.0-only`，Noto Sans SC 字体 SIL OFL 1.1。

## 最终真实包与 Win11 x64 桌面

使用 CI #269 的实际包和全新独立缓存构建消费者及普通 Demo，未使用项目引用冒充包消费。五个 UI 消费包的 SHA512、执行 DLL、字体与官方 Toolkit 依赖均逐项匹配；消费者和普通 Demo 分别有 50/89 份 PDB 仓库源码匹配验收提交。

| 验收内容 | 最终结果 |
| --- | --- |
| 全控件真实包消费者 | 原生模板、字体、主题色、权限绑定、窗口隔离、导航与生命周期通过，外部 UIA 读取实际 PASS |
| 控件实验室 | 76/76 检查，73 个示例状态；主题/主题色/角色、搜索、代码标签与片段通过；非默认 65 MPa 预警离页后返回保持，已释放的预览重新创建 |
| 自定义启动存储 | 窗口创建前读取一次启动快照；第一次 Loaded 即 Dark / 协议青，无具体 JSON 存储类型依赖 |
| 普通 Demo 系统矩阵 | 61 步外部 UIA；浅色、深色/协议青、运行中高对比度无→夜空→无及实际 DPI 100%→125%→100%，缓存页、仪表与代码保留，截图留档 |
| 双人复核 | 当前 OP-01、复核 ENG-02；同页批准后当前会话不变，SQLite 实际记录双身份、目标和动作，退出审计保留当前账号 |
| 诊断导出 | 四次真实保存选择器导出：基线、高对比度、125%、恢复后；每份 ZIP 五项、0 警告，内容/哈希与脱敏校验通过 |
| 恢复与清理 | 系统主题、高对比度注册值、DPI、QA appsettings 恢复；仅正常关闭自建窗口，测试进程/任务为 0，保留原有设置窗口及其他用户应用 |

上述为最终包的补充全量和系统回归，不替代已完成的阶段 A 各功能专项。阶段 A 静态/动态矩阵、原生选择器、快捷键、工作区重启和所有新增控件的交互证据见阶段 A 汇总；B1 模板、实验室和长稳专项见 [阶段 B 记录](COMMERCIAL_STAGE_B_ACCEPTANCE.md)。

## 长稳基准

这是目标书规定的有限迭代资源回归，不声称已经持续运行 168 小时。

- 同一正式包消费者在 Win11 x64 真实窗口内完成 **500 次导航往返**；强制 GC 与最终释放后，501 个页面和 501 个 ViewModel 均回收，存活数 0。实际 UIA 点击启动、读取 `NAVIGATION SOAK PASSED`，正常关窗后进程为 0。
- 两架构各 10,240 条通知入队/过期清理，通过有界集合 96 项、载荷回收与定时器生命周期断言。
- 两架构各 12 轮 SQLite 基准，分别实际写入 49,440 行遥测、192 行审计，丢弃 0；保留清理/WAL 与资源边界断言通过。
- x64 / ARM64 最大托管内存增长分别 18,832 / 17,088 字节，最大私有内存增长 4,505,600 / 3,891,200 字节，最大句柄增长 4 / 1，最终数据库增长均 81,920 字节。这些是本次测试的增量，不是所有生产工作负载的性能保证。

## 交付与体验入口

- 仓库本地产物：`artifacts/releases/2.0.0/`，七个 `.nupkg`、五个 `.snupkg`、排序 `SHA256SUMS.txt` 和包校验报告。
- 完整压缩包：`artifacts/releases/WinUI.DFUI.2.0.0.zip`，SHA256 `3b835a7ccf2015b33a8f168a174c284191454fcdc03ce1dd24f2d843380fe8a1`。
- 全部十二个包的文件名及 SHA256 见 [正式校验清单](RELEASE_2_0_0_SHA256SUMS.txt)。本次为正式版本源码和可安装包交付，未声称已上传 NuGet.org。
- Win11 桌面仍使用 `WinUI DFUI Demo` 快捷方式；安装目录 `C:\Users\user\Apps\WinUI-DFUI\2.0.0-12efcee-desktop`。417 个文件复制前后逐项校验，真实快捷方式启动到登录页、执行进程路径和正常关闭通过。保留旧版目录与原快捷方式，不改变 PowerShell 执行策略。
- 临时验证文件不进入源码提交；旧的未跟踪 preview.58 审阅草稿完整归档在本任务工作目录 `work/commercial-ga/user-draft-archive/`，未删除或改写内容。

## 封存证据

本机任务工作目录为 `/home/user/Documents/Codex/2026-11-30/https-endfield-hypergryph-com-notice-https`。下列四个封存包位于其 `work/commercial-ga/`，包含原始回执、独立验证器、逐文件哈希及截图；不将 QA 账号记录和本机环境路径上传公共源码库。

| 封存文件 | SHA256 |
| --- | --- |
| `evidence-verified-ci269.zip` | `575ac16c61fa668afdc6fcbaf4bbb1ba32b43a419debf6b34192a62e6d0660a5` |
| `evidence-verified-ci269-desktop.zip` | `7aa5f5d8c6192e6973f16d33a34130fdc867c6f566fa2b84965f62cd1a6bcbb1` |
| `evidence-verified-final-navigation.zip` | `f2381c99c063d5b2d98d8a7b0a37843c48c38daf8500d3eba31aabc716180b08` |
| `evidence-verified-deployment.zip` | `768d1c09f9bd07cbf98e5768384f30d884a589d447d6374f534673e5c011dcda` |

各阶段封存时的验证报告保留其当时的未完成范围，不能独立代表最终完成状态；最终状态由本报告与本地 `artifacts/releases/2.0.0/ACCEPTANCE.json` 汇总。后者记录最终 main SHA、远端一致性、工作区、包/证据哈希和五项停止条件的实际复核结果。

## 五项停止条件

| 条件 | 结论与依据 |
| --- | --- |
| 1. A/B 交付进入 main、工作区干净 | 已满足；阶段报告齐备，验收源为 main 祖先，最终文档提交后自动复核本地/远端 SHA 和干净工作区 |
| 2. 全部 2.0.0 包、零警告错误、API 与真实消费 | 已满足；十二个包/符号产物、Shipped API、实际 DLL/字体、模板与两架构消费者核对 |
| 3. 双架构 CI、模板和长稳 | 已满足；CI #269 success，各 544/544；八模板应用、通知/SQLite 基准及 500 次实际窗口导航通过 |
| 4. Win11 桌面全量交互、截图及系统恢复 | 已满足；阶段 A 全专项和最终包 76 项/61 步系统矩阵、复核审计/四份诊断 ZIP、截图及恢复回执 |
| 5. ARM64 最高可验证范围 | 已满足；原生 Windows ARM64 CI、真实包、14 个 PE/哈希通过；没有把交叉编译或无物理桌面冒充 ARM64 桌面验收 |
