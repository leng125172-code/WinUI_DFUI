# 阶段 B 与 2.0.0 GA 验收进度

状态：**已完成**。阶段B全部交付已合入main，版本2.0.0。最终验收源 `12efcee` 的CI #269两架构各544项、五包真实消费者、76项实验室检查及Win11系统/交互专项均通过；417文件普通Demo已更新，并通过真实桌面快捷方式启动核验。完整停止条件与交付见 [2.0.0最终验收报告](GA_2_0_0_ACCEPTANCE.md)。下文保留各候选阶段的历史事实。

## B1 已完成

- 模板：见 [`COMMERCIAL_TEMPLATES_ACCEPTANCE.md`](COMMERCIAL_TEMPLATES_ACCEPTANCE.md)。
- 控件实验室：见 [`CONTROL_LAB.md`](CONTROL_LAB.md) 及其最终验收记录。
- 长稳：源 `53b2bfc`，[CI #267](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/47229983115) x64 / 原生 ARM64 各537/537、实际包/符号/源码/资源复核通过；见 [`COMMERCIAL_SOAK_ACCEPTANCE.md`](COMMERCIAL_SOAK_ACCEPTANCE.md)。

## B2.1 启动主题接口：已完成（以下为初始候选记录）

- `IDfuiConfigStore.ReadStartupSnapshot()` 默认返回 `Snapshot`，保留既有自定义实现兼容性。内置 JSON 保留已异步加载时不重读文件的快速路径。
- 启动生命周期通过接口恢复主题，先于资源加载与首个窗口创建。自定义持久化实现应在此提交快照，使后续 `Snapshot` / `LoadAsync()` 一致。
- 关闭自动偏好时不调用启动主题读取；此选项不是全局禁止配置 IO。预期 IO/权限/格式异常仍保留默认主题，非法主题色不覆盖现有颜色。
- 新增7项回归：自定义返回值与默认值不同、读取/模式/主题色/资源加载顺序及幂等、旧实现的两个默认接口成员、关闭自动偏好、三类读取错误、无效主题色。原有窗口布局测试改为通过接口验证不重读已加载快照。
- 最终 Windows x64 全量544/544，0失败/0跳过，构建0警告/0错误。真实Core NuGet独立缓存还原/运行DLL一致，新增 `--startup-theme <绝对结果目录>` 模式不修改进程或系统环境变量。
- Win11 实际按钮验证：首个窗口创建前应用Dark / `#FF00D9F5`，首次Loaded为Dark，宿主启动后仍为Dark，读取次数1。测试窗口使用原生主题背景，截图中深色背景/文字/原生青色开关正确；正常关闭后自建进程/任务为0。系统主题/DPI和普通Demo桌面入口未改动。
- 程序/PDB关联与源码校验：Core47、消费者40、单测62份；383个源码/打包输入与Windows及代码提交 `1a2b092` 一致。最终复核包含同步后的包说明，包内README校验通过。
- 本地候选Core包SHA256：`7ff30ddafe39b654768985d9b62c2eaf63b6c2c1e7933a84db006b8f6192c44e`。这是独立验收源的preview.82候选，尚非2.0.0正式包。
- 已复核证据：任务工作目录 `work/commercial-b2/evidence-verified-startup-dev5.zip`，SHA256 `5d7d56b561dad67b1ef7ea3bf9bf58c15f44d99fa430c1cb4a74bf6278577298`。最初测试窗口漏设主题背景的问题已在最终消费者修正；最终截图与证据采用修正后的窗口。

## B2 正式包候选：68c62c8 / CI #268

- [CI #268](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/47239515894) 的 x64 与原生 ARM64 均为 success，各544/544、0失败/0跳过；构建和打包使用 warnaserror，日志无编译、分析器或打包警告。
- 7个nupkg、5个snupkg全部为2.0.0，仓库提交为 `68c62c8260961e0686ff0a89be6b02e900829e53`；`package-verification.json` 的 RepositoryCommitVerified / ApiPromotionVerified 均为true，生成包内SHA256清单。代码许可保持AGPL-3.0-only，Noto字体保持OFL。
- 四组PublicAPI已无遗漏迁入Shipped；Unshipped仅保留nullable声明。五份生产PDB关联及123份源码校验、435个提交输入、14个ARM64 PE/哈希、两架构各4种独立模板工程均复核通过。解压证据逐条与原始Actions ZIP字节一致。
- 两架构通知基准各10,240条、有界96条且payload保留0；SQLite各12轮、49,440条遥测/192条审计、drop0、WAL回落0。预热后最大托管增长x64为18,440字节/ARM64为16,320字节，句柄增长分别为0/1。此为有限迭代长稳基准，不宣称已连续运行168小时。
- CI证据包 `work/commercial-ga/evidence-verified-ci268.zip`，SHA256 `35fdb595538578f24b9af3bb0bf21eabdd79e043a88df79a63e39c2266cf8656`（位于任务工作目录）。最终核验脚本已实际输出PASS。
- 本地正式包构建544/544及真实包消费者分别留档：GA4证据SHA256 `d92f7c43378bd6967f1e20915d0d15a95cf4249f6e21e24a599b3bafcc2a72fe`；GA7消费者证据SHA256 `a71b38b859896b87c41756446e860fc4dc95040bd467466f10f357a1a562d7ce`。本地复制源码不带.git，不以本地包证明repository commit；最终该项以CI包为准。
- 同CI包已在Win11独立缓存还原并通过完整控件消费者检查。普通Demo通过公开账号登录、深色与协议青实时切换；仪表预警65MPa离开实验室再返回时重置为35MPa，被实际往返断言识别。因此最终桌面门禁尚未通过，未更新用户桌面入口。

## 最终收尾门禁：已全部通过

1. CI #269 x64/原生ARM64各544/544成功；12包、123份生产PDB源码、14个ARM64 PE、8个独立模板应用和435输入核对通过。
2. Win11真实包完整控件、76项实验室与61步外部UIA通过；实际夜空高对比度、125%及恢复后缓存页、HMI、双人复核和诊断ZIP均核验。
3. 两个真实包消费者独立缓存、DLL/字体、50/89份PDB源码匹配；七个nupkg、五个snupkg和排序SHA256清单已交付，417文件新版入口及旧版保留已核验。
4. 全部交付已合入main；最终文档只补充验收与交付事实，生产源码/构建和包输入沿用通过CI的12efcee。五项停止条件见最终验收报告。

## GA补充：实验室缓存状态恢复

- 源 `12efceefe468411d0998c6026cf8a2e724798b2f`：回到缓存实验室时按状态Tag恢复选择；切换示例仍重置默认状态，离开页面仍释放预览，返回重新创建预览。未重复实现控件，公开库API与实现不变。
- 真实CI #268的五个NuGet包消费、警告视为错误构建，以及完整实验室76/76通过：73声明状态、搜索/主题/主题色、三种真实角色与权限；新断言验证缓存页面身份、gauge/Warning=65、搜索、C#标签和片段不变且预览实例新建。测试为滚动断言固定溢出视口、先将焦点移到代码区；保留滚动位置断言。未激活TabView内容使用已有控件引用，避免Namescope查找失效。
- 普通Demo关闭验收观察器，真实登录→Dark/ProtocolCyan→gauge/Warning→C#→设置→返回，15步UIA全部通过，65MPa预警、搜索和选中标签保留；滚动后的实际仪表与代码区截图已核对。
- 两批各435个源码输入均与修复提交一致，五包资产SHA512/运行DLL/字体匹配CI #268；消费者PDB分别50/89份源码关联一致。正常关闭后0自建进程；QA输出appsettings已还原，系统HC/DPI与用户入口未修改。
- 实验室证据SHA256 `60869763cd8fceeaf7dc07165970d9f63ac0b63995ec9e4943864af4d2cc1aac`；普通Demo证据SHA256 `a3c270a770a2a55975c5e8fee38e2cf256af025d52824bad9bdb53f450860227`，分别为任务工作目录 `work/commercial-ga/evidence-verified-labfix.zip` / `evidence-verified-ordinary-fix.zip`。失败尝试仍保留为失败，未以空白测试结束窗口截图代替普通Demo视觉验收。
- [CI #269](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/47247466947) 仅手动触发一次，开启原生ARM64与Shipped API门禁。上述补充回归最初使用CI #268包；随后已用CI #269五包独立缓存重新构建并通过完整消费者、76项实验室与最终桌面矩阵，最终回执以GA报告为准。
