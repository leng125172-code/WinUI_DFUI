# HSL 私有伴生仓库关联

状态：仓库隔离与本地双向关联已配置；当前私有固定提交为`69a16dc380d0835d5473aba2bf7589e07f00be2e`。私有仓库已包含相互隔离的Modbus TCP、UDP、RTU-over-TCP与ASCII-over-TCP寄存器适配能力，并以固定派生内核完成4项受控本机回环读写/帧证据、4项延迟响应正控制和80项阻塞读取生命周期用例；这仍不是可发布内核/生产包、真实设备、全平台生命周期、授权或分发验收。

## 范围

用户确认已购买完整源码与二次修改授权，同时明确禁止开源发布。以该说明作为当前研发授权依据，保留厂商授权机制；不记录截图中的公司信息、标识、授权码或其他凭据。派生二进制/SDK 的具体对外交付范围在发布前另按合同核对。

| 公开框架仓库 | 私有伴生仓库 |
| --- | --- |
| 自主编写的 BCL 合同、Generic Host 运行时、模拟器、vendor-independent DFUI bridge | HSL 源码及派生内核/适配器、厂商专用测试夹具、许可允许的 SDK 集成 |
| 公开 CI 不读取私有配置/凭据，不下载或上传厂商库 | 私有集成 CI 按固定框架版本消费公开部分；厂商相关构建/测试/产物仅在私有范围 |
| 公开框架的默认 NuGet/release 不混入厂商实现；派生二进制如发布，由私有构建按专门门禁交付，任何公开产物不得含闭源源码或凭据 | 私有包/产物的部署分发遵守购买合同及第三方许可，不自动公开发布 |

原计划中的 HslKernel / Drivers.Hsl 等厂商相关项目归属私有仓库，不能建立在公开 src 下参与默认打包。协议完整保全要求不变，不能因分库静默丢掉协议。公开和私有部分各自合入其 main，不能把“全部合入 main”解释成上传厂商代码到公开 main。

## 关联方式

采用两个独立 Git 仓库和**忽略的本地配置**，不创建默认递归拉取私有源码的公开子模块。

- 公开 checkout 的 `.private/workspace.json` 记录独立私有 checkout 路径/远端/固定提交，整个 `.private/` 被忽略；本地 Git 配置 `dfui.communicationPrivatePath` / `dfui.communicationPrivateCommit` 同步固定。
- 私有 checkout 的 `framework.local.json` 和本地 `dfui.publicFrameworkPath` 指回公开 checkout；本机路径文件被私有仓库忽略。
- 私有仓库跟踪 `FRAMEWORK_REF.json` 的公开版本基线、`SOURCE_LOCK.json` 的固定上游摘要与许可范围，不跟踪本机许可码和私钥。
- 本机私有远端的具体 URL 在 Git origin 和忽略的 workspace 中可查；本公开文件不硬编码该私有远端或机器路径。普通公开克隆和 CI 不要求私有账号权限。

## 实际校验

```text
python tools/Verify-CommunicationBoundary.py
python tools/Verify-CommunicationWorkspace.py
```

第一条可在公开 CI 运行：检查 Git index 的 staged 字节和可提交工作区，拒绝已知厂商源码摘要、HSL C# 依赖、私有路径和命名厂商归档。它不是完整凭据扫描或版权检测器；代码审阅和产物来源核对仍必需。

第二条仅用于有授权的本地集成环境：核对两个独立 checkout、相互 Git 配置、远端身份、忽略规则和固定提交。GitHub Private 可见性另通过服务端 receipt 确认，不能仅凭本地仓库名称判断。

公开 workflow 持续执行边界检查；公开仓库不读取私有checkout。私有仓库已确认保持Private，并在独立Windows x64/原生ARM64工作流中运行受控边界与固定真实SDK探针；上传策略只允许报告、日志和许可证文本，不上传厂商源码、派生源码、DLL或包。v6 managed操作门CI48216519185已核验精确Git输入和双架构45案例；首个私有适配批次及帧模式扩展另有27项受控合同案例、闭合构建输入与默认不复制厂商二进制的门禁。两者均不构成完整HSL运行、Modbus报文、授权、在途排空或发布验收。

后续更新私有提交需要显式更新本地 pin 并重新校验；DMS 更新不能自动替换私有开发树或运行库。已有公开 Shipped API 不因分库更改。公开框架的 AGPL 与闭源厂商实现的组合交付边界仍需记录，不能以“放私有库”替代所有分发义务。

用户新增的派生二进制 NuGet 规则见 [发布门禁](HSL_NUGET_RELEASE_REQUIREMENTS.md)：必须列实际修改、指向 HSL、保留原加密授权、声明授权通过 HSL 获取；私有仓库已保存包装 README 模板和发布策略，尚未发布。
