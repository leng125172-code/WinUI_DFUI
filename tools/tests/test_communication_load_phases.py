# ============================================================================
# 文件名称 / File Name   : test_communication_load_phases.py
# 项目/模块 / Module      : tools/tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-01
# 修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
# 功能说明 / Description : 用合成采样核对轮询相位、首尾区间和线程池计数。
#                          Check polling phases, observation boundaries and thread pool counts with synthetic data.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-01
# 核心职责 / Core Duty   : 验证跨周期最短弧、5 ms 边界、缺批处理和多次运行隔离。
#                          Verify wraparound, 5 ms endpoints, partial batches and independent runs.
# 关键约束 / Constraints : 只在临时目录写入合成数据，不依赖正式长稳记录或现场设备。
#                          Write only temporary fixtures without relying on archived loads or field devices.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""以已知时间和计数检验诊断算法。 / Check diagnostic calculations against known timestamps and counts."""

from copy import deepcopy
import hashlib
import json
from pathlib import Path
import runpy
import subprocess
import sys
import tempfile
import unittest


_SCRIPT = Path(__file__).resolve().parents[1] / "Analyze-CommunicationLoadPhases.py"
_SUMMARIZE = runpy.run_path(str(_SCRIPT))["summarize"]
# [AI-Note] 沿用同一探针的三组订阅夹具，只添加线程和带七位小数的 UTC 时间。
# [AI-Note] Reuse the probe's three subscription groups and supply thread counts and seven-digit UTC fractions.
_FIXTURE = runpy.run_path(str(Path(__file__).with_name("test_communication_load_liveness.py")))["_row"]


def _row(tick: int, drain: bool = False) -> dict:
    """20 台设备相邻相位相差 5 ms，已完成工作每秒增加 100 项。 / Space 20 devices 5 ms apart and add 100 completions per second."""
    row = _FIXTURE(tick, draining=drain)
    row["Resource"].update(Threads=18, Subscriptions=60)
    row["ThreadObservation"].update(ProcessThreads=18, PoolThreads=9, PoolPending=0, PoolCompleted=tick * 100)
    for index, item in enumerate(row["Subscriptions"][40:]):
        stamp = f"2027-01-01T00:00:{tick % 60:02}.{index * 50_000:07}+00:00"
        item["OldestBufferedReceivedAt"] = stamp if item["BufferedSamples"] else None
    return row


class CommunicationLoadPhaseTests(unittest.TestCase):
    """独立验证每次采样和终止报告的对应关系。 / Match each journal to its own optional report."""

    def setUp(self):
        """分配可清理的输入目录。 / Allocate an isolated fixture directory with automatic cleanup."""
        temp = tempfile.TemporaryDirectory(prefix="dfui-phase-")
        self.addCleanup(temp.cleanup)
        self.directory = Path(temp.name)
        self.rows = [_row(tick) for tick in range(4)] + [_row(3, True)]
        self.report = {"Mode": "software_simulation_only_no_vendor_or_field", "Result": "PASS",
                       "RequestedSeconds": 3, "ActualSeconds": 3.02, "Devices": 20, "PointsPerDevice": 100,
                       "NominalPollIntervalMilliseconds": 100, "stoppedEarly": False, "Failure": None,
                       "EightHourResourceQualification": "NOT_RUN_DURATION_BELOW_8H_OR_INCOMPLETE"}

    def _write(self, rows: list, report: dict | None = None, directory: Path | None = None) -> Path:
        """保留字节顺序标记和换行用于独立核对文件摘要。 / Include a BOM and CRLF to check the raw file digest."""
        root = directory or self.directory
        root.mkdir(exist_ok=True)
        raw = "".join(json.dumps(row) + "\r\n" for row in rows)
        (root / "resources.jsonl").write_bytes(raw.encode("utf-8-sig"))
        if report is not None:
            data = {"ResourceRows": len(rows), "InitialResource": rows[0]["Resource"],
                    "FinalResource": rows[-1]["Resource"], **report}
            (root / "report.json").write_bytes(json.dumps(data).encode("utf-8"))
        return root

    def test_complete_preserves_original_bytes_and_verdict(self):
        """独立复核摘要，首行和排空行不计入运行段。 / Verify both hashes and exclude startup and drain from active metrics."""
        root = self._write(self.rows, self.report)
        before = {p.name: p.read_bytes() for p in root.iterdir()}
        result = _SUMMARIZE(root)
        self.assertEqual(before, {p.name: p.read_bytes() for p in root.iterdir()})
        self.assertEqual(hashlib.sha256(before["resources.jsonl"]).hexdigest(), result["resourcesSha256"])
        self.assertEqual(hashlib.sha256(before["report.json"]).hexdigest(), result["reportSha256"])
        self.assertEqual("complete_probe", result["record"])
        self.assertEqual(self.report["EightHourResourceQualification"], result["reportedResourceQualification"])
        self.assertEqual([1], result["incompleteFifoLines"])
        self.assertEqual([2, 4], result["running"]["lines"])
        self.assertEqual([1.01, 3.01], result["running"]["seconds"])
        self.assertEqual(5, result["drain"]["line"])
        self.assertIsNone(result["postWarmup"])
        metrics = result["running"]["metrics"]
        self.assertEqual({"min": 95, "median": 95, "max": 95, "count": 3}, metrics["arcMs"])
        self.assertEqual(2, metrics["peakDevices5Ms"]["median"])
        self.assertAlmostEqual(100, metrics["poolCompletedPerSecond"]["median"])

    def test_wrap_keeps_the_seventh_digit_and_includes_exactly_five_ms(self):
        """边界上 19 台同时落窗，第 20 台晚 100 ns。 / Include 19 devices on the boundary and exclude one 100 ns later."""
        fifo = self.rows[1]["Subscriptions"][40:]
        for index, item in enumerate(fifo):
            item["OldestBufferedReceivedAt"] = ("2027-01-01T00:00:00.998Z" if index < 10
                                               else "2027-01-01T00:00:01.0030000+00:00")
        fifo[-1]["OldestBufferedReceivedAt"] = "2027-01-01T00:00:01.0030001Z"
        for item in self.rows[2]["Subscriptions"][40:]:
            item["OldestBufferedReceivedAt"] = "2027-01-01T00:00:02Z"
        result = _SUMMARIZE(self._write(self.rows[:3]))
        self.assertEqual({"count": 2, "min": 0, "median": 2.50005, "max": 5.0001},
                         result["running"]["metrics"]["arcMs"])
        self.assertEqual(19, result["running"]["metrics"]["peakDevices5Ms"]["min"])
        self.assertEqual(20, result["running"]["metrics"]["peakDevices5Ms"]["max"])

    def test_partial_batch_keeps_thread_sample_even_when_fifo_is_full(self):
        """50 点已填满 FIFO 仍可能只发布了半批。 / A full 50-point FIFO may hold only half a batch."""
        self.rows[2]["Subscriptions"][40].update(Offered=1950, Dropped=1900)
        self.rows[2]["ThreadObservation"].update(PoolPending=17)
        result = _SUMMARIZE(self._write(self.rows))
        self.assertEqual([1, 3], result["incompleteFifoLines"])
        self.assertEqual(2, result["running"]["metrics"]["arcMs"]["count"])
        self.assertEqual(3, result["running"]["metrics"]["poolPending"]["count"])
        self.assertEqual(17, result["running"]["metrics"]["poolPending"]["max"])

    def test_orphaned_journal_keeps_last_active_sample_and_actual_rate(self):
        """无报告时不推断末行排空或运行完成。 / A missing report implies neither drain nor completion."""
        self.rows[2]["Resource"]["Seconds"] = 5.01
        result = _SUMMARIZE(self._write(self.rows[:3]))
        self.assertEqual("journal_only", result["record"])
        self.assertIsNone(result["reportSha256"])
        self.assertIsNone(result["drain"])
        self.assertEqual([2, 3], result["running"]["lines"])
        self.assertAlmostEqual(25, result["running"]["metrics"]["poolCompletedPerSecond"]["min"])

    def test_stopped_early_report_does_not_qualify(self):
        """主动停机的报告仍可诊断，保留未完成标识。 / Retain early-stop status even when drained metrics are available."""
        self.report.update(Result="FAIL", stoppedEarly=True, RequestedSeconds=28800)
        result = _SUMMARIZE(self._write(self.rows, self.report))
        self.assertEqual("incomplete_probe", result["record"])
        self.assertEqual(3, result["running"]["rows"])

    def test_warmup_endpoints_keep_drain_and_do_not_overlap(self):
        """满 3600 秒的行计入预热后窗口，末次采样不能提前一条。 / Include 3600 s and the final drain in the endpoint windows."""
        rows = [_row(tick) for tick in range(21)] + [_row(20, True)]
        for number, row in enumerate(rows):
            row["Resource"]["Seconds"] = 3598 + number
            if 2 <= number < 7:
                row["Resource"]["Threads"] = row["ThreadObservation"]["ProcessThreads"] = 17
        result = _SUMMARIZE(self._write(rows))
        self.assertEqual([3, 22], result["postWarmup"]["lines"])
        self.assertEqual(17.5, result["firstTenPostWarmup"]["metrics"]["processThreads"]["median"])
        self.assertEqual([13, 22], result["lastTenPostWarmup"]["lines"])
        self.assertEqual(18, result["lastTenPostWarmup"]["metrics"]["processThreads"]["median"])
        short = _SUMMARIZE(self._write(rows[:-1]))
        self.assertIsNone(short["firstTenPostWarmup"])
        self.assertIsNone(short["lastTenPostWarmup"])


    def test_reject_mislabeled_sessions_and_fifo_groups(self):
        """错误设备、换会话、错组及伪造读取都必须拒绝。 / Reject wrong devices, mixed sessions, swapped groups and readers."""
        for change in ("duplicate", "session", "swapped", "reader", "timestamp", "badUtc", "dropped"):
            with self.subTest(change=change):
                rows = deepcopy(self.rows)
                items = rows[2]["Subscriptions"]
                if change == "duplicate":
                    items[40] = items[41]
                elif change == "session":
                    items[40]["Session"]["Generation"] = 2
                elif change == "swapped":
                    items[20], items[40] = items[40], items[20]
                elif change == "reader":
                    items[40]["Reading"] = True
                elif change == "timestamp":
                    items[40]["OldestBufferedReceivedAt"] = None
                elif change == "badUtc":
                    items[40]["OldestBufferedReceivedAt"] = "2027-01-32T00:00:00.0100000Z"
                else:
                    items[40]["Dropped"] += 1
                with self.assertRaisesRegex(ValueError, "row 3"):
                    _SUMMARIZE(self._write(rows))

    def test_reject_clock_regression_split_thread_counts_and_late_rows(self):
        """不在计数重置、重复时刻或停机后样本之间计算速率。 / Never compute rates across resets, duplicate times or late rows."""
        for field, value in (("PoolCompleted", 1), ("ProcessThreads", 17), ("PoolPending", True),
                             ("Seconds", 1.01), ("Seconds", float("inf"))):
            with self.subTest(field=field):
                rows = deepcopy(self.rows)
                rows[2]["Resource" if field == "Seconds" else "ThreadObservation"][field] = value
                with self.assertRaisesRegex(ValueError, "row 3"):
                    _SUMMARIZE(self._write(rows))
        with self.assertRaisesRegex(ValueError, "row 6"):
            _SUMMARIZE(self._write(self.rows + [_row(4)]))

    def test_reject_different_mode_period_or_report(self):
        """拒绝错用现场、不同周期或其他运行的报告。 / Reject a field mode, changed period or unrelated terminal report."""
        for key, value in (("Mode", "field"), ("NominalPollIntervalMilliseconds", 200),
                           ("ResourceRows", 4), ("InitialResource", {}), ("FinalResource", {})):
            with self.subTest(key=key), self.assertRaises(ValueError):
                _SUMMARIZE(self._write(self.rows, {**self.report, key: value}))
        with self.assertRaises(ValueError):
            _SUMMARIZE(self._write(self.rows[:-1], self.report))

    def test_cli_keeps_runs_separate_and_rejects_torn_tail(self):
        """独立输出各自摘要。损坏的末行不应被悄悄丢弃。 / Keep runs separate and never silently drop a torn last row."""
        first = self._write(self.rows, self.report, self.directory / "full")
        second = self._write(self.rows[:3], directory=self.directory / "part")
        command = [sys.executable, "-B", str(_SCRIPT), str(first), str(second)]
        result = subprocess.run(command, check=True, capture_output=True)
        runs = json.loads(result.stdout)["runs"]
        self.assertEqual([5, 3], [item["resourceRows"] for item in runs])
        self.assertNotEqual(runs[0]["resourcesSha256"], runs[1]["resourcesSha256"])
        with (second / "resources.jsonl").open("ab") as stream:
            stream.write(b'{"Resource":')
        failed = subprocess.run(command, check=False, capture_output=True)
        self.assertEqual(1, failed.returncode)
        failure = json.loads(failed.stdout)
        self.assertEqual(2, failure["input"])
        self.assertNotIn("runs", failure)
        self.assertIn("row 4", failure["error"])


if __name__ == "__main__":
    unittest.main()
