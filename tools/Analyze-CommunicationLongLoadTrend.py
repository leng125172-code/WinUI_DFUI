#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Analyze-CommunicationLongLoadTrend.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-12
# 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
#                          2026-12-27 Codex 按同一时窗统计碎片和线程 / Align fragmentation and thread observations
#                          2026-12-27 Codex 标出最长上升区间与同期内存变化 / Locate increases and aligned memory changes
#                          2026-12-28 Codex 对照预热后首尾十次采样 / Compare the first and last ten post-warmup samples
# 功能说明 / Description : 汇总软件负载下的内存变化，趋势图不参与验收判定。
#                          Summarize raw software-load memory observations without qualifying a run.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
# 生成时间 / Generated   : 2026-12-12
# 核心职责 / Core Duty   : 按指定输入核对执行结果，并向调用方报告差异。
#                          Evaluate results against the supplied inputs and report discrepancies.
# 关键约束 / Constraints : 仅对当前输入与运行环境作结论，错误不得被当作成功。
#                          Scope results to the supplied inputs and environment. Propagate failures.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""汇总软件负载下的内存变化，趋势图不参与验收判定。 / Summarize raw software-load memory observations without qualifying a run.
"""

import argparse
import hashlib
import json
import math
from pathlib import Path
from statistics import median


FIELDS = (
    ("workingSetMiB", "Resource", "WorkingSet"),
    ("privateBytesMiB", "Resource", "PrivateBytes"),
    ("managedBytesMiB", "Resource", "ManagedBytes"),
    ("linuxPssMiB", "LinuxMemory", "PssBytes"),
    ("linuxPrivateDirtyMiB", "LinuxMemory", "PrivateDirtyBytes"),
    ("linuxAnonymousMiB", "LinuxMemory", "AnonymousBytes"),
    ("gcHeapMiB", "Gc", "HeapSizeBytes"),
    ("gcFragmentedMiB", "Gc", "FragmentedBytes"),
    ("gcCommittedMiB", "Gc", "TotalCommittedBytes"),
)
COUNTERS = (
    ("processHandles", "Resource", "Handles"),
    ("processThreads", "Resource", "Threads"),
    ("poolThreads", "ThreadObservation", "PoolThreads"),
    ("gen2CollectionsEnd", "Gc", "Gen2Collections"),
)
MIB = 1_048_576


def _number(value, name):
    """拒绝布尔、负数和无穷值，缺项由调用方处理。 / Reject booleans, negatives and nonfinite measurements."""
    if type(value) not in (int, float) or not 0 <= value <= 2**63 - 1 or not math.isfinite(value):
        raise ValueError(f"Invalid measurement {name}")
    return value


def _sample(row, line):
    """只保留计算所需的数值，避免长期持有设备和订阅明细。 / Keep only measurements, releasing device details."""
    if not isinstance(row, dict) or not isinstance(row.get("Resource"), dict):
        raise ValueError(f"Missing resource object at line {line}")
    sample = {"second": _number(row["Resource"].get("Seconds"), "Seconds")}
    for name, group, key in FIELDS + COUNTERS:
        block = row.get(group)
        if block is not None and not isinstance(block, dict):
            raise ValueError(f"Invalid {group} at line {line}")
        value = block.get(key) if block else None
        if value is None and name != "workingSetMiB":
            sample[name] = None
            continue
        sample[name] = _number(value, key)
        if name in ("gen2CollectionsEnd", "processThreads", "poolThreads", "processHandles") and type(value) is not int:
            raise ValueError(f"Invalid counter {key} at line {line}")
    # [AI-Note] 两个中位数之差不等于差值的中位数。按同一次 GC 记录相减，不推断对象存活或泄漏。
    # [AI-Note] Subtract within each GC observation before taking the median. This does not establish object liveness.
    heap, fragments = sample["gcHeapMiB"], sample["gcFragmentedMiB"]
    sample["gcHeapLessFragmentationMiB"] = None
    if heap is not None and fragments is not None:
        sample["gcHeapLessFragmentationMiB"] = _number(heap - fragments, "HeapSizeBytes - FragmentedBytes")
    return sample


def _interval(windows):
    """取最长连续上升段首末窗口中位数之差，缺测指标留空。
    Compare the first and last window medians of a longest rise. Leave incomplete metrics absent.

    Args:
        windows: 相邻完整窗口及未经舍入的内存中位数。 / Adjacent complete windows with unrounded memory medians.

    Returns:
        起止时刻和各项独立变化量，不能相加推算用量。 / Bounds and separate, non-additive changes.
    """
    first, last = windows[0], windows[-1]
    changes = {}
    for key in first["bytes"]:
        available = all(window["bytes"][key] is not None for window in windows)
        changes[key.removesuffix("MiB").removesuffix("Bytes") + "Bytes"] = last["bytes"][key] - first["bytes"][key] if available else None
    return {"startSeconds": first["start"], "endSecondsExclusive": last["end"],
            "samplesPerWindow": [w["samples"] for w in windows], "medianChanges": changes}


def _endpoints(rows):
    """按探针首尾各十条的口径复算稳定期观测值，保留最后一次停机前采样。
    Compare the first and last ten stable samples, including the final pre-shutdown observation.

    Args:
        rows: 按时间排序的单次运行采样。 / Time-ordered samples from one process.

    Returns:
        首尾中位数、差值和稳定期峰值。样本重叠时不作比较。
        Endpoint medians, changes and stable peaks, or no comparison for overlapping samples.
    """
    stable = [row for row in rows if row["second"] >= 3600]
    if len(stable) < 20:
        return None
    first, last = stable[:10], stable[-10:]
    metrics = {}
    for name in stable[0]:
        if name in ("second", "gen2CollectionsEnd"):
            continue
        key = name.removesuffix("MiB").removesuffix("Bytes") + "Bytes" if name.endswith("MiB") else name
        # [AI-Note] 缺测时不从邻近采样补值。中段缺测不影响完整的首尾中位数。
        # [AI-Note] Never impute missing readings. Interior gaps do not invalidate complete endpoints.
        values = [row[name] for row in stable]
        start = None if None in values[:10] else median(values[:10])
        end = None if None in values[-10:] else median(values[-10:])
        metrics[key] = {"firstMedian": start, "lastMedian": end,
                        "delta": None if start is None or end is None else end - start,
                        "peak": None if None in values else max(values)}
    return {"samples": len(stable), "firstSeconds": [first[0]["second"], first[-1]["second"]],
            "lastSeconds": [last[0]["second"], last[-1]["second"]], "metrics": metrics}


def summarize(path: Path) -> dict:
    """汇总预热结束后十四个半小时窗口，保留输入摘要和未完成标志。
    Summarize fourteen post-warmup windows, preserving input identity and incomplete windows.

    Args:
        path: 本次运行的原始资源记录。 / Raw resource file for one run.

    Returns:
        只供诊断的趋势，不产生验收结论。 / Diagnostic trends without an acceptance decision.

    Raises:
        ValueError: 空文件、时间倒退或采样值错误。 / Empty input, non-increasing time or invalid readings.
    """
    rows = []
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for number, raw in enumerate(stream, 1):
            digest.update(raw)
            line = raw.decode("utf-8-sig" if number == 1 else "utf-8")
            if not line.strip():
                continue
            sample = _sample(json.loads(line), number)
            if rows and sample["second"] <= rows[-1]["second"]:
                raise ValueError(f"Resource seconds are not increasing at line {number}")
            rows.append(sample)
    if not rows:
        raise ValueError("No resource rows")

    buckets = []
    longest = completed = 0
    streak = []
    rises = []
    for index in range(14):
        start = 3600 + index * 1800
        end = start + 1800
        selected = [row for row in rows if start <= row["second"] < end]
        if not selected:
            streak.clear()
            continue
        complete = rows[-1]["second"] >= end
        values = {"index": index, "startSeconds": start,
                  "endSeconds": end, "samples": len(selected), "complete": complete}
        raw_bytes = {}
        for name in selected[0]:
            if name == "second":
                continue
            samples = [row[name] for row in selected]
            if None in samples:
                value = None
            elif name == "gen2CollectionsEnd":
                value = samples[-1]
            else:
                value = median(samples)
            if name.endswith("MiB"):
                raw_bytes[name] = value
                values[name] = None if value is None else round(value / MIB, 4)
            else:
                values[name] = value
        buckets.append(values)
        # [AI-Note] 未结束或空白的窗口不能连接两个上升区间。比较原始字节，避免显示舍入改变趋势。
        # [AI-Note] Never bridge missing or unfinished windows. Compare bytes before display rounding.
        if complete:
            if streak and raw_bytes["workingSetMiB"] <= streak[-1]["bytes"]["workingSetMiB"]:
                streak.clear()
            streak.append({"start": start, "end": end, "samples": len(selected), "bytes": raw_bytes})
            if len(streak) > longest:
                rises.clear()
                longest = len(streak)
            if len(streak) == longest and longest > 1:
                rises.append(_interval(streak))
            completed += 1
    return {
        "kind": "diagnostic_only_not_qualification",
        "resourcesSha256": digest.hexdigest(),
        "resourceRows": len(rows),
        "lastResourceSeconds": rows[-1]["second"],
        "stableEndpoints": _endpoints(rows),
        "completeHalfHourBuckets": completed,
        "longestIncreasingCompleteWorkingSetRun": longest,
        "longestWorkingSetRises": rises,
        "buckets": buckets,
    }


def main() -> int:
    """执行 Analyze-CommunicationLongLoadTrend.py 入口流程，汇总本次运行的输出和失败状态。 / Drive Analyze-CommunicationLongLoadTrend.py and report the outcome of this invocation.

    Returns:
        调用方用于判断执行结果的状态。 / Status for the invoking process.
    """
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("resources", type=Path)
    args = parser.parse_args()
    print(json.dumps(summarize(args.resources), ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
