#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : test_win11_communication_observations.py
# 项目/模块 / Module      : tools.tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-01
# 修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
# 功能说明 / Description : 检查真实应用报告与观测记录的交叉核算。
#                          Check the reconciliation of the application report and observations.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-01
# 核心职责 / Core Duty   : 拒绝进程混用、伪造计数、时间错序和损坏截图。
#                          Reject mixed processes, altered counts, reordered observations and damaged captures.
# 关键约束 / Constraints : 只用脱敏报告和测试夹具，不把夹具当成实窗证据。
#                          Use a sanitized report and fixtures only. Fixtures are never interactive evidence.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""实窗核对器回归。 / Regression tests for the Win11 observation verifier."""
from __future__ import annotations

from datetime import datetime, timedelta
from hashlib import sha256
import json
from pathlib import Path
import runpy
import struct
import tempfile
import unittest
import zlib

TOOLS = Path(__file__).resolve().parents[1]
CAPTURES = runpy.run_path(str(TOOLS / "Verify-Win11CommunicationObservations.py"))
EVIDENCE = TOOLS.parent / "docs/communication/evidence/3d807e7-win11"


def image(index: int) -> bytes:
    """生成颜色各异的单像素 PNG 供校验测试使用。 / Generate distinct one-pixel PNG files for integrity tests."""
    def chunk(kind: bytes, data: bytes) -> bytes:
        """按类型与载荷计算校验和。 / Encode a chunk with a CRC over its type and payload."""
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", 1, 1, 8, 0, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(bytes([0, index]))) + chunk(b"IEND", b""))


class Observations(unittest.TestCase):
    """用临时目录构造观测序列，并逐项破坏。 / Mutate individual records in a temporary capture sequence."""

    def setUp(self):
        """载入脱敏报告，将 19 个采集帧和一个停机帧写到临时目录。
        Load the redacted report and write 19 live frames and one end frame into a temporary folder.
        """
        area = tempfile.TemporaryDirectory()
        self.addCleanup(area.cleanup)
        self.root = Path(area.name)
        self.files = self.root / "captures"
        self.files.mkdir()
        self.report = json.loads((EVIDENCE / "communication-ui-load-1800.json").read_bytes())
        self.rows = []
        self.packets = []
        start = datetime.fromisoformat(self.report["Heartbeat"]["StartedUtc"])
        for i in range(20):
            body = f"Running · Session 2\nTrend points 10 · active alarms 0 · samples {500 + i * 380}\n"
            if i < 19:
                body += "20 devices × 100 points\n" + "".join(f"D{j:02}: {100+i} samples\n" for j in range(20))
                body += f"Total delivered: {(100+i)*20}"
            else:
                body += '"UI load finished · 15807 batched refreshes · clean stop"'
            state = dict(pid=11116, window_id=103, app_name="WinUI.DFUI.Demo.exe", window_title="Workbench",
                         window_bounds=dict(width=1, height=1), screenshot_width=1, screenshot_height=1,
                         screenshot_mime_type="image/png", snapshot_id=f"s{i}", capture_id=f"frame{i}",
                         total_element_count=1, returned_element_count=1, element_count=1, tree_markdown=body,
                         elements_complete=True, truncated=False)
            self.packets.append(dict(ok=True, executed=1, total=1, steps=[dict(tool="press_key", ok=True)],
                                     observation=dict(ok=True, state=state)) if i else state)
            stamp = start + timedelta(seconds=10 + i * 95)
            name = f"ui-load-{i:02}"
            self.rows.append(dict(File=name + ".json", Utc=stamp.isoformat()))
            (self.files / (name + ".png")).write_bytes(image(i))

    def verify(self):
        """按变更后的内容重算树摘要，再核对观测。 / Rehash changed trees before checking semantic consistency."""
        for packet, row in zip(self.packets, self.rows, strict=True):
            data = json.dumps(packet).encode()
            (self.files / row["File"]).write_bytes(data)
            row["SHA256"] = sha256(data).hexdigest()
        (self.root / "observations.json").write_text(json.dumps(self.rows), encoding="utf-8")
        return CAPTURES["check"](self.root, self.report, 103, 20)

    def test_report_and_all_frames(self):
        """逐帧交叉核对，并明确按键送达未经证实。 / Check each frame without assuming key delivery."""
        result = self.verify()
        self.assertEqual(52, result["loadChecks"])
        self.assertEqual(20, len(result["observations"]))
        self.assertIsNone(result["observations"][-1]["delivered"])
        self.assertIs(result["keyDeliveryConfirmed"], False)

    def test_report_failed(self):
        """截图不能替代心跳门槛。 / Captures do not override a failed heartbeat."""
        self.report["Heartbeat"]["MissingTicks"] = 1
        with self.assertRaisesRegex(ValueError, "heartbeat"):
            self.verify()

    def test_wrong_window_or_peer(self):
        """屏蔽错误进程、窗口和不完整的自动化树。 / Reject wrong processes, windows or incomplete trees."""
        for key, value in (("pid", 11117), ("window_id", 104), ("truncated", True), ("elements_complete", False),
                           ("returned_element_count", 0), ("degraded", True), ("window_title", "Other")):
            with self.subTest(key=key), self.assertRaisesRegex(ValueError, "window"):
                self.packets[0][key] = value
                self.verify()
            self.packets[0][key] = self.packets[1]["observation"]["state"].get(key, False)

    def test_device_membership_and_totals(self):
        """拒绝重复设备或明细之和不符。 / Reject duplicate devices or an incompatible total."""
        body = self.packets[0]["tree_markdown"]
        for old, new in (("D19:", "D11:"), ("2000", "1999"), ("Session 2", "Session 4")):
            with self.subTest(old=old), self.assertRaises(ValueError):
                self.packets[0]["tree_markdown"] = body.replace(old, new)
                self.verify()

    def test_frozen_counter_with_balanced_total(self):
        """合计增长不能掩盖单台采集停滞。 / A growing total must not hide one stalled device."""
        state = self.packets[1]["observation"]["state"]
        state["tree_markdown"] = state["tree_markdown"].replace("D11: 101", "D11: 100").replace("2020", "2019")
        with self.assertRaisesRegex(ValueError, "device count"):
            self.verify()

    def test_missing_end(self):
        """启动过程中的截图不能充当停机证据。 / An in-flight capture cannot stand for a clean stop."""
        self.packets[-1]["observation"]["state"]["tree_markdown"] = self.packets[0]["tree_markdown"]
        with self.assertRaisesRegex(ValueError, "end state"):
            self.verify()

    def test_no_duplicate_snapshots(self):
        """拒绝重复的快照编号。 / Reject repeated snapshot IDs."""
        self.packets[0]["snapshot_id"] = "s1"
        with self.assertRaisesRegex(ValueError, "reused"):
            self.verify()

    def test_corrupted_image(self):
        """不能仅凭文件名认可截图。 / A file name alone does not validate a screenshot."""
        for data in (image(0)[:-1], image(0) + b"?", image(0)[:-4] + bytes(4), image(1)):
            with self.subTest(size=len(data)), self.assertRaises(ValueError):
                (self.files / "ui-load-00.png").write_bytes(data)
                self.verify()

    def test_invalid_timing(self):
        """拒绝采集中断档与早于结束时间的停机记录。 / Reject missing observations and a premature end frame."""
        self.rows[-1]["Utc"] = self.report["Heartbeat"]["FinishedUtc"]
        with self.assertRaisesRegex(ValueError, "capture time"):
            self.verify()
        self.rows[1]["Utc"] = self.rows[2]["Utc"]
        with self.assertRaisesRegex(ValueError, "capture time"):
            self.verify()

    def test_failed_observation(self):
        """不能使用失败请求附带的旧画面。 / A failed observation cannot supply a fresh screen."""
        self.packets[3]["observation"]["ok"] = False
        with self.assertRaisesRegex(ValueError, "request"):
            self.verify()


if __name__ == "__main__":
    unittest.main()
