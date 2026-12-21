# ============================================================================
# 文件名称 / File Name   : test_win11_communication_ui_load.py
# 项目/模块 / Module      : tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-14
# 修改记录 / History     : 2026-12-14 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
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
"""验证 test win11 communication ui load.py 的输入边界与拒绝条件。 / Exercises accepted inputs and rejection paths for test win11 communication ui load.py."""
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
    """汇集 win11 communication ui load.py 的成功条件和回归用例。 / Groups regression cases for win11 communication ui load.py."""
    def verify(self, report):
        """核对 test win11 communication ui load.py 的输入约束，检查范围包括 verify。 / Check test win11 communication ui load.py invariants including verify.

        Args:
            report: 待处理的原始输入，不能预先视作已通过。 / Original input whose validity must not be assumed.

        Returns:
            verify 针对本次输入的结果。 / Result of verify for this input.
        """
        return VERIFIER.verify(report, "communication-ui-load-1801", 5216)

    def test_accepted_archived_report(self):
        """验证 win11 communication ui load.py 场景下的 accepted archived report，以实际断言为判据。 / Check the observable outcome for “accepted archived report” in win11 communication ui load.py."""
        self.assertEqual(self.verify(REPORT)["result"], "PASS")

    def test_application_pass_cannot_hide_unloaded_page(self):
        """核对拒绝条件（application pass cannot hide unloaded page），避免无效输入被计为成功。 / Exercise the negative case “application pass cannot hide unloaded page” and check rejection."""
        changed = copy.deepcopy(REPORT)
        changed["PageStayedLoaded"] = False
        self.assertFalse(self.verify(changed)["checks"]["page stayed loaded"])

    def test_application_pass_cannot_hide_temporary_lock(self):
        """核对拒绝条件（application pass cannot hide temporary lock），避免无效输入被计为成功。 / Exercise the negative case “application pass cannot hide temporary lock” and check rejection."""
        changed = copy.deepcopy(REPORT)
        changed["LockObserved"] = True
        self.assertFalse(self.verify(changed)["checks"]["no application lock"])

    def test_heartbeat_pass_cannot_hide_temporary_lock(self):
        """核对拒绝条件（heartbeat pass cannot hide temporary lock），避免无效输入被计为成功。 / Exercise the negative case “heartbeat pass cannot hide temporary lock” and check rejection."""
        changed = copy.deepcopy(REPORT)
        changed["Heartbeat"]["LockObserved"] = True
        self.assertFalse(self.verify(changed)["checks"]["heartbeat no application lock"])

    def test_application_pass_cannot_hide_slow_heartbeat(self):
        """核对拒绝条件（application pass cannot hide slow heartbeat），避免无效输入被计为成功。 / Exercise the negative case “application pass cannot hide slow heartbeat” and check rejection."""
        changed = copy.deepcopy(REPORT)
        changed["Heartbeat"]["P99DelayMilliseconds"] = 101
        self.assertFalse(self.verify(changed)["checks"]["heartbeat p99"])

    def test_application_pass_cannot_hide_missing_ticks(self):
        """核对拒绝条件（application pass cannot hide missing ticks），避免无效输入被计为成功。 / Exercise the negative case “application pass cannot hide missing ticks” and check rejection."""
        changed = copy.deepcopy(REPORT)
        changed["Heartbeat"]["ObservedTicks"] -= 21
        changed["Heartbeat"]["Posted"] -= 21
        changed["Heartbeat"]["Executed"] -= 21
        self.assertFalse(self.verify(changed)["checks"]["heartbeat tick accounting"])

    def test_application_pass_cannot_hide_command_loss(self):
        """核对拒绝条件（application pass cannot hide command loss），避免无效输入被计为成功。 / Exercise the negative case “application pass cannot hide command loss” and check rejection."""
        changed = copy.deepcopy(REPORT)
        changed["CommandsAcknowledged"] -= 1
        self.assertFalse(self.verify(changed)["checks"]["commands balanced"])

    def test_application_pass_cannot_hide_missing_device(self):
        """核对拒绝条件（application pass cannot hide missing device），避免无效输入被计为成功。 / Exercise the negative case “application pass cannot hide missing device” and check rejection."""
        changed = copy.deepcopy(REPORT)
        changed["Reads"][19] = copy.deepcopy(changed["Reads"][0])
        self.assertFalse(self.verify(changed)["checks"]["20 unique devices"])

    def test_application_pass_cannot_hide_subscription_accounting_error(self):
        """核对拒绝条件（application pass cannot hide subscription accounting error），避免无效输入被计为成功。 / Exercise the negative case “application pass cannot hide subscription accounting error” and check rejection."""
        changed = copy.deepcopy(REPORT)
        changed["Reads"][0]["Subscription"]["Offered"] += 1
        self.assertFalse(self.verify(changed)["checks"]["read 00"])


if __name__ == "__main__":
    unittest.main()
