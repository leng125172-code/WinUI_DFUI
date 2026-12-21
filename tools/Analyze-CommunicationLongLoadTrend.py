#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Analyze-CommunicationLongLoadTrend.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-12
# 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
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
import json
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
)
MIB = 1_048_576


def summarize(path: Path) -> dict:
    """为 Analyze-CommunicationLongLoadTrend.py 处理 summarize，结果仅对应当前输入。 / Handle summarize for the current Analyze-CommunicationLongLoadTrend.py inputs.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.

    Returns:
        summarize 针对本次输入的结果。 / Result of summarize for this input.

    Raises:
        ValueError: 输入或执行状态违反本步骤的约束。 / An input or runtime condition prevents this step from completing.
    """
    rows = []
    with path.open(encoding="utf-8-sig") as stream:
        for number, line in enumerate(stream, 1):
            if not line.strip():
                continue
            row = json.loads(line)
            second = row["Resource"]["Seconds"]
            if rows and second <= rows[-1][0]:
                raise ValueError(f"Resource seconds are not increasing at line {number}")
            rows.append((second, row))
    if not rows:
        raise ValueError("No resource rows")

    buckets = []
    for index in range(14):
        start = 3600 + index * 1800
        end = start + 1800
        selected = [row for second, row in rows if start <= second < end]
        # A running final bucket must not be represented as a completed window.
        complete = bool(selected) and rows[-1][0] >= end
        values = {"index": index, "startSeconds": start,
                  "endSeconds": end, "samples": len(selected), "complete": complete}
        for name, group, field in FIELDS:
            samples = [row[group][field] for row in selected
                       if isinstance(row.get(group), dict) and
                       isinstance(row[group].get(field), (int, float))]
            values[name] = round(median(samples) / MIB, 4) if len(samples) == len(selected) and samples else None
        if selected and all(isinstance(row.get("Gc", {}).get("Gen2Collections"), int)
                            for row in selected):
            values["gen2CollectionsEnd"] = selected[-1]["Gc"]["Gen2Collections"]
        else:
            values["gen2CollectionsEnd"] = None
        if selected:
            buckets.append(values)

    complete_working_sets = [
        median(row["Resource"]["WorkingSet"] for second, row in rows
               if bucket["startSeconds"] <= second < bucket["endSeconds"])
        for bucket in buckets if bucket["complete"]
    ]
    longest = streak = 0
    for index, current in enumerate(complete_working_sets):
        streak = streak + 1 if index and current > complete_working_sets[index - 1] else 1
        longest = max(longest, streak)
    return {
        "kind": "diagnostic_only_not_qualification",
        "resourceRows": len(rows),
        "lastResourceSeconds": rows[-1][0],
        "completeHalfHourBuckets": len(complete_working_sets),
        "longestIncreasingCompleteWorkingSetRun": longest,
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
