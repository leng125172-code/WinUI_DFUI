#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Analyze-CommunicationLongLoadTrend.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-12
# 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
#                          2026-12-26 Codex 分列 GC 提交量、碎片和交换页 / Separate GC commitments, fragmentation and swap
#                          2026-12-27 Codex 按同一时窗统计碎片和线程 / Align fragmentation and thread observations
#                          2026-12-27 Codex 标出最长上升区间与同期内存变化 / Locate increases and aligned memory changes
#                          2026-12-28 Codex 对照预热后首尾十次采样 / Compare the first and last ten post-warmup samples
#                          2026-12-28 Codex 按回收序号核对分代采样 / Match generation samples by collection index
#                          2027-01-02 Codex 按原始采样间隔断开趋势 / Split trends at missing samples across windows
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
    ("linuxSwapMiB", "LinuxMemory", "SwapBytes"),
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
MAX_RESOURCE_GAP_SECONDS = 61


def _number(value, name):
    """拒绝布尔、负数和无穷值，缺项由调用方处理。 / Reject booleans, negatives and nonfinite measurements."""
    if type(value) not in (int, float) or not 0 <= value <= 2**63 - 1 or not math.isfinite(value):
        raise ValueError(f"Invalid measurement {name}")
    return value


_HEAPS = ("Gen0", "Gen1", "Gen2", "Loh", "Poh")
_GC_KEYS = {"Index", "Generation", "Compacted", "PinnedObjectsCount", "Generations"}


def _gc_sample(gc, line, seen):
    """检查一次回收的五个堆区域，旧版采样不补零。
    Check five heap regions from one collection, leaving legacy observations unavailable.

    Args:
        gc: 当前资源行的回收记录。 / GC fields from a single resource row.
        line: 原始行号。 / Source line number.
        seen: 本文件已见序号及其回收快照。 / Collection snapshots already observed in this file.

    Returns:
        当前行的回收后大小和碎片，未采集时为空。 / Post-GC sizes and fragmentation, or no measurements.

    Raises:
        ValueError: 记录不完整、计数非法或相同序号的快照矛盾。 / Incomplete, invalid or conflicting snapshots.
    """
    if not gc or _GC_KEYS.isdisjoint(gc):
        return None
    if not _GC_KEYS.issubset(gc) or type(gc["Compacted"]) is not bool:
        raise ValueError(f"Missing GC fields at line {line}")
    for name in ("Index", "Generation", "PinnedObjectsCount"):
        if type(gc[name]) is not int:
            raise ValueError(f"Invalid GC {name} at line {line}")
        _number(gc[name], name)
    index = gc["Index"]
    regions = gc["Generations"]
    if gc["Generation"] > 2 or type(regions) is not list or len(regions) != (5 if index else 0):
        raise ValueError(f"Invalid generation count at line {line}")
    if index == 0:
        return {}
    result = {}
    for name, region in zip(_HEAPS, regions, strict=True):
        if type(region) is not dict:
            raise ValueError(f"Invalid GC region at line {line}")
        for phase in ("Before", "After"):
            size = region.get(f"Size{phase}Bytes")
            holes = region.get(f"Fragmentation{phase}Bytes")
            if type(size) is not int or type(holes) is not int or not 0 <= holes <= size <= 2**63 - 1:
                raise ValueError(f"Invalid GC {name} {phase} at line {line}")
        result[f"gc{name}SizeMiB"] = region["SizeAfterBytes"]
        result[f"gc{name}FragmentedMiB"] = region["FragmentationAfterBytes"]
    # [AI-Note] 统计采样时看到的回收序号。同一快照可能跨多行，独立读取的累计计数不参与比对。
    # [AI-Note] A collection can span multiple observations. Exclude separately read cumulative counters from identity.
    identity = {key: gc.get(key) for key in _GC_KEYS | {"HeapSizeBytes", "FragmentedBytes", "TotalCommittedBytes"}}
    if seen.setdefault(index, identity) != identity:
        raise ValueError(f"Conflicting GC snapshot at line {line}")
    return result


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
        if name == "workingSetMiB" and type(value) is not int:
            raise ValueError(f"Invalid WorkingSet byte count at line {line}")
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


def summarize(path: Path, *, continuous: bool = True) -> dict:
    """汇总预热结束后十四个半小时窗口，保留输入摘要和未完成标志。
    Summarize fourteen post-warmup windows, preserving input identity and incomplete windows.

    Args:
        path: 本次运行的原始资源记录。 / Raw resource file for one run.
        continuous: 默认核对采样连续性。仅汇总稀疏观测时可单看时间边界。
            Require continuous sampling by default. Elapsed windows alone describe sparse observations.

    Returns:
        只供诊断的趋势，不产生验收结论。 / Diagnostic trends without an acceptance decision.

    Raises:
        ValueError: 空文件、时间倒退或采样值错误。 / Empty input, non-increasing time or invalid readings.
    """
    if type(continuous) is not bool:
        raise ValueError("Expected a sampling policy flag")
    rows = []
    snapshots = {}
    generation_rows = []
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for number, raw in enumerate(stream, 1):
            digest.update(raw)
            line = raw.decode("utf-8-sig" if number == 1 else "utf-8")
            if not line.strip():
                continue
            decoded = json.loads(line)
            sample = _sample(decoded, number)
            generation_rows.append(_gc_sample(decoded.get("Gc"), number, snapshots))
            if rows and sample["second"] <= rows[-1]["second"]:
                raise ValueError(f"Resource seconds are not increasing at line {number}")
            rows.append(sample)
    if not rows:
        raise ValueError("No resource rows")

    # [AI-Note] 新数据按采样时间取中位数。未发生回收的行和旧行保持空值，不把序号差当作回收次数。
    # [AI-Note] Medians weight observations by sample. Never infer collection counts from index gaps.
    diagnostics = {}
    if any(data is not None for data in generation_rows):
        for row, data in zip(rows, generation_rows, strict=True):
            for region in _HEAPS:
                for suffix in ("SizeMiB", "FragmentedMiB"):
                    key = f"gc{region}{suffix}"
                    row[key] = data.get(key) if data else None
        diagnostics["generationObservations"] = {
            "distinctSnapshots": len(snapshots),
            "rowsWithCollection": sum(bool(data) for data in generation_rows),
            "rowsBeforeFirstCollection": generation_rows.count({}),
            "rowsWithoutDiagnostics": generation_rows.count(None),
        }
    buckets = []
    longest = completed = 0
    longest_start = longest_end = previous_sample = None
    streak = []
    rises = []
    for index in range(14):
        start = 3600 + index * 1800
        end = start + 1800
        selected = [row for row in rows if start <= row["second"] < end]
        if not selected:
            streak.clear()
            continue
        times = [row["second"] for row in selected]
        gaps = [times[0] - start, end - times[-1]]
        gaps.extend(right - left for left, right in zip(times, times[1:]))
        # [AI-Note] 两侧各缺一个 30 秒采样时，单看分界线两侧会漏掉 90 秒的实际间隔。
        # Measure across the boundary as well. Two missing readings can split a 90 s gap into shorter spans.
        boundary = None if previous_sample is None else times[0] - previous_sample
        previous_sample = times[-1]
        complete = rows[-1]["second"] >= end and (not continuous or max(gaps) <= MAX_RESOURCE_GAP_SECONDS)
        values = {"index": index, "startSeconds": start,
                  "endSeconds": end, "samples": len(selected), "complete": complete,
                  "gapFromPreviousSeconds": boundary, "maxGapWithinWindowSeconds": max(gaps)}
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
        # 保留早期表格的字段名，共用同一组逐行差值。 / Keep the earlier field name for the same row-wise differences.
        values["gcHeapMinusFragmentationMiB"] = values["gcHeapLessFragmentationMiB"]
        buckets.append(values)
        # [AI-Note] 未结束或空白的窗口不能连接两个上升区间。比较原始字节，避免显示舍入改变趋势。
        # [AI-Note] Never bridge missing or unfinished windows. Compare bytes before display rounding.
        if continuous and (not complete or boundary is not None and boundary > MAX_RESOURCE_GAP_SECONDS):
            streak.clear()
        if complete:
            if streak and raw_bytes["workingSetMiB"] <= streak[-1]["bytes"]["workingSetMiB"]:
                streak.clear()
            streak.append({"start": start, "end": end, "samples": len(selected), "bytes": raw_bytes})
            if len(streak) > longest:
                rises.clear()
                longest = len(streak)
                longest_start, longest_end = streak[0]["start"], end
            if len(streak) == longest and longest > 1:
                rises.append(_interval(streak))
            completed += 1
    return {
        "kind": "diagnostic_only_not_qualification",
        "samplingPolicy": "continuous" if continuous else "elapsed_only",
        **diagnostics,
        "resourcesSha256": digest.hexdigest(),
        "resourceRows": len(rows),
        "lastResourceSeconds": rows[-1]["second"],
        "stableEndpoints": _endpoints(rows),
        "completeHalfHourBuckets": completed,
        "longestIncreasingCompleteWorkingSetRun": longest,
        "longestRunStartSeconds": longest_start,
        "longestRunEndSeconds": longest_end,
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
