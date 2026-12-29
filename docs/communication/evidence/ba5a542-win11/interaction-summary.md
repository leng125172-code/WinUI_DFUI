# 实窗交互旁注 / Interaction summary notes

[interaction-summary.json](interaction-summary.json) 是派生记录。应用清单、构建报告、模块检查和外部归档按 SHA-256 关联。逐个比对源文件与 Git 对象、包归档与 CI 产物、依赖图与包内容摘要、已加载模块与发布文件清单。数据库按只读方式核对完整性和操作顺序。归档包、截图、数据库、终端配置及原始自动化树均未附入。

This summary binds application inventories, CI reports, process checks and external archives by SHA-256. Source files were compared with Git objects, package archives with CI outputs, dependency graphs with content hashes and loaded modules with published file lists. Database checks used immutable read-only access. Original archives, images, databases, settings and automation trees stay in the test environment.

- `applications` 保留各消费程序的实际提交和 DLL 摘要。时间为归档文件修改时间。 / The consumer revisions and DLL digests are recorded separately. Manifest times come from archive entries.
- `audit` 只列总数、通讯动作及锁定时刻，精度到秒。 / Audit counts, communication events and lock times are shown at second resolution.
- `settings` 只确认已记录的系统值。`stationPage` 为缓存页检查，`navigation` 为通讯页移出后的回收检查。 / Restoration covers recorded system values only. Cached station-page checks differ from collection of the detached communication page.
- `narrowTrend` 来自原图逐张复核。`smokeFailures` 与 `subsequentSmoke` 分属两个消费程序构建，依据发布清单和原归档时序区分。 / Narrow-window clipping was reviewed visually. Smoke outcomes are separated using manifest revisions and archive chronology. No per-process module proof is available for the smoke runs.
