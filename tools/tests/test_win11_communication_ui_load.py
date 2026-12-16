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
    def verify(self, report):
        return VERIFIER.verify(report, "communication-ui-load-1801", 5216)

    def test_accepted_archived_report(self):
        self.assertEqual(self.verify(REPORT)["result"], "PASS")

    def test_application_pass_cannot_hide_unloaded_page(self):
        changed = copy.deepcopy(REPORT)
        changed["PageStayedLoaded"] = False
        self.assertFalse(self.verify(changed)["checks"]["page stayed loaded"])

    def test_application_pass_cannot_hide_temporary_lock(self):
        changed = copy.deepcopy(REPORT)
        changed["LockObserved"] = True
        self.assertFalse(self.verify(changed)["checks"]["no application lock"])

    def test_heartbeat_pass_cannot_hide_temporary_lock(self):
        changed = copy.deepcopy(REPORT)
        changed["Heartbeat"]["LockObserved"] = True
        self.assertFalse(self.verify(changed)["checks"]["heartbeat no application lock"])

    def test_application_pass_cannot_hide_slow_heartbeat(self):
        changed = copy.deepcopy(REPORT)
        changed["Heartbeat"]["P99DelayMilliseconds"] = 101
        self.assertFalse(self.verify(changed)["checks"]["heartbeat p99"])

    def test_application_pass_cannot_hide_missing_ticks(self):
        changed = copy.deepcopy(REPORT)
        changed["Heartbeat"]["ObservedTicks"] -= 21
        changed["Heartbeat"]["Posted"] -= 21
        changed["Heartbeat"]["Executed"] -= 21
        self.assertFalse(self.verify(changed)["checks"]["heartbeat tick accounting"])

    def test_application_pass_cannot_hide_command_loss(self):
        changed = copy.deepcopy(REPORT)
        changed["CommandsAcknowledged"] -= 1
        self.assertFalse(self.verify(changed)["checks"]["commands balanced"])

    def test_application_pass_cannot_hide_missing_device(self):
        changed = copy.deepcopy(REPORT)
        changed["Reads"][19] = copy.deepcopy(changed["Reads"][0])
        self.assertFalse(self.verify(changed)["checks"]["20 unique devices"])

    def test_application_pass_cannot_hide_subscription_accounting_error(self):
        changed = copy.deepcopy(REPORT)
        changed["Reads"][0]["Subscription"]["Offered"] += 1
        self.assertFalse(self.verify(changed)["checks"]["read 00"])


if __name__ == "__main__":
    unittest.main()
