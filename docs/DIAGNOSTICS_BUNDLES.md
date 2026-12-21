# 故障诊断 ZIP（A1.4）

`WinUI.DFUI.Diagnostics` 提供后台 `IDfuiDiagnosticsBundleService`。它依赖 Core，
不依赖普通 SQLite 包；SQLite 和 SQLCipher 通过 Core 的轻量
`IDfuiDiagnosticsSource` 合同贡献摘要，保持提供程序可替换。

```csharp
builder.Services.AddDfuiDiagnosticsBundles();
// 可选：复用现有存储，自动注册 sqlite 摘要来源。
builder.AddDfuiSqlite();
builder.Services.AddDfuiSqliteAudit();

using var host = builder.Build();
await host.StartAsync(token);
try
{
    var exporter = host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>();
    var result = await exporter.ExportAsync(absoluteZipPath, cancellationToken: token);
}
finally { await host.StopAsync(CancellationToken.None); }
```

已有桌面宿主应复用其服务，不必重建 Host。

桌面端通过同窗口 `IDfuiDialogWindow.PickAsync` 选择 `SaveFilePath`，再用
`RunBusyAsync` 展示可取消遮罩。该选择方式仅返回路径，不先创建或清空文件。
原有 `SaveFile` 模式保留原先的 `StorageFile` 行为。确认替换后，显式传入
`overwrite: true`；没有这个参数时已有目标不会被覆盖。

`DfuiDiagnosticsContext` 的窗口缩放和系统高对比度值需在 UI 线程捕获，之后
将标量传给导出服务。文件读取、SQLite 摘要、JSON 编码和 ZIP 压缩在后台执行。
取消在发布前生效，唯一临时文件会清理；成功关闭和刷新 ZIP 后原子发布。
发布完成是提交点，随后到达的取消不会撤回成品。外部文件系统阻止清理时，
保留原始异常并向宿主日志记录清理失败。

## 内容与默认隐私策略

| 条目 | 内容 |
| --- | --- |
| `environment.json` | 采集时间、应用/Core/运行时版本、OS/进程架构和可选窗口缩放/高对比度 |
| `configuration.json` | 框架主题、合法主题色、侧栏状态和业务配置数量；不导出账号或任意扩展值 |
| `logs/NNNN.jsonl` | 近期日志的时间、级别、事件号、包内类别别名及是否有异常 |
| `sources/sqlite.json` | 数据库大小、行数、写入指标和审计完整性摘要；不含数据库路径或原始记录 |
| `manifest.json` | 版本、各条目 SHA256、采集状态和提示代码 |

默认不复制原始日志文件或其中的自由文本。业务确需消息或异常内容时，配置
`DfuiDiagnosticsBundleOptions.LogTextRedactor`，由业务提供线程安全的脱敏函数；
函数不得捕获窗口或返回秘密。未配置、抛错或返回超限结果时，不会回退为原文。
类别别名仅在单个 ZIP 内关联，不使用可离线猜测的稳定类别摘要。

默认最多 7 个日志文件、单文件 2 MiB、日志总计 8 MiB、10,000 条日志。
额度优先保留最近的有效记录；被截断、格式不完整、轮转删除或不可读的记录
会通过清单提示。每个扩展摘要上限 1 MiB，最多 32 个唯一安全来源名。

来源必须线程安全、配合取消，并只返回经过审核的非敏感字段。对象中的可选
`status` 字段支持 `collected`、`disabled`、`not_started`、`partial`、`unavailable`；
后三种同步进入清单提示。来源失败不会把异常原文写入包。

SQLite 未启动时只报告 `not_started`，不为导出创建数据库。审计读取失败时
保留已取得的统计并标记部分可用；关闭哈希链和验证失败是不同状态。
统计与审计为独立实时查询，不冒充同一个事务快照。服务不导出数据库、WAL、
连接字符串、审计正文、环境变量或当前账号。

设置页已有保存入口。单元测试见 `DiagnosticsBundleTests.cs`，真实 NuGet
消费者见 `App.DiagnosticsChecks.cs`；完整阶段 A 的高对比度、多 DPI 和最终门禁
仍按商业能力目标书统一验收。
