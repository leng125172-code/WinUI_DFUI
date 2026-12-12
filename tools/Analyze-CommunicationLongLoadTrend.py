#!/usr/bin/env python3
"""Summarize raw software-load memory observations without qualifying a run."""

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
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("resources", type=Path)
    args = parser.parse_args()
    print(json.dumps(summarize(args.resources), ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
