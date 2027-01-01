#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Verify-CommunicationLoadLiveness.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-01
# 修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
# 功能说明 / Description : 从已结束的软件负载采样中逐台检查轮询、快慢订阅和 FIFO 溢出。
#                          Check polling, fast and slow delivery and FIFO overflow per simulated device.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-01
# 核心职责 / Core Duty   : 按会话比较相邻运行采样，识别计数停滞、回退和订阅错配。
#                          Detect stalls, counter regressions and mismatched subscriptions by session.
# 关键约束 / Constraints : 只读同次运行的记录。保留原资源判定，不能据此认定八小时或现场通过。
#                          Read one run without changing its resource verdict or certifying duration or field use.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""检查已结束的软件模拟负载中每台设备的收数情况。 / Check per-device progress in a finished software load.

运行示例 / Usage: python tools/Verify-CommunicationLoadLiveness.py <load-directory>
另行运行原有长稳和包验收。 / Run the existing package and long-load checks separately.
"""

import argparse
import hashlib
import json
import math
from pathlib import Path
import re
from uuid import UUID


_DEVICES = tuple(f"load-{i}" for i in range(20))
_GROUPS = ("fast", "slow", "fifo")
_READS = ("Attempts", "PublishedBatches", "PublishedSamples")
_EVENTS = ("Offered", "Delivered", "Coalesced", "Dropped")
_PROGRESS = (*_READS, "fast.Offered", "fast.Delivered", "slow.Offered", "slow.Delivered",
             "fifo.Offered", "fifo.Dropped")
_MODE = "software_simulation_only_no_vendor_or_field"


def _require(condition: bool, message: str) -> None:
    """检查失败时报告首个不合格位置。 / Raise ValueError at the first inconsistent observation."""
    if not condition:
        raise ValueError(message)


def _counters(item: dict, fields: tuple[str, ...], where: str) -> dict:
    """返回非负整数计数，拒绝缺项和布尔值。 / Read nonnegative counts, rejecting missing fields and booleans."""
    result = {}
    for key in fields:
        value = item.get(key)
        _require(type(value) is int and value >= 0, f"{where} invalid {key}")
        result[key] = value
    return result


def _polling(devices: list, where: str) -> tuple[dict, dict]:
    """按设备提取会话和轮询计数，拒绝跨会话或不完整的发布记录。

    Args:
        devices: 当前采样的设备列表。 / Device snapshots from one observation.
        where: 原始行号。 / Source row label.

    Returns:
        设备对应的会话与计数。 / Session identities and counters keyed by device.

    Raises:
        ValueError: 设备重复、会话无效或发布点数与整批数不符。 / Duplicate, invalid session or broken batch count.
    """
    _require(isinstance(devices, list) and len(devices) == len(_DEVICES), f"{where} expected 20 devices")
    sessions, counts = {}, {}
    connections = set()
    for device in devices:
        name = device["DeviceId"]
        label = f"{where} {name}"
        _require(name in _DEVICES and name not in sessions, f"{label} duplicate or unknown device")
        session = device["Owner"]["Session"]
        connection = UUID(session["ConnectionId"])
        _require(session["DeviceId"] == name and type(session["Generation"]) is int and session["Generation"] > 0
                 and connection.int and connection not in connections, f"{label} invalid session")
        connections.add(connection)
        sessions[name] = session
        poll = device["Polling"]
        _require(poll["Started"] is True and poll["Stopping"] is False, f"{label} polling inactive")
        counters = _counters(poll, _READS, label)
        batches = counters["PublishedBatches"]
        # [AI-Note] 同一设备串行读取。采样时可能有一批已发起，尚未计入发布数。
        # [AI-Note] One serial read per device can be in flight between admission and publication.
        _require(0 <= counters["Attempts"] - batches <= 1 and counters["PublishedSamples"] == 100 * batches,
                 f"{label} inconsistent read attempts or published batch size")
        counts[name] = counters
    return sessions, counts


def _subscriptions(items: list, sessions: dict, where: str, disposed: bool = False) -> dict:
    """核对三组订阅的设备、缓存容量及样本去向。

    Args:
        items: 按快、慢、FIFO 三组写入的快照。 / Probe snapshots in fast, slow and FIFO groups.
        sessions: 首行逐台记录的会话。 / Per-device sessions from the first row.
        where: 行号或终止报告。 / Row label or terminal report.
        disposed: 仅停机释放后允许清空 FIFO。 / Permit a cleared FIFO only after disposal.

    Returns:
        按设备和组别区分的累计计数。 / Cumulative event counters by device and group.

    Raises:
        ValueError: 身份、配额或计数不一致。 / Invalid identity, capacity or accounting.
    """
    width = len(_DEVICES)
    _require(isinstance(items, list) and len(items) == width * len(_GROUPS), f"{where} expected 60 subscriptions")
    result = {name: {} for name in _DEVICES}
    # [AI-Note] CommunicationLoadProbe 按 fast、slow、fifo 拼接。各组内依据会话关联，不能依赖设备枚举顺序。
    # [AI-Note] CommunicationLoadProbe concatenates fast, slow and fifo. Join by session within each group.
    for index, group in enumerate(_GROUPS):
        seen = set()
        for item in items[index * width:(index + 1) * width]:
            session = item["Session"]
            name = session["DeviceId"]
            label = f"{where} {name} {group}"
            _require(name in sessions and name not in seen and session == sessions[name]
                     and type(session["Generation"]) is int, f"{label} duplicate or mismatched session")
            seen.add(name)
            _require(item["Completed"] is disposed and item["Disposed"] is disposed,
                     f"{label} unexpected completion or disposal")
            events = _counters(item, _EVENTS, label)
            sizes = _counters(item, ("BufferedSamples", "PeakBufferedSamples", "BufferedBytes", "PeakBufferedBytes"), label)
            buffered = sizes["BufferedSamples"]
            fifo = group == "fifo"
            _require(buffered <= sizes["PeakBufferedSamples"] <= (50 if fifo else 100)
                     and sizes["BufferedBytes"] <= sizes["PeakBufferedBytes"] <= 65_536
                     and (buffered == 0) == (sizes["BufferedBytes"] == 0) and (not disposed or buffered == 0),
                     f"{label} invalid buffer occupancy or peak")
            _require(events["Offered"] == events["Delivered"] + events["Coalesced"] + events["Dropped"] + buffered,
                     f"{label} sample accounting mismatch")
            if fifo:
                # [AI-Note] FIFO 故意无人读取。快照可落在第一批中途，停机时剩余样本也计入丢弃。
                # [AI-Note] No reader drains this FIFO. The first batch may be partial and disposal drops the tail.
                _require(item["Reading"] is False and events["Delivered"] == events["Coalesced"] == 0
                         and buffered == (0 if disposed else min(50, events["Offered"])),
                         f"{label} expected unread drop-oldest FIFO")
            else:
                _require(disposed or events["Dropped"] == 0, f"{label} unexpected loss before disposal")
            result[name].update({f"{group}.{key}": value for key, value in events.items()})
    return result


def _advance(previous: dict, current: dict, minima: dict, where: str, running: bool) -> None:
    """比较相邻快照，记录各设备运行期间最小增量。

    Args:
        previous: 上次采样值。 / Previous cumulative values.
        current: 同一会话本次采样值。 / Current values for the same session.
        minima: 就地更新的逐设备最小增量。 / Per-device minimum deltas updated in place.
        where: 用于定位停滞的两行。 / Source interval for diagnostics.
        running: 两行之间是否持续生成负载。 / Whether traffic generation spans both rows.

    Raises:
        ValueError: 累计计数回退或运行期间没有进展。 / Counter regression or stalled active interval.
    """
    for name, values in current.items():
        for key, value in values.items():
            prior = previous[name][key]
            change = value - prior
            _require(change >= 0, f"{where} {name} {key} regressed from {prior} to {value}")
            if running and key in _PROGRESS:
                _require(change > 0, f"{where} {name} {key} stalled at {value}")
                minima[name][key] = min(change, minima[name].get(key, change))


def _provenance(directory: Path, report: dict) -> dict:
    """附上同目录启动记录的构建标识。 / Identify the declared build without opening paths from the receipt.

    Args:
        directory: 本次采样目录。 / Single load directory.
        report: 终止报告，用于核对架构和时长。 / Terminal report used to match duration and architecture.

    Returns:
        声明的来源及启动文件摘要。短测可无启动记录。 / Declared build hashes or no receipt for short runs.

    Raises:
        ValueError: 长稳缺少启动记录或摘要格式无效。 / Missing long-load receipt or invalid digest.
    """
    receipts = [directory / name for name in ("start-receipt.json", "launch-receipt.json", "launch.json")
                if (directory / name).is_file()]
    if not receipts:
        _require(report["RequestedSeconds"] < 28_800, "missing long-load receipt")
        return {}
    _require(len(receipts) == 1, "ambiguous launch receipts")
    raw = receipts[0].read_bytes()
    receipt = json.loads(raw)
    fixed = receipts[0].name == "start-receipt.json"
    _require(receipt.get("scope") == _MODE if fixed else receipt.get("mode") == "software_simulation_only",
             "unexpected receipt scope")
    _require(receipt["requestedSeconds"] == report["RequestedSeconds"] and
             receipt.get("architecture", report["ProcessArchitecture"]).lower() == report["ProcessArchitecture"].lower(),
             "receipt duration or architecture mismatch")
    fields = {"sourceCommit": receipt["sourceCommit"], "consumerDllSha256": receipt["consumerDllSha256"],
              "packageReportSha256": receipt.get("packageReportSha256", receipt.get("candidateReportSha256"))}
    for key, value in fields.items():
        length = 40 if key == "sourceCommit" else 64
        _require(isinstance(value, str) and len(value) == length and re.fullmatch("[0-9a-fA-F]+", value),
                 f"invalid receipt {key}")
    return {"receiptSha256": hashlib.sha256(raw).hexdigest(), **fields}


def audit(directory: Path) -> dict:
    """只读核对单次完整软件负载的各个运行区间，不代替包验证或长稳资源判定。

    Args:
        directory: 包含原始采样和终止报告的目录。 / Directory with the original journal and terminal report.

    Returns:
        采样摘要、原资源判定和逐设备最小增量。 / Raw digests, recorded resource verdict and minimum deltas.

    Raises:
        OSError: 证据不可读。 / An input could not be read.
        ValueError: 记录不完整或至少一台设备停止收数。 / Incomplete observations or stalled device.
    """
    report_bytes = (directory / "report.json").read_bytes()
    report = json.loads(report_bytes)
    requested, elapsed, total = report["RequestedSeconds"], report["ActualSeconds"], report["ResourceRows"]
    _require(report["Mode"] == _MODE and report["Result"] == "PASS" and report["Failure"] is None
             and report["stoppedEarly"] is False and report["ResourcesReleased"] is True
             and type(requested) is int and type(elapsed) in (int, float) and math.isfinite(elapsed)
             and 2 <= requested <= elapsed and type(total) is int and (940 if requested >= 28_800 else 3) <= total <= 4096,
             "incomplete software load")
    _require((report["Devices"], report["PointsPerDevice"], report["NominalPollIntervalMilliseconds"]) == (20, 100, 100),
             "unexpected load topology or cadence")
    declared = _provenance(directory, report)
    minima = {name: {} for name in _DEVICES}
    digest = hashlib.sha256()
    sessions, previous = {}, {}
    count = 0
    last_time = max_gap = 0
    with (directory / "resources.jsonl").open("rb") as stream:
        for count, raw in enumerate(stream, 1):
            label = f"row {count}"
            digest.update(raw)
            try:
                row = json.loads(raw)
            except (json.JSONDecodeError, UnicodeError) as error:
                raise ValueError(f"{label} malformed resource record") from error
            resource = row["Resource"]
            seconds = resource["Seconds"]
            _require(count <= total and type(seconds) in (float, int) and math.isfinite(seconds)
                     and 0 <= seconds <= elapsed + 10
                     and (0 < seconds - last_time <= 61 if count > 1 else seconds <= 61),
                     f"{label} invalid sampling time or gap")
            draining = count == total
            if count == 1 or draining:
                expected = report["FinalResource" if draining else "InitialResource"]
                _require(resource == expected and (not draining or seconds >= elapsed), f"{label} report endpoint mismatch")
            # [AI-Note] 最后一行在两个消费者和命令任务退出后采集。只允许这一行停止增加交付数。
            # [AI-Note] Only the final sample follows both consumers and the command worker stopping.
            tasks = row["ThreadObservation"]
            expected_tasks = (3, 0, 3, 0, 0) if draining else (3, 3, 0, 0, 0)
            workers = _counters(tasks, ("ProbeTasksTotal", "ProbeTasksIncomplete", "ProbeTasksSucceeded",
                                        "ProbeTasksFaulted", "ProbeTasksCancelled"), label)
            _require(tuple(workers.values()) == expected_tasks, f"{label} unexpected probe worker state")
            identities, current = _polling(row["Devices"], label)
            if count == 1:
                sessions = identities
            _require(identities == sessions, f"{label} device session changed")
            for name, values in _subscriptions(row["Subscriptions"], sessions, label).items():
                current[name].update(values)
            if previous:
                _advance(previous, current, minima, f"rows {count - 1}-{count}", not draining)
                max_gap = max(max_gap, seconds - last_time)
            previous, last_time = current, seconds
    _require(count == total, "journal length differs from terminal report")
    _require(math.isclose(max_gap, report["MaximumResourceSampleGapSeconds"], abs_tol=1e-4),
             "maximum sampling gap differs from terminal report")
    final = _subscriptions(report["SubscriptionStatistics"], sessions, "report", disposed=True)
    _advance(previous, final, minima, "report", False)
    for name, values in final.items():
        for group in ("fast", "slow"):
            key = f"{group}.Delivered"
            _require(values[key] == previous[name][key], f"report {name} {key} changed after consumer exit")
        _require(values["fast.Delivered"] > values["slow.Delivered"], f"report {name} fast/slow delivery order")
    return {"scope": "software_simulation_device_liveness_only", "status": "PROGRESS_OBSERVED",
            "reportedResourceQualification": report["EightHourResourceQualification"],
            "declaredBuild": declared, "reportSha256": hashlib.sha256(report_bytes).hexdigest(),
            "resourcesSha256": digest.hexdigest(), "resourceRows": count, "runningIntervals": count - 2,
            "maxGapSeconds": max_gap, "minimumRunningDeltas": minima}


def main() -> int:
    """向标准输出写一份独立诊断，读取失败或停滞时返回非零。 / Emit JSON and return nonzero on invalid data or a stall."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path, help="软件负载输出目录 / Completed software load directory")
    args = parser.parse_args()
    try:
        result = audit(args.directory)
    except (OSError, ValueError, TypeError, AttributeError, KeyError, OverflowError) as error:
        print(json.dumps({"status": "LIVENESS_UNCONFIRMED", "error": str(error)}))
        return 1
    print(json.dumps(result, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
