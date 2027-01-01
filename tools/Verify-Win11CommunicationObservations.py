#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Verify-Win11CommunicationObservations.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-01
# 修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
# 功能说明 / Description : 逐次核对英文通讯页的负载显示与应用报告。
#                          Reconcile English load-page observations with the application report.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-01
# 核心职责 / Core Duty   : 核对进程、窗口、会话、各设备样本、截图和观测时刻。
#                          Verify process, window, session, device counters, screenshots and observation times.
# 关键约束 / Constraints : 只读本地副本。不把键盘投递、图像摘要或 UIA 文本单独作为实窗验收。
#                          Read copies only. Keystrokes, image hashes and UIA text cannot establish acceptance alone.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""英文实窗负载观测。/ English load-page observations."""
from __future__ import annotations

import argparse
from datetime import datetime
from hashlib import sha256
import json
from pathlib import Path
import re
import runpy
import struct
import zlib


def require(ok: bool, why: str) -> None:
    """遇到缺失证据立即停止。 / Reject incomplete evidence in every interpreter mode."""
    if not ok:
        raise ValueError(why)


def png(data: bytes, width: int, height: int) -> None:
    """按窗口记录的宽高检查截图，签名、尺寸或校验和异常时拒绝。

    Check the capture against the window dimensions. Raise ValueError on a bad signature, size or checksum.
    """
    require(data.startswith(b"\x89PNG\r\n\x1a\n"), "bad PNG signature")
    offset, chunks = 8, []
    while offset < len(data):
        require(len(data) - offset >= 12, "short PNG chunk")
        size, name = struct.unpack_from(">I4s", data, offset)
        end = offset + 8 + size
        require(end + 4 <= len(data) and zlib.crc32(data[offset+4:end]) == struct.unpack_from(">I", data, end)[0],
                "PNG checksum")
        if not chunks:
            require(name == b"IHDR" and size == 13 and width > 0 and height > 0
                    and struct.unpack_from(">II", data, offset + 8) == (width, height), "wrong capture dimensions")
        if name == b"IEND":
            require(size == 0 and end + 4 == len(data), "trailing image data")
        chunks.append(name)
        offset = end + 4
    require(b"IDAT" in chunks and chunks[-1] == b"IEND" and chunks.count(b"IHDR") == 1, "unfinished PNG")


def extract(tree: str, generation: int, final: bool, updates: int) -> tuple[int, list[int]]:
    """逐台核算页面总数，并区分采集帧与结束帧。 / Check each counter and distinguish live and stopped states."""
    sessions = re.findall(r"Running · Session (\d+)\b", tree)
    samples = re.findall(r"Trend points \d+ · active alarms \d+ · samples (\d+)", tree)
    require(sessions == [str(generation)] and len(samples) == 1, "missing session or trend")
    matches = re.findall(r"\bD(\d{2}): (\d+) samples\b", tree)
    totals = re.findall(r"Total delivered: (\d+)", tree)
    if final:
        require(f'"UI load finished · {updates} batched refreshes · clean stop"' in tree
                and not matches and not totals, "missing end state")
        return int(samples[0]), []
    require("UI load finished" not in tree and "20 devices × 100 points" in tree
            and [int(k) for k, _ in matches] == list(range(20)) and len(totals) == 1, "incomplete load view")
    values = [int(value) for _, value in matches]
    require(min(values) > 0 and sum(values) == int(totals[0]), "counter mismatch")
    return int(samples[0]), values


def check(root: Path, report: dict, window: int, checkpoints: int) -> dict:
    """交叉核对同轮的页面、心跳与订阅统计。 / Reconcile a single run's UI, heartbeat and subscriber totals.

    Args:
        root: 实窗观测副本目录。 / Folder with the original captures.
        report: 同次应用报告。 / Report from the same execution.
        window: 目标窗口句柄。 / Captured window handle.
        checkpoints: 计划观测次数，含停机帧。 / Expected count including the stopped view.

    Returns:
        不含桌面路径的计数及摘要。 / Measurements and hashes without desktop paths.

    Raises:
        ValueError: 报告或任一观测不符。 / Invalid report or observation.
    """
    verify = runpy.run_path(str(Path(__file__).with_name("Verify-Win11CommunicationUiLoad.py")))["verify"]
    verdict = verify(report, "communication-ui-load-1800", report["ProcessId"])
    require(verdict["result"] == "PASS" and window > 0, "load or heartbeat rejected")
    hb = report["Heartbeat"]
    pid, generation = report["ProcessId"], hb["BeforeGeneration"]
    require(hb["ProcessId"] == pid and hb["AfterGeneration"] == generation and generation > 0
            and report["Command"] == "communication-ui-load-1800", "report identity")
    start, stop = (datetime.fromisoformat(hb[key]) for key in ("StartedUtc", "FinishedUtc"))
    ceiling = {row["Id"]: row["Delivered"] for row in report["Reads"]}
    observed = json.loads((root / "observations.json").read_bytes())
    require(len(observed) == checkpoints and checkpoints >= 3, "checkpoint count")
    readings, previous, earlier = [], [0]*20, start
    last_background = hb["BeforeSamples"]
    snapshots, captures, images = set(), set(), set()
    for index, item in enumerate(observed):
        final = index == checkpoints - 1
        require(item["File"] == f"ui-load-{index:02}.json", "capture order")
        path = root / "captures" / item["File"]
        raw, picture = path.read_bytes(), path.with_suffix(".png").read_bytes()
        digest, picture_id = sha256(raw).hexdigest(), sha256(picture).hexdigest()
        require(item["SHA256"] == digest, "observation hash")
        stamp = datetime.fromisoformat(item["Utc"])
        # [AI-Note] 本轮约每 98 秒观测一次，135 秒只检查观测是否缺失，不改变派发延迟门槛。
        # [AI-Note] A 135 s gap flags a missing capture at the chosen 98 s cadence, not a dispatcher limit.
        require(0 < (stamp - earlier).total_seconds() <= 135 and (stamp > stop if final else stamp <= stop),
                "capture time")
        packet = json.loads(raw)
        # [AI-Note] 首次为直接采集，后续按键请求只核查返回的完整观测，不推断按键已送达。
        # [AI-Note] Only the initial frame is a direct observation. A successful post does not establish key delivery.
        if index:
            require(packet["ok"] is True and packet["executed"] == packet["total"] == 1
                    and packet["observation"]["ok"] is True and len(packet["steps"]) == 1
                    and packet["steps"][0]["ok"] is True and packet["steps"][0]["tool"] == "press_key", "request")
            state = packet["observation"]["state"]
        else:
            state = packet
        require(state["pid"] == pid and state["app_name"] == "WinUI.DFUI.Demo.exe"
                and state["window_id"] == window and state["truncated"] is False
                and state["elements_complete"] is True and state["screenshot_mime_type"] == "image/png"
                and state["window_title"] == "Workbench" and state.get("degraded", False) is False
                and state["element_count"] == state["returned_element_count"] == state["total_element_count"] > 0
                and all(state["window_bounds"][axis] == state[f"screenshot_{axis}"] for axis in ("width", "height"))
                and state["snapshot_id"] and state["capture_id"], "wrong or truncated window")
        png(picture, state["screenshot_width"], state["screenshot_height"])
        snapshots.add(state["snapshot_id"])
        captures.add(state["capture_id"])
        images.add(picture_id)
        samples, values = extract(state["tree_markdown"], generation, final, report["UiUpdates"])
        require(samples > last_background, "no background progress")
        require(samples >= hb["AfterSamples"] if final else samples <= hb["AfterSamples"], "wrong background range")
        if not final:
            require(all(prior < value <= ceiling[f"ui-load-{i}"] for i, (prior, value) in
                        enumerate(zip(previous, values, strict=True))), "device count outside run")
            previous = values
        readings.append(dict(index=index, utc=item["Utc"], background=samples, delivered=sum(values) if values else None,
                             deviceCounts=values, treeSha256=digest, pngSha256=picture_id))
        earlier, last_background = stamp, samples
    require(len(snapshots) == len(captures) == len(images) == checkpoints, "reused evidence")
    return dict(process=pid, window=window, generation=generation, loadChecks=len(verdict["checks"]),
                keyDeliveryConfirmed=False, observations=readings)


def main() -> None:
    """输出可脱敏归档的观测清单。 / Emit a portable record without window text or desktop paths."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("report", type=Path)
    parser.add_argument("--window", type=int, required=True)
    parser.add_argument("--count", type=int, required=True)
    args = parser.parse_args()
    print(json.dumps(check(args.root, json.loads(args.report.read_bytes()), args.window, args.count), indent=2))


if __name__ == "__main__":
    main()
