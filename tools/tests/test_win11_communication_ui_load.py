# ============================================================================
# 文件名称 / File Name   : test_win11_communication_ui_load.py
# 项目/模块 / Module      : tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-14
# 修改记录 / History     : 2026-12-14 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
#                          2026-12-21 Codex 覆盖峰值时间与计数偏差 / Test peak timing and inconsistent tick counts
# 功能说明 / Description : 验证 test win11 communication ui load.py 的输入边界与拒绝条件。
#                          Exercises accepted inputs and rejection paths for test win11 communication ui load.py.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
# 生成时间 / Generated   : 2026-12-14
# 核心职责 / Core Duty   : 用独立用例检查期望结果和失败路径。
#                          Check expected results and failure paths in isolated cases.
# 关键约束 / Constraints : 失败样本必须触发对应拒绝条件，不能通过跳过断言获得成功。
#                          Negative cases must reach the intended rejection without skipping assertions.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""对照归档记录检查新版复核程序。 / Run the current verifier against an archived observation."""
import copy
import importlib.util
import json
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
MODULE_PATH = ROOT / "tools" / "Verify-Win11CommunicationUiLoad.py"
SPEC = importlib.util.spec_from_file_location("win11_ui_load_verifier", MODULE_PATH)
VERIFIER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(VERIFIER)
REPORT = json.loads((ROOT / "docs" / "communication" / "evidence" / "b919e6f-win11-ui" /
                     "communication-ui-load-1801.json").read_text(encoding="utf-8"))


class Win11UiLoadVerifierTests(unittest.TestCase):
    """逐项修改通过记录，验证每个异常都能独立触发失败。 / Change one condition at a time to isolate each rejection."""
    def verify(self, report):
        """按归档时的命令和进程号复核测试输入。 / Use the command and process ID recorded at launch.

        Args:
            report: 待处理的原始输入，不能预先视作已通过。 / Original input whose validity must not be assumed.

        Returns:
            包含各检查项的复核结果。 / Verdict with individual checks.
        """
        return VERIFIER.verify(report, "communication-ui-load-1801", 5216)

    def test_accepted_archived_report(self):
        """旧报告未记录峰值时刻，仍按当时已有的测量值复算。 / Recheck older measurements without requiring peak timestamps."""
        self.assertEqual(self.verify(REPORT)["result"], "PASS")

    def test_application_pass_cannot_hide_unloaded_page(self):
        """离开通讯页后不能认定界面持续刷新。 / Leaving the page invalidates continuous UI observation."""
        changed = copy.deepcopy(REPORT)
        changed["PageStayedLoaded"] = False
        self.assertFalse(self.verify(changed)["checks"]["page stayed loaded"])

    def test_application_pass_cannot_hide_temporary_lock(self):
        """短暂锁屏也会遮挡工作台。 / Even a brief lock hides the workbench."""
        changed = copy.deepcopy(REPORT)
        changed["LockObserved"] = True
        self.assertFalse(self.verify(changed)["checks"]["no application lock"])

    def test_heartbeat_pass_cannot_hide_temporary_lock(self):
        """即使主报告未记录锁屏，也要检查心跳期间的锁屏事件。 / Check heartbeat lock events independently of the outer report."""
        changed = copy.deepcopy(REPORT)
        changed["Heartbeat"]["LockObserved"] = True
        self.assertFalse(self.verify(changed)["checks"]["heartbeat no application lock"])

    def test_peak_time_matches_measured_delay(self):
        """复算派发延迟，并拒绝观测范围外的采样间隔。 / Recompute dispatch delay and reject gaps outside the run."""
        changed = copy.deepcopy(REPORT)
        heartbeat = changed["Heartbeat"]
        heartbeat["PeakTiming"] = {
            "ProducerGapStartUtc": heartbeat["StartedUtc"],
            "ProducerGapMilliseconds": 75.4,
            "DispatcherPostUtc": "2026-12-14T02:12:19.9200009+00:00",
            "DispatcherRunUtc": "2026-12-14T02:12:20.0473062+00:00",
        }
        self.assertTrue(self.verify(changed)["checks"]["heartbeat peak timing"])
        for key, value in (("ProducerGapMilliseconds", 1802000), ("ProducerGapMilliseconds", -1),
                           ("DispatcherPostUtc", "2026-12-14T02:12:19.920000"),
                           ("DispatcherRunUtc", "2026-12-14T02:12:20.050000Z"),
                           ("ProducerGapStartUtc", None)):
            with self.subTest(key=key, value=value):
                invalid = copy.deepcopy(changed)
                invalid["Heartbeat"]["PeakTiming"][key] = value
                self.assertFalse(self.verify(invalid)["checks"]["heartbeat peak timing"])

    def test_inconsistent_summary(self):
        """拒绝虚增丢失次数及低于分位值的最大延迟。 / Reject inflated loss counts and a maximum below p99."""
        changed = copy.deepcopy(REPORT)
        changed["Heartbeat"]["MissingTicks"] += 1
        changed["Heartbeat"]["MaximumDelayMilliseconds"] = 1
        checks = self.verify(changed)["checks"]
        self.assertFalse(checks["heartbeat tick accounting"])
        self.assertFalse(checks["heartbeat maximum"])

    def test_application_pass_cannot_hide_slow_heartbeat(self):
        """复核 p99 上限，防止直接沿用程序自报的通过结果。 / Enforce the p99 limit independently of the application verdict."""
        changed = copy.deepcopy(REPORT)
        changed["Heartbeat"]["P99DelayMilliseconds"] = 101
        self.assertFalse(self.verify(changed)["checks"]["heartbeat p99"])

    def test_application_pass_cannot_hide_missing_ticks(self):
        """已投递与已执行数量相等时，仍可能漏记定时器唤醒。 / Matching post and execution counts can still hide missed wakeups."""
        changed = copy.deepcopy(REPORT)
        changed["Heartbeat"]["ObservedTicks"] -= 21
        changed["Heartbeat"]["Posted"] -= 21
        changed["Heartbeat"]["Executed"] -= 21
        self.assertFalse(self.verify(changed)["checks"]["heartbeat tick accounting"])

    def test_application_pass_cannot_hide_command_loss(self):
        """每条已受理命令都必须收到应答。 / Every accepted command needs an acknowledgement."""
        changed = copy.deepcopy(REPORT)
        changed["CommandsAcknowledged"] -= 1
        self.assertFalse(self.verify(changed)["checks"]["commands balanced"])

    def test_application_pass_cannot_hide_missing_device(self):
        """重复记录不能补足缺失的设备。 / Duplicate records cannot replace a missing device."""
        changed = copy.deepcopy(REPORT)
        changed["Reads"][19] = copy.deepcopy(changed["Reads"][0])
        self.assertFalse(self.verify(changed)["checks"]["20 unique devices"])

    def test_application_pass_cannot_hide_subscription_accounting_error(self):
        """每个订阅样本都应能在交付、合并、丢弃或缓冲中找到去向。 / Account for each sample as delivered, coalesced, dropped or buffered."""
        changed = copy.deepcopy(REPORT)
        changed["Reads"][0]["Subscription"]["Offered"] += 1
        self.assertFalse(self.verify(changed)["checks"]["read 00"])


if __name__ == "__main__":
    unittest.main()
