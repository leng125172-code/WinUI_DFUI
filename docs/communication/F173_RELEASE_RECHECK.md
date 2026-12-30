# 框架包与通讯模板复核 / Framework packages and communication templates

2026-12-30 · Linux x64 · SDK 10.0.402 · PowerShell 7.6.11

[原始对照](F173_PUBLIC_API.md)及[摘要索引](F173_API_EVIDENCE.json)固定在 `f173b38376d59d7d25b49aedd66f5528ade26ece`。本文记录后续校验脚本和新模板的离线检查。旧包、旧日志和 API 名单未改动。

The [original comparison](F173_PUBLIC_API.md) and [index](F173_API_EVIDENCE.json) describe the pinned commit. The following checks use updated tools and a separately generated template package. Earlier archives, logs and API lists remain unchanged.

## 调试符号 / Symbols

- #736 和 #737 各取一份独立副本。每组 7 个框架包、5 个符号包通过普通发行检查。逐个用另一批次的同名符号包替换，两个方向共 10 次都因 Portable CodeView 身份不符被拒绝。失败后没有遗留成功清单。
- 复核两种 SQLite 包的同名程序集，各自匹配本包符号，互换均被拒绝。额外启用 `-RequireShippedApi` 后，脚本在 Core 停止。未将待审核 API 改作已发布接口。
- 新检查逐项比对目标路径和可移植 CodeView 的标识、时间戳及 Age，内嵌符号存在时也核对其标识。相同标识不能证明整个文件逐字节一致，继续核对包摘要。

Each copy of #736 and #737 passed the ordinary seven-package, five-symbol check. All ten one-at-a-time cross-build substitutions failed on portable CodeView identity and left no stale success report. Swapping symbols between the two SQLite variants failed in both directions. With `-RequireShippedApi`, the script stopped at Core. There was no API promotion.

The check matches the assembly path, GUID, stamp and age for portable CodeView records and compares any embedded portable identity. It retains whole-package digests because matching debug identifiers alone cannot establish byte equality.

## 两套生成工程 / Both generated projects

本轮模板 SHA-256 为 `096a3eb8138b82c27d7d47ffdd5e559b95a07f0e7791cf5f44f64d49465eabe5`。框架包来自历史运行 47844951267 和 #736。桥接与通讯运行时为 #736 的 `0.0.0-sdkpreview.gf173b38376d5.n63275b47`。两个模板均选 SQLite，六个独立目录各用空缓存和离线包源。

The template package above was installed in a private hive. Both templates used SQLite. Each restore used an empty cache and the original archives from runs 47844951267 and #736. The communication preview came from #736.

| 工程 / Project | Core | 通讯 / Communication | 每次核对包数 / Packages per restore | 结果 / Result |
| --- | --- | --- | ---: | --- |
| dfui-app、dfui-workbench | 2.1.0 | 关闭 / Off | 60 | 还原成功 / Restored |
| dfui-app、dfui-workbench | 2.2.0 | 启用 / On | 63 | 还原成功 / Restored |
| dfui-app、dfui-workbench | 2.1.0 | 启用 / On | 63 | 各自仅报 NU1605 / NU1605 only |

两次混版还原均保留了 NuGet 的降级诊断，日志同时显示 `DFUI Core [2.1.0]` 和 `--dfui-version`。版本针对所选桥接包。本地 PowerShell 预检从真实包清单读到 `[2.2.0]`，传入 2.1.0 时报告 `DFUI1002`。传入相符版本时到达模板引擎调用点，此项预检特意指定了不存在的启动程序，未执行 Windows 构建。

Both incompatible restores reported the actual Core pin, the option to change and NuGet's downgrade diagnostic. In a separate preflight the script read `[2.2.0]` from the selected bridge and rejected 2.1.0 with `DFUI1002`. The matching case reached a deliberately absent executable. This preflight did not run a Windows build.

首次回归发现模板引擎删除了含 MSBuild 条件的提示，两个新用例失败。改用集合表达式读取生成项目的 Core 引用后，24 项模板测试通过。六项实际还原记录的 SHA-256 为 `1d0cd50ace9b44acaebc50c9c841be75d5eda529a50a097844541fe2879f25c7`。

The first test run exposed a message removed by the template engine in both projects. Reading the Core reference through the item collection fixed the issue. All 24 template tests passed. The digest above identifies the separate six-case restore record.
