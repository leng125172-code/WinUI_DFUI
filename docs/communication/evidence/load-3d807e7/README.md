# 第六轮复核原件 / Run six records

[验收报告](../../SOFTWARE_LOAD_3D807E7_20270102.md)使用 2027-01-01 UTC 采集的 Linux x64 模拟数据。只读复核在进程退出后执行。八小时原始输出保留在受控目录。公开的文件不含主机路径或凭据。

The [report](../../SOFTWARE_LOAD_3D807E7_20270102.md) covers the January 1 UTC Linux x64 simulation. All checks ran after process exit. Raw load files remain in controlled storage.

| 复核程序 / Tool | 回执 / Record | 退出码 / Exit |
|---|---|---:|
| [Review-CommunicationFrozenLoad](../../../../tools/Review-CommunicationFrozenLoad.py) | [完整复算 / Full review](../../SOFTWARE_LOAD_3D807E7_20270102.json) | 0 |
| [Verify-CommunicationLongLoad](../../../../tools/Verify-CommunicationLongLoad.py) | [原始验收 / Frozen audit](independent-audit.json.md) | 0 |
| [communication_load_independent_audit](../../../../tools/communication_load_independent_audit.py) | [独立复核 / Independent checks](independent.json.md) | 0 |
| [Analyze-CommunicationCommandHistory](../../../../tools/Analyze-CommunicationCommandHistory.py) | [逐台命令 / Commands](commands.json.md) | 0 |
| [Verify-CommunicationLoadLiveness](../../../../tools/Verify-CommunicationLoadLiveness.py) | [持续采集 / Sampling](liveness.json.md) | 0 |
| [Analyze-CommunicationLoadPhases](../../../../tools/Analyze-CommunicationLoadPhases.py) | [接收时序 / Timing](phases.json.md) | 0 |
| [Analyze-CommunicationLongLoadTrend](../../../../tools/Analyze-CommunicationLongLoadTrend.py) | [资源趋势 / Resource trend](trend.json.md) | 0 |

[第五轮时序](round5-phases.json.md)来自独立目录。查看 [SHA256SUMS](SHA256SUMS.md) 时按本目录解析路径。只有原包及其冻结验收结果可用于本次资格判定。相同源码的其他包也需记录各自的摘要。

[Run five](round5-phases.json.md) is an independent reference. Resolve the [checksum entries](SHA256SUMS.md) from this directory. The qualification applies only to the recorded package.

从仓库根目录核对归档，不启动负载。 / Check the archive from the repository root without starting a load.

```sh
python3 -BO tools/tests/test_communication_load_archived.py
```
