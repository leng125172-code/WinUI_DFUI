#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Verify-CommunicationLongLoad.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-12
# 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 独立复核八小时软件负载记录的时长与采样完整性。
#                          Independently audit a completed eight-hour software-only load observation.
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
"""独立复核八小时软件负载记录的时长与采样完整性。 / Independently audit a completed eight-hour software-only load observation.
"""

import argparse
import hashlib
import json
import math
from pathlib import Path
from statistics import median
import sys


class Rejected(ValueError):
    """封装 Verify-CommunicationLongLoad.py 使用的 Rejected 数据和约束。 / Groups Rejected data and constraints for Verify-CommunicationLongLoad.py."""
    pass


def require(condition: bool, reason: str) -> None:
    """将不满足的前置条件作为核验失败报告，阻止继续使用无效输入。 / Stop validation on a failed precondition instead of consuming invalid input.

    Args:
        condition: require 调用所用的 condition。 / Condition supplied by the caller.
        reason: 失败或诊断时使用的说明。 / Context for diagnostics or failure reporting.

    Raises:
        Rejected: 输入或执行状态违反本步骤的约束。 / An input or runtime condition prevents this step from completing.
    """
    if not condition:
        raise Rejected(reason)


def read_json(path: Path) -> dict:
    """从输入读取结构化记录，后续核验仍需检查字段和来源。 / Decode the input record. Callers must still validate its fields and provenance.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.

    Returns:
        read_json 针对本次输入的结果。 / Result of read json for this input.
    """
    value = json.loads(path.read_text(encoding="utf-8-sig"))
    require(type(value) is dict, f"Expected a JSON object: {path}")
    return value


def sha256(path: Path) -> str:
    """按原始字节计算内容摘要，比较前不能擅自转换编码或换行。 / Hash the original bytes without normalizing encoding or line endings.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.

    Returns:
        供内容比对的摘要。 / Content digest for comparison.
    """
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def close(actual: float, expected: float, label: str) -> None:
    """为 Verify-CommunicationLongLoad.py 处理 close，结果仅对应当前输入。 / Handle close for the current Verify-CommunicationLongLoad.py inputs.

    Args:
        actual: close 调用所用的 actual。 / Actual supplied by the caller.
        expected: 用于独立比对的预期值。 / Reference value used for comparison.
        label: 失败或诊断时使用的说明。 / Context for diagnostics or failure reporting.
    """
    require(math.isfinite(actual) and math.isclose(actual, expected, rel_tol=1e-9, abs_tol=1e-4),
            f"Reported {label} differs from raw observations")


def audit(output: Path, package_report: Path, consumer_dll: Path, source_commit: str,
          architecture: str) -> dict:
    """核对 Verify-CommunicationLongLoad.py 的输入约束，检查范围包括 pid, StableObservationSeconds, Seconds, WorkingSet。 / Check Verify-CommunicationLongLoad.py invariants including pid, StableObservationSeconds, Seconds, WorkingSet.

    Args:
        output: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        package_report: audit 调用所用的 package_report。 / Package report supplied by the caller.
        consumer_dll: audit 调用所用的 consumer_dll。 / Consumer dll supplied by the caller.
        source_commit: audit 调用所用的 source_commit。 / Source commit supplied by the caller.
        architecture: 用于区分不同运行环境的标识。 / Target identity separating runtime environments.

    Returns:
        audit 针对本次输入的结果。 / Result of audit for this input.
    """
    launch_path = output / "launch-receipt.json"
    if not launch_path.is_file():
        launch_path = output / "launch.json"
    if not launch_path.is_file():
        launch_path = output / "start-receipt.json"
    launch = read_json(launch_path)
    report_path = output / "report.json"
    report = read_json(report_path)
    progress = read_json(output / "progress.json")
    require(launch.get("sourceCommit") == source_commit and len(source_commit) == 40,
            "Launch source commit differs from the requested source")
    require(launch.get("requestedSeconds") == 28_800,
            "Launch is not the fixed eight-hour software load")
    if launch_path.name == "start-receipt.json":
        require(launch.get("scope") == "software_simulation_only_no_vendor_or_field" and
                launch.get("command") == ["dotnet", str(consumer_dll.resolve()), "load",
                                          architecture, "28800", str(output.resolve())] and
                type(launch.get("pid")) is int and launch["pid"] > 0,
                "Start receipt does not identify the fixed software load process")
    else:
        require(launch.get("mode") == "software_simulation_only",
                "Launch is not the fixed eight-hour software load")
    expected_package_hash = launch.get("packageReportSha256", launch.get("candidateReportSha256"))
    require(expected_package_hash == sha256(package_report), "Package report differs from the launch receipt")
    package = read_json(package_report)
    require(package.get("result") == "PASS" and package.get("sourceCommit") == source_commit and
            package.get("worktreeDirty") is False and
            package.get("platform", "").lower() == architecture.lower() and
            package.get("consumer", {}).get("Result") == "PASS" and
            package.get("consumer", {}).get("ProcessArchitecture", "").lower() == architecture.lower(),
            "Package consumer is not a clean successful build of the requested source and architecture")
    require(launch.get("consumerDllSha256") == sha256(consumer_dll),
            "Consumer DLL differs from the launched artifact")
    require(launch.get("architecture", architecture).lower() == architecture.lower(),
            "Launch architecture differs from the requested architecture")

    elapsed = report.get("ActualSeconds")
    require(type(elapsed) in (float, int) and elapsed >= 28_800 and
            report.get("RequestedSeconds") == 28_800 and report.get("stoppedEarly") is False,
            "Eight-hour duration is incomplete")
    require(report.get("Result") == "PASS" and report.get("Failure") is None and
            report.get("EightHourResourceQualification") == "PASS" and
            report.get("Mode") == "software_simulation_only_no_vendor_or_field" and
            report.get("ProcessArchitecture", "").lower() == architecture.lower(),
            "Terminal report does not qualify the software load")
    require(progress.get("State") == "Completed" and progress.get("Result") == "PASS" and
            progress.get("EightHourResourceQualification") == "PASS", "Progress is not terminal and qualified")
    close(float(progress.get("ActualSeconds", -1)), elapsed, "progress duration")
    require(report.get("WarmupSeconds") == 3600 and
            report.get("StableObservationSeconds", -1) >= 25_200,
            "Warmup or stable observation interval is incomplete")
    close(float(report["StableObservationSeconds"]), elapsed - 3600, "stable duration")
    require(report.get("Devices") == 20 and report.get("PointsPerDevice") == 100 and
            report.get("NominalPollIntervalMilliseconds") == 100 and
            report.get("GlobalCommandIntervalSeconds") == 1,
            "Fixed load topology or nominal cadence changed")
    require(report.get("ResourcesReleased") is True and report.get("SubscriptionAccountingBalanced") is True and
            0 <= report.get("StopMilliseconds", -1) <= 10_000 and report.get("FinalLeases") == 0,
            "Stop or managed release did not qualify")
    for group, fields in {
        "FinalIo": ("Active", "Waiting"),
        "FinalCommandCapacity": ("Outstanding", "OutstandingBytes"),
        "FinalSampleHub": ("Streams", "Points", "Subscriptions", "ReservedBufferBytes"),
    }.items():
        require(all(report.get(group, {}).get(field) == 0 for field in fields),
                f"{group} did not return to zero")
    subscriptions = report.get("SubscriptionStatistics", [])
    require(len(subscriptions) == 60 and all(
        item.get("Disposed") is True and item.get("BufferedSamples") == 0 and
        item.get("BufferedBytes") == 0 and item.get("Offered", -1) ==
        item.get("Delivered", -2) + item.get("Coalesced", -2) + item.get("Dropped", -2)
        for item in subscriptions), "Subscription accounting or disposal differs")

    receipt_path = output / "command-receipts.jsonl"
    resource_path = output / "resources.jsonl"
    require(0 < receipt_path.stat().st_size <= 67_108_864 and
            0 < resource_path.stat().st_size <= 67_108_864, "Evidence files exceed the bounded observation budget")
    operation_ids: set[str] = set()
    count = 0
    previous_command_seconds = -1.0
    with receipt_path.open(encoding="utf-8-sig") as stream:
        for line in stream:
            item = json.loads(line)
            identity = item.get("OperationId")
            seconds = item.get("Seconds")
            require(type(identity) is str and identity not in operation_ids and
                    item.get("Stage") == "Acknowledged" and
                    item.get("DeviceId") in {f"load-{index}" for index in range(20)} and
                    type(seconds) in (float, int) and previous_command_seconds <= seconds <= elapsed + 10,
                    "Command receipt is duplicated, out of order or outside the load")
            operation_ids.add(identity)
            previous_command_seconds = seconds
            count += 1
    require(count >= 28_000 and all(report.get(field) == count for field in
            ("AcceptedCommands", "AcknowledgedCommands", "CommandReceipts")),
            "Command count or ACK receipt accounting differs")

    with resource_path.open(encoding="utf-8-sig") as stream:
        raw_rows = [json.loads(line) for line in stream]
    rows = [item.get("Resource", {}) for item in raw_rows]
    require(940 <= len(rows) <= 4096 and len(rows) == report.get("ResourceRows") and
            report.get("InitialResource") == rows[0] and report.get("FinalResource") == rows[-1],
            "Resource row count or endpoints differ")
    require(all(len(item.get("Devices", [])) == 20 and len(item.get("Subscriptions", [])) == 60 and
                item.get("Resource", {}).get("Subscriptions") == 60 and
                item.get("Resource", {}).get("ReservedBytes") <= 3_932_160 and
                item.get("CommandCapacity", {}).get("Outstanding", 999) <= 1 and
                item.get("Io", {}).get("Waiting", 999) <= 256
                for item in raw_rows), "Resource topology or budget changed")
    seconds = [item["Seconds"] for item in rows]
    gaps = [end - start for start, end in zip(seconds, seconds[1:])]
    require(seconds[0] >= 0 and seconds[-1] <= elapsed + 10 and all(gap > 0 for gap in gaps),
            "Resource time is not monotonic within the load")
    maximum_gap = max(gaps)
    require(maximum_gap <= 61, "Resource observation gap exceeds 61 seconds")
    close(float(report.get("MaximumResourceSampleGapSeconds", -1)), maximum_gap, "maximum sample gap")
    warm = [item for item in rows if item["Seconds"] >= 3600]
    require(len(warm) >= 20 and report.get("StableBaselineRows") == warm[:10] and
            report.get("StableEndRows") == warm[-10:], "Stable endpoint rows differ")
    first = warm[:10]
    last = warm[-10:]
    growth = median(item["WorkingSet"] for item in last) / median(item["WorkingSet"] for item in first) - 1
    close(float(report.get("MemoryGrowth", 999)), growth, "WorkingSet growth")
    require(growth <= 0.2 and median(item["Threads"] for item in last) <=
            median(item["Threads"] for item in first) and
            median(item["Handles"] for item in last) <= median(item["Handles"] for item in first),
            "Stable resource median increased past its limit")
    buckets: dict[int, list[int]] = {}
    for item in warm:
        buckets.setdefault(int((item["Seconds"] - 3600) / 1800), []).append(item["WorkingSet"])
    half_hour = [median(values) for _, values in sorted(buckets.items()) if len(values) >= 5]
    require(half_hour == report.get("RssHalfHourMedians"), "Half-hour memory medians differ")
    longest = streak = 1
    for prior, current in zip(half_hour, half_hour[1:]):
        streak = streak + 1 if current > prior else 1
        longest = max(longest, streak)
    require(longest < 6 and report.get("LongestStrictlyIncreasingMedianRun") == longest,
            "Sustained resource growth differs or exceeds the limit")
    require(report.get("PeakWorkingSetBytes") == max(item["WorkingSet"] for item in rows) and
            report.get("PeakThreads") == max(item["Threads"] for item in rows) and
            report.get("PeakHandlesOrFds") == max(item["Handles"] for item in rows),
            "Reported resource peaks differ from raw rows")
    require(report.get("InitialThreadObservation") == raw_rows[0].get("ThreadObservation") and
            report.get("LastThreadObservation") == raw_rows[-1].get("ThreadObservation"),
            "Thread observation endpoints differ")
    after = report.get("AfterTeardownThreadObservation", {})
    require(after.get("ProbeTasksIncomplete") == 0 and after.get("ResourcesReleased") is True and
            all(after.get(field) == 0 for field in ("OwnedSessions", "Scopes", "Leases",
                                                    "ActiveLifecycleCalls", "ActiveAbortCalls")),
            "Thread or session ownership remained after teardown")
    return {
        "status": "PASS_EIGHT_HOUR_SOFTWARE_ONLY_INDEPENDENT_AUDIT",
        "sourceCommit": source_commit,
        "architecture": architecture,
        "reportSha256": sha256(report_path),
        "consumerDllSha256": sha256(consumer_dll),
        "packageReportSha256": expected_package_hash,
        "actualSeconds": elapsed,
        "commandReceipts": count,
        "resourceRows": len(rows),
        "workingSetGrowth": growth,
        "baselineThreadsMedian": median(item["Threads"] for item in first),
        "finalThreadsMedian": median(item["Threads"] for item in last),
        "scope": "software_simulation_only_not_hsl_vendor_field_or_win11_acceptance",
    }


def main() -> int:
    """执行 Verify-CommunicationLongLoad.py 入口流程，汇总本次运行的输出和失败状态。 / Drive Verify-CommunicationLongLoad.py and report the outcome of this invocation.

    Returns:
        调用方用于判断执行结果的状态。 / Status for the invoking process.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
    """
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--package-report", required=True, type=Path)
    parser.add_argument("--consumer-dll", required=True, type=Path)
    parser.add_argument("--source-commit", required=True)
    parser.add_argument("--architecture", choices=("x64", "arm64"), required=True)
    parser.add_argument("--evidence", type=Path)
    args = parser.parse_args()
    try:
        result = audit(args.output, args.package_report, args.consumer_dll,
                       args.source_commit, args.architecture)
        if args.evidence is not None:
            require(not args.evidence.exists(), "Evidence output must be new")
            args.evidence.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
        print(json.dumps(result, separators=(",", ":")))
        return 0
    except (OSError, ValueError, KeyError, TypeError, OverflowError) as error:
        print(f"REJECT_EIGHT_HOUR_SOFTWARE_LOAD {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
