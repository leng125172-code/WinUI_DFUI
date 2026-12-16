#!/usr/bin/env python3
"""Recalculate the software-only eight-hour load gate from raw evidence.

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
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def lines(path):
    with path.open(encoding="utf-8") as stream:
        for line_number, line in enumerate(stream, 1):
            if line.strip():
                try:
                    yield json.loads(line)
                except json.JSONDecodeError as error:
                    raise ValueError(f"{path.name}:{line_number}: malformed JSON") from error


def near(left, right):
    return math.isclose(left, right, rel_tol=1e-9, abs_tol=1e-6)


def audit(directory, package_override=None, dll_override=None):
    failures = []

    def require(condition, reason):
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
