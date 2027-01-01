# SOFTWARE_LOAD_PHASES_20270101.json 旁注 / Diagnostic fields

2027-01-01 · Codex / GPT-6 · 初始创建，待人工复核 / Initial record, pending human review

[记录与复核命令](SOFTWARE_LOAD_PHASES_20270101.md)按进程列出版本和取样范围。三个输入的顺序固定。`initial` 和 `drain` 为启动、流量排空时的快照。相位为空表示不足 20 份整批样本。`postWarmup` 为空表示无预热后的可用样本。未把缺测补为零。

The [run notes](SOFTWARE_LOAD_PHASES_20270101.md) give the input order and versions. Phase statistics exclude partial batches. Null post-warmup statistics mean the run has no eligible rows. The diagnostic keeps the reported resource qualification and cannot issue a new one.

SHA-256 · `b9268eeeda3db05a98d37fce73372c2a63be6865f4126ef8a46aa052230fed90`
