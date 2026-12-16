# 四个自主通讯工程的实际 SDK 预览打包

本入口直接 `dotnet pack` 四个实际工程，验证 SDK 自行生成的 nuspec、nupkg 和 snupkg；不生成替代 nuspec、不重写打包结果、不用历史 DLL。它补上早期 metadata-only 容器未证明的工程打包环节。仅自主代码；不是厂商派生包、稳定 API 发布或完整 P1/P5 验收。

## 默认关闭，显式开启

四个 csproj 的默认 `IsPackable=false` 不变。仅显式 `DfuiCommunicationPreviewPack=true` 时，由共享预览属性为这四个项目临时启用；其他项目不导入它。根 DFUI 版本拟为 2.2.0（MIT 候选），七包/五符号包和 RequireShippedApi 门禁仍须执行，不能把通讯包混进原 feed。

构建与打包阶段拒绝：缺少显式开关；未给版本或使用正式版本；全局 Version/PackageVersion/PackageId 覆盖；没有匹配的 RepositoryCommit/SourceRevisionId；版本中的提交前缀不符；IncludeSource/EmbedAllSources/EmbedUntrackedSources 开启。允许的唯一版本格式为 `0.0.0-sdkpreview.g{commit12}.n{nonce8}`。这些格式检查不代替真实源码证据；**SDK 验证入口还会在创建输出之前拒绝 dirty 工作区**，保存实际 HEAD 和输入摘要，避免包内容来自工作区而 SourceLink 指向未对应的提交。手工 pack 仅有格式检查，不构成通过验证的交付产物。

推荐在仓库根目录用唯一输出目录执行：

```bash
python3 tools/Verify-CommunicationPackages.py --platform x64 --sdk-preview --load-seconds 5 --output artifacts/communication-sdk-example
python3 tools/Verify-CommunicationApi.py --platform x64 --output artifacts/communication-sdk-guards-example
```

ARM64 必须在原生 ARM64 环境运行包消费者。构建参数本身不是架构运行证据；最终由实际 Console 的 ProcessArchitecture 和程序集加载结果确认。入口只写本地/CI 验证产物，没有 NuGet push、release 或安装/替换虚拟机程序的动作。

可选 `--lifecycle-cycles 2..100` 从同次真实包执行[双Host重复创建/启停/销毁](LIFECYCLE_CYCLES.md)，CI各20轮；报告为逐轮实际资源与命令账目，不把循环短测算作长稳。

## 实际打包与消费证据

1. 新 `--artifacts-path` 严格构建测试和四库，显式独立版本与同一来源提交；公共 API 分析仍启用。预览开启时避免与根打包目标重复添加分析器，PrivateAssets=all 不变。
2. 用这次 fresh 产物实际执行全部 408 项合同，再对四个真实 csproj 分别 SDK pack `--no-build --no-restore`。只允许四个 nupkg 加四个匹配 snupkg。
3. 主包白名单为指定 DLL、SDK 元数据、MIT LICENSE、README 和图标。README/许可/图标逐字节比较仓库输入。符号包只允许指定便携 PDB 与 SDK 元数据。DLL/PDB 必须逐字节匹配同次严格构建；包/符号另记摘要。未把别的 DLL 或源码夹进包。
4. 验证两个清单的 ID/版本、net10.0、来源提交/公开仓库、预览声明与依赖集合。不改写 SDK 默认清单：**依赖是相同预览/中央 Hosting 版本的最低版本约束，不能声称它们是精确封闭区间**。当前消费者对四个 DFUI 包都显式 exact pin，隔离 feed 只有本次版本，再核对 cache/assets/运行 DLL 的哈希。正式分发前仍需审定长期依赖兼容策略。
5. SDK 默认 SourceLink 映射必须只指向公开仓库同一提交，且经检查的 UTF-8 映射负载确实存在于同次 PDB 字节中；记录映射。现在另以真正 MetadataReader 逐项检查 PDB 中的 tracked document SHA256 与 Git blob 一致；不能用正确 URL 代替正确源码校验值。3类 SDK 生成文件单列，不冒充 Git 已跟踪文件。自动负例修改预期 checksum，必须被拒绝。仍未把此项当第三方调试器完整交互测试。打包属性禁止源码嵌入，归档白名单拒绝源码文件；不扫描或引用私有伴生源。
6. 独立 Console 只用 PackageReference 和全新 NuGet 缓存，逐项验证四包 SHA512、发布/实际装载 DLL SHA256、来源版本和实际进程架构。运行冷注册、可选设备隔离、采集/写入不确定/重连不重放及真实 Stop；可选短负载的回执和资源 JSONL 也核对。继续保留原 metadata-only 模式以回归两条路径。

## 自动拒绝的实测

`Verify-CommunicationApi.py` 在隔离的自主源副本执行 11 案：正常构建，未登记/失效/缺失 API 清单，以及上述 7 类 SDK 预览误用。每个拒绝都需要实际非零退出和指定诊断，普通构建失败不能充数。

包证据测试另覆盖：稳定或错误来源版本、私有/无关 SourceLink、主包/符号包夹源码、DLL/PDB/依赖不符、PDB 缺少所检查的映射。它们是校验器负面单测，不能替代真正 SDK 打包与运行。

Windows CI 两个平台分别执行实际 SDK pack 和原生消费者，上传日志、包/符号、SourceLink、assets、deps/runtimeconfig、实际 DLL 与负载报告。旧批次没有的包或配置文件不靠后来生成的文件补证。

## 还没有完成

API 仍全部 Unshipped，生命周期语义/长期版本策略与正式包兼容门禁尚待收口；没有稳定通讯 NuGet 发布。8 小时观测继续使用原 `48799bf` 发布物，不被本次构建覆盖，也不自动代表本批新打包身份已跑 8 小时。WinUI 真实包交互/30 分钟心跳、反复创建/销毁完整报告、合法 HSL 授权 ≥26 小时及全部协议/SDK/分发与现场门禁保留。

### 跨平台换行符修正

远端3770cde Windows包读取发现 README 为CRLF，而 Git blob 为LF（规范文本相同）。进一步直接读取其PDB文档：CommunicationDeviceDefinition.cs 的checksum匹配CRLF工作副本，不匹配Git LF。因此旧CI的功能/打包通过不能补称SourceLink源码checksum已经对应提交。

新增定向`.gitattributes`，只固定自主通讯包输入、共同构建文件/配置和许可/README为LF，不改原框架API。SDK入口除拒绝dirty，还逐字节比较实际输入与提交，拒绝“Git status干净、但checkout换行符变化”的情况。PDB读取器正例已验证四个本地LF库；真实旧Windows CRLF符号被拒绝。最终修正后的Windows x64/原生ARM64仍需各自CI重新给出正例。
