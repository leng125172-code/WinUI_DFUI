> 本文记录历史 2.0.0/2.1.0 交付；当前 `main` 自主源码已采用 MIT，拟议的 2.2.0 新包尚未正式发布，见[许可沿革](LICENSE_HISTORY.md)。历史包与源码提交保持原 AGPL 标识。

# 打包与 2.0 升级

## 公开框架的 GitHub Release 发布流程

[Windows 工作流](../.github/workflows/windows.yml) 在发布正式 GitHub Release 时自动推送公开框架包。直接推送分支、创建标签、预发布和手动验收均不会上传。标签必须是 `v` 加 [DfuiPackageVersion](../Directory.Build.props) 的正式版本号，且对应提交已进入 main。

1. 在 nuget.org 账号下配置 [Trusted Publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing)。仓库所有者填 `leng125172-code`，仓库填 `WinUI_DFUI`，工作流文件填 `windows.yml`，环境填 `nuget-public`。GitHub Actions 的 `NUGET_USER` 保存 NuGet 个人资料用户名。
2. 发布前将本版公开 API 转入 Shipped。手动运行 Windows 工作流，勾选 `verify_native_arm64` 和 `verify_shipped_api`。检查结果后再发布对应版本的正式 Release。
3. Release 会重新验证 API、x64 与原生 ARM64。发布作业只下载同一次运行的 `windows-x64-nuget`，核对提交、版本、七个包和五个符号包的 SHA-256，再通过 GitHub OIDC 获取短期推送凭据。包清单不包含通讯预览包或私有内核。

若上传中断，先核对 nuget.org 上已存在的包 ID、版本和内容，再补发缺少的文件。已发布的版本不能覆盖。不要在开发机、工作流文件或仓库中保存长期推送密钥。

## 2.0.0 发布合同

2.0.0已完成阶段A、B并合入main。最终验收源 `12efcee`，CI #269两架构各544项、真实包和Win11系统桌面通过；普通Demo桌面入口已更新，旧版保留。见 [最终报告](GA_2_0_0_ACCEPTANCE.md) 与 [七个nupkg/五个snupkg校验清单](RELEASE_2_0_0_SHA256SUMS.txt)。交付文件位于仓库本地 `artifacts/releases/2.0.0/`，整包为 `artifacts/releases/WinUI.DFUI.2.0.0.zip`。

版本统一为 `2.0.0`；Core、Controls、Storage.Sqlite、Diagnostics 的现有公开合同已迁入 `PublicAPI.Shipped.txt`，Unshipped 仅保留 nullable 头。字体与模板不产生 CLR API 基线；SQLCipher 与普通 SQLite 共用已转正的合同。代码保持 `AGPL-3.0-only`，Noto 字体保持 SIL OFL 1.1；未修改仓库 LICENSE。

Controls 使用稳定版 Toolkit SettingsControls `8.2.251219`。该版本声明旧的 WindowsAppSDK 包 ID，Controls 显式将它固定到与 Core 分包一致的 `2.7.0`，避免混用旧运行库。Core 的独立依赖保持不变。构建和打包将警告视为错误，不屏蔽正式包依赖预览版的 NU5104。

交付七个 nupkg（Core、Controls、Storage.Sqlite、Storage.Sqlite.SqlCipher、Diagnostics、Fonts.NotoSansSC、Templates）和五个代码 snupkg。CI 校验版本、许可、仓库提交与符号包组成，并生成文件名排序的 `SHA256SUMS.txt` 和 `package-verification.json`。正式验收与 main 合并状态见 [阶段 B 验收记录](COMMERCIAL_STAGE_B_ACCEPTANCE.md)，打包不等同于已上传公共 NuGet 源。

自定义配置存储可以实现 `IDfuiConfigStore.ReadStartupSnapshot()`，在窗口创建前提交启动快照；旧实现默认读取 Snapshot。详情见 [Core 接入说明](../src/WinUI.DFUI.Core/PACKAGE.md#自定义配置存储的启动主题)。

## 构建与包元数据

所有包共用 [Directory.Build.props](../Directory.Build.props) 中的 `DfuiPackageVersion`。Windows CI 在 Release 构建中检查公开 API，运行 MSTest，并生成 NuGet 包、代码符号包和 TRX 测试报告。Noto Sans SC 包随附字体及 OFL 授权文件。CI 另外构建可选的 SQLCipher 包及其符号包，启动独立的 NuGet 消费程序，并验证驱动冲突检查。

托管库以 AnyCPU 打包。应用用 `win-x64` 或 `win-arm64` 运行时标识选取原生 WinUI 与 SQLite 依赖。CI 用同一组包交叉发布 ARM64 Demo 和 SQLCipher 消费程序，将程序集架构不匹配作为构建错误。

框架按 `Microsoft.Windows.SDK.NET.Ref` 10.0.26100.57 编译。这是 .NET SDK 10.0.404 使用的 Windows SDK 投影版本。维持该编译基线可以让使用已验证 SDK 的应用引用较新托管 CI 生成的包。

在 GitHub Actions 手动运行 Windows 工作流并勾选 `verify_native_arm64` 后，`windows-11-arm` runner 会执行同次构建交叉发布的宿主测试和 SQLCipher 消费程序。脚本核对可执行文件与 SQLite 驱动的 PE 架构，并由 SQLCipher 进程报告操作系统及进程架构。运行结果保存在 `windows-arm64-runtime-results`，包括 TRX、日志和二进制哈希。原生运行还包括通知/存储真实包与长稳测试。当前缺少原生 ARM64 物理桌面时，以原生 CI、真实包和 PE/哈希复核作为最高验证范围；不将交叉编译冒充桌面验收。阶段 A/B1 的 Win11 x64 交互专项已完成；最终2.0.0同源回执以阶段B验收记录为准。

```powershell
dotnet build WinUI.DFUI.slnx -c Release -p:Platform=x64
dotnet test --project tests/WinUI.DFUI.HostingTests/WinUI.DFUI.HostingTests.csproj -c Release --no-build -p:Platform=x64 --report-trx --results-directory artifacts/test-results
dotnet pack WinUI.DFUI.slnx -c Release --no-build -p:Platform=x64 -o artifacts/nuget
dotnet pack src/WinUI.DFUI.Storage.Sqlite/WinUI.DFUI.Storage.Sqlite.csproj -c Release -p:Platform=x64 -p:DfuiSqlCipher=true --artifacts-path artifacts/sqlcipher-build -o artifacts/nuget
```

在 Windows 11 测试机的管理员 Windows PowerShell 中，可以用当前构建的 NuGet 包验证真实 MSIX 存储路径。将 Windows SDK 的 x64 `MakeAppx.exe` 放入 `PATH`，或用 `-MakeAppx` 传入可执行文件路径。

```powershell
.\tools\Verify-Msix.ps1 -Feed .\artifacts\nuget -OutputPath .\artifacts\msix-storage.json
```

脚本临时安装带有唯一身份的测试包，验证默认 `LocalFolder` 和显式 `DataDirectory` 两种设置。第二次启动会读取第一次写入的偏好、缓存、审计记录和文件日志。报告写入指定位置后，脚本移除测试包。

代码包使用 portable PDB 和确定性编译。发布构建使用已提交且配置远端的 Git 检出，由 .NET SDK 生成 Source Link 映射，并将仓库信息写入 NuGet 清单。构建环境可使用 `ContinuousIntegrationBuild=true` 启用 CI 路径规范化。上述历史 2.0.0/2.1.0 代码包的许可证表达式为 `AGPL-3.0-only`；当前源码的新包候选为 MIT。Noto Sans SC 包通过其 NuGet 清单指向包内的 SIL Open Font License 1.1 文件。[当前框架许可证全文](../LICENSE)

手动正式版门禁同时勾选 `verify_native_arm64` 与 `verify_shipped_api`。常规开发 CI 允许新 API 暂存 Unshipped；仅显式发布门禁要求 Unshipped 为空。

`PublicAPI.Shipped.txt` 保存已确定的公开合同。修改公开签名前先评估消费方与 XAML 兼容性，新增签名写入对应项目的 `PublicAPI.Unshipped.txt`，发布时移入 `Shipped`。编译会检查缺少的签名、无对应实现的签名以及基线的格式错误。

## 1.x 和早期 2.0 预览升级

| 原用法 | 新用法 |
| --- | --- |
| 引用 `WinUI.DFUI` 单包 | 总是使用 Core。按需要追加 Controls、Storage.Sqlite、Fonts.NotoSansSC 或 Diagnostics。使用控件时调用 `builder.Services.AddDfuiControls()` |
| `using WinUI.DFUI.Hosting` 获取鉴权类型 | 为凭据、会话、角色、命名权限和策略添加 `using WinUI.DFUI.Security`。托管、调度和导航仍使用 `WinUI.DFUI.Hosting` |
| `host.GetRequiredUiService<T>()` 与 `host.GetUiService<T>()` | 使用 `host.Services.GetRequiredService<T>()` 与 `host.Services.GetService<T>()`，并导入 `Microsoft.Extensions.DependencyInjection` |
| 用应用名推导数据目录 | 用 `Dfui:AppId` 保存稳定的 ASCII 标识，用 `Dfui:DisplayName` 提供显示名。已有数据可先把 `DfuiStorage:DataDirectory` 设为原路径 |
| 修改 `IDfuiConfigStore.Current` | 用 `Snapshot` 读已提交状态，用 `UpdateAsync` 修改。业务配置通过 `AddDfuiWritableOptions<T>()` 叠加本地设置 |
| 使用内置 SQLite、审计或遥测 | 显式安装并注册 `AddDfuiSqlite()`，按需注册审计和遥测。查询和写入通过对应模块服务 |
| 选用加密存储 | 引用 `WinUI.DFUI.Storage.Sqlite.SqlCipher`，注册 `AddDfuiSqliteEncryption()`，并按 SQLite 包文档迁移已有明文数据库。加密审计恢复文件由创建文件的 Windows 用户重放 |
| 在生产存储上运行压测 | 调用 Diagnostics 的 `DfuiSqliteBenchmark.RunAsync()`，在隔离的临时 SQLite 库中压测 |
| 手动刷新设置控件颜色或在主窗管理全部页面 | 使用 Toolkit 设置样式和 DFUI 模板。用 `AddDfuiPage<TPage,TViewModel>()` 注册页面，通过每个 Frame 的导航服务切换 |

配置迁移按 `IDfuiConfigMigration.FromVersion` 逐版本执行。每一步在 `Apply(JsonObject)` 中修改 JSON 文档，交由存储服务提交。SQLite 迁移用唯一的版本号，核心模块占用版本 `1`。在 `ApplyAsync` 中为每条命令使用迁移传入的连接和事务，框架会将迁移与版本记录一起提交。升级现有数据库前准备对应版本的备份。

JSON 偏好中的 `schemaVersion` 只能出现一次，字段名匹配忽略大小写。遇到重复版本字段或迁移结果无法绑定到设置类型时，读取会报告 `InvalidDataException`，错误文件可保留用于修正和重试。主配置的原始 JSON 无法解析时，仍可从有效备份恢复。

关闭 `DfuiStorage:RememberLastSignedInAccount` 时，加载会先检查需要保留的备份版本，并清理主配置和备份中的账号字段。迁移即使删除了账号字段，也会检查磁盘上的原始记录，避免把旧账号随主文件轮换进备份。备份版本有冲突时，先修正或恢复一份受支持的备份，再重试加载。

`AdditionalProperties` 用于保留主配置中的额外顶层字段。通过 `UpdateAsync` 写入时，框架会拒绝与已定义偏好重名的扩展键，匹配忽略大小写。应用自己的选项可以通过 `SetSectionAsync` 或 `IDfuiWritableOptions<T>` 写入自定义节。

主窗口启动后的 `DfuiHostLifecycle.DisposeAsync()` 会走完整关闭流程，与 `CloseAsync()` 共享关闭任务。窗口模块的 `Detach` 在 UI 线程上执行，早于依赖容器释放。尚未启动窗口的实例仍可直接处置宿主资源。

通过 `CloseAsync()` 关闭时，DFUI 会保留异常监控到主窗口关闭调用结束。启用滚动文件日志时，容器处置和最终关窗阶段的托管异常仍可同步写入应用数据目录的 `logs/`，沿用 `DfuiLogging` 的开关、级别和保留设置。

从 1.x 升级时，可以用 `DfuiStorage:DataDirectory` 指向已有数据目录。新版会读取旧偏好、缓存和日志，并沿用旧表的行号分配规则与应用自定义视图。新建日志表使用 `INTEGER PRIMARY KEY`。配置的保留周期也适用于已有遥测。启用审计哈希链时，已有审计记录会使用原行号补建哈希链。

有关最小接入、线程约定和配置项，见 [Core](../src/WinUI.DFUI.Core/PACKAGE.md)、[Controls](../src/WinUI.DFUI.Controls/PACKAGE.md) 和 [SQLite](../src/WinUI.DFUI.Storage.Sqlite/PACKAGE.md) 的包文档。
