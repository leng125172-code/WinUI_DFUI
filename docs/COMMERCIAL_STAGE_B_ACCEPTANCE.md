# 阶段 B 与 2.0.0 GA 验收进度

状态：**进行中**。B1 模板、控件实验室与长稳全部交付；B2 启动主题候选已通过本地回归；PublicAPI 已迁入 Shipped、版本与模板默认值已改为2.0.0，最终正式包构建、双架构/桌面门禁与 main 合并尚未完成。本记录不代表正式版已发布。

## B1 已完成

- 模板：见 [`COMMERCIAL_TEMPLATES_ACCEPTANCE.md`](COMMERCIAL_TEMPLATES_ACCEPTANCE.md)。
- 控件实验室：见 [`CONTROL_LAB.md`](CONTROL_LAB.md) 及其最终验收记录。
- 长稳：源 `53b2bfc`，[CI #267](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/47229983115) x64 / 原生 ARM64 各537/537、实际包/符号/源码/资源复核通过；见 [`COMMERCIAL_SOAK_ACCEPTANCE.md`](COMMERCIAL_SOAK_ACCEPTANCE.md)。

## B2.1 启动主题接口候选

- `IDfuiConfigStore.ReadStartupSnapshot()` 默认返回 `Snapshot`，保留既有自定义实现兼容性。内置 JSON 保留已异步加载时不重读文件的快速路径。
- 启动生命周期通过接口恢复主题，先于资源加载与首个窗口创建。自定义持久化实现应在此提交快照，使后续 `Snapshot` / `LoadAsync()` 一致。
- 关闭自动偏好时不调用启动主题读取；此选项不是全局禁止配置 IO。预期 IO/权限/格式异常仍保留默认主题，非法主题色不覆盖现有颜色。
- 新增7项回归：自定义返回值与默认值不同、读取/模式/主题色/资源加载顺序及幂等、旧实现的两个默认接口成员、关闭自动偏好、三类读取错误、无效主题色。原有窗口布局测试改为通过接口验证不重读已加载快照。
- 最终 Windows x64 全量544/544，0失败/0跳过，构建0警告/0错误。真实Core NuGet独立缓存还原/运行DLL一致，新增 `--startup-theme <绝对结果目录>` 模式不修改进程或系统环境变量。
- Win11 实际按钮验证：首个窗口创建前应用Dark / `#FF00D9F5`，首次Loaded为Dark，宿主启动后仍为Dark，读取次数1。测试窗口使用原生主题背景，截图中深色背景/文字/原生青色开关正确；正常关闭后自建进程/任务为0。系统主题/DPI和普通Demo桌面入口未改动。
- 程序/PDB关联与源码校验：Core47、消费者40、单测62份；383个源码/打包输入与Windows及代码提交 `1a2b092` 一致。最终复核包含同步后的包说明，包内README校验通过。
- 本地候选Core包SHA256：`7ff30ddafe39b654768985d9b62c2eaf63b6c2c1e7933a84db006b8f6192c44e`。这是独立验收源的preview.82候选，尚非2.0.0正式包。
- 已复核证据：任务工作目录 `work/commercial-b2/evidence-verified-startup-dev5.zip`，SHA256 `5d7d56b561dad67b1ef7ea3bf9bf58c15f44d99fa430c1cb4a74bf6278577298`。最初测试窗口漏设主题背景的问题已在最终消费者修正；最终截图与证据采用修正后的窗口。

## 未完成门禁

1. 将新接口及其回归纳入最终同源x64/原生ARM64 CI（最低测试数至少544），再关闭B2.1。
2. 复核已转正的四组PublicAPI与2.0.0正式包，保持现有代码AGPL-3.0-only和字体OFL许可；包校验脚本须核对七个nupkg/五个snupkg、版本/仓库提交并生成SHA256清单。
3. 最终2.0.0真实NuGet/模板/长稳与Win11交互桌面汇总验收，输出七个nupkg、五个snupkg及SHA256清单。
4. 合入main、核验相同源码门禁与干净工作区，再逐条确认目标书五项停止条件。
