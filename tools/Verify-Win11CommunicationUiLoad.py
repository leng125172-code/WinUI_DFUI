#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Verify-Win11CommunicationUiLoad.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-14
# 修改记录 / History     : 2026-12-14 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 复核 Win11 演示程序的半小时界面心跳和模拟负载记录。
#                          Independently check the opt-in Win11 Demo's 30-minute simulation report.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
# 生成时间 / Generated   : 2026-12-14
# 核心职责 / Core Duty   : 按指定输入核对执行结果，并向调用方报告差异。
#                          Evaluate results against the supplied inputs and report discrepancies.
# 关键约束 / Constraints : 仅对当前输入与运行环境作结论，错误不得被当作成功。
#                          Scope results to the supplied inputs and environment. Propagate failures.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""复核 Win11 演示程序的半小时界面心跳和模拟负载记录。 / Independently check the opt-in Win11 Demo's 30-minute simulation report.
"""

import argparse
import hashlib
import json
import math
from pathlib import Path


def _number(value):
    """为 Verify-Win11CommunicationUiLoad.py 处理  number，结果仅对应当前输入。 / Handle  number for the current Verify-Win11CommunicationUiLoad.py inputs.

    Args:
        value: _number 调用所用的 value。 / Value supplied by the caller.

    Returns:
        _number 针对本次输入的结果。 / Result of  number for this input.
    """
    return isinstance(value, (int, float)) and not isinstance(value, bool) and math.isfinite(value)


def verify(report, command, process_id):
    """核对 Verify-Win11CommunicationUiLoad.py 的输入约束，检查范围包括 ActualSeconds, UiUpdates, MinimumUiIntervalMilliseconds, CommandsAccepted。 / Check Verify-Win11CommunicationUiLoad.py invariants including ActualSeconds, UiUpdates, MinimumUiIntervalMilliseconds, CommandsAccepted.

    Args:
        report: 待处理的原始输入，不能预先视作已通过。 / Original input whose validity must not be assumed.
        command: verify 调用所用的 command。 / Command supplied by the caller.
        process_id: verify 调用所用的 process_id。 / Process id supplied by the caller.

    Returns:
        verify 针对本次输入的结果。 / Result of verify for this input.
    """
    duration = int(command.removeprefix("communication-ui-load-"))
    reads = report.get("Reads")
    reads = reads if isinstance(reads, list) else []
    heartbeat = report.get("Heartbeat")
    heartbeat = heartbeat if isinstance(heartbeat, dict) else {}
    expected_devices = {f"ui-load-{index}" for index in range(20)}
    identities = [row.get("Id") for row in reads if isinstance(row, dict)]
    checks = {
        "application result": report.get("Result") == "PASS",
        "qualification": report.get("Qualification") == "20x100_10HZ_UI_AND_30_MINUTE_HEARTBEAT",
        "command": report.get("Command") == command and duration >= 1800,
        "process": report.get("ProcessId") == process_id and process_id > 0,
        "x64": report.get("ProcessArchitecture") == "X64",
        "workload shape": report.get("Devices") == 20 and report.get("PointsPerDevice") == 100
            and report.get("NominalPollMilliseconds") == 100,
        "duration": _number(report.get("ActualSeconds")) and report["ActualSeconds"] >= duration,
        "page stayed loaded": report.get("PageStayedLoaded") is True,
        "UI refresh cap": _number(report.get("UiUpdates")) and _number(report.get("ActualSeconds"))
            and 0 < report["UiUpdates"] <= report["ActualSeconds"] * 10 + 1,
        "UI refresh spacing": _number(report.get("MinimumUiIntervalMilliseconds"))
            and report["MinimumUiIntervalMilliseconds"] >= 100,
        "commands balanced": _number(report.get("CommandsAccepted"))
            and report.get("CommandsAccepted") == report.get("CommandsAcknowledged")
            and report["CommandsAccepted"] >= duration * 0.95,
        "stop bound": _number(report.get("StopMilliseconds"))
            and 0 <= report["StopMilliseconds"] <= 10_000,
        "resources released": report.get("ResourcesReleased") is True,
        "no failure": report.get("Failure") is None,
        "20 unique devices": len(reads) == 20 and set(identities) == expected_devices,
        "software-only label": "simulator" in str(report.get("Workload", "")).lower()
            and "no HSL" in str(report.get("Workload", "")),
        "heartbeat result": heartbeat.get("Result") == "PASS"
            and heartbeat.get("Qualification") == "30_MINUTE_UI_DISPATCHER",
        "heartbeat identity": heartbeat.get("Command") == f"communication-heartbeat-{duration}"
            and heartbeat.get("ProcessId") == process_id
            and heartbeat.get("ProcessArchitecture") == "X64",
        "heartbeat duration": heartbeat.get("RequestedSeconds") == duration
            and _number(heartbeat.get("ActualProducerSeconds"))
            and heartbeat["ActualProducerSeconds"] >= duration,
        "50 ms interval": heartbeat.get("IntervalMilliseconds") == 50
            and heartbeat.get("ExpectedTicks") == duration * 20,
        "heartbeat post accounting": _number(heartbeat.get("ObservedTicks"))
            and _number(heartbeat.get("SkippedWhilePending"))
            and _number(heartbeat.get("Posted"))
            and heartbeat["ObservedTicks"] == heartbeat["SkippedWhilePending"] + heartbeat["Posted"],
        "heartbeat tick accounting": _number(heartbeat.get("ObservedTicks"))
            and _number(heartbeat.get("MissingTicks"))
            and heartbeat["MissingTicks"] >= 0
            and heartbeat["ObservedTicks"] + heartbeat["MissingTicks"] >= duration * 20,
        "heartbeat execution": _number(heartbeat.get("Posted"))
            and heartbeat.get("Executed") == heartbeat.get("Posted")
            and heartbeat["Posted"] >= duration * 20 * 0.95,
        "heartbeat drained": heartbeat.get("CallbacksDrained") is True,
        "heartbeat p99": _number(heartbeat.get("P99DelayMilliseconds"))
            and heartbeat["P99DelayMilliseconds"] <= 100,
        "heartbeat maximum": _number(heartbeat.get("MaximumDelayMilliseconds"))
            and heartbeat["MaximumDelayMilliseconds"] <= 500,
        "same connection generation": _number(heartbeat.get("BeforeGeneration"))
            and heartbeat["BeforeGeneration"] > 0
            and heartbeat.get("AfterGeneration") == heartbeat.get("BeforeGeneration"),
        "collection advanced": _number(heartbeat.get("BeforeSamples"))
            and _number(heartbeat.get("AfterSamples"))
            and heartbeat["AfterSamples"] > heartbeat["BeforeSamples"],
        "environment recorded": bool(heartbeat.get("Machine")) and bool(heartbeat.get("OS"))
            and bool(heartbeat.get("Theme")) and bool(heartbeat.get("UICulture"))
            and _number(heartbeat.get("XamlRasterizationScale"))
            and heartbeat["XamlRasterizationScale"] > 0,
    }

    if "LockObserved" in report:
        checks["no application lock"] = report["LockObserved"] is False
    if "LockObserved" in heartbeat:
        checks["heartbeat no application lock"] = heartbeat["LockObserved"] is False

    for index, row in enumerate(reads):
        if not isinstance(row, dict):
            checks[f"read {index:02d}"] = False
            continue
        subscription = row.get("Subscription")
        subscription = subscription if isinstance(subscription, dict) else {}
        session = subscription.get("Session")
        session = session if isinstance(session, dict) else {}
        offered = subscription.get("Offered")
        delivered = subscription.get("Delivered")
        coalesced = subscription.get("Coalesced")
        dropped = subscription.get("Dropped")
        buffered = subscription.get("BufferedSamples")
        checks[f"read {index:02d}"] = (
            row.get("Id") in expected_devices
            and row.get("PointsObserved") == 100
            and _number(row.get("ReadHz")) and row["ReadHz"] >= 9
            and _number(row.get("Delivered")) and row["Delivered"] > 0
            and row["Delivered"] == delivered
            and session.get("DeviceId") == row.get("Id")
            and _number(session.get("Generation")) and session["Generation"] > 0
            and subscription.get("Completed") is True
            and subscription.get("Disposed") is True
            and subscription.get("Reading") is False
            and buffered == 0 and subscription.get("BufferedBytes") == 0
            and all(_number(value) and value >= 0 for value in (offered, delivered, coalesced, dropped))
            and offered == delivered + coalesced + dropped + buffered
        )

    return {"result": "PASS" if all(checks.values()) else "FAIL", "checks": checks}


def main():
    """执行 Verify-Win11CommunicationUiLoad.py 入口流程，汇总本次运行的输出和失败状态。 / Drive Verify-Win11CommunicationUiLoad.py and report the outcome of this invocation.

    Returns:
        调用方用于判断执行结果的状态。 / Status for the invoking process.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
    """
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--report", type=Path, required=True)
    parser.add_argument("--command", required=True)
    parser.add_argument("--process-id", type=int, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    if not args.command.startswith("communication-ui-load-") or not args.command.removeprefix("communication-ui-load-").isdigit():
        parser.error("--command must be communication-ui-load-<seconds>")
    raw = args.report.read_bytes()
    report = json.loads(raw)
    if not isinstance(report, dict):
        parser.error("--report must contain a JSON object")
    outcome = verify(report, args.command, args.process_id)
    read_rows = report.get("Reads") if isinstance(report.get("Reads"), list) else []
    heartbeat_info = report.get("Heartbeat") if isinstance(report.get("Heartbeat"), dict) else {}
    read_rates = [row["ReadHz"] for row in read_rows if isinstance(row, dict) and _number(row.get("ReadHz"))]
    outcome.update({"command": args.command, "processId": args.process_id,
                    "sourceReportSha256": hashlib.sha256(raw).hexdigest(),
                    "actualSeconds": report.get("ActualSeconds"),
                    "minimumReadHz": min(read_rates, default=None),
                    "uiUpdates": report.get("UiUpdates"),
                    "heartbeatP99Milliseconds": heartbeat_info.get("P99DelayMilliseconds"),
                    "heartbeatMaximumMilliseconds": heartbeat_info.get("MaximumDelayMilliseconds"),
                    "stopMilliseconds": report.get("StopMilliseconds")})
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(outcome, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(outcome["result"])
    return 0 if outcome["result"] == "PASS" else 2


if __name__ == "__main__":
    raise SystemExit(main())
