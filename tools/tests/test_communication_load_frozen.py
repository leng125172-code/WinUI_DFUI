#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : test_communication_load_frozen.py
# 项目/模块 / Module      : WinUI.DFUI.Communication
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-02
# 修改记录 / History     : 2027-01-02 Codex 初始创建 / Initial creation
# 功能说明 / Description : 验证八小时复算窗口和拒绝状态
#                          Verify the fixed eight-hour windows and rejection state
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-02
# 核心职责 / Core Duty   : 检查基线、排空采样、峰值和连续增长
#                          Check baseline, drain, peaks and increasing medians
# 关键约束 / Constraints : 仅用构造输入检验算法，不作为运行记录
#                          Use constructed values for algorithm tests only, never as run evidence
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================

"""用固定时刻和计数测试复算逻辑。 / Test reconstruction with deterministic timestamps and counts."""

from pathlib import Path
import runpy
import tempfile
import unittest

REVIEW = runpy.run_path(str(Path(__file__).resolve().parents[1] / "Review-CommunicationFrozenLoad.py"))


class FrozenResourceTests(unittest.TestCase):
    """单独测试资源判定，不启动负载。 / Exercise resource calculations without running a load."""

    def setUp(self) -> None:
        """构造每 30 秒一条的测试数据，含末次排空采样。 / Build 30-second fixture rows including the last drain."""
        self.points = [dict(Seconds=t, Threads=13, Handles=117, WorkingSet=100, ManagedBytes=10,
                            PrivateBytes=120, Subscriptions=60, ReservedBytes=3932160) for t in range(0, 28801, 30)]
        self.rows = [dict(Resource=r, ThreadObservation=dict(PoolThreads=4, PoolPending=0),
                          Gc=dict(FragmentedBytes=0)) for r in self.points]
        self.report = dict(ResourceRows=len(self.rows), InitialResource=self.points[0], FinalResource=self.points[-1],
                           StableBaselineRows=self.points[120:130], StableEndRows=self.points[-10:],
                           MaximumResourceSampleGapSeconds=30, PeakThreads=13, PeakHandlesOrFds=117,
                           PeakWorkingSetBytes=100, LongestStrictlyIncreasingMedianRun=1, RssHalfHourMedians=[100] * 14,
                           MemoryGrowth=0, EightHourResourceQualification="PASS")

    def rejected(self, field: str) -> dict:
        """验证错误的通过标记会被拒绝，并返回原判不合格的统计。 / Reject a false pass and return the failure metrics for field."""
        with self.assertRaisesRegex(ValueError, "resource verdict"):
            REVIEW["trends"](self.rows, self.report)
        self.report["EightHourResourceQualification"] = "FAIL_OR_REQUIRES_REVIEW"
        data = REVIEW["trends"](self.rows, self.report)
        self.assertEqual([name for name, ok in data["gates"].items() if not ok], [field])
        return data

    def test_even_thread_median_and_drain(self) -> None:
        """最后一行参与十项中位数，半个线程的差异仍须拒绝。 / Count the drain in the ten-row median and reject a half-thread increase."""
        for point in self.points[-5:]:
            point["Threads"] = 14
        self.report["PeakThreads"] = 14
        data = self.rejected("threads")
        self.assertEqual(data["metrics"]["Threads"], [13, 14, 14, 13, 13.5])

    def test_handles(self) -> None:
        """句柄与线程独立比较。 / Compare handles separately from threads."""
        for point in self.points[-10:]:
            point["Handles"] = 118
        self.report["PeakHandlesOrFds"] = 118
        self.rejected("handles")

    def test_tenth_row_cannot_be_shifted(self) -> None:
        """不得把基线移动到相邻时刻。 / A baseline at an adjacent timestamp is invalid."""
        self.report["StableBaselineRows"] = self.points[121:131]
        with self.assertRaisesRegex(ValueError, "endpoint"):
            REVIEW["trends"](self.rows, self.report)

    def test_memory_limit(self) -> None:
        """区分增长 20% 和 21%。 / Distinguish 20 percent growth from 21 percent."""
        for value in (120, 121):
            for point in self.points[-10:]:
                point["WorkingSet"] = value
            self.report.update(MemoryGrowth=value / 100 - 1, PeakWorkingSetBytes=value)
            if value == 120:
                self.assertTrue(REVIEW["trends"](self.rows, self.report)["gates"]["memory"])
            else:
                self.rejected("memory")

    def test_six_buckets(self) -> None:
        """首小时不计入稳定期。连续六个半小时中位数递增应拒绝。 / Exclude warmup and reject six increasing half-hour medians."""
        for b in range(6):
            for point in self.points[120 + 60 * b:180 + 60 * b]:
                point["WorkingSet"] += b
        self.report.update(PeakWorkingSetBytes=105, LongestStrictlyIncreasingMedianRun=6,
                           RssHalfHourMedians=list(range(100, 106)) + [100] * 8)
        self.rejected("increasingRun")

    def test_61_second_limit(self) -> None:
        """保留长间隔证据，但不得将超过 61 秒的间隔算作通过。 / Preserve long gaps while rejecting intervals above 61 seconds."""
        for gap in (61, 62):
            self.points[1]["Seconds"] = gap
            self.points[2]["Seconds"] = gap + 10
            self.report["MaximumResourceSampleGapSeconds"] = gap
            if gap == 61:
                self.assertTrue(REVIEW["trends"](self.rows, self.report)["gates"]["sampleGap"])
            else:
                self.rejected("sampleGap")

    def test_guard_incomplete(self) -> None:
        """拒绝采集中和缺少退出回执的目录。 / Refuse active and interrupted captures without exit evidence."""
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "load").mkdir()
            with self.assertRaisesRegex(ValueError, "finished run"):
                REVIEW["review"](root, root, "a" * 40, "b" * 64, 20)

    def test_false_rejection(self) -> None:
        """不得预设任何一项失败。 / Do not assume a failure before reading the evidence."""
        self.report["EightHourResourceQualification"] = "FAIL_OR_REQUIRES_REVIEW"
        with self.assertRaisesRegex(ValueError, "resource verdict"):
            REVIEW["trends"](self.rows, self.report)


if __name__ == "__main__":
    unittest.main()
