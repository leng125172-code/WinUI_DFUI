#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Analyze-CommunicationCommandHistory.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-28
# 修改记录 / History     : 2026-12-28 Codex 初始创建 / Initial implementation
# 功能说明 / Description : 对照模拟写入回执、各设备去重记录与末次队列计数。
#                          Reconcile simulated write receipts with per-device history and final queue counts.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2026-12-28
# 核心职责 / Core Duty   : 即使资源验收失败，也能独立定位命令丢失、重复和设备顺序变化。
#                          Locate missing, repeated or misrouted commands even when resource qualification fails.
# 关键约束 / Constraints : 仅读取已结束的固定模拟负载，不修改原件，不给出验收结论。
#                          Read completed simulation output only. Preserve originals and issue no qualification.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""逐台核对固定模拟负载的队列和回执。 / Reconcile each simulated device's queue and command receipts."""

import argparse
import hashlib
import json
import math
from pathlib import Path
from uuid import UUID


DEVICES = tuple(f"load-{n}" for n in range(20))


def require(condition, reason):
    """缺项与错误均中止计算。 / Stop on incomplete or inconsistent observations."""
    if not condition:
        raise ValueError(reason)


def unique_object(pairs):
    """拒绝同一对象中被后值覆盖的字段。 / Reject duplicate fields before conversion to a dict."""
    result = dict(pairs)
    require(len(result) == len(pairs), "Duplicate JSON property")
    return result


def rows(path, digests):
    """按行读取，摘要覆盖原始字节。 / Stream rows while hashing the original bytes."""
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for number, line in enumerate(stream, 1):
            digest.update(line)
            row = json.loads(line, object_pairs_hook=unique_object)
            require(type(row) is dict, f"{path.name}:{number}: expected object")
            yield row
    digests[path.name] = digest.hexdigest()


def counter(row, key):
    """布尔值不能作为计数。 / Do not treat booleans as counts."""
    value = row.get(key)
    require(type(value) is int and value >= 0, f"Invalid {key}")
    return value


def timestamp(row, last):
    """按单调计时器核对先后顺序。 / Order observations by monotonic elapsed time."""
    value = row.get("Seconds")
    require(type(value) in (int, float) and 0 <= value <= 2**63 - 1 and math.isfinite(value) and value > last,
            "Invalid or out-of-order timestamp")
    return value


def receipts(path, digests):
    """固定负载依次轮转二十台设备。 / The fixed workload visits twenty devices in order."""
    counts = dict.fromkeys(DEVICES, 0)
    ids = set()
    last = 0
    for i, row in enumerate(rows(path, digests)):
        target = DEVICES[i % len(DEVICES)]
        raw = row.get("OperationId")
        require(type(raw) is str, f"Missing operation ID at receipt {i+1}")
        identity = UUID(raw)
        require(str(identity) == raw and identity.version == 4 and identity not in ids,
                f"Invalid or repeated operation ID at receipt {i+1}")
        require(row.get("DeviceId") == target and row.get("Stage") == "Acknowledged",
                f"Expected acknowledgment for {target} at receipt {i+1}")
        last = timestamp(row, last)
        ids.add(identity)
        counts[target] += 1
    require(ids, "Empty command history")
    return counts, last


def queues(path, digests, counts, last_receipt):
    """逐行检查队列内部计数，排空后才进行跨表等值比较。
    Check per-queue counters on each row and compare independent totals only after drain.
    """
    previous = dict.fromkeys(DEVICES, (0, 0))
    totals = (0, 0, 0)
    last, number = -1, 0
    for number, row in enumerate(rows(path, digests), 1):
        require(type(row.get("Resource")) is dict, f"No resource snapshot at row {number}")
        last = timestamp(row["Resource"], last)
        devices = row.get("Devices")
        require(type(devices) is list and len(devices) == len(DEVICES), f"Device count at row {number}")
        for name, device in zip(DEVICES, devices, strict=True):
            require(type(device) is dict and device.get("DeviceId") == name and type(device.get("Commands")) is dict,
                    f"Missing or misplaced {name} at row {number}")
            cmd = device["Commands"]
            accepted, completed = counter(cmd, "Accepted"), counter(cmd, "Completed")
            require(accepted == counter(cmd, "RememberedOperations") == completed + counter(cmd, "Outstanding")
                    and counter(cmd, "Rejected") == 0 and accepted <= counts[name]
                    and accepted >= previous[name][0] and completed >= previous[name][1],
                    f"{name}: inconsistent queue counters at row {number}")
            previous[name] = accepted, completed
        # [AI-Note] 设备快照与写入任务的全局计数分时采集。采样过程中可能刚好完成一条命令。
        # [AI-Note] A command may complete between the device snapshot and the independent global counters.
        current = tuple(counter(row, field) for field in ("CommandsAccepted", "CommandsAcknowledged", "Receipts"))
        require(all(a <= b for a, b in zip(totals, current)), f"Counter decreased at row {number}")
        totals = current
    require(number >= 2 and last >= last_receipt, "Missing resource interval or late receipt")
    require(totals == (sum(counts.values()),) * 3, "Global drain counters disagree with receipts")
    for name, count in counts.items():
        require(previous[name] == (count, count), f"{name}: final queue and receipt totals differ")
    return number, last


def summarize(directory: Path) -> dict:
    """保留原始终态，不以命令核对结果代替长稳审计。 / Keep the terminal result separate from receipt diagnostics."""
    path = directory / "report.json"
    content = path.read_bytes()
    report = json.loads(content, object_pairs_hook=unique_object)
    require(type(report) is dict and report.get("Mode") == "software_simulation_only_no_vendor_or_field"
            and counter(report, "Devices") == len(DEVICES) and report.get("Result") in ("PASS", "FAIL"),
            "Expected the fixed simulation report")
    digests = {path.name: hashlib.sha256(content).hexdigest()}
    counts, last = receipts(directory / "command-receipts.jsonl", digests)
    number, end = queues(directory / "resources.jsonl", digests, counts, last)
    total = sum(counts.values())
    require(number == counter(report, "ResourceRows") and
            all(counter(report, field) == total for field in ("AcceptedCommands", "AcknowledgedCommands", "CommandReceipts")),
            "Terminal counts differ from raw output")
    return dict(kind="diagnostic_only_not_qualification", terminalResult=report["Result"],
                resourceQualification=report.get("EightHourResourceQualification"), commandReceipts=total,
                resourceRows=number, perDevice=counts, lastReceiptSeconds=last, lastResourceSeconds=end,
                inputsSha256=digests)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    try:
        print(json.dumps(summarize(parser.parse_args().directory), indent=2, allow_nan=False))
    except (OSError, ValueError, OverflowError) as error:
        parser.exit(1, f"Command history mismatch: {error}\\n")
