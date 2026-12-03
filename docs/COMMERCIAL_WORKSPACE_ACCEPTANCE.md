# A2.5 工作区验收进度

## 已验证的基础层

本批实现 `IndustrialWorkspaceDocument`、`IndustrialWorkspaceModel`、布局 DTO 与 `IndustrialWorkspaceLayoutStore`，为后续原生双 TabView 模板控件提供稳定状态契约。未重复实现已有标签导航；尚不构成 `IndustrialWorkspaceTabs` 交付，阶段 A/B 与 2.0.0 GA 未完成。

- 稳定文档 ID、有限数量、重复打开激活原内容、永久/固定关闭保护。
- 独立栏位选择、最终索引重排、跨栏一次变更、保留内容身份、明确合并与空栏策略。
- 只含布局信息的版本化快照；未知文档跳过、缺失选择回退，损坏/重复/未知格式不修改当前状态。
- 原子配置 section、后台调用自定义存储、合并突发保存、失败可重试、写入中更新保留、取消等待不丢数据、最近成功布局读回。
- 关闭等待加载与刷新，默认 5 秒期限；取消回调异步执行并观察异常，迟到加载及 mutation 检查操作令牌。未知/缺失/重复版本标记与新版本并发写入保留原配置。

契约和调用顺序见 [`HMI_WORKSPACE.md`](HMI_WORKSPACE.md)。

## Win11 x64 结果

最终基础层源码快照 `foundation-dev3`：

- 完整解决方案与 PublicAPI：**0 警告、0 错误**，未关闭 API 分析器。
- HostingTests：**520/520，0 失败、0 跳过**；其中新增工作区测试 **47/47**。
- 来宾解压源码、测试与构建配置 **327 份 SHA256** 与快照和当前工作区一致。
- 自有构建/测试进程已退出，无残留。没有启动或替换普通桌面 Demo。
- 证据包 SHA256：`91b3ef22b21e9c51ff2a1c2d9f0762cb363c295b0370abf9200c39f5a445306c`。

证据与可复跑核验脚本在任务工作区 `work/commercial-a-workspace/`：`foundation-dev3-evidence.zip`、源码快照及 manifest、`verify-foundation.py`。脚本实际输出 PASS，核对最终 TRX、源码及零警告构建。早期 `foundation-dev1` 的旧布局读回失败已修正；该失败记录没有计入最终通过结果。

## 尚待完成的门禁

`IndustrialWorkspaceTabs` 模板视图、固定/移动/关闭交互与 Demo 尚未接入；真实 NuGet 消费者、GitHub x64/原生 ARM64 CI、Win11 x64 交互、重启恢复、卸载/模板生命周期、浅深/高对比度/DPI 验收均待后续执行。此基础层提交使用 `[skip ci]`，在完整工作区候选完成后运行整批双架构 CI。

版本保持未发布 `2.0.0-preview.82`，61 条新基础层 API 为 Unshipped，AGPL-3.0-only 不变。桌面入口仍为已验收的步骤条体验版 `2.0.0-preview.82-14ab817-desktop`。
