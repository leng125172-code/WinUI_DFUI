# ============================================================================
# 文件名称 / File Name   : test_communication_load_liveness.py
# 项目/模块 / Module      : tools/tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-01
# 修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
# 功能说明 / Description : 用合成记录检查单台模拟设备停读、订阅停收和 FIFO 异常能否被识别。
#                          Check that one stalled reader, blocked subscriber or broken FIFO is detected.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-01
# 核心职责 / Core Duty   : 即使全局计数增长、任务未退出，仍须检查每台设备的实际交付。
#                          Check each device even when aggregate counts rise and tasks remain incomplete.
# 关键约束 / Constraints : 合成输入只写临时目录，禁止依赖现场设备、历史长稳目录或授权文件。
#                          Use temporary fixtures without field access, historical runs or license files.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""模拟停读、停收和停机边界。 / Exercise polling, delivery and drain boundaries with synthetic data."""

from copy import deepcopy
import hashlib
import importlib.util
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from uuid import UUID


_SCRIPT = Path(__file__).resolve().parents[1] / "Verify-CommunicationLoadLiveness.py"
_SPEC = importlib.util.spec_from_file_location("communication_load_liveness", _SCRIPT)
_AUDIT = importlib.util.module_from_spec(_SPEC)
_SPEC.loader.exec_module(_AUDIT)


def _row(tick: int, draining: bool = False) -> dict:
    """按模拟秒数生成独立快照。排空时仅改变任务状态和采样时间。 / Build one second of counts or a drained worker snapshot."""
    devices, subscriptions = [], []
    for index in range(20):
        name = f"load-{index}"
        session = {"DeviceId": name, "Generation": 1, "ConnectionId": str(UUID(int=index + 1))}
        devices.append({"DeviceId": name, "Owner": {"Session": session},
                        "Polling": {"Started": True, "Stopping": False, "Attempts": tick * 10,
                                    "PublishedBatches": tick * 10, "PublishedSamples": tick * 1000}})
    offered = tick * 1000
    for group in ("fast", "slow", "fifo"):
        delivered = {"fast": offered, "slow": tick * 200, "fifo": 0}[group]
        buffered = min(50, offered) if group == "fifo" else 0
        peak = min(offered, 50 if group == "fifo" else 100)
        dropped = offered - buffered if group == "fifo" else 0
        for device in devices:
            subscriptions.append({
                "Session": device["Owner"]["Session"].copy(), "Offered": offered, "Delivered": delivered,
                "Coalesced": offered - delivered - buffered - dropped, "Dropped": dropped,
                "BufferedSamples": buffered, "PeakBufferedSamples": peak, "BufferedBytes": 12 * buffered,
                "PeakBufferedBytes": 12 * peak, "Reading": False, "Completed": False, "Disposed": False,
            })
    return {"Resource": {"Seconds": tick + (0.05 if draining else 0.01)}, "Devices": devices,
            "Subscriptions": subscriptions, "ThreadObservation": {
                "ProbeTasksTotal": 3, "ProbeTasksIncomplete": 0 if draining else 3,
                "ProbeTasksSucceeded": 3 if draining else 0, "ProbeTasksFaulted": 0, "ProbeTasksCancelled": 0}}


class DeviceLivenessTests(unittest.TestCase):
    """从同一份有效记录出发，每次只破坏一项约束。 / Isolate each fault using an otherwise valid trace."""

    def setUp(self):
        """准备三段运行采样和一行停流快照。 / Prepare three active intervals and one drained sample."""
        temp = tempfile.TemporaryDirectory(prefix="dfui-liveness-")
        self.addCleanup(temp.cleanup)
        self.directory = Path(temp.name)
        self.rows = [_row(i) for i in range(4)] + [_row(3, draining=True)]
        final = deepcopy(self.rows[-1]["Subscriptions"])
        for item in final:
            item.update(Completed=True, Disposed=True, Dropped=item["Dropped"] + item["BufferedSamples"],
                        BufferedSamples=0, BufferedBytes=0)
        self.report = {
            "Result": "PASS", "Failure": None, "stoppedEarly": False, "ResourcesReleased": True,
            "Mode": "software_simulation_only_no_vendor_or_field", "ProcessArchitecture": "X64",
            "RequestedSeconds": 3, "ActualSeconds": 3.04, "ResourceRows": len(self.rows),
            "MaximumResourceSampleGapSeconds": 1.0,
            "Devices": 20, "PointsPerDevice": 100, "NominalPollIntervalMilliseconds": 100,
            "InitialResource": self.rows[0]["Resource"].copy(), "FinalResource": self.rows[-1]["Resource"].copy(),
            "EightHourResourceQualification": "NOT_RUN_DURATION_BELOW_8H_OR_INCOMPLETE", "SubscriptionStatistics": final,
        }
        self.journal = self.directory / "resources.jsonl"
        self.terminal = self.directory / "report.json"

    def _write(self):
        """保留 CRLF 原始字节用于校验摘要。 / Write CRLF bytes so newline normalization changes the digest."""
        self.journal.write_bytes(b"".join(json.dumps(row).encode() + b"\r\n" for row in self.rows))
        self.terminal.write_bytes(json.dumps(self.report).encode())

    def _reject(self, reason: str):
        """检查失败原因能定位被破坏的记录。 / Require the rejection to identify the affected evidence."""
        self._write()
        with self.assertRaisesRegex(ValueError, reason):
            _AUDIT.audit(self.directory)

    def test_active_intervals_and_read_only_digests(self):
        """记录最小增量，排除末尾停流区间，保留原资源结论。 / Exclude drain from progress and retain the resource verdict."""
        self.report["EightHourResourceQualification"] = "FAIL_OR_REQUIRES_REVIEW"
        self._write()
        before = {p.name: p.read_bytes() for p in self.directory.iterdir()}
        result = _AUDIT.audit(self.directory)
        self.assertEqual(before, {p.name: p.read_bytes() for p in self.directory.iterdir()})
        self.assertEqual(hashlib.sha256(before["resources.jsonl"]).hexdigest(), result["resourcesSha256"])
        self.assertEqual(hashlib.sha256(before["report.json"]).hexdigest(), result["reportSha256"])
        self.assertEqual("FAIL_OR_REQUIRES_REVIEW", result["reportedResourceQualification"])
        self.assertEqual(3, result["runningIntervals"])
        self.assertEqual(20, len(result["minimumRunningDeltas"]))
        self.assertEqual({"Attempts": 10, "PublishedBatches": 10, "PublishedSamples": 1000,
                          "fast.Offered": 1000, "fast.Delivered": 1000, "slow.Offered": 1000, "slow.Delivered": 200,
                          "fifo.Offered": 1000, "fifo.Dropped": 950}, result["minimumRunningDeltas"]["load-19"])

    def test_partial_publication_and_independent_device_order(self):
        """轮询和订阅在不同时刻采样，首批尚未填满 FIFO。 / Allow a partial first FIFO and reordered device lists."""
        self.rows[0]["Devices"][0]["Polling"]["Attempts"] = 1
        self.rows[0]["Subscriptions"][40].update(Offered=19, BufferedSamples=19, PeakBufferedSamples=19,
                                                 BufferedBytes=228, PeakBufferedBytes=228)
        self.rows[1]["Devices"].reverse()
        items = self.rows[2]["Subscriptions"]
        items[0], items[19] = items[19], items[0]
        self._write()
        self.assertEqual(3, _AUDIT.audit(self.directory)["runningIntervals"])

    def test_stalled_device_recovers_before_final_totals(self):
        """单台停读一段后追回，整场均值和最终数均正常。 / Detect a polling stall despite later catch-up."""
        self.rows[2]["Devices"][7]["Polling"] = self.rows[1]["Devices"][7]["Polling"]
        self._reject("rows 2-3 load-7 Attempts stalled")

    def test_fast_or_slow_reader_never_woken(self):
        """即使全部样本已合并、任务仍在等待，也必须发现未交付。 / Catch blocked readers even with balanced coalescing."""
        for offset, group in ((0, "fast"), (20, "slow")):
            with self.subTest(group=group):
                item = self.rows[2]["Subscriptions"][offset + 9]
                saved = item.copy()
                delivered = self.rows[1]["Subscriptions"][offset + 9]["Delivered"]
                item.update(Reading=True, Delivered=delivered, Coalesced=item["Offered"] - delivered)
                self._reject(f"rows 2-3 load-9 {group}.Delivered stalled")
                item.update(saved)

    def test_full_fifo_must_continue_evicting(self):
        """FIFO 满后容量不变，投递和淘汰仍应增加。 / A full FIFO must keep accepting and evicting samples."""
        self.rows[2]["Subscriptions"][58] = self.rows[1]["Subscriptions"][58]
        self._reject("load-18 fifo.Offered stalled")

    def test_fifo_cannot_be_read_or_exceed_capacity(self):
        """在计数守恒时仍拒绝消费或超容。 / Reject an unexpected reader or excess peak despite balanced accounting."""
        item = self.rows[2]["Subscriptions"][45]
        item.update(Delivered=1, Dropped=item["Dropped"] - 1)
        self._reject("load-5 fifo expected unread")
        item.update(PeakBufferedSamples=51)
        self._reject("load-5 fifo invalid buffer")

    def test_missing_device_or_duplicate_subscriber(self):
        """总数符合时仍核对每组会话唯一性。 / Verify identities when list lengths still match."""
        items = self.rows[2]["Subscriptions"]
        items[27] = items[26]
        self._reject("load-6 slow duplicate")
        self.rows[2]["Devices"].pop()
        self._reject("expected 20 devices")

    def test_foreign_run_rejected_even_with_identical_device_name(self):
        """另一场同名模拟设备不能续接当前计数。 / Reject a foreign session even when its device name matches."""
        self.rows[2]["Devices"][19]["Owner"]["Session"]["ConnectionId"] = str(UUID(int=900))
        self._reject("row 3 device session changed")

    def test_polling_and_delivery_counts_require_real_integers(self):
        """布尔值和小数都不能冒充累计次数。 / Reject boolean and floating-point event counts."""
        self.rows[0]["Devices"][7]["Polling"]["Attempts"] = True
        self._reject("load-7 invalid Attempts")
        self.rows[0]["Devices"][7]["Polling"]["Attempts"] = 0
        self.rows[1]["Subscriptions"][33]["Delivered"] = 200.0
        self._reject("load-13 slow invalid Delivered")

    def test_published_points_must_cover_whole_batches(self):
        """总发布点数必须与设备批次对应。 / Reject a partial batch in the atomic polling snapshot."""
        self.rows[2]["Devices"][2]["Polling"]["PublishedSamples"] -= 1
        self._reject("load-2 inconsistent read")

    def test_report_must_match_drained_session_and_delivery(self):
        """消费者退出后不能再增加已交付数。 / Reject delivery changes after consumers exit."""
        self.report["SubscriptionStatistics"][21].update(Offered=3001, Delivered=601)
        self._reject("report load-1 slow.Delivered changed after consumer exit")

    def test_early_worker_exit_not_a_drain(self):
        """中途任务退出不能作为停流行跳过。 / Never skip a mid-run worker exit as a terminal drain."""
        self.rows[2]["ThreadObservation"] = self.rows[-1]["ThreadObservation"]
        self._reject("row 3 unexpected probe worker state")

    def test_no_truncated_or_interrupted_evidence(self):
        """缺少终止采样或进程提前退出时拒绝结论。 / Decline truncated journals and early shutdown."""
        self.rows.pop()
        self._reject("journal length")
        self.report["stoppedEarly"] = True
        self._reject("incomplete software load")

    def test_receipt_hash_and_declared_build_scope(self):
        """按启动文件原始字节标记来源，拒绝架构不匹配。 / Hash receipt bytes and reject cross-architecture input."""
        self._write()
        receipt = {"scope": self.report["Mode"], "requestedSeconds": 3, "architecture": "x64",
                   "sourceCommit": "a" * 40, "packageReportSha256": "b" * 64, "consumerDllSha256": "c" * 64}
        path = self.directory / "start-receipt.json"
        path.write_bytes(json.dumps(receipt).encode())
        build = _AUDIT.audit(self.directory)["declaredBuild"]
        self.assertEqual(build["sourceCommit"], receipt["sourceCommit"])
        self.assertEqual(build["consumerDllSha256"], receipt["consumerDllSha256"])
        self.assertEqual(build["packageReportSha256"], receipt["packageReportSha256"])
        self.assertEqual(build["receiptSha256"], hashlib.sha256(path.read_bytes()).hexdigest())
        self.report["ProcessArchitecture"] = "Arm64"
        self._reject("receipt duration or architecture mismatch")

    def test_regression_during_drain_is_still_rejected(self):
        """停流时允许持平，不能让累计计数回退。 / Drain counters can remain flat but must never regress."""
        self.rows[-1]["Devices"][16]["Polling"] = self.rows[2]["Devices"][16]["Polling"]
        self._reject("rows 4-5 load-16 Attempts regressed")

    def test_missing_interval_and_bad_gap_summary(self):
        """时间戳回退或报告隐去的间隔不能通过。 / Reject a reversed timestamp and a concealed observation gap."""
        self.report["MaximumResourceSampleGapSeconds"] = 0.5
        self._reject("maximum sampling gap differs")
        self.rows[2]["Resource"]["Seconds"] = 0.1
        self._reject("row 3 invalid sampling time")

    def test_cli_failure_is_nonzero_and_does_not_create_evidence(self):
        """尚无终止报告时命令失败，保持目录原样。 / Fail without creating evidence when no report exists."""
        result = subprocess.run([sys.executable, str(_SCRIPT), str(self.directory)], capture_output=True, check=False)
        self.assertEqual(1, result.returncode)
        self.assertEqual("LIVENESS_UNCONFIRMED", json.loads(result.stdout)["status"])
        self.assertEqual([], list(self.directory.iterdir()))


if __name__ == "__main__":
    unittest.main()
