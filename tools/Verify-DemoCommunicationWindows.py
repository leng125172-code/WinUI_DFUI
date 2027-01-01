#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Verify-DemoCommunicationWindows.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-01
# 修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
# 功能说明 / Description : 核对 Win11 Demo 发布、实窗、审计和清理状态。
#                          Verify Win11 Demo publication, windows, audit and cleanup.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-01
# 核心职责 / Core Duty   : 只导出无用户信息的摘要和计数。
#                          Export counts and hashes without user information.
# 关键约束 / Constraints : 实窗心跳、短时诊断及其他进程不得拼接。
#                          Keep the full UI load separate from short diagnostics and other processes.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================from __future__ import annotations

import argparse
from contextlib import closing
from io import BytesIO
import json
from pathlib import Path
import runpy
import sqlite3
import tarfile
from tempfile import TemporaryDirectory
from zipfile import ZipFile

TOOLS = Path(__file__).resolve().parent
ART = TOOLS.parent / "docs/communication/evidence/3d807e7-win11"
SHARED = runpy.run_path(str(TOOLS / "Verify-GalleryCommunicationWindows.py"))
read, check = SHARED["read"], SHARED["check"]
digest, unique = SHARED["digest"], SHARED["unique"]
LOAD = "communication-ui-load-1800"
ORIGINALS = {
    "745": "0158210de9860ffdca9ffa9b0a031b719480e9c09168bc7817abe94ffb97aa73",
    "11116-exit": "4ecbdbdac132b352fc5b83c5d16c4eea5df8403762db6d696f55b9443f993d60",
    "7128-exit": "121c898c9a3c464d0d9968fabbb2f9e2dc8d96f2e90bc190def66585b537649b",
}
PIN = "1f85d1d872a1160252f0802d8ff8a18ce7ce940ab2ac7ad6d99e4d73129f0706"


def archive(root: Path, tag: str) -> dict:
    """归档须与复制的实验室原始文件逐字相符。 / Compare the retained lab files with the original tar."""
    raw = (root / f"evidence-{tag}.tar").read_bytes()
    check(digest(raw) == ORIGINALS[tag], "archive hash")
    with tarfile.open(fileobj=BytesIO(raw), mode="r:") as stream:
        files = unique((m.name, stream.extractfile(m).read()) for m in stream if m.isfile())
    folder = root / ("evidence-745" if tag == "745" else "post" + tag.split("-")[0])
    for name, value in files.items():
        check((folder / name).read_bytes() == value, "archive copy")
    return unique((Path(name).name, value) for name, value in files.items())


def audit(data: bytes) -> dict:
    """在私有临时副本只读核对六条审计动作。 / Check six audit actions using an immutable private copy."""
    with TemporaryDirectory() as tmp:
        # [AI-Note] WAL 模式的已关闭文件须按原文件格式只读打开。核对前已确认归档无待合并日志。
        # [AI-Note] Open the closed WAL-mode database as a file. The pinned archive has no outstanding journal.
        copy = Path(tmp) / "snapshot.db"
        copy.write_bytes(data)
        with closing(sqlite3.connect(copy.resolve().as_uri() + "?mode=ro&immutable=1", uri=True)) as db:
            db.execute("PRAGMA query_only=ON")
            check(db.execute("PRAGMA integrity_check").fetchall() == [("ok",)], "audit integrity")
            rows = dict(db.execute("SELECT action, COUNT(*) FROM dfui_audit_log "
                                   "WHERE action LIKE 'Communication.%' GROUP BY action"))
    check(rows == {f"Communication.{action}{suffix}": 1 for action in ("Connect", "Disconnect", "Reconnect")
                   for suffix in ("", ".Completed")}, "audit actions")
    return dict(actions=rows, databaseSha256=digest(data))


def environment(files: dict) -> dict:
    """核对实际 DPI、高对比度及恢复后的系统状态。 / Check actual DPI, high contrast and system restoration."""
    results = {}
    for key, dpi, high, compared in (
        ("before", 96, False, False), ("dark-100", 96, False, True), ("dark-125", 120, False, False),
        ("dark-restored", 96, False, True), ("hc-night", 96, True, False), ("hc-restored", 96, False, True),
    ):
        data = read(files[f"sys-{key}.json"])
        system = data["system"]
        check(data["processId"] == 11116 and data["baselineCompared"] is compared and not data["differences"]
              and system["windowDpi"] == dpi and system["highContrast"] is high and system["build"] == "26300"
              and system["uiCulture"] == "zh-CN", "system observation")
        if key != "before":
            for control in ("Connect", "Disconnect", "Reconnect", "LiveStatus", "BoundaryNotice"):
                elements = data["controls"]["DemoCommunication" + control]
                check(any(r["main"] and r["visible"] for r in elements), "visible controls")
        if compared:
            check(system == results["before"], "system restoration")
        results[key] = system
    return results


def check_load(files: dict, published: dict) -> None:
    """原始记录只允许替换机器名和会话随机标识。 / Limit redactions to the host label and session identifiers."""
    raw = read(files[LOAD + ".json"])
    raw["Heartbeat"]["Machine"] = "Win11-x64-lab"
    origin, renamed = set(), set()
    for a, b in zip(raw["Reads"], published["Reads"], strict=True):
        session = a["Subscription"]["Session"]
        origin.add(session["ConnectionId"])
        new_id = b["Subscription"]["Session"]["ConnectionId"]
        renamed.add(new_id)
        session["ConnectionId"] = new_id
    check(len(origin) == len(renamed) == 20 and origin.isdisjoint(renamed)
          and SHARED["canonical"](raw) == SHARED["canonical"](published), "load redactions")


def diagnostics(data: bytes) -> dict:
    """只读取诊断包的模拟通讯字段。 / Extract only simulator fields from diagnostics."""
    with ZipFile(BytesIO(data)) as zipped:
        check(len(zipped.namelist()) == 6, "diagnostic archive")
        entry = read(zipped.read("sources/demo-communication.json"))
    row = entry["subscription"]
    check(entry["driver"] == "managed-memory-simulator" and entry["fieldConnection"] is entry["writesEnabled"]
          is False and entry["hostGeneration"] == 2 and row["Delivered"] == row["Offered"] == 9998 and
          row["Dropped"] == row["Coalesced"] == row["Buffered"] == 0, "simulator diagnostics")
    return dict(sha256=digest(data), delivered=row["Delivered"], fieldConnection=False, writesEnabled=False)


def auxiliary(files: dict) -> dict:
    """分开核对短测、切页和工作站返回。 / Keep short diagnostics, page release and cached pages separate."""
    brief = []
    for seconds, scale in ((7, 1), (8, 1.25), (9, 1)):
        d = read(files[f"communication-heartbeat-{seconds}.json"])
        check(d["Result"] == "DIAGNOSTIC" and d["Qualification"] == "DURATION_BELOW_30_MINUTES"
              and d["ExpectedTicks"] == d["ObservedTicks"] == seconds * 20 and d["MissingTicks"] == 0
              and d["ProcessId"] == 11116 and d["Posted"] == d["Executed"] > 0 and d["Theme"] == "Dark"
              and d["XamlRasterizationScale"] == scale and d["AfterSamples"] > d["BeforeSamples"], "short check")
        brief.append(dict(seconds=seconds, scale=scale, theme=d["Theme"], posted=d["Posted"],
                          ticks=d["ObservedTicks"], skipped=d["SkippedWhilePending"], missing=0))
    checks = {}
    for name in ("baseline", "detached-dark", "return-dark", "detached-light", "return-light"):
        item = read(files[f"stations-{name}.json"])
        check(item["Result"] == "PASS" and item["Checks"] and all(v is True for v in item["Checks"].values()),
              "station page")
        checks[name] = len(item["Checks"])
    before = read(files["communication-lifetime-baseline.json"])
    after = read(files["communication-lifetime-detached.json"])
    check(before["Result"] == "BASELINE" and after["Result"] == "PASS" and before["ProcessId"] == after["ProcessId"] == 11116
          and before["Generation"] == after["BeforeGeneration"] == after["AfterGeneration"] == 2
          and before["Samples"] == after["BeforeSamples"] == 356 and after["AfterSamples"] == 7828
          and before["TimerRunning"] and all(after[k] is True for k in
          ("PreviousPageUnloaded", "PreviousRefreshTimerStopped", "PreviousPageCollected", "BackgroundCollectionContinued")),
          "page lifetime")
    return dict(diagnostics=brief, stations=checks, lifetime={k: v for k, v in after.items() if k != "Navigation"})


def replay(root: Path) -> dict:
    """从三次原始归档重放。 / Reconcile three separate archives without exporting desktop content."""
    mid = archive(root, "745")
    en, zh = archive(root, "11116-exit"), archive(root, "7128-exit")
    check(mid["application.txt"] == en["application.txt"] and
          en["application.txt"].decode().split()[:2] == ["11116", "en-US"] and
          zh["application.txt"].decode().split()[:2] == ["7332", "zh-CN"], "launch markers")
    modules = read(en["loaded.json"])
    check(modules == read(mid["loaded.json"]) == read(zh["loaded.json"]), "loaded modules")
    build = SHARED["check_build"](root, SHARED["REVISION"], modules, "Demo")
    login = read(zh["sys-login-en.json"])
    subset = read(zh["loaded-8992.json"])
    check(len(subset) == 7 and subset.items() <= modules.items() and login["processId"] == 8992
          and login["dllSha256"] == build["dllSha256"] and login["exeSha256"] == build["exeSha256"]
          and login["controls"]["LoginTabPassword"][0]["label"] == "Sign in with a password"
          and login["controls"]["LoginLanguageSelector"][0]["visible"], "language switch")
    report = read(en[LOAD + ".json"])
    check(mid[LOAD + ".json"] == en[LOAD + ".json"], "same process report")
    check_load(en, read((ART / (LOAD + ".json")).read_bytes()))
    compare = runpy.run_path(str(TOOLS / "Verify-Win11CommunicationObservations.py"))["check"]
    live = compare(root / "evidence-745", report, 328538, 20)
    check(live == read((ART / "observations.json").read_bytes()), "interactive capture ledger")
    pictures = {}
    for batch in (en, zh):
        for name, payload in batch.items():
            if name.endswith(".png"):
                width = int.from_bytes(payload[16:20], "big")
                height = int.from_bytes(payload[20:24], "big")
                SHARED["check_png"](payload, width, height)
                check(name not in pictures and width > 0 and height > 0, "desktop captures")
                pictures[name] = dict(width=width, height=height, sha256=digest(payload))
    return dict(source=SHARED["REVISION"], preview=SHARED["VERSION"], archives=ORIGINALS, build=build,
                loaded=modules, system=environment(en), diagnostics=diagnostics(en["dfui-g745-diagnostics.zip"]),
                auditEnglish=audit(en["dfui-local.db"]), auditChinese=audit(zh["dfui-local.db"]),
                extra=auxiliary(en), screenshots=pictures,
                portable={name: digest((ART / name).read_bytes().replace(b"\r\n", b"\n"))
                          for name in (LOAD + ".json", "review-1800.json", "observations.json")})


def validate(data: dict) -> None:
    """对公开数据重算 52 项条件并检查观测范围。 / Replay the 52 public checks and the observation bounds."""
    check(digest(SHARED["canonical"](data)) == PIN, "desktop receipt")
    for name, expected in data["portable"].items():
        check(digest((ART / name).read_bytes().replace(b"\r\n", b"\n")) == expected, "public files")
    report = read((ART / (LOAD + ".json")).read_bytes())
    outcome = read((ART / "review-1800.json").read_bytes())
    verify = runpy.run_path(str(TOOLS / "Verify-Win11CommunicationUiLoad.py"))["verify"]
    actual = verify(report, LOAD, 11116)
    check(outcome["checks"] == actual["checks"] and outcome["result"] == actual["result"] == "PASS"
          and len(actual["checks"]) == 52 and outcome["sourceReportSha256"] == data["portable"][LOAD + ".json"],
          "UI load")
    live = read((ART / "observations.json").read_bytes())
    validate_frames(live, report)


def validate_frames(live: dict, report: dict) -> None:
    """检查 19 次采集中读数和一次停止后空表。 / Verify 19 active readings followed by a cleared device table."""
    checks = live["observations"]
    check(live["process"] == report["ProcessId"] and live["keyDeliveryConfirmed"] is False
          and len(checks) == len({r["pngSha256"] for r in checks}) == 20
          and len({r["treeSha256"] for r in checks}) == 20, "UI summaries")
    ceiling = {item["Id"]: item["Delivered"] for item in report["Reads"]}
    previous = [0] * 20
    background = report["Heartbeat"]["BeforeSamples"]
    for i, row in enumerate(checks):
        check(row["index"] == i and row["background"] > background, "background sequence")
        background = row["background"]
        if i == 19:
            # [AI-Note] 停机后只显示汇总，逐台最终交付数由进程回执提供。
            # [AI-Note] The stopped view shows a summary. Final device totals come from the process report.
            check(row["deviceCounts"] == [] and row["delivered"] is None and
                  background >= report["Heartbeat"]["AfterSamples"], "stopped view")
            continue
        counts = row["deviceCounts"]
        check(len(counts) == 20 and row["delivered"] == sum(counts) and
              background <= report["Heartbeat"]["AfterSamples"] and
              all(previous[j] < n <= ceiling[f"ui-load-{j}"] for j, n in enumerate(counts)), "live device totals")
        previous = counts


def main() -> None:
    """默认重放公开数据，实验室复查还须比对原件。 / Replay public records by default or compare laboratory originals."""
    parser = argparse.ArgumentParser()
    parser.add_argument("--lab", type=Path)
    args = parser.parse_args()
    expected = read((ART / "desktop.json").read_bytes())
    validate(expected)
    if args.lab:
        check(replay(args.lab) == expected, "desktop replay")
    print("PASS" + (" archive replay" if args.lab else " portable replay") + " | Demo 52 checks, 20 observations")


if __name__ == "__main__":
    main()
