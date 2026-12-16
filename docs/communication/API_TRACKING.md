# 自主通讯 API 清单与发布前门禁

本批建立四个自主程序集的 API 变更检查，**不是 API 转正、生产包发布或 P1 整阶段完成**。原框架 main `823571c` / 2.1.0 的八份 PublicAPI 文件不变。厂商源码、SDK 与闭源适配器不在本清单中。

## 当前清单

| 程序集 | Unshipped 声明条数 | Shipped 声明条数 |
| --- | ---: | ---: |
| Communication.Abstractions | 182 | 0 |
| Communication | 780 | 0 |
| Communication.Simulator | 119 | 0 |
| Communication.TestKit | 133 | 0 |

共 1214 条包括成员、枚举值、生成的 record 成员和可空签名；不是 1214 个独立功能或类型。清单由实际 Roslyn PublicApiAnalyzers CodeFix 从源码生成，四份 Shipped 仅保留 `#nullable enable`，因为这些通讯程序集尚未正式发布。Unshipped 完整登记当前公开表面，不用空清单绕过正式发布门禁。

所有四个工程显式导入 `tools/CommunicationApi.targets`。即使 `IsPackable=false`，构建也加载固定中央版本的 PublicApiAnalyzers、要求两份清单存在，并把漏登/失效/重复声明及库异步检查纳入严格构建。分析器是 `PrivateAssets=all` 的构建依赖；不进入运行时程序集引用或消费者包依赖。不能把开发工具依赖误报成设备运行时依赖。

现有 Hub、Queue、Owner、IO/容量、Execution 配置类型保留为明确的低层独立使用入口；本批只读复核没有发现需隐藏的意外公开类型、外部可改的共享配置集合或伪装释放问题。这不代表未来适配工作不再需要复核。

## 构造函数的发布前修正

首次启用分析器后，四个类型触发 RS0027：较短构造重载带可选参数，而存在更长公开重载。修正范围仅为尚未发布的通讯草案：

- `CommunicationDeviceDefinition` 新增三参数委托构造，原四/五参数 CLR 构造签名保留，四参数不再标为 optional。
- `CommunicationCommandExecution`、`CommunicationCommandQueue`、`CommunicationSessionOwner` 保留原公开 CLR 构造签名，将可选默认值放在最长公开重载，继续支持原有位置参数/命名参数省略方式。
- 原默认值、委托目标和读写/停止行为不变；可选参数元数据有所调整，不宣称草案元数据逐字节不变。全量旧调用源码重新编译及真实包消费者必须继续通过。不对原框架 Shipped API 做此调整。

没有压掉 RS0027 或移除严格警告。首次失败日志保留，修正后 x64/ARM64 交叉构建 0 警告/0 错误，408 项原合同回归通过。

## 可复核的失败用例

```bash
python3 tools/Verify-CommunicationApi.py --platform x64 --output artifacts/communication-api-example
```

工具只复制自主源码到新的隔离目录，不改在用源码或八小时观测发布物。四个工程都检查清单/导入/私有分析器和不可打包状态；在 Abstractions 副本实际编译四种情况：正常清单成功、添加未登记公开类型触发 RS0016、添加不存在的已声明类型触发 RS0017、删除 Unshipped 文件触发明确缺失错误。失败是预期结果，必须同时有非零退出和指定诊断，不能把普通构建失败算门禁有效。`report.json` 保留各案退出码、来源提交和 dirty 状态；日志均保留。其余三库的清单由实际全量严格构建检查。

Windows x64 CI 保存这些门禁日志；两个架构的全量编译都检查实际 API 清单，原生 ARM64 的运行证据仍须来自其实际执行作业。`--platform ARM64` 本身只表示构建配置，不证明进程原生执行。

已有本地验证包工具的输入指纹现在也包含 API 清单、公共构建目标和分析器配置；消费者检查拒绝分析器泄漏。它继续使用隔离缓存/PackageReference/实际装载证明，未把 metadata-only 本地容器当生产包。

## 正式冻结前还需完成

`ICommunicationSessionLifetime` 仍明确为 Draft。它的 Open、RequestAbort、Stop、Stopped 和 IAsyncDisposable 是未来适配器必须实现的合同，不能仅移动清单就宣称语义稳定。正式包前逐项确定：回调/在途归属、借用资源寿命、超时和取消不等于释放、可选故障通知、写阶段/读回/不确定性、配置固定及重连世代。

已将当前实现与代表测试逐项对账，形成[生命周期语义候选](LIFETIME_CONTRACT.md)。故障通知 XML 明确允许 Ready 前完成、owner 可能在 Open 返回后才观察；仅澄清已有行为，未改变接口签名/运行路径。该记录不替代正式冻结、版本及完整 P1 验收。

接续复核已形成[P1独立底座综合记录](P1_BASELINE_REVIEW.md)：当前行为语义接受供后续适配，软件基线重新408项通过，同源x64/原生ARM64真实四包验证通过；P0顺序门禁仍保留。Draft/Unshipped继续表示未发布，不要求进入后续开发前批量转正。8h/授权26h/WinUI心跳属于P5，正式发布API/包兼容仍须在发行前收口，不将它们误记为独立底座一直无法复核的理由。

生产工程默认保持 `IsPackable=false`；现仅有[显式 SDK 预览开关](SDK_PREVIEW_BUILD.md)，允许独立的 `0.0.0-sdkpreview` 版本，要求干净提交并生成实际 SDK 包与符号。门禁副本测试扩为 11 案，额外验证误用打包/版本/身份/来源/嵌入开关。

冻结时仍须做有记录的合同复核、选择长期通讯版本及依赖兼容策略、完成正式包/API兼容门禁、实际 Console 消费和 x64/原生 ARM64 CI 与 P1 综合证据。之后才按真实发布范围将对应 API 转入 Shipped；不能篡改原框架 2.1.0 版本来假装通讯功能已经发布。P0 SDK/分发、P2 全协议、P4 桥接及最终 P5 门禁继续独立保留。
