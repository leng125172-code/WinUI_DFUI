#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : test_communication_load_archived.py
# 项目/模块 / Module      : WinUI.DFUI.Communication
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-02
# 修改记录 / History     : 2027-01-02 Codex 初始创建 / Initial creation
# 功能说明 / Description : 核对已入库的第六轮长稳摘要与逐台观测。
#                          Verify the archived sixth run and its per-device observations.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-02
# 核心职责 / Core Duty   : 核对各份记录的同一输入、固定窗口与命令数。
#                          Check shared inputs, fixed resource windows and command counts.
# 关键约束 / Constraints : 只读脱敏资料，不启动负载或授予其他构建验收。
#                          Read de-identified records only. Never launch a load or qualify another build.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""归档一致性单元测试。 / Consistency tests for the archived run."""

import hashlib
import json
from pathlib import Path
from statistics import median
import unittest


DOCS = Path(__file__).resolve().parents[2] / "docs/communication"
ARCHIVE = DOCS / "evidence/load-3d807e7"
DIGEST = "4eafc787c4d186dd17ec300d2dfba5f97a0915e233ebae88306560fe50823f10"
REVISION = "3d807e7b31d470fe307971678e240d809849c995"


def receipt(name):
    """按文件名加载 JSON，解析失败即停止。 / Load a named JSON receipt and propagate any parse error."""
    return json.loads((ARCHIVE / name).read_bytes())


class ArchivedLoadTests(unittest.TestCase):
    """资料可随仓库离线校验。 / Check the evidence without access to the load machine."""

    def setUp(self):
        """每项测试独立读取复算记录。 / Read a fresh copy of the independent review before every test."""
        self.review = json.loads((DOCS / "SOFTWARE_LOAD_3D807E7_20270102.json").read_bytes())

    def test_frozen_bytes(self):
        """先核对清单自身，再确认八个文件的完整摘要。 / Check the inventory before its eight entries."""
        manifest = (ARCHIVE / "SHA256SUMS").read_bytes()
        self.assertEqual(hashlib.sha256(manifest).hexdigest(), DIGEST)
        lines = [line.split("  ") for line in manifest.decode("ascii").splitlines()]
        self.assertEqual(len(lines), 8)
        self.assertEqual(len({name for _, name in lines}), 8)
        for expected, name in lines:
            path = ARCHIVE / name
            self.assertTrue(path.resolve(strict=True).is_relative_to(DOCS))
            self.assertFalse(path.is_symlink())
            self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(), expected, name)

    def test_auditors_refer_to_the_same_consumer(self):
        """原验收器和另一复核程序必须读取同一个冻结构建。 / Bind both auditors to the same frozen build."""
        run = self.review
        self.assertEqual(run["inputs"]["commit"], REVISION)
        self.assertEqual(run["exits"], [0, 0])
        self.assertEqual(run["outcome"]["EightHourResourceQualification"], "PASS")
        self.assertEqual(hashlib.sha256((ARCHIVE / "independent-audit.json").read_bytes()).hexdigest(),
                         run["evidence"]["independent-audit.json"])
        for name in ("independent-audit.json", "independent.json"):
            audit = receipt(name)
            self.assertEqual(audit["sourceCommit"], REVISION)
            self.assertEqual(audit["reportSha256"], run["evidence"]["report.json"])
            self.assertEqual(audit["packageReportSha256"], run["inputs"]["report"])
            self.assertEqual(audit["consumerDllSha256"], run["inputs"]["consumer"])
            self.assertEqual(audit["actualSeconds"], run["outcome"]["ActualSeconds"])
            self.assertGreaterEqual(audit["actualSeconds"], 28800)
            self.assertEqual(audit["commandReceipts"], 28800)
            self.assertEqual(audit["status"], "PASS_EIGHT_HOUR_SOFTWARE_ONLY_INDEPENDENT_AUDIT")
        self.assertEqual(receipt("independent.json")["failures"], [])

    def test_devices_contributed_and_commands_balanced(self):
        """逐台核对采集进展及命令回执。 / Verify device progress and counts independently of aggregate traffic."""
        counts, live = receipt("commands.json"), receipt("liveness.json")
        for name, digest in counts["inputsSha256"].items():
            self.assertEqual(self.review["evidence"][name], digest)
        devices = {f"load-{i}" for i in range(20)}
        self.assertEqual(counts["perDevice"], dict.fromkeys(devices, 1440))
        self.assertEqual(live["minimumRunningDeltas"].keys(), devices)
        self.assertEqual(live["declaredBuild"]["sourceCommit"], REVISION)
        self.assertEqual(live["resourcesSha256"], self.review["evidence"]["resources.jsonl"])
        self.assertEqual(live["runningIntervals"], 957)
        for row in live["minimumRunningDeltas"].values():
            self.assertGreater(row["PublishedSamples"], 0)
        for group in self.review["samples"]["groups"].values():
            self.assertEqual(group["Offered"], group["Delivered"] + group["Coalesced"] + group["Dropped"])

    def test_fixed_windows_do_not_mix_revisions(self):
        """按十行窗口重算首末中位数，保留上一轮失败。 / Keep ten-row endpoint medians separate from the prior rejection."""
        stable = self.review["resources"]
        trend = receipt("trend.json")
        self.assertEqual(stable["rows"], 959)
        self.assertEqual(stable["stableRows"], 839)
        self.assertEqual(trend["resourcesSha256"], self.review["evidence"]["resources.jsonl"])
        self.assertEqual(trend["longestIncreasingCompleteWorkingSetRun"], stable["longest"])
        for field, key in (("Threads", "processThreads"), ("Pool", "poolThreads"),
                           ("WorkingSet", "workingSetBytes"), ("Handles", "processHandles")):
            values = trend["stableEndpoints"]["metrics"][key]
            self.assertEqual(stable["metrics"][field][-2:], [values["firstMedian"], values["lastMedian"]])
        for series in ("Threads", "Pool"):
            for index, window in enumerate(stable["endpoints"]):
                self.assertEqual(len(window[series]), 10)
                self.assertEqual(median(window[series]), stable["metrics"][series][3 + index])
        old, new = (receipt(name)["runs"][0] for name in ("round5-phases.json", "phases.json"))
        self.assertNotEqual(old["resourcesSha256"], new["resourcesSha256"])
        self.assertEqual(new["resourcesSha256"], self.review["evidence"]["resources.jsonl"])
        self.assertEqual(old["reportedResourceQualification"], "FAIL_OR_REQUIRES_REVIEW")
        self.assertEqual(new["reportedResourceQualification"], "PASS")
        self.assertEqual([run["postWarmup"]["metrics"]["peakDevices5Ms"]["median"] for run in (old, new)], [11, 2])


if __name__ == "__main__":
    unittest.main()
