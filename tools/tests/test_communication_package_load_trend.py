# ============================================================================
# 文件名称 / File Name   : test_communication_package_load_trend.py
# 项目/模块 / Module      : tools.tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-26
# 修改记录 / History     : 2026-12-26 Codex 初始创建 / Initial creation
#                          2027-01-02 Codex 核对采样上下限和并列区间 / Check cadence limits and tied intervals
# 功能说明 / Description : 复核内存趋势分档与诊断数据缺失时的行为。
#                          Verify memory windows and missing diagnostic observations.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2026-12-26
# 核心职责 / Core Duty   : 防止缺采、取整和碎片统计导致趋势误判。
#                          Check gaps, rounding and fragmentation statistics.
# 关键约束 / Constraints : 只测诊断结果，不签发资格。
#                          Test diagnostics only. Never issue qualification.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""软件负载趋势测试。 / Software-load trend tests."""
import json
from pathlib import Path
import runpy
import tempfile
import unittest

TREND = runpy.run_path(str(Path(__file__).resolve().parents[1] / "Analyze-CommunicationLongLoadTrend.py"))


class LoadTrendTests(unittest.TestCase):
    """使用可复算的采样序列检查诊断窗口。 / Exercise windows with deterministic observations."""

    @staticmethod
    def _rows():
        """生成微小递增的六个窗口和一条尾部记录。 / Generate six rising windows and a tail sample."""
        return [{"Resource": {"Seconds": 3600 + i * 30, "WorkingSet": 1048576 + i // 60}}
                for i in range(361)]

    @staticmethod
    def _summarize(rows):
        """按真实逐行格式写入临时目录再读取。 / Round-trip observations through a temporary JSONL file."""
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "resources.jsonl"
            path.write_text("".join(json.dumps(row) + "\n" for row in rows), encoding="utf-8")
            return TREND["summarize"](path)

    def test_compare_raw_bytes_and_exclude_unfinished_tail(self):
        """比较原始字节，不把尾档当成完整窗口。 / Compare bytes and exclude the unfinished tail."""
        report = self._summarize(self._rows())
        self.assertEqual(report["longestIncreasingCompleteWorkingSetRun"], 6)
        self.assertEqual((report["longestRunStartSeconds"], report["longestRunEndSeconds"]), (3600, 14400))
        self.assertFalse(report["buckets"][-1]["complete"])
        self.assertIsNone(report["buckets"][0]["gcCommittedMiB"])

    def test_gaps_break_the_streak(self):
        """整档缺失和档内缺采必须中断连续性。 / Missing windows and gaps both break a run."""
        for omitted in (range(120, 180), range(125, 127)):
            rows = [row for i, row in enumerate(self._rows()) if i not in omitted]
            self.assertEqual(self._summarize(rows)["longestIncreasingCompleteWorkingSetRun"], 3)

    def test_gap_split_across_window_boundary(self):
        """跨窗口的 90 秒间隔不能拆成两个合规间隔。 / Do not split a 90-second gap across two windows."""
        rows = self._rows()
        del rows[179:181]
        report = self._summarize(rows)
        self.assertEqual(report["buckets"][3]["gapFromPreviousSeconds"], 90)
        self.assertEqual(report["longestIncreasingCompleteWorkingSetRun"], 3)

    def test_fragmentation_is_subtracted_before_aggregation(self):
        """先相减再聚合，缺值时不推算。 / Subtract per row and never impute a missing value."""
        rows = self._rows()
        for i, row in enumerate(rows[:60]):
            heap, fragmented = [(4, 2), (8, 7), (10, 1)][i % 3]
            row["Gc"] = {"HeapSizeBytes": heap << 20, "FragmentedBytes": fragmented << 20,
                         "TotalCommittedBytes": 12 << 20}
        bucket = self._summarize(rows)["buckets"][0]
        self.assertEqual(bucket["gcHeapMinusFragmentationMiB"], 2)
        self.assertEqual(bucket["gcCommittedMiB"], 12)
        rows[2]["Gc"] = None
        self.assertIsNone(self._summarize(rows)["buckets"][0]["gcHeapMinusFragmentationMiB"])

    def test_invalid_resource_fields_fail(self):
        """排除错误类型、负数和非有限时间戳。 / Reject invalid types, negative sizes and nonfinite time."""
        for key, value in (("WorkingSet", False), ("WorkingSet", -1), ("WorkingSet", 1.5), ("Seconds", float("nan"))):
            rows = self._rows()
            rows[0]["Resource"][key] = value
            with self.assertRaises(ValueError):
                self._summarize(rows)

    def test_limit_including_fractional_gap(self):
        """61 秒等于上限，超过上限即断开。 / A 61 s gap is allowed. Longer gaps split the series."""
        for delay, windows in ((31, 6), (31.01, 5)):
            rows = self._rows()
            del rows[130]
            rows[130]["Resource"]["Seconds"] += delay - 30
            report = self._summarize(rows)
            self.assertEqual(report["samplingPolicy"], "continuous")
            self.assertEqual(report["completeHalfHourBuckets"], windows)
            self.assertAlmostEqual(report["buckets"][2]["maxGapWithinWindowSeconds"], 30 + delay)

    def test_tied_rises_and_earliest_limits(self):
        """两个等长区间均保留，旧字段给出首段。 / Keep both tied runs. Earlier field names refer to the first."""
        rows = self._rows()
        for row in rows:
            if row["Resource"]["Seconds"] >= 9000:
                row["Resource"]["WorkingSet"] -= 3
        result = self._summarize(rows)
        self.assertEqual((result["longestRunStartSeconds"], result["longestRunEndSeconds"]), (3600, 9000))
        self.assertEqual([x["startSeconds"] for x in result["longestWorkingSetRises"]], [3600, 9000])

    def test_incomplete_leading_window(self):
        """首个时窗缺少开头采样时不计入连续增长。 / Discard a window with missing observations at its start."""
        report = self._summarize(self._rows()[3:])
        self.assertFalse(report["buckets"][0]["complete"])
        self.assertEqual(report["longestRunStartSeconds"], 5400)
        self.assertEqual(report["longestIncreasingCompleteWorkingSetRun"], 5)
        short = self._summarize(self._rows()[:2])
        self.assertIsNone(short["longestRunStartSeconds"])
        self.assertIsNone(short["longestRunEndSeconds"])

    def test_swap_bytes_and_legacy_fragmentation_names(self):
        """保留换出量，并按窗口对齐两个碎片指标名。 / Preserve swap observations and both fragmentation names."""
        rows = self._rows()
        for row in rows:
            row["LinuxMemory"] = {"SwapBytes": 123 << 20}
            row["Gc"] = {"HeapSizeBytes": 4 << 20, "FragmentedBytes": 1 << 20}
        bucket = self._summarize(rows)["buckets"][0]
        self.assertEqual(bucket["linuxSwapMiB"], 123)
        self.assertEqual(bucket["gcHeapLessFragmentationMiB"], 3)
        self.assertEqual(bucket["gcHeapMinusFragmentationMiB"], 3)
