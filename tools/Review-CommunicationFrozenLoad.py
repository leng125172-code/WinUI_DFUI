#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Review-CommunicationFrozenLoad.py
# 项目/模块 / Module      : WinUI.DFUI.Communication
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-30
# 修改记录 / History     : 2026-12-30 Codex 首次独立复算 / Initial independent review
#                          2027-01-02 Codex 核对每批独立输入与原有结论 / Bind each input set and preserve its verdict
# 功能说明 / Description : 从已结束的八小时软件负载原件复算线程及计数。
#                          Recompute thread medians and counters for one completed software run.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2026-12-30
# 核心职责 / Core Duty   : 保留原始失败状态，独立验证固定窗口及完整性。
#                          Retain the failed verdict and independently verify fixed windows and integrity.
# 关键约束 / Constraints : 仅读取指定原件及 Git 对象，不运行消费者或签发资格。
#                          Read only designated inputs and Git objects. Never launch a load or certify it.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""只输出本批脱敏复算结果。 / Emit only this run's sanitized reconstruction."""
import argparse
from collections import Counter, defaultdict
from hashlib import sha256
from itertools import pairwise
import json
from pathlib import Path
from statistics import median
import re
import subprocess
import sys
from uuid import UUID
from zipfile import ZipFile

IDS = [f"load-{n}" for n in range(20)]
REJECTED = "FAIL_OR_REQUIRES_REVIEW"


def check(condition, label):
    """即使 Python 启用优化也要拒绝错配。 / Reject mismatches even under Python optimization."""
    if not condition:
        raise ValueError(label)


def digest(path):
    """按原始字节比对。 / Hash exact file bytes."""
    check(path.is_file() and not path.is_symlink(), "file")
    return sha256(path.read_bytes()).hexdigest()


def read(path):
    """读取一份完整回执。 / Read a complete receipt."""
    check(path.is_file() and not path.is_symlink(), "receipt file")
    return json.loads(path.read_bytes())


def verify_inputs(folder, repo, launch, revision, manifest_hash, cycles):
    """同时核对 49 个输入、发布组件、原包及固定提交。 / Match the 49 inputs, modules, archives and revision.

    folder 和 repo 分别定位原件和 Git 对象，launch 为该进程启动记录。
    folder and repo locate the captured bytes and Git objects. launch is the process receipt.
    revision、manifest_hash 和 cycles 须来自启动前选定的批次，返回该批次摘要。
    Supply revision, manifest_hash and cycles from the selected batch. Return its verified digests.
    """
    check(re.fullmatch(r"[0-9a-f]{40}", revision) and re.fullmatch(r"[0-9a-f]{64}", manifest_hash)
          and type(cycles) is int and 20 <= cycles <= 100, "input identity")
    check(digest(folder / "manifest.json") == manifest_hash == launch["manifestSha256"], "manifest")
    manifest = read(folder / "manifest.json")
    files = manifest["files"]
    check(isinstance(files, dict) and all(not Path(k).is_absolute() and ".." not in Path(k).parts and
          (folder / k).resolve() == folder / k for k in files), "input location")
    check(len(files) == 49 and all(digest(folder / name) == value for name, value in files.items()), "input hashes")
    check(set(files) == {x.relative_to(folder).as_posix() for x in folder.rglob("*")
                         if x.is_file() and x.relative_to(folder).parts[0] not in ("load", "manifest.json")}, "input set")
    package = read(folder / "report.json")
    check(package["sourceCommit"] == launch["sourceCommit"] == manifest["sourceCommit"] == revision and
          package["worktreeDirty"] is False and package["result"] == "PASS" and package["committedInputBytesVerified"]
          and files["report.json"] == launch["packageReportSha256"] and
          files["publish/CommunicationPackageConsumer.dll"] == launch["consumerDllSha256"], "package origin")
    sources = {r["path"]: r["sha256"] for r in package["consumerSources"]}
    sources["tools/Verify-CommunicationLongLoad.py"] = files["audit.py"]
    expected_sources = {"tools/communication-package-consumer/" + n + ".cs" for n in
                        ("CommunicationLifecycleProbe", "CommunicationLoadProbe", "CommunicationPdbProbe", "Program")}
    check(sources.keys() == expected_sources | {"tools/Verify-CommunicationLongLoad.py"}, "pinned source paths")
    for name, expected in sources.items():
        source = subprocess.check_output(["git", "--no-replace-objects", "-C", repo, "cat-file", "blob", revision + ":" + name])
        check(sha256(source).hexdigest() == expected, "consumer source or audit")
    check(len(sources) == 5 and len(package["consumerSources"]) == len(package["packages"]) == 4, "consumer and package count")
    check({r["id"] for r in package["packages"]} ==
          {"WinUI.DFUI.Communication" + suffix for suffix in ("", ".Abstractions", ".TestKit", ".Simulator")},
          "SDK package set")
    libraries = {}
    for item in package["packages"]:
        name = item["id"] + ".dll"
        check(item["version"] == manifest["version"] and item["repositoryCommit"] == revision and
              files["feed/" + item["file"]] == item["sha256"] and
              files["feed/" + item["symbolFile"]] == item["symbolSha256"], "NuGet")
        with ZipFile(folder / "feed" / item["file"]) as z:
            binary, = [k for k in z.namelist() if k.endswith("/" + name)]
            check(sha256(z.read(binary)).hexdigest() == files["publish/" + name] == item["assemblySha256"], "DLL")
        libraries[item["id"]] = item["sha256"]
    lifecycle = package["lifecycle"]
    check(lifecycle["Result"] == "PASS" and lifecycle["ResourcesReleased"] and lifecycle["CommandsBalanced"] and
          lifecycle["CompletedCycles"] == cycles and lifecycle["HostsPerCycle"] == 2 and
          lifecycle["CreatedSessions"] == lifecycle["DisposedSessions"] == 40 * cycles and
          lifecycle["AcceptedCommands"] == lifecycle["AcknowledgedCommands"] + lifecycle["IndeterminateCommands"],
          "separate lifecycle")
    return dict(commit=revision, version=manifest["version"], sdk=package["sdkVersion"], count=len(files),
                manifest=manifest_hash, packages=libraries, report=files["report.json"],
                consumer=launch["consumerDllSha256"], audit=files["audit.py"],
                lifecycle={k: lifecycle[k] for k in ("CompletedCycles", "HostsPerCycle", "CreatedSessions",
                           "DisposedSessions", "AcceptedCommands", "AcknowledgedCommands", "IndeterminateCommands")})


def commands(path, report):
    """逐行校验唯一操作、确认时间、轮换顺序与最终计数。 / Check unique operations, ACK timing, rotation and totals."""
    ids, counts, previous = set(), Counter(), -1
    with path.open(encoding="utf-8") as stream:
        for i, line in enumerate(stream):
            row = json.loads(line)
            uid = UUID(row["OperationId"])
            check(uid.version == 4 and uid not in ids and row["DeviceId"] == IDS[i % 20] and
                  row["Stage"] == "Acknowledged" and previous <= row["Seconds"] <= report["ActualSeconds"] + 10,
                  "command")
            ids.add(uid)
            previous = row["Seconds"]
            counts[row["DeviceId"]] += 1
    check(counts == dict.fromkeys(IDS, 1440) and all(report[k] == len(ids) for k in
          ("AcceptedCommands", "AcknowledgedCommands", "CommandReceipts")), "ACK totals")
    return dict(unique=len(ids), perDevice=1440, lastSeconds=previous)


def subscriptions(stats, terminal):
    """核对三组各 20 个订阅，每条观测与停机后单独结账。 / Reconcile three groups at each snapshot and after disposal."""
    check(len(stats) == 60, "subscription count")
    for i, item in enumerate(stats):
        check(item["Session"]["DeviceId"] == IDS[i % 20] and item["Session"]["Generation"] == 1 and
              item["Offered"] == sum(item[k] for k in ("Delivered", "Coalesced", "Dropped", "BufferedSamples")) and
              item["PeakBufferedSamples"] <= (50 if i >= 40 else 128) and item["PeakBufferedBytes"] <= 65536,
              "subscription identity or accounting")
        if terminal:
            check(item["Disposed"] and item["Completed"] and not item["Reading"] and
                  item["BufferedSamples"] == item["BufferedBytes"] == 0, "release")


def snapshots(rows):
    """核对采样行中的所有设备和订阅归属。 / Check every device and subscription owner in each sample."""
    sessions = [d["Owner"]["Session"] for d in rows[0]["Devices"]]
    check(len(sessions) == 20 and len({s["ConnectionId"] for s in sessions}) == 20, "sessions")
    for row in rows:
        devices, subs, obs = row["Devices"], row["Subscriptions"], row["ThreadObservation"]
        check(row["SampleHub"]["AcceptedSamples"] == row["Resource"]["PublishedSamples"] and
              row["SampleHub"]["RejectedSessionBatches"] == row["SampleHub"]["RejectedSequenceSamples"] ==
              row["SampleHub"]["RejectedPointBatches"] == 0, "sample hub")
        check([d["DeviceId"] for d in devices] == IDS and [d["Owner"]["Session"] for d in devices] == sessions and
              [s["Session"] for s in subs] == sessions * 3, "generation")
        for d in devices:
            owner, poll = d["Owner"], d["Polling"]
            check(d["HasScope"] and d["HasLease"] and owner["HasOwnedSession"] and
                  owner["CreateCalls"] == owner["OpenCalls"] == 1 and
                  not (owner["Failures"] or owner["DiagnosticFailures"] or owner["Faults"]) and
                  poll["PublishedSamples"] == poll["PublishedBatches"] * 100 and
                  poll["Attempts"] - poll["PublishedBatches"] in (0, 1), "device")
        check(row["Resource"]["Threads"] == obs["ProcessThreads"] and
              row["Resource"]["Subscriptions"] == 60 and row["Resource"]["ReservedBytes"] == 3932160 and
              all(obs[k] == 20 for k in ("OwnedSessions", "Scopes", "Leases", "PollingLoopsStarted",
                                        "CommandLoopsStarted")) and obs["ActiveLifecycleCalls"] == obs["ActiveAbortCalls"] == 0
              and row["CommandCapacity"]["Outstanding"] <= 1 and row["Io"]["Waiting"] <= 256, "budget")
        subscriptions(subs, False)
    return sessions


def counters(rows, report, sessions):
    """区分流量停止前的采样与宿主关闭后的计数。 / Separate final pre-stop snapshots from post-release totals."""
    last = rows[-1]
    check(all(d["Commands"]["Accepted"] == d["Commands"]["Completed"] == 1440 and
              d["Commands"]["Rejected"] == 0 for d in last["Devices"]), "device commands")
    check(last["CommandsAccepted"] == last["CommandsAcknowledged"] == last["Receipts"] == 28800, "command rows")
    stats = report["SubscriptionStatistics"]
    subscriptions(stats, True)
    check([s["Session"] for s in stats] == sessions * 3, "final binding")
    hub, io, cmd = report["FinalSampleHub"], report["FinalIo"], report["FinalCommandCapacity"]
    check(hub["Closed"] and all(hub[k] == 0 for k in ("Streams", "Points", "Subscriptions", "ReservedBufferBytes",
          "RejectedSessionBatches", "RejectedSequenceSamples", "RejectedPointBatches", "RejectedRegistrations"))
          and cmd["Outstanding"] == cmd["OutstandingBytes"] == cmd["Rejected"] == 0 and cmd["Accepted"] == 28800 and
          io["Active"] == io["SynchronousActive"] == io["Waiting"] == io["Rejected"] == 0 and
          report["FinalLeases"] == 0 and report["ResourcesReleased"] and report["SubscriptionAccountingBalanced"],
          "final resources")
    groups = {}
    for n, kind in enumerate(("fast", "slow", "fifo")):
        group = stats[n * 20:n * 20 + 20]
        groups[kind] = {k: sum(item[k] for item in group) for k in ("Offered", "Delivered", "Coalesced", "Dropped")}
        check(groups[kind]["Offered"] + hub["UnobservedSamples"] == hub["AcceptedSamples"], "fan-out")
    hz = [r["Hz"] for r in report["ObservedDeviceReadHz"]]
    check(len(hz) == 20 and all(9.99 < rate < 10.01 for rate in hz), "observed cadence")
    return dict(groups=groups, minHz=min(hz), maxHz=max(hz), accepted=hub["AcceptedSamples"],
                unobserved=hub["UnobservedSamples"], lastSampled=last["Resource"]["PublishedSamples"],
                ioPeak=io["PeakActive"], maxObservedWaiting=max(x["Io"]["Waiting"] for x in rows),
                commandPeak=cmd["PeakOutstanding"], commandPeakBytes=cmd["PeakOutstandingBytes"])


def trends(rows, report):
    """复算固定首末十行和半小时分组，保留末次排空采样。
    Recompute fixed ten-row endpoints and half-hour buckets including the final drain capture.
    """
    resources = [row["Resource"] for row in rows]
    check(940 <= len(rows) == report["ResourceRows"] <= 4096 and resources[0] == report["InitialResource"] and
          resources[-1] == report["FinalResource"], "samples")
    gaps = [b["Seconds"] - a["Seconds"] for a, b in pairwise(resources)]
    check(min(gaps) > 0 and max(gaps) == report["MaximumResourceSampleGapSeconds"], "sampling gap")
    points = []
    for row in rows:
        sample = row["Resource"]
        t = row["ThreadObservation"]
        # [AI-Note] 差值仅为非原子计数之差，并无系统线程身份。
        # [AI-Note] This difference of non-atomic counters carries no OS thread identity.
        points.append(dict(sample, Pool=t["PoolThreads"], Difference=sample["Threads"] - t["PoolThreads"],
                           Pending=t["PoolPending"], Fragmented=row["Gc"]["FragmentedBytes"]))
    stable = [p for p in points if p["Seconds"] >= 3600]
    check(len(stable) >= 20, "stable rows")
    first, last = stable[:10], stable[-10:]
    check([r for r in resources if r["Seconds"] >= 3600][:10] == report["StableBaselineRows"] and
          resources[-10:] == report["StableEndRows"], "endpoint windows")
    def measures(field):
        """分开统计瞬时量、峰值和中位数。 / Separate instantaneous samples, peaks and medians."""
        return [points[0][field], points[-1][field], max(x[field] for x in points),
                median(x[field] for x in first), median(x[field] for x in last)]
    metrics = {key: measures(key) for key in ("WorkingSet", "ManagedBytes", "PrivateBytes", "Fragmented", "Threads",
               "Pool", "Difference", "Pending", "Handles", "Subscriptions", "ReservedBytes")}
    for field, key in (("Threads", "PeakThreads"), ("Handles", "PeakHandlesOrFds"), ("WorkingSet", "PeakWorkingSetBytes")):
        check(metrics[field][2] == report[key], "peaks")
    growth = metrics["WorkingSet"][4] / metrics["WorkingSet"][3] - 1
    buckets = defaultdict(list)
    for p in stable:
        buckets[int((p["Seconds"] - 3600) / 1800)].append(p)
    medians = {k: [median(x[k] for x in group) for group in buckets.values() if len(group) >= 5]
               for k in ("WorkingSet", "Threads", "Pool", "Difference")}
    streak = longest = 1
    for a, b in pairwise(medians["WorkingSet"]):
        streak = streak + 1 if b > a else 1
        longest = max(longest, streak)
    check(medians["WorkingSet"] == report["RssHalfHourMedians"] and longest == report["LongestStrictlyIncreasingMedianRun"]
          and growth == report["MemoryGrowth"], "trend")
    reasons = dict(memory=growth <= .2, increasingRun=longest < 6, sampleGap=max(gaps) <= 61,
                   threads=metrics["Threads"][4] <= metrics["Threads"][3],
                   handles=metrics["Handles"][4] <= metrics["Handles"][3])
    verify_verdict(report["EightHourResourceQualification"], reasons)
    endpoints = [{k: [x[k] for x in group] for k in ("Threads", "Pool")} for group in (first, last)]
    peak = next(p for p in points if p["Threads"] == metrics["Threads"][2])
    return dict(peakThreadSeconds=peak["Seconds"], poolAtPeak=peak["Pool"], rows=len(rows),
                warmRows=len(rows) - len(stable), stableRows=len(stable), gap=max(gaps), metrics=metrics,
                endpoints=endpoints, windows=[[g[0]["Seconds"],g[-1]["Seconds"]] for g in (first,last)],
                halfHours=medians, bucketSizes=[len(v) for v in buckets.values()], growth=growth,
                longest=longest, pendingSamples=sum(p["Pending"] > 0 for p in points), gates=reasons)


def verify_verdict(verdict: str, gates: dict) -> None:
    """原件结论必须与全部门槛一致。 / Require the original verdict to agree with all checks.

    verdict 是终态标志，gates 由原始时间序列重算。缺项、错判或类型不符时抛出 ValueError。
    verdict is the original terminal flag. Reject missing, mistyped or conflicting recomputed gates.
    """
    check(set(gates) == {"memory", "increasingRun", "sampleGap", "threads", "handles"} and
          all(type(value) is bool for value in gates.values()), "resource checks")
    check(verdict == ("PASS" if all(gates.values()) else REJECTED), "resource verdict")


def review(folder, repo, revision, manifest_hash, cycles):
    """输入已结束的归档和只读仓库，返回无身份字段的复算记录。错配抛错。
    Given a finished archive and read-only checkout, return a de-identified reconstruction or raise on mismatch.

    folder 和 repo 定位原件与仓库，revision、manifest_hash 和 cycles 在启动前固定。
    folder and repo locate raw files and the repository. Bind revision, manifest_hash and cycles before launch.
    """
    data = folder / "load"
    check(data.is_dir() and not data.is_symlink() and (data / "exit.json").is_file(), "finished run required")
    check(all(file.is_file() and not file.is_symlink() for file in data.iterdir()), "terminal files")
    launch = read(data / "start-receipt.json")
    origin = verify_inputs(folder, repo, launch, revision, manifest_hash, cycles)
    report, status = read(data / "report.json"), read(data / "exit.json")
    progress = read(data / "progress.json")
    passed = report["EightHourResourceQualification"] == "PASS"
    check(type(status["process"]) is int and type(status["audit"]) is int and
          status["process"] == 0 and status["audit"] == (0 if passed else 1) and status["frozenInputsIntact"] is True and
          progress["State"] == "Completed" and progress["Result"] == report["Result"] and
          progress["ActualSeconds"] == report["ActualSeconds"] and
          report["Result"] == "PASS" and report["Failure"] is None and report["stoppedEarly"] is False and
          report["EightHourResourceQualification"] == progress["EightHourResourceQualification"]
          and report["Mode"] == "software_simulation_only_no_vendor_or_field" and report["RequestedSeconds"] == 28800
          and report["ActualSeconds"] >= 28800 and report["WarmupSeconds"] == 3600 and
          report["StableObservationSeconds"] == report["ActualSeconds"] - 3600 and report["StopMilliseconds"] <= 10000
          and report["Devices"] == 20 and report["PointsPerDevice"] == report["NominalPollIntervalMilliseconds"] == 100
          and report["GlobalCommandIntervalSeconds"] == 1, "terminal report")
    check(all(0 < (data / f).stat().st_size <= 67108864 for f in ("command-receipts.jsonl", "resources.jsonl")),
          "evidence size")
    check(report["StableObservationSeconds"] >= 25200 and launch["auditSha256"] == origin["audit"] and
          report["ProcessArchitecture"] == "X64" and launch["requestedSeconds"] == report["RequestedSeconds"],
          "platform or duration")
    required = {"exit.json", "start-receipt.json", "progress.json", "report.json", "process.log",
                "independent-audit.log", "command-receipts.jsonl", "resources.jsonl"}
    if passed:
        required.add("independent-audit.json")
        auditor = read(data / "independent-audit.json")
        check(auditor["status"] == "PASS_EIGHT_HOUR_SOFTWARE_ONLY_INDEPENDENT_AUDIT" and
              auditor["sourceCommit"] == revision and auditor["consumerDllSha256"] == origin["consumer"] and
              auditor["packageReportSha256"] == origin["report"] and
              auditor["reportSha256"] == digest(data / "report.json"), "independent evidence")
    check({f.name for f in data.iterdir()} == required, "terminal file set")
    receipts = commands(data / "command-receipts.jsonl", report)
    with (data / "resources.jsonl").open(encoding="utf-8") as stream:
        rows = [json.loads(line) for line in stream]
    sessions = snapshots(rows)
    after = report["AfterTeardownThreadObservation"]
    check(after["SupervisorCompleted"] and after["ResourcesReleased"] and
          after["ProbeTasksSucceeded"] == after["ProbeTasksTotal"] == 3 and all(after[k] == 0 for k in
          ("ProbeTasksIncomplete", "ProbeTasksFaulted", "ProbeTasksCancelled", "OwnedSessions", "Scopes", "Leases",
           "PollingReadsActive", "ActiveLifecycleCalls", "ActiveAbortCalls")), "teardown")
    check(report["InitialThreadObservation"] == rows[0]["ThreadObservation"] and
          report["LastThreadObservation"] == rows[-1]["ThreadObservation"], "thread records")
    resources = trends(rows, report)
    if passed:
        check(auditor["commandReceipts"] == receipts["unique"] and auditor["resourceRows"] == len(rows)
              and auditor["workingSetGrowth"] == resources["growth"] and auditor["actualSeconds"] == report["ActualSeconds"]
              and auditor["baselineThreadsMedian"] == resources["metrics"]["Threads"][3]
              and auditor["finalThreadsMedian"] == resources["metrics"]["Threads"][4], "auditor totals")
    return dict(inputs=origin, evidence={f.name: digest(f) for f in sorted(data.iterdir())},
                outcome={k: report[k] for k in ("StartedUtc", "EndedUtc", "ActualSeconds", "WarmupSeconds",
                "StableObservationSeconds", "LogicalProcessors", "DotnetVersion", "ProcessArchitecture", "Result",
                "EightHourResourceQualification", "TrafficDrainMilliseconds", "StopMilliseconds", "HostTeardownMilliseconds")},
                exits=[status["process"], status["audit"]], commands=receipts, samples=counters(rows, report, sessions),
                resources=resources, after=after)


def main() -> int:
    """按原门槛输出复算结果。拒收为 1，输入错误为 2。 / Return 1 for a rejection or 2 for invalid evidence."""
    parser = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--source-commit", required=True)
    parser.add_argument("--manifest-sha256", required=True)
    parser.add_argument("--cycles", type=int, required=True)
    args = parser.parse_args()
    try:
        result = review(args.folder.resolve(strict=True), Path(__file__).resolve().parents[1], args.source_commit,
                        args.manifest_sha256, args.cycles)
    except (KeyError, IndexError, ValueError, TypeError, ArithmeticError, OSError, subprocess.CalledProcessError) as error:
        print("Invalid load evidence", type(error).__name__, str(error), file=sys.stderr)
        return 2
    print(json.dumps(result, sort_keys=True, ensure_ascii=True, indent=2))
    return 0 if result["outcome"]["EightHourResourceQualification"] == "PASS" else 1


if __name__ == "__main__":
    raise SystemExit(main())
