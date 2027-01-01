# windows.json 旁注 / Field notes

2027-01-01 · Codex / GPT-6 · 初始创建，待人工复核 / Initial record, pending human review

[来源、结果和命令 / Sources, results and commands](README.md)

- `templateSha256` 来自模板交接清单。`sourceSha256` 为生成工程 ZIP 的文件摘要。`catalogSha256`、`ciSha256`、`scriptSha256` 和 `launcherSourceSha256` 分别标识 Windows 输入表、CI 参考图归档、v2 脚本和启动器源码。
- `variants` 中每项对应一次独立生成。`generationSha256`、`stagesSha256` 覆盖各自命令记录的顺序摘要。`assets` 标识该次实际还原文件，`graph` 只含三个对照字段。`published` 仅列发布目录根下的 DFUI DLL，`publishedSha256` 覆盖完整清单。`files` 是逐文件比对的数量。
- `windowsSha256` 对应七个进程的 35 份原件归档。`window` 记录首屏、物理像素、UIA 元素数、进程、退出码及采样时刻的模块和网络计数。`loaded` 仅列应用与 DFUI 模块。`runtimeSha256` 是 XAML、CoreCLR 和 hostfxr 的模块名与文件摘要的组合值。公开记录不含凭据、窗口原文、原始截图或个人目录。
- 复合摘要使用键排序、无额外空白的 ASCII JSON。独立文件直接按原始字节计算 SHA-256。Windows 脚本的 `launchPerformed` 为假。启动证据另由窗口归档中的进程标记、实际加载记录、截图、UIA 和退出码提供。

The template hash comes from the source handoff. Other input hashes identify the source ZIP, Windows catalog, CI graph archive, v2 script and launcher source. The ordered command digests cover generation and Windows SDK stages separately. The assets hash covers the raw restore file. The graph hash covers the three dependency sections. The publication hash covers the complete file list, while the displayed list is limited to DFUI DLLs.

Each launch contributes a process marker, module sample, UIA record, screenshot and exit record. The publication step itself does not launch an application. The runtime digest covers file names and hashes for XAML, CoreCLR and hostfxr. Composite digests use sorted ASCII JSON with no added whitespace. File hashes use original bytes.

实验室根目录须保留两组原件。前者含生成日志、交接文件和 x64 参考图，后者含构建记录、发布目录、独立复核结果、启动器源码及首屏归档。

Supply both groups under the same private root. The first holds generation and CI records. The second holds the published apps and independent launch evidence.

- `templates745/generation/<variant>/records`, `templates745/handoff`, `templates745/ci745/windows-template-verification.zip`
- `win-templates-745/<variant>/records`, `win-templates-745/<variant>/pub`, `win-templates-745/<variant>-review.json`, `win-templates-745/TemplateLaunch745.cs`, `win-templates-745/sessions-7.tar`

SHA-256 · `39ee014556829ed2d6fe12dda3f009866230ffc20aee550f15d103561c3ba7df`
