#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : test_win11_communication_demo.py
# 项目/模块 / Module      : tools.tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-01
# 修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
# 功能说明 / Description : 测试原始 Demo 验收的跨文件约束。
#                          Test the relationships among Win11 Demo evidence files.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-01
# 核心职责 / Core Duty   : 检查设备停滞、无效末帧及过度脱敏。
#                          Reject stalled devices, false final readings and excess redaction.
# 关键约束 / Constraints : 只修改内存副本，禁止回写实测记录。
#                          Mutate memory copies only and leave measured records intact.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================from __future__ import annotations

import copy
import json
from pathlib import Path
import runpy
import unittest

VERIFY = runpy.run_path(str(Path(__file__).resolve().parents[1] / "Verify-DemoCommunicationWindows.py"))
ROOT = VERIFY["ART"]


class DemoRecords(unittest.TestCase):
    """区分负载、观察和停止后的汇总。 / Distinguish load data, window observations and the stopped summary."""

    def setUp(self):
        """读取脱敏副本。 / Read public records into memory."""
        self.live = json.loads((ROOT / "observations.json").read_bytes())
        self.report = json.loads((ROOT / "communication-ui-load-1800.json").read_bytes())
        self.frames = self.live["observations"]

    def reject(self, reason):
        """按预期的原因拒绝更改。 / Reject the change for its expected reason."""
        with self.assertRaisesRegex(ValueError, reason):
            VERIFY["validate_frames"](self.live, self.report)

    def test_pinned(self):
        """核对全量计数和摘要。 / Validate counts and the receipt hash."""
        VERIFY["validate"](json.loads((ROOT / "desktop.json").read_bytes()))

    def test_stalled_device_despite_total_progress(self):
        """总数增长时仍须逐台增长。 / One stalled device cannot hide behind the total."""
        frame = self.frames[6]
        frame["deviceCounts"][4] = self.frames[5]["deviceCounts"][4]
        frame["delivered"] = sum(frame["deviceCounts"])
        self.assertGreater(frame["delivered"], self.frames[5]["delivered"])
        self.reject("live device totals")

    def test_total(self):
        """总数与分项之和不符。 / Total differs from its components."""
        self.frames[4]["delivered"] += 1
        self.reject("live device totals")

    def test_stopped_total(self):
        """禁止用最终报告的总数填补已清空的视图。 / Never fill the cleared view with report totals."""
        self.frames[-1]["delivered"] = sum(r["Delivered"] for r in self.report["Reads"])
        self.reject("stopped view")

    def test_background(self):
        """后台样本必须持续增长。 / Require ongoing background progress."""
        self.frames[-1]["background"] = self.frames[-2]["background"]
        self.reject("background sequence")

    def test_reused_capture(self):
        """窗口图和 UIA 树都不能重复。 / Reject reused images and UIA snapshots."""
        for field in ("pngSha256", "treeSha256"):
            with self.subTest(field=field):
                saved = self.frames[2][field]
                self.frames[2][field] = self.frames[1][field]
                self.reject("UI summaries")
                self.frames[2][field] = saved

    def test_click_post_is_not_delivery(self):
        """发出请求不能当作已收到按键。 / Submission alone cannot establish keystroke delivery."""
        self.live["keyDeliveryConfirmed"] = True
        self.reject("UI summaries")

    def test_redaction(self):
        """只有机器名和连接标识可以替换。 / Only the host label and connection IDs can be replaced."""
        raw = copy.deepcopy(self.report)
        raw["Heartbeat"]["Machine"] = "test-source"
        for i, row in enumerate(raw["Reads"]):
            row["Subscription"]["Session"]["ConnectionId"] = f"test-{i}"
        key = "communication-ui-load-1800.json"
        VERIFY["check_load"]({key: json.dumps(raw).encode()}, self.report)
        raw["Reads"][0]["Delivered"] += 1
        with self.assertRaisesRegex(ValueError, "load redactions"):
            VERIFY["check_load"]({key: json.dumps(raw).encode()}, self.report)
