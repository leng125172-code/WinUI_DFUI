#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Analyze-CommunicationLoadPhases.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-01
# 修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
# 功能说明 / Description : 对比模拟负载中各台设备的轮询时刻与线程池计数。
#                          Compare device polling phases and thread pool counters under simulated load.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-01
# 核心职责 / Core Duty   : 从未消费的 FIFO 取最近一批接收时间，分次计算最短覆盖弧和 5 ms 内的设备峰值。
#                          Use unread FIFO timestamps to measure the shortest arc and peak devices in 5 ms per run.
# 关键约束 / Constraints : 只读原始记录。相位和线程的统计关系不能证明因果或代替长稳及现场验收。
#                          Read raw records only. The statistics establish neither causality nor stability or field acceptance.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""比较已停止的软件负载，每个目录单独统计。 / Compare stopped software loads without pooling their samples.

python -B tools/Analyze-CommunicationLoadPhases.py baseline/load candidate/load

每台模拟设备每批 100 点共用接收时间。无人读取的 FIFO 只留最后 50 点，整批入队后最早时间即该批时间。
同一采样的 20 个时间对 100 ms 取余。扣除环上最大间隙得到最短覆盖弧。5 ms 滑窗包含两端。
线程池速率为相邻两行完成工作项的增量除以实测秒差。独立快照不能归因到具体线程或调用。

All 100 points in a simulator batch share a timestamp. After a full batch, the unread FIFO retains its last 50.
Reduce the 20 timestamps modulo 100 ms. Subtract the largest circular gap to find the shortest covering arc.
Include both endpoints in a 5 ms window. Divide adjacent completed-work deltas by elapsed seconds.
Independent snapshots cannot attribute work to individual threads or calls.

运行段不含首行和停流采样。预热后从第 3600 秒起算，包含停流采样。缺批仅跳过该行的相位指标。
Active metrics exclude startup and drain. Post-warmup metrics include drain from 3600 s onward.
A partial batch excludes only the phase measurements for that row.
"""

import argparse
from datetime import datetime
import hashlib
import json
import math
from pathlib import Path
import re
import runpy
from statistics import median


# [AI-Note] 与逐台收数检查共用设备、会话和 FIFO 校验。中断记录缺少终止报告，不能套用完整运行的判据。
# [AI-Note] Share device, session and FIFO checks. A journal alone cannot support the completed-run audit.
_SCHEMA = runpy.run_path(str(Path(__file__).with_name("Verify-CommunicationLoadLiveness.py")))
_require = _SCHEMA["_require"]
_TICKS_PER_MS = 10_000
_PERIOD = 100 * _TICKS_PER_MS
_WINDOW = 5 * _TICKS_PER_MS
_UTC = re.compile(r"([0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2})(?:\.([0-9]{1,7}))?(?:Z|\+00:00)")
_WORKERS = ("ProbeTasksTotal", "ProbeTasksIncomplete", "ProbeTasksSucceeded", "ProbeTasksFaulted", "ProbeTasksCancelled")
_METRICS = ("arcMs", "peakDevices5Ms", "processThreads", "poolThreads", "poolPending", "poolCompleted", "poolCompletedPerSecond")


def _phase(stamp: str) -> int:
    """保留 .NET 时间戳的第七位小数。每整秒含十个完整周期。 / Preserve 100 ns precision across whole-second boundaries."""
    match = _UTC.fullmatch(stamp)
    _require(match is not None, "invalid UTC FIFO timestamp")
    datetime.fromisoformat(match[1])
    return int((match[2] or "").ljust(7, "0")) % _PERIOD


def _cluster(fifo: list) -> tuple[float | None, int | None]:
    """仅在 20 台设备均已整批入队时计算相位。 / Measure phases only when all 20 devices have complete batches.

    Args:
        fifo: 已核实设备身份和计数的未读队列。 / Unread queues with verified identities and accounting.

    Returns:
        最短覆盖弧毫秒数及 5 ms 设备峰值，缺批时两项均为空。 / Arc in ms and peak devices, both absent for partial batches.
    """
    phases = []
    for item in fifo:
        stamp = item["OldestBufferedReceivedAt"]
        _require((stamp is None) == (item["BufferedSamples"] == 0), "timestamp and FIFO occupancy disagree")
        if stamp is not None:
            phase = _phase(stamp)
            if item["BufferedSamples"] == 50 and item["Offered"] % 100 == 0:
                phases.append(phase)
    if len(phases) != 20:
        return None, None

    # [AI-Note] 在末尾追加下一周期，跨过零点的窗口也只统计每台设备一次。
    # [AI-Note] Duplicate the cycle so a window crossing zero still counts each device at most once.
    phases.sort()
    ring = phases + [value + _PERIOD for value in phases]
    gap = max(ring[i + 1] - value for i, value in enumerate(phases))
    peak = max(sum(start <= value <= start + _WINDOW for value in ring) for start in phases)
    return (_PERIOD - gap) / _TICKS_PER_MS, peak


def _sample(row: dict, number: int, sessions: dict, previous: dict | None) -> dict:
    """按行核对计数和设备身份。即使相位缺测也保留线程和时间。 / Preserve time and thread counts even on partial rows."""
    label = f"row {number}"
    identities, _ = _SCHEMA["_polling"](row["Devices"], label)
    if not sessions:
        sessions.update(identities)
    _require(identities == sessions, "device session changed")
    _SCHEMA["_subscriptions"](row["Subscriptions"], sessions, label)
    arc, peak = _cluster(row["Subscriptions"][40:])
    resource = row["Resource"]
    second = resource["Seconds"]
    _require(type(second) in (int, float) and 0 <= second <= 2**63 - 1, "invalid elapsed time")
    threads = _SCHEMA["_counters"](row["ThreadObservation"],
                                   ("ProcessThreads", "PoolThreads", "PoolPending", "PoolCompleted", *_WORKERS), label)
    _require(type(resource["Threads"]) is int and resource["Threads"] == threads["ProcessThreads"]
             and resource["Subscriptions"] == 60, "thread count or subscription count mismatch")
    workers = tuple(threads[name] for name in _WORKERS)
    _require(workers in ((3, 3, 0, 0, 0), (3, 0, 3, 0, 0)), "unexpected probe task state")
    _require(previous is not None or workers[1] == 3, "unexpected drain at startup")
    completed = threads["PoolCompleted"]
    rate = None
    if previous:
        _require(not previous["drained"], "sample after traffic drain")
        _require(second > previous["second"] and completed >= previous["poolCompleted"], "time or counter regression")
        rate = (completed - previous["poolCompleted"]) / (second - previous["second"])
        _require(math.isfinite(rate), "invalid work rate")
    return {"line": number, "second": second, "drained": workers[1] == 0, "arcMs": arc, "peakDevices5Ms": peak,
            "processThreads": threads["ProcessThreads"], "poolThreads": threads["PoolThreads"],
            "poolPending": threads["PoolPending"], "poolCompleted": completed, "poolCompletedPerSecond": rate}


def _window(rows: list) -> dict | None:
    """缺测仅从对应指标剔除，保留每项的样本量和原始区间。 / Report bounds and counts without imputing missing values."""
    if not rows:
        return None
    metrics = {}
    for key in _METRICS:
        values = [row[key] for row in rows if row[key] is not None]
        metrics[key] = ({"count": len(values), "min": min(values), "median": median(values), "max": max(values)}
                        if values else None)
    return {"rows": len(rows), "lines": [rows[0]["line"], rows[-1]["line"]],
            "seconds": [rows[0]["second"], rows[-1]["second"]], "metrics": metrics}


def _terminal(directory: Path, rows: list, first: dict, last: dict) -> dict:
    """仅引用同目录报告，保留其原始判定。 / Match the optional terminal report and preserve its original verdict."""
    path = directory / "report.json"
    if not path.exists():
        return {"record": "journal_only", "reportSha256": None, "reportedResourceQualification": None}
    raw = path.read_bytes()
    report = json.loads(raw)
    _require(report["Mode"] == _SCHEMA["_MODE"] and report["Devices"] == 20 and report["PointsPerDevice"] == 100
             and report["NominalPollIntervalMilliseconds"] == 100, "wrong probe mode, topology or period")
    _require(report["ResourceRows"] == len(rows) and report["InitialResource"] == first
             and report["FinalResource"] == last, "report and journal differ")
    _require(report["Result"] in ("PASS", "FAIL") and type(report["stoppedEarly"]) is bool
             and isinstance(report["EightHourResourceQualification"], str),
             "unknown report state")
    complete = report["Result"] == "PASS"
    if complete:
        _require(not report["stoppedEarly"] and report["Failure"] is None and rows[-1]["drained"]
                 and type(report["RequestedSeconds"]) is int and type(report["ActualSeconds"]) in (float, int)
                 and 2 <= report["RequestedSeconds"] <= report["ActualSeconds"] <= last["Seconds"],
                 "completed report lacks matching duration or drain")
    return {"record": "complete_probe" if complete else "incomplete_probe",
            "reportSha256": hashlib.sha256(raw).hexdigest(),
            "reportedResourceQualification": report["EightHourResourceQualification"]}


def summarize(directory: Path) -> dict:
    """从同一目录独立复算相位与线程池指标，不产生验收结论。
    Compute phase and pool metrics separately for one directory without assigning an acceptance verdict.

    Args:
        directory: 存放 resources.jsonl 和可选 report.json 的目录。 / Directory with the journal and optional report.

    Returns:
        原始字节摘要、首尾样本、运行段和预热后的指标。 / Raw digests, boundary samples, active and post-warmup metrics.

    Raises:
        ValueError: 设备、计数、时间、报告或原始行无法对应。 / Inconsistent identity, counts, time, report or source row.
        OSError: 原件无法读取。 / Evidence unavailable.
    """
    rows, sessions = [], {}
    digest = hashlib.sha256()
    with (directory / "resources.jsonl").open("rb") as stream:
        for number, raw in enumerate(stream, 1):
            digest.update(raw)
            try:
                row = json.loads(raw)
                sample = _sample(row, number, sessions, rows[-1] if rows else None)
            except (KeyError, AttributeError, TypeError, ValueError, OverflowError) as error:
                raise ValueError(f"row {number} invalid resource or FIFO data ({error})") from error
            if not rows:
                first = row["Resource"]
            rows.append(sample)
    _require(bool(rows), "empty resource journal")
    terminal = _terminal(directory, rows, first, row["Resource"])

    # [AI-Note] 运行段略去启动行和明确排空的末行。无终止报告时，不能把最后一个正常采样当作排空行。
    # [AI-Note] Omit startup and known drain from active samples. Keep a journal's last running sample.
    running = [sample for sample in rows[1:] if not sample["drained"]]
    # [AI-Note] 预热后保留末行，按原始行截取首尾各十条，再统计各项。缺批不会改变线程比较的样本。
    # [AI-Note] Keep drain after warmup. Slice raw endpoints before aggregation so partial batches never move thread windows.
    stable = [sample for sample in rows if sample["second"] >= 3600]
    return {**terminal, "resourcesSha256": digest.hexdigest(), "resourceRows": len(rows),
            "seconds": [rows[0]["second"], rows[-1]["second"]],
            "incompleteFifoLines": [sample["line"] for sample in rows if sample["arcMs"] is None],
            "initial": rows[0], "drain": rows[-1] if rows[-1]["drained"] else None,
            "running": _window(running), "postWarmup": _window(stable),
            "firstTenPostWarmup": _window(stable[:10]) if len(stable) >= 20 else None,
            "lastTenPostWarmup": _window(stable[-10:]) if len(stable) >= 20 else None}


def main() -> int:
    """逐个目录输出诊断，任一原件损坏时不输出比较值。 / Emit separate diagnostics only if every input is readable and consistent."""
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("directories", type=Path, nargs="+", help="各次软件负载的目录 / Separate software load directories")
    args = parser.parse_args()
    runs = []
    for index, directory in enumerate(args.directories, 1):
        try:
            runs.append({"input": index, **summarize(directory)})
        except (OSError, ValueError, KeyError, TypeError, AttributeError, OverflowError) as error:
            print(json.dumps({"input": index, "error": str(error)}))
            return 1
    print(json.dumps({"scope": "software_load_diagnostic_only_no_causality_or_acceptance",
                      "periodMs": 100, "inclusiveWindowMs": 5, "warmupSeconds": 3600, "runs": runs},
                     indent=2, allow_nan=False))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
