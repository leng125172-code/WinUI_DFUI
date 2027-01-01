# 公开 CI 摘要 / Public CI receipt

[receipt.json](receipt.json) · SHA-256 `81002605be7253e8abed8bd270e26f17db6ab2eff210232da22020f546bb8e1c`

| 字段 / Field | 来源与用途 / Evidence and scope |
| --- | --- |
| `runs`、`archives` | 工作流序号、运行 ID、已下载的 17 个产物 ID、字节数与 ZIP 摘要。 / Run numbers, run IDs and the IDs, sizes and SHA-256 hashes of 17 downloaded archives. |
| `previewPrefix`、`token` | 直接拼接得到公开 NuGet 预览版本。后缀仅标识本次打包。 / Concatenate the prefix and suffix to obtain a public NuGet preview version. |
| `observed.consumers` | 每份 `nupkg`、`snupkg`、DLL 及 PDB 的 SHA-256。短测单位为秒，`cycles` 仅汇总该批 20 轮。 / Digests of every package and its assembly or symbols. Load durations use seconds. Each cycle summary covers its own 20 rounds. |
| `observed.api`、`tests` | 独立的 API 拒绝用例与 TRX 全部逐项结果。 / API rejection counts and totals verified from individual TRX results. |
| `observed.bridge` | 宿主包版本、桥接包字节及控制台回执。`core220ReportSha256` 取自运行报告。 / Bridge package bytes and console results. The 2.2.0 Core hash is reported by CI. |
| `observed.templates`、`windows` | 按令牌区分原生模块、交叉发布和实窗。模板包摘要来自报告。 / Separate native modules, cross-publishes and first windows by preview. Template package hashes come from reports. |
| `observed.arm64`、`x64Storage747` | 启动映像检查与存储专项。 / Native image checks and separate storage tests. |

[复核命令与范围](README.md)仅适用于这次已保留的公开产物。未收入日志、进程标识、路径、可执行文件和包原件。不得以新结果覆盖本次记录。

The [offline checks](README.md) apply only to these public artifacts. Logs, process identifiers, local paths, executables and package files are omitted. Preserve this record for its exact inputs.
