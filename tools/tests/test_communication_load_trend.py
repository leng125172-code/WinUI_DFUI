# ============================================================================
# 文件名称 / File Name   : test_communication_load_trend.py
# 项目/模块 / Module      : tools/tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-27
# 修改记录 / History     : 2026-12-27 Codex 初始创建 / Initial creation
#                          2026-12-27 Codex 核对连续上升区间 / Verify increasing intervals
#                          2026-12-28 Codex 对照预热后首尾十次采样 / Compare the first and last ten post-warmup samples
#                          2026-12-28 Codex 按回收序号核对分代采样 / Match generation samples by collection index
#                          2027-01-02 Codex 区分稀疏计算用例与连续采样 / Separate sparse arithmetic cases from continuous logs
# 功能说明 / Description : 用合成资源记录检查半小时内存和线程趋势。
#                          Check half-hour memory and thread trends with synthetic resource records.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2026-12-27
# 核心职责 / Core Duty   : 检查原始字节摘要、逐样本堆差值、缺测和连续窗口计数。
#                          Verify raw byte hashes, per-sample heap differences, missing data and consecutive windows.
# 关键约束 / Constraints : 只在临时目录写合成输入。诊断汇总不得代替长稳验收。
#                          Write synthetic input only in temporary storage. Diagnostics cannot qualify a stability run.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""用短记录隔离验证长稳趋势统计。 / Isolate long-load trend calculations with short synthetic traces."""

import hashlib
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest


_SPEC = importlib.util.spec_from_file_location(
    "communication_load_trend", Path(__file__).resolve().parents[1] / "Analyze-CommunicationLongLoadTrend.py")
_TREND = importlib.util.module_from_spec(_SPEC)
_SPEC.loader.exec_module(_TREND)
_MIB = 1_048_576


def _row(second, working_set=8):
    """以秒数和工作集 MiB 生成独立样本。 / Return a fresh sample for elapsed seconds and working set in MiB."""
    return {
        "Resource": {"Seconds": second, "WorkingSet": working_set * _MIB, "PrivateBytes": 6 * _MIB,
                     "ManagedBytes": 4 * _MIB, "Threads": 11},
        "LinuxMemory": {"PssBytes": 5 * _MIB, "PrivateDirtyBytes": 3 * _MIB, "AnonymousBytes": 2 * _MIB},
        "Gc": {"HeapSizeBytes": 4 * _MIB, "FragmentedBytes": _MIB,
               "TotalCommittedBytes": 5 * _MIB, "Gen2Collections": 2},
        "ThreadObservation": {"PoolThreads": 4},
    }


def _regions(second, index=5):
    """合成一份分代采样，保留同一序号的原始计数。 / Create one synthetic snapshot at a specified index."""
    row = _row(second)
    gc = row["Gc"]
    gc.update(Index=index, Generation=2 if index else 0, Compacted=False, PinnedObjectsCount=0,
              HeapSizeBytes=15 * _MIB if index else 0, FragmentedBytes=5 * _MIB if index else 0,
              TotalCommittedBytes=20 * _MIB if index else 0,
              Generations=[dict(SizeBeforeBytes=i * _MIB, FragmentationBeforeBytes=0,
                                SizeAfterBytes=(i + 1) * _MIB, FragmentationAfterBytes=_MIB)
                           for i in range(5)] if index else [])
    return row


class CommunicationLoadTrendTests(unittest.TestCase):
    """核对诊断记录与原始输入的对应关系。 / Match diagnostic summaries to their exact source records."""

    def setUp(self):
        """为每个用例分配临时文件，退出后删除。 / Allocate a per-test file and remove it on cleanup."""
        directory = tempfile.TemporaryDirectory(prefix="dfui-trend-")
        self.addCleanup(directory.cleanup)
        self.path = Path(directory.name) / "synthetic.jsonl"

    def _summarize(self, *rows, continuous=True):
        """将各行写入临时文件，返回汇总并保留输入异常。 / Write rows locally and return the summary, propagating input errors."""
        self.path.write_bytes(b"".join(json.dumps(row).encode("utf-8") + b"\n" for row in rows))
        return _TREND.summarize(self.path, continuous=continuous)

    def _elapsed(self, *rows):
        """仅用稀疏观测复核原有中位数及边界算法，另核对其不能充当连续采样。
        Preserve sparse arithmetic and boundary cases. Verify that they cannot stand in for continuous samples.
        """
        strict = self._summarize(*rows)
        self.assertEqual(strict["samplingPolicy"], "continuous")
        self.assertEqual(strict["completeHalfHourBuckets"], 0)
        self.assertFalse(strict["longestWorkingSetRises"])
        elapsed = _TREND.summarize(self.path, continuous=False)
        self.assertEqual(elapsed["samplingPolicy"], "elapsed_only")
        self.assertEqual(elapsed["resourcesSha256"], strict["resourcesSha256"])
        return elapsed

    def test_distinct_generation_snapshots(self):
        """重复序号只算一份回收快照，按时间采样的中位数仍保留重复行。 / Count snapshots once and retain time weighting."""
        first = _regions(3600)
        again = _regions(3660)
        again["Gc"]["Gen2Collections"] += 1
        latest = _regions(3690, 19)
        latest["Gc"]["Generations"][2]["FragmentationAfterBytes"] = 0
        latest["Gc"]["FragmentedBytes"] -= _MIB
        result = self._summarize(_regions(0, 0), first, again, latest, _row(5400))
        self.assertEqual(result["generationObservations"],
                         dict(distinctSnapshots=2, rowsWithCollection=3, rowsBeforeFirstCollection=1, rowsWithoutDiagnostics=1))
        bucket = result["buckets"][0]
        for i, name in enumerate(("Gen0", "Gen1", "Gen2", "Loh", "Poh")):
            self.assertEqual(bucket[f"gc{name}SizeMiB"], i + 1)
            self.assertEqual(bucket[f"gc{name}FragmentedMiB"], 1)
        self.assertIsNone(result["buckets"][1]["gcGen2FragmentedMiB"])

    def test_legacy_and_pre_collection(self):
        """旧版记录与回收前的空数组不产生虚假的零值。 / Neither older records nor pre-GC rows imply zero fragmentation."""
        old = self._summarize(_row(3600))
        self.assertNotIn("generationObservations", old)
        self.assertNotIn("gcPohSizeMiB", old["buckets"][0])
        result = self._summarize(_regions(3600, 0), _regions(3601, 1))
        self.assertIsNone(result["buckets"][0]["gcPohSizeMiB"])
        self.assertEqual(result["generationObservations"]["distinctSnapshots"], 1)

    def test_invalid_collection_header(self):
        """拒绝不完整或类型错误的分代记录。 / Reject partial and mistyped snapshot headers."""
        for key, value in (("Index", True), ("Index", -1), ("Index", 0), ("Index", 2**63),
                           ("Generation", 3), ("Generation", 0.0), ("Compacted", 1),
                           ("PinnedObjectsCount", -1), ("Generations", []), ("Generations", None)):
            row = _regions(3600)
            row["Gc"][key] = value
            with self.subTest(key=key, value=value), self.assertRaises(ValueError):
                self._summarize(row)
        row = _regions(3600)
        del row["Gc"]["Index"]
        with self.assertRaises(ValueError):
            self._summarize(row)

    def test_invalid_region(self):
        """各代和两个回收阶段独立检查范围。 / Check each region independently before and after collection."""
        for index in range(5):
            for phase in ("Before", "After"):
                for field, value in (("Size", -1), ("Size", False), ("Size", 2**63),
                                     ("Fragmentation", -1), ("Fragmentation", 9 * _MIB), ("Fragmentation", 1.0)):
                    row = _regions(3600)
                    row["Gc"]["Generations"][index][f"{field}{phase}Bytes"] = value
                    with self.subTest(index=index, phase=phase, field=field, value=value), self.assertRaises(ValueError):
                        self._summarize(row)

    def test_reused_snapshot_index(self):
        """同一序号不能带两套堆数据。 / One index cannot identify two heap layouts."""
        altered = _regions(3690)
        altered["Gc"]["Generations"][3]["SizeAfterBytes"] += 1
        with self.assertRaisesRegex(ValueError, "Conflicting GC"):
            self._summarize(_regions(3600), _regions(3630, 6), altered)

    def test_generation_changes_across_stable_windows(self):
        """稳定期和连续上升段均保持字节精度。 / Preserve byte precision in endpoint and rise comparisons."""
        rows = [_regions(3600 + i * 180, i + 1) for i in range(20)]
        for row in rows[10:]:
            row["Resource"]["WorkingSet"] += 1
            row["Gc"]["Generations"][1]["FragmentationAfterBytes"] -= 2
            row["Gc"]["FragmentedBytes"] -= 2
        result = self._elapsed(*rows, _regions(7200, 21))
        self.assertEqual(result["longestWorkingSetRises"][0]["medianChanges"]["gcGen1FragmentedBytes"], -2)
        self.assertEqual(result["stableEndpoints"]["metrics"]["gcGen1FragmentedBytes"]["delta"], -2)

    def test_disjoint_stable_endpoints(self):
        """预热不计入，少于二十条不重叠取样。 / Exclude warmup and require two disjoint ten-sample windows."""
        rows = [_row(3600 + i, i) for i in range(20)]
        self.assertIsNone(self._summarize(_row(3599, 100), *rows[:-1])["stableEndpoints"])
        rows[-1]["Resource"]["Seconds"] = 28800.25
        for i, row in enumerate(rows):
            row["Resource"]["Handles"] = 119 - i
        result = self._summarize(_row(3599, 100), *rows)["stableEndpoints"]
        self.assertEqual(result["samples"], 20)
        self.assertEqual(result["firstSeconds"], [3600, 3609])
        self.assertEqual(result["lastSeconds"], [3610, 28800.25])
        self.assertEqual(result["metrics"]["workingSetBytes"],
                         dict(firstMedian=4.5 * _MIB, lastMedian=14.5 * _MIB, delta=10 * _MIB, peak=19 * _MIB))
        self.assertEqual(result["metrics"]["processHandles"],
                         dict(firstMedian=114.5, lastMedian=104.5, delta=-10, peak=119))

    def test_endpoint_missing_data(self):
        """分别检查首段、末段和中段缺测。 / Distinguish missing start, end and interior readings."""
        rows = [_row(3600 + i) for i in range(21)]
        del rows[0]["Resource"]["Threads"]
        del rows[-1]["ThreadObservation"]
        del rows[10]["Gc"]
        metrics = self._summarize(*rows)["stableEndpoints"]["metrics"]
        self.assertEqual(metrics["processThreads"], dict(firstMedian=None, lastMedian=11, delta=None, peak=None))
        self.assertEqual(metrics["poolThreads"], dict(firstMedian=4, lastMedian=None, delta=None, peak=None))
        self.assertEqual(metrics["gcHeapLessFragmentationBytes"],
                         dict(firstMedian=3 * _MIB, lastMedian=3 * _MIB, delta=0, peak=None))
        self.assertNotIn("gen2CollectionsEnd", metrics)

    def test_handle_counter_is_integral(self):
        """拒绝非整数或越界的句柄数量。 / Reject invalid process handle counts."""
        for value in (False, -1, 1.5, 2**63):
            row = _row(3600)
            row["Resource"]["Handles"] = value
            with self.subTest(value=value), self.assertRaises(ValueError):
                self._summarize(row)

    def test_six_rising_windows_and_subsequent_drop(self):
        """后续回落不能抹去已出现的六窗上升。 / Preserve a six-window rise after a subsequent drop."""
        rows = [_row(3600 + i * 1800, i + 1) for i in range(6)]
        rows[-1]["Gc"]["TotalCommittedBytes"] -= 123
        report = self._elapsed(*rows, _row(14400, 1), _row(16200, 7))
        self.assertEqual(report["longestIncreasingCompleteWorkingSetRun"], 6)
        rise, = report["longestWorkingSetRises"]
        self.assertEqual((rise["startSeconds"], rise["endSecondsExclusive"]), (3600, 14400))
        self.assertEqual(rise["samplesPerWindow"], [1] * 6)
        self.assertEqual(rise["medianChanges"]["workingSetBytes"], 5 * _MIB)
        self.assertEqual(rise["medianChanges"]["gcCommittedBytes"], -123)
        self.assertEqual(rise["medianChanges"]["privateBytes"], 0)
        self.assertEqual(rise["medianChanges"]["managedBytes"], 0)
        self.assertEqual(report["kind"], "diagnostic_only_not_qualification")

    def test_equal_length_intervals_exclude_partial_tail_and_missing_windows(self):
        """保留并列区间，不跨越空窗或未完成的尾窗。 / Keep ties separate across gaps and exclude a partial tail."""
        report = self._elapsed(_row(3600, 1), _row(5400, 2), _row(9000, 3), _row(10800, 4), _row(12600, 5))
        self.assertEqual([r["startSeconds"] for r in report["longestWorkingSetRises"]], [3600, 9000])
        self.assertEqual(self._elapsed(_row(3600), _row(5400))["longestWorkingSetRises"], [])

    def test_missing_intermediate_observation(self):
        """中间窗口缺测时，仅对应的差值无效。 / Suppress only the change affected by an interior gap."""
        middle = _row(5400, 2)
        del middle["Gc"]["FragmentedBytes"]
        rise, = self._elapsed(_row(3600, 1), middle, _row(7200, 3), _row(9000))["longestWorkingSetRises"]
        self.assertIsNone(rise["medianChanges"]["gcFragmentedBytes"])
        self.assertIsNone(rise["medianChanges"]["gcHeapLessFragmentationBytes"])
        self.assertEqual(rise["medianChanges"]["gcHeapBytes"], 0)

    def test_rise_uses_raw_half_byte_medians(self):
        """显示值相等时仍可定位原始中位数的微小上升。 / Locate small rises even when displayed values tie."""
        later = _row(5401)
        later["Resource"]["WorkingSet"] += 1
        report = self._elapsed(_row(3600), _row(5400), later, _row(7200))
        rise, = report["longestWorkingSetRises"]
        self.assertEqual(rise["samplesPerWindow"], [1, 2])
        self.assertEqual(rise["medianChanges"]["workingSetBytes"], 0.5)
        self.assertEqual(report["buckets"][0]["workingSetMiB"], report["buckets"][1]["workingSetMiB"])

    def test_hash_covers_bom_blank_lines_and_line_endings(self):
        """逻辑行相同也要保留文件字节差异。 / Equal logical rows must retain distinct physical hashes."""
        line = json.dumps(_row(3600)).encode("utf-8")
        results = []
        for raw in (line + b"\n", b"\xef\xbb\xbf\r\n" + line + b"\r\n \r\n"):
            self.path.write_bytes(raw)
            report = _TREND.summarize(self.path)
            self.assertEqual(report["kind"], "diagnostic_only_not_qualification")
            self.assertEqual(report["resourcesSha256"], hashlib.sha256(raw).hexdigest())
            self.assertEqual(report["resourceRows"], 1)
            self.assertEqual(self.path.read_bytes(), raw)
            results.append(report)
        self.assertEqual(results[0]["buckets"], results[1]["buckets"])
        self.assertNotEqual(results[0]["resourcesSha256"], results[1]["resourcesSha256"])

    def test_heap_difference_precedes_median_and_rounding(self):
        """先逐行扣除碎片，再求中位数并换算。 / Subtract fragmentation per row before taking the median and converting units."""
        rows = [_row(3600), _row(4200), _row(5399.75)]
        # [AI-Note] 各行差值为 1、2、29 MiB 加 276 字节。分别取中位数再相减会误报约 11 MiB。
        # [AI-Note] Row differences are 1, 2 and 29 MiB plus 276 bytes. Subtracting medians would report about 11 MiB.
        for row, heap, fragmented, gen2 in zip(rows, (10, 20, 30), (9, 18, 1), (2, 5, 11)):
            row["Gc"].update(HeapSizeBytes=heap * _MIB + 407, FragmentedBytes=fragmented * _MIB + 131,
                             TotalCommittedBytes=2 * heap * _MIB + 537, Gen2Collections=gen2)
        bucket = self._summarize(*rows, _row(5400))["buckets"][0]
        self.assertEqual(bucket["samples"], 3)
        self.assertEqual(bucket["gcHeapMiB"], 20.0004)
        self.assertEqual(bucket["gcFragmentedMiB"], 9.0001)
        self.assertEqual(bucket["gcCommittedMiB"], 40.0005)
        self.assertEqual(bucket["gcHeapLessFragmentationMiB"], 2.0003)
        self.assertEqual(bucket["gen2CollectionsEnd"], 11)
        self.assertEqual([bucket[key] for key in ("workingSetMiB", "privateBytesMiB", "managedBytesMiB",
                                                   "linuxPssMiB", "linuxPrivateDirtyMiB", "linuxAnonymousMiB")],
                         [8, 6, 4, 5, 3, 2])

    def test_thread_medians_and_zero_heap_remainder(self):
        """线程数保留半数位，堆全部碎片化仍有有效的零差值。 / Preserve fractional thread medians and valid zero heap differences."""
        first, second = _row(3600), _row(5399)
        first["Resource"]["Threads"] = 16
        second["ThreadObservation"]["PoolThreads"] = 7
        for row in (first, second):
            row["Gc"]["FragmentedBytes"] = row["Gc"]["HeapSizeBytes"]
        bucket = self._summarize(first, second, _row(5400))["buckets"][0]
        self.assertEqual(bucket["processThreads"], 13.5)
        self.assertEqual(bucket["poolThreads"], 5.5)
        self.assertEqual(bucket["gcHeapLessFragmentationMiB"], 0.0)

    def test_partial_data_invalidates_only_dependent_metrics_in_one_window(self):
        """单行缺测不允许缩小中位数样本集，也不能污染下一窗。 / Missing values must neither shrink a median's input nor affect the next window."""
        baseline = {"gcHeapMiB": 4, "gcFragmentedMiB": 1, "gcHeapLessFragmentationMiB": 3,
                    "gcCommittedMiB": 5, "gen2CollectionsEnd": 2, "processThreads": 11, "poolThreads": 4}
        cases = [
            ("Gc", "HeapSizeBytes", {"gcHeapMiB", "gcHeapLessFragmentationMiB"}),
            ("Gc", "FragmentedBytes", {"gcFragmentedMiB", "gcHeapLessFragmentationMiB"}),
            ("Gc", "TotalCommittedBytes", {"gcCommittedMiB"}),
            ("Gc", "Gen2Collections", {"gen2CollectionsEnd"}),
            ("Resource", "Threads", {"processThreads"}),
            ("ThreadObservation", "PoolThreads", {"poolThreads"}),
            ("Gc", None, set(baseline) - {"poolThreads", "processThreads"}),
            ("ThreadObservation", None, {"poolThreads"}),
        ]
        for group, field, affected in cases:
            for missing in (True, False):
                with self.subTest(group=group, field=field, missing=missing):
                    row = _row(3900)
                    parent, key = (row[group], field) if field else (row, group)
                    if missing:
                        del parent[key]
                    else:
                        parent[key] = None
                    first, second = self._summarize(_row(3600), row, _row(4500), _row(5400))["buckets"]
                    for name, expected in baseline.items():
                        self.assertEqual(first[name], None if name in affected else expected, name)
                        self.assertEqual(second[name], expected, name)

    def test_missing_window_breaks_streak_and_partial_tail_cannot_extend_it(self):
        """首小时不计，空窗断开递增段，最后半窗仅展示。 / Ignore warm-up, split streaks at gaps and display the unfinished tail only."""
        report = self._elapsed(_row(3599.5, 99), _row(3600, 1), _row(5400, 2),
                                 _row(9000, 3), _row(10800, 4), _row(12600, 5))
        self.assertEqual(report["lastResourceSeconds"], 12600)
        self.assertEqual(report["resourceRows"], 6)
        self.assertEqual(report["completeHalfHourBuckets"], 4)
        self.assertEqual(report["longestIncreasingCompleteWorkingSetRun"], 2)
        self.assertEqual([(b["index"], b["workingSetMiB"], b["complete"]) for b in report["buckets"]],
                         [(0, 1, True), (1, 2, True), (3, 3, True), (4, 4, True), (5, 5, False)])

    def test_no_complete_window_and_full_eight_hour_boundary(self):
        """未结束的第一窗不计，八小时终点只封闭末窗。 / Exclude the first partial window and use the eight-hour endpoint only to close the last one."""
        partial = self._elapsed(_row(3600), _row(5399.99))
        self.assertEqual(partial["completeHalfHourBuckets"], 0)
        self.assertEqual(partial["longestIncreasingCompleteWorkingSetRun"], 0)
        full = self._elapsed(*[_row(3600 + 1800 * i, i + 1) for i in range(15)])
        self.assertEqual(len(full["buckets"]), 14)
        self.assertEqual(full["completeHalfHourBuckets"], 14)
        self.assertEqual(full["longestIncreasingCompleteWorkingSetRun"], 14)
        self.assertEqual(full["buckets"][-1]["workingSetMiB"], 14)

    def test_equal_medians_break_streak_before_display_rounding(self):
        """相等的工作集不能延长趋势，单字节增长仍按原值统计。 / Equal working sets break a run while one-byte rises count before display rounding."""
        rows = [_row(3600 + 1800 * i) for i in range(6)]
        for row, extra in zip(rows, (1, 2, 2, 3, 4, 5)):
            row["Resource"]["WorkingSet"] += extra
        self.assertEqual(self._elapsed(*rows)["longestIncreasingCompleteWorkingSetRun"], 3)

    def test_reject_invalid_seconds_and_empty_input(self):
        """拒绝缺失、非有限、倒序或重复的时间戳。 / Reject absent, non-finite, reversed or duplicated timestamps."""
        for second in (None, False, True, -0.1, "3600", [], {}, 2**63, float("nan"), float("inf"), -float("inf")):
            with self.subTest(second=second), self.assertRaises(ValueError):
                self._summarize(_row(second))
        for rows in ((), ({},), ({"Resource": {}},), ({"Resource": None},),
                     (_row(3600), _row(3600)), (_row(3600), _row(3599))):
            with self.subTest(rows=rows), self.assertRaises(ValueError):
                self._summarize(*rows)

    def test_reject_malformed_diagnostics(self):
        """类型错误和负计数必须报错，不得标成缺测。 / Invalid types and negative counters must raise errors, not gaps."""
        for group, fields in _row(3600).items():
            for field in fields:
                if field == "Seconds":
                    continue
                for value in (True, False, -1, "17", [], {}, 2**63, float("nan"), float("inf"), -float("inf")):
                    with self.subTest(group=group, field=field, value=value), self.assertRaises(ValueError):
                        row = _row(3900)
                        row[group][field] = value
                        self._summarize(_row(3600), row, _row(5400))
        for group in ("Gc", "LinuxMemory", "ThreadObservation"):
            with self.subTest(group=group), self.assertRaises(ValueError):
                row = _row(3600)
                row[group] = []
                self._summarize(row)

    def test_working_set_required_but_optional_groups_may_be_absent(self):
        """工作集是趋势计算的必填值，旧记录仍可缺少诊断组。 / Require working sets but allow legacy records without optional groups."""
        for resource in ({"Seconds": 3600}, {"Seconds": 3600, "WorkingSet": None}):
            with self.subTest(resource=resource), self.assertRaises(ValueError):
                self._summarize({"Resource": resource})
        minimal = {"Resource": {"Seconds": 3600, "WorkingSet": 0}}
        bucket = self._summarize(minimal, _row(5400))["buckets"][0]
        self.assertEqual(bucket["workingSetMiB"], 0)
        for key in ("managedBytesMiB", "privateBytesMiB", "linuxPssMiB", "linuxPrivateDirtyMiB",
                    "linuxAnonymousMiB", "gcHeapMiB", "gcFragmentedMiB", "gcHeapLessFragmentationMiB",
                    "gcCommittedMiB", "gen2CollectionsEnd", "poolThreads", "processThreads"):
            self.assertIsNone(bucket[key], key)

    def test_counter_inputs_are_integers_even_when_medians_are_fractional(self):
        """允许中位数出现小数，但原始计数必须为整数。 / Medians may be fractional, but individual counters must be integers."""
        for group, field in (("Resource", "Threads"), ("ThreadObservation", "PoolThreads"), ("Gc", "Gen2Collections")):
            for value in (1.0, 1.5):
                with self.subTest(group=group, value=value), self.assertRaises(ValueError):
                    row = _row(3600)
                    row[group][field] = value
                    self._summarize(row)

    def test_reject_fragmentation_above_heap_even_when_median_is_valid(self):
        """单个样本碎片超过堆大小即拒绝。 / Reject any sample whose fragmentation exceeds its heap size."""
        row = _row(4000)
        row["Gc"]["FragmentedBytes"] = row["Gc"]["HeapSizeBytes"] + 1
        with self.assertRaises(ValueError):
            self._summarize(_row(3600), row, _row(4500), _row(5400))
