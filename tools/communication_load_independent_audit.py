#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : communication_load_independent_audit.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-13
# 修改记录 / History     : 2026-12-13 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 从原始采样值重新计算八小时软件负载的验收指标。
#                          Recalculate the software-only eight-hour load gate from raw evidence.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
# 生成时间 / Generated   : 2026-12-13
# 核心职责 / Core Duty   : 按指定输入核对执行结果，并向调用方报告差异。
#                          Evaluate results against the supplied inputs and report discrepancies.
# 关键约束 / Constraints : 仅对当前输入与运行环境作结论，错误不得被当作成功。
#                          Scope results to the supplied inputs and environment. Propagate failures.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""从原始采样值重新计算八小时软件负载的验收指标。 / Recalculate the software-only eight-hour load gate from raw evidence.

This audits an already terminated process. It never starts, stops, or resumes
the load, and it does not assert HSL/vendor/field/Win11 acceptance.
"""

import argparse
import hashlib
import json
import math
from pathlib import Path
from statistics import median


def sha256(path):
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


def lines(path):
    """为 communication load independent audit.py 处理 lines，结果仅对应当前输入。 / Handle lines for the current communication load independent audit.py inputs.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.

    Returns:
        lines 针对本次输入的结果。 / Result of lines for this input.

    Raises:
        ValueError: 输入或执行状态违反本步骤的约束。 / An input or runtime condition prevents this step from completing.
    """
    with path.open(encoding="utf-8") as stream:
        for line_number, line in enumerate(stream, 1):
            if line.strip():
                try:
                    yield json.loads(line)
                except json.JSONDecodeError as error:
                    raise ValueError(f"{path.name}:{line_number}: malformed JSON") from error


def near(left, right):
    """为 communication load independent audit.py 处理 near，结果仅对应当前输入。 / Handle near for the current communication load independent audit.py inputs.

    Args:
        left: near 调用所用的 left。 / Left supplied by the caller.
        right: near 调用所用的 right。 / Right supplied by the caller.

    Returns:
        near 针对本次输入的结果。 / Result of near for this input.
    """
    return math.isclose(left, right, rel_tol=1e-9, abs_tol=1e-6)


def audit(directory, package_override=None, dll_override=None):
    """核对 communication load independent audit.py 的输入约束，检查范围包括 packageReport, consumerDll, packageReportSha256, consumerDllSha256。 / Check communication load independent audit.py invariants including packageReport, consumerDll, packageReportSha256, consumerDllSha256.

    Args:
        directory: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        package_override: audit 调用所用的 package_override。 / Package override supplied by the caller.
        dll_override: audit 调用所用的 dll_override。 / Dll override supplied by the caller.

    Returns:
        audit 针对本次输入的结果。 / Result of audit for this input.
    """
    failures = []

    def require(condition, reason):
        """将不满足的前置条件作为核验失败报告，阻止继续使用无效输入。 / Stop validation on a failed precondition instead of consuming invalid input.

        Args:
            condition: require 调用所用的 condition。 / Condition supplied by the caller.
            reason: 失败或诊断时使用的说明。 / Context for diagnostics or failure reporting.
        """
        if not condition:
            failures.append(reason)

    receipt_path = directory / "start-receipt.json"
    if not receipt_path.exists():
        receipt_path = directory / "launch-receipt.json"
    receipt = json.loads(receipt_path.read_text(encoding="utf-8"))
    report_path = directory / "report.json"
    report = json.loads(report_path.read_text(encoding="utf-8"))
    package_path = package_override or Path(receipt["packageReport"])
    dll_path = dll_override or Path(receipt["consumerDll"])
    package = json.loads(package_path.read_text(encoding="utf-8"))
    report_hash = sha256(report_path)
    require(sha256(package_path).lower() == receipt["packageReportSha256"].lower(),
            "package report hash differs from start receipt")
    require(sha256(dll_path).lower() == receipt["consumerDllSha256"].lower(),
            "published consumer DLL hash differs from start receipt")
    require(package.get("sourceCommit") == receipt["sourceCommit"],
            "package source commit differs from start receipt")
    require(package.get("result") == "PASS" and package.get("worktreeDirty") is False,
            "fixed package build did not pass from a clean source")
    require(all(item.get("repositoryCommit") == receipt["sourceCommit"]
                for item in package.get("packages", [])) and len(package.get("packages", [])) == 4,
            "four real packages do not bind to the fixed source commit")
    require(report.get("Mode") == "software_simulation_only_no_vendor_or_field" and
            receipt.get("architecture", "").lower() == report.get("ProcessArchitecture", "").lower(),
            "simulation mode or process architecture mismatch")

    receipts = list(lines(directory / "command-receipts.jsonl"))
    operation_ids = [row.get("OperationId") for row in receipts]
    require(len(receipts) == len(set(operation_ids)) and all(operation_ids),
            "command operation IDs are missing or duplicated")
    require(all(row.get("Stage") == "Acknowledged" for row in receipts),
            "raw command receipt contains a non-ACK stage")
    require(len(receipts) == report.get("CommandReceipts") == report.get("AcceptedCommands") ==
            report.get("AcknowledgedCommands"), "raw command/ACK counts differ")
    require(len({row.get("DeviceId") for row in receipts}) == 20,
            "command receipts do not cover 20 devices")

    raw_resources = list(lines(directory / "resources.jsonl"))
    resources = [row["Resource"] for row in raw_resources]
    seconds = [row["Seconds"] for row in resources]
    require(len(resources) == report.get("ResourceRows") and len(resources) >= 20,
            "resource row count differs or is too small")
    require(all(later > earlier for earlier, later in zip(seconds, seconds[1:])),
            "resource timestamps do not increase")
    max_gap = max((later - earlier for earlier, later in zip(seconds, seconds[1:])), default=float("inf"))
    require(near(max_gap, report.get("MaximumResourceSampleGapSeconds", float("nan"))) and max_gap <= 61,
            "resource sampling gap differs or exceeds 61 seconds")
    require(resources[0] == report.get("InitialResource") and resources[-1] == report.get("FinalResource"),
            "terminal report does not bind first and final resource rows")

    warm = [row for row in resources if row["Seconds"] >= 3600]
    first, last = warm[:10], warm[-10:]
    require(first == report.get("StableBaselineRows") and last == report.get("StableEndRows"),
            "stable resource windows differ from raw observations")
    growth = median(row["WorkingSet"] for row in last) / median(row["WorkingSet"] for row in first) - 1
    buckets = {}
    for row in warm:
        buckets.setdefault(int((row["Seconds"] - 3600) / 1800), []).append(row["WorkingSet"])
    medians = [median(values) for values in buckets.values() if len(values) >= 5]
    streak = longest = 1
    for earlier, later in zip(medians, medians[1:]):
        streak = streak + 1 if later > earlier else 1
        longest = max(longest, streak)
    require(near(growth, report.get("MemoryGrowth", float("nan"))) and growth <= 0.2,
            "WorkingSet growth differs or exceeds 20 percent")
    require(len(medians) == len(report.get("RssHalfHourMedians", [])) and
            all(near(a, b) for a, b in zip(medians, report.get("RssHalfHourMedians", []))) and
            longest == report.get("LongestStrictlyIncreasingMedianRun") and longest < 6,
            "half-hour WorkingSet median trend differs or reaches six rising buckets")
    require(median(row["Threads"] for row in last) <= median(row["Threads"] for row in first) and
            median(row["Handles"] for row in last) <= median(row["Handles"] for row in first),
            "stable thread or handle median increased")

    requested = receipt["requestedSeconds"]
    actual = report.get("ActualSeconds", 0)
    require(requested >= 28_800 and report.get("RequestedSeconds") == requested and
            actual >= requested and report.get("stoppedEarly") is False,
            "process did not naturally complete its requested eight hours")
    require(report.get("Result") == "PASS" and
            report.get("EightHourResourceQualification") == "PASS" and
            report.get("Failure") is None, "terminal integrity or resource gate did not pass")
    require(report.get("Devices") == 20 and report.get("PointsPerDevice") == 100 and
            report.get("NominalPollIntervalMilliseconds") == 100 and
            len(report.get("ObservedDeviceReadHz", [])) == 20 and
            all(9.5 <= item["Hz"] <= 10.5 for item in report.get("ObservedDeviceReadHz", [])),
            "observed device/point/poll rate differs from the specified load")
    require(report.get("ResourcesReleased") is True and
            report.get("SubscriptionAccountingBalanced") is True and
            report.get("StopMilliseconds", float("inf")) <= 10_000,
            "stopping, release, or subscription accounting failed")
    require(report.get("FinalIo", {}).get("Active") == 0 and
            report.get("FinalIo", {}).get("Waiting") == 0 and
            report.get("FinalCommandCapacity", {}).get("Outstanding") == 0 and
            report.get("FinalCommandCapacity", {}).get("OutstandingBytes") == 0 and
            report.get("FinalSampleHub", {}).get("Streams") == 0 and
            report.get("FinalSampleHub", {}).get("Subscriptions") == 0 and
            report.get("FinalSampleHub", {}).get("ReservedBufferBytes") == 0 and
            report.get("FinalLeases") == 0,
            "final resource ownership did not drain to zero")
    subscriptions = report.get("SubscriptionStatistics", [])
    require(len(subscriptions) == 60 and all(
        item.get("Disposed") is True and item.get("BufferedSamples") == 0 and
        item.get("Offered") == item.get("Delivered") + item.get("Coalesced") + item.get("Dropped")
        for item in subscriptions), "raw subscription accounting or disposal failed")

    return {
        "status": "PASS_EIGHT_HOUR_SOFTWARE_ONLY_INDEPENDENT_AUDIT" if not failures
                  else "REJECT_EIGHT_HOUR_SOFTWARE_LOAD",
        "sourceCommit": receipt["sourceCommit"],
        "architecture": receipt["architecture"],
        "reportSha256": report_hash,
        "consumerDllSha256": receipt["consumerDllSha256"],
        "packageReportSha256": receipt["packageReportSha256"],
        "actualSeconds": actual,
        "commandReceipts": len(receipts),
        "resourceRows": len(resources),
        "workingSetGrowth": growth,
        "longestRisingMedianRun": longest,
        "maximumResourceGapSeconds": max_gap,
        "failures": failures,
        "scope": "software_simulation_only_not_hsl_vendor_field_or_win11_acceptance"
    }


def main():
    """执行 communication load independent audit.py 入口流程，汇总本次运行的输出和失败状态。 / Drive communication load independent audit.py and report the outcome of this invocation.

    Raises:
        SystemExit: 输入或执行状态违反本步骤的约束。 / An input or runtime condition prevents this step from completing.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
    """
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("run_directory", type=Path)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--package-report", type=Path,
                        help="exact reviewed report for historical receipts without an artifact path")
    parser.add_argument("--consumer-dll", type=Path,
                        help="exact published DLL for historical receipts without an artifact path")
    args = parser.parse_args()
    result = audit(args.run_directory, args.package_report, args.consumer_dll)
    output = json.dumps(result, ensure_ascii=False, indent=2) + "\n"
    if args.output:
        args.output.write_text(output, encoding="utf-8")
    print(output, end="")
    raise SystemExit(0 if result["status"].startswith("PASS_") else 1)


if __name__ == "__main__":
    main()
