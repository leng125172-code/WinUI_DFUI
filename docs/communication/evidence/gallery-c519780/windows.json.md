# windows.json 旁注 / Field notes

2027-01-01 · Codex / GPT-6 · 初始创建，待人工复核 / Initial record, pending human review

[复核步骤和结果 / Results and verification](README.md)

- `ciRun`、`version` 指通讯包的构建批次和版本。`runs[].revision` 是该次 Gallery 的应用源码提交。`archiveSha256` 对应退出后封存的原始 TAR 文件。六个进程单独计数。
- `build` 记录源码 ZIP、发布清单、还原图、包核对清单、进程所用 EXE 和 DLL 的 SHA-256。`librariesSha256` 覆盖八个框架 DLL 名及其摘要。
- `pairs` 是同一进程、同一窗口的完整 UIA 树与同尺寸 PNG 数量。检查 PNG 分块校验和并去除重复采集名。`omitted` 列出排除原因。`switching` 是模拟说明和运行状态语言不同的帧数。`queries`、`openOnEmpty` 统计帧数，不能当作操作次数。只有搜索框存在且未报告输入值时才记为空。
- `frames` 按 `columns` 排列，只列基线和最后一次逐帧数据。快照编号从十六进制转成十进制。宽度为窗口物理像素。`missing` 表示读数控件未出现在 UIA 中，其后八项为 `null`。`clientReadings` 单独记客户区宽度和可读计数。空数组表示没有该组记录。
- `framesSha256` 按每个进程的有效帧计算。复合摘要将对象键按序排列，使用 ASCII JSON，去掉分隔符后的空格和文件尾换行。原件摘要直接读取字节。

The package run and preview version identify the communication packages. Each application revision and exit archive has a separate identity. The build records cover the source ZIP, publication manifest, assets file, package verification file, loaded app and a digest of eight library identities.

Pairs require a complete UIA tree and a PNG with matching dimensions and valid chunk checksums. Counts describe frames, including transitions with mixed language labels. The baseline and final rows follow `columns`. Snapshot IDs are decimal, widths are physical pixels and missing UIA values remain null. Independent client readings pair the client width with the counter. Empty arrays mean no rows are attached. Structured digests use sorted ASCII JSON without extra whitespace. File hashes use the original bytes.

实验室目录由五版发布输入和六份退出归档组成。根目录及 `g745a` 到 `g745d` 各含 `manifest.json`、`source.zip`、`batch01/Gallery`。每次进程归档为根目录的 `evidence-<pid>-exit.tar`。验证工具只读归档，不释放到工作区。

The private archive root and its four revision subdirectories each supply the manifest, source ZIP and Gallery publication records. Place the six original exit TARs at that root. The verifier reads them in memory.

SHA-256 · `283f36b1e90f735cc3320b42cf33eeb356ad3676ead12c49f2417fa2870c8cb2`
