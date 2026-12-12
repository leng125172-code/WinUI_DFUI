import copy
import importlib.util
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[2]
SPEC = importlib.util.spec_from_file_location("communication_p1", ROOT / "tools" / "Verify-CommunicationP1.py")
assert SPEC and SPEC.loader
P1 = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(P1)


class CommunicationP1GateTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.profile = json.loads((ROOT / "tools" / "communication-p1-acceptance.json").read_text(encoding="utf-8"))
        cls.fingerprint, cls.inputs = P1.source_fingerprint()
        cls.baseline_fingerprint = cls.profile["sourceFingerprintSha256"]

    def assert_rejected(self, mutate):
        profile = copy.deepcopy(self.profile)
        mutate(profile)
        with self.assertRaises(ValueError):
            P1.validate_profile(profile, self.baseline_fingerprint)

    def test_reviewed_profile_accepts_only_its_exact_source_fingerprint_and_projects(self):
        P1.validate_profile(self.profile, self.baseline_fingerprint)
        if self.fingerprint != self.baseline_fingerprint:
            with self.assertRaises(ValueError):
                P1.validate_profile(self.profile, self.fingerprint)
        else:
            P1.validate_profile(self.profile, self.fingerprint)
        projects = P1.validate_projects()
        self.assertEqual(set(projects), set(P1.PROJECT_IDS))
        self.assertGreater(len(self.inputs), 40)
        names = [record["path"] for record in self.inputs]
        self.assertEqual(names, sorted(names))

    def test_validate_only_cli_respects_exact_baseline_without_creating_evidence_directory(self):
        with tempfile.TemporaryDirectory() as directory:
            output = Path(directory) / "must-not-exist"
            result = subprocess.run(
                [sys.executable, str(ROOT / "tools" / "Verify-CommunicationP1.py"),
                 "--validate-only", "--platform", P1.native_architecture(), "--output", str(output)],
                cwd=ROOT, capture_output=True, text=True, encoding="utf-8", timeout=60)
            self.assertEqual(result.returncode == 0, self.fingerprint == self.baseline_fingerprint,
                             result.stdout + result.stderr)
            self.assertFalse(output.exists())
            if self.fingerprint == self.baseline_fingerprint:
                self.assertIn('"result": "PASS"', result.stdout)
            else:
                self.assertIn("P1 source fingerprint differs from the reviewed baseline", result.stderr)

    def test_stale_or_substituted_source_fingerprint_is_rejected(self):
        self.assert_rejected(lambda profile: profile.__setitem__("sourceFingerprintSha256", "0" * 64))
        required = {
            ".gitattributes", ".gitignore", "tools/Verify-CommunicationBoundary.py", "tools/Verify-CommunicationP1.py",
            "tools/tests/test_communication_p1.py", "tools/tests/test_communication_packages.py",
            "tools/tests/test_communication_boundary.py",
            ".github/workflows/communication-p1.yml",
            "docs/communication/HSL_13_0_4_SOURCE_INVENTORY.json",
            "docs/communication/HSL_13_0_4_SOURCE_DISPOSITION.csv",
            "docs/communication/SDK_PREVIEW_PACKAGE.md", "LICENSE", "assets/PackageIcon.png",
        }
        actual = {record["path"] for record in self.inputs}
        self.assertTrue(required <= actual)
        values = [(record["path"], (ROOT / record["path"]).read_bytes()) for record in self.inputs]
        changed = list(values)
        changed[0] = (changed[0][0], changed[0][1] + b"\n")
        self.assertNotEqual(P1.fingerprint_records(values), P1.fingerprint_records(changed))

    def test_scope_and_test_floor_cannot_be_widened_or_reduced(self):
        self.assert_rejected(lambda profile: profile.__setitem__("scope", "production_release"))
        self.assert_rejected(lambda profile: profile.__setitem__("minimumDiscoveredTests", 407))
        self.assert_rejected(lambda profile: profile.__setitem__("minimumDiscoveredTests", 410))
        self.assert_rejected(lambda profile: profile.__setitem__("redistributionEvidence", "accepted"))

    def test_required_test_set_cannot_be_shortened_replaced_duplicated_or_extended(self):
        self.assert_rejected(lambda profile: profile.__setitem__("requiredTestCases", profile["requiredTestCases"][:-1]))
        self.assert_rejected(lambda profile: profile["requiredTestCases"].__setitem__(0, "UnreviewedReplacement"))
        self.assert_rejected(lambda profile: profile["requiredTestCases"].append(profile["requiredTestCases"][0]))
        self.assert_rejected(lambda profile: profile["requiredTestCases"].append("UnreviewedAdditionalTest"))

    def test_phase_release_protocol_field_ui_and_long_run_claims_fail_closed(self):
        for claim in P1.REQUIRED_FALSE_CLAIMS:
            with self.subTest(claim=claim):
                self.assert_rejected(lambda profile, name=claim: profile["claims"].__setitem__(name, True))

    def test_claim_set_cannot_hide_or_add_a_different_acceptance(self):
        self.assert_rejected(lambda profile: profile["claims"].pop("protocolAccepted"))
        self.assert_rejected(lambda profile: profile["claims"].__setitem__("redistributionAccepted", False))
        self.assert_rejected(lambda profile: profile["claims"].__setitem__("p1SoftwareBaselineAccepted", False))

    def test_preview_and_unshipped_modes_are_closed(self):
        self.assert_rejected(lambda profile: profile.__setitem__("packageMode", "production"))
        self.assert_rejected(lambda profile: profile.__setitem__("apiMode", "stable"))

    def test_test_listing_parser_keeps_data_rows_and_rejects_headers(self):
        listing = "header\n  ExactCase\n  CountAndByteLimitsAreInclusive\n  DataCase (True)\n  Count 3\n测试发现摘要\n"
        self.assertEqual(P1.parse_discovered_tests(listing), ["ExactCase", "CountAndByteLimitsAreInclusive", "DataCase (True)"])

    def test_discovered_test_count_is_exact_and_required_cases_cannot_disappear(self):
        baseline = list(P1.EXPECTED_REQUIRED_TESTS)
        baseline.extend("ReviewedFiller" + str(index) for index in range(self.profile["minimumDiscoveredTests"] - len(baseline)))
        P1.validate_discovered_tests(baseline, self.profile)
        with self.assertRaises(ValueError):
            P1.validate_discovered_tests(baseline + ["ExtraTest"], self.profile)
        with self.assertRaises(ValueError):
            P1.validate_discovered_tests(baseline[:-1], self.profile)
        missing = list(baseline); missing[0] = "SubstitutedRequiredCase"
        with self.assertRaises(ValueError):
            P1.validate_discovered_tests(missing, self.profile)

    def test_test_summary_requires_balanced_zero_skip_evidence(self):
        summary = P1.parse_test_summary("total: 452\nfailed: 0\nsucceeded: 452\nskipped: 0\n")
        self.assertEqual(summary, {"total": 452, "failed": 0, "succeeded": 452, "skipped": 0})
        with self.assertRaises(ValueError):
            P1.parse_test_summary("total: 452\nfailed: 0\nsucceeded: 423\nskipped: 0\n")
        with self.assertRaises(ValueError):
            P1.parse_test_summary("total: 452\nfailed: 0\nsucceeded: 452\n")


if __name__ == "__main__":
    unittest.main()
