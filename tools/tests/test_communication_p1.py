# ============================================================================
# 文件名称 / File Name   : test_communication_p1.py
# 项目/模块 / Module      : tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-10
# 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 验证 test communication p1.py 的输入边界与拒绝条件。
#                          Exercises accepted inputs and rejection paths for test communication p1.py.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
# 生成时间 / Generated   : 2026-12-10
# 核心职责 / Core Duty   : 用独立用例检查期望结果和失败路径。
#                          Check expected results and failure paths in isolated cases.
# 关键约束 / Constraints : 失败样本必须触发对应拒绝条件，不能通过跳过断言获得成功。
#                          Negative cases must reach the intended rejection without skipping assertions.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""验证 test communication p1.py 的输入边界与拒绝条件。 / Exercises accepted inputs and rejection paths for test communication p1.py."""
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
    """汇集 communication p1.py 的成功条件和回归用例。 / Groups regression cases for communication p1.py."""
    @classmethod
    def setUpClass(cls):
        """在执行断言前准备测试上下文，避免沿用上一个场景的结果。 / Prepare the test context before evaluating assertions against the fixture."""
        cls.profile = json.loads((ROOT / "tools" / "communication-p1-acceptance.json").read_text(encoding="utf-8"))
        cls.fingerprint, cls.inputs = P1.source_fingerprint()
        cls.baseline_fingerprint = cls.profile["sourceFingerprintSha256"]

    def assert_rejected(self, mutate):
        """核对 test communication p1.py 的输入约束，检查范围包括 assert rejected。 / Check test communication p1.py invariants including assert rejected.

        Args:
            mutate: assert_rejected 调用所用的 mutate。 / Mutate supplied by the caller.
        """
        profile = copy.deepcopy(self.profile)
        mutate(profile)
        with self.assertRaises(ValueError):
            P1.validate_profile(profile, self.baseline_fingerprint)

    def test_reviewed_profile_accepts_only_its_exact_source_fingerprint_and_projects(self):
        """验证 communication p1.py 场景下的 reviewed profile accepts only its exact source fingerprint and projects，以实际断言为判据。 / Check the observable outcome for “reviewed profile accepts only its exact source fingerprint and projects” in communication p1.py."""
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
        """验证 communication p1.py 场景下的 validate only cli respects exact baseline without creating evidence directory，以实际断言为判据。 / Check the observable outcome for “validate only cli respects exact baseline without creating evidence directory” in communication p1.py.

        Side effects:
            运行外部进程。 / Starts an external process.
        """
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
        """核对拒绝条件（stale or substituted source fingerprint is rejected），避免无效输入被计为成功。 / Exercise the negative case “stale or substituted source fingerprint is rejected” and check rejection."""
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
        """核对拒绝条件（scope and test floor cannot be widened or reduced），避免无效输入被计为成功。 / Exercise the negative case “scope and test floor cannot be widened or reduced” and check rejection."""
        self.assert_rejected(lambda profile: profile.__setitem__("scope", "production_release"))
        self.assert_rejected(lambda profile: profile.__setitem__("minimumDiscoveredTests", 407))
        self.assert_rejected(lambda profile: profile.__setitem__("minimumDiscoveredTests", 410))
        self.assert_rejected(lambda profile: profile.__setitem__("redistributionEvidence", "accepted"))

    def test_required_test_set_cannot_be_shortened_replaced_duplicated_or_extended(self):
        """核对拒绝条件（required test set cannot be shortened replaced duplicated or extended），避免无效输入被计为成功。 / Exercise the negative case “required test set cannot be shortened replaced duplicated or extended” and check rejection."""
        self.assert_rejected(lambda profile: profile.__setitem__("requiredTestCases", profile["requiredTestCases"][:-1]))
        self.assert_rejected(lambda profile: profile["requiredTestCases"].__setitem__(0, "UnreviewedReplacement"))
        self.assert_rejected(lambda profile: profile["requiredTestCases"].append(profile["requiredTestCases"][0]))
        self.assert_rejected(lambda profile: profile["requiredTestCases"].append("UnreviewedAdditionalTest"))

    def test_phase_release_protocol_field_ui_and_long_run_claims_fail_closed(self):
        """核对拒绝条件（phase release protocol field ui and long run claims fail closed），避免无效输入被计为成功。 / Exercise the negative case “phase release protocol field ui and long run claims fail closed” and check rejection."""
        for claim in P1.REQUIRED_FALSE_CLAIMS:
            with self.subTest(claim=claim):
                self.assert_rejected(lambda profile, name=claim: profile["claims"].__setitem__(name, True))

    def test_claim_set_cannot_hide_or_add_a_different_acceptance(self):
        """核对拒绝条件（claim set cannot hide or add a different acceptance），避免无效输入被计为成功。 / Exercise the negative case “claim set cannot hide or add a different acceptance” and check rejection."""
        self.assert_rejected(lambda profile: profile["claims"].pop("protocolAccepted"))
        self.assert_rejected(lambda profile: profile["claims"].__setitem__("redistributionAccepted", False))
        self.assert_rejected(lambda profile: profile["claims"].__setitem__("p1SoftwareBaselineAccepted", False))

    def test_preview_and_unshipped_modes_are_closed(self):
        """验证 communication p1.py 场景下的 preview and unshipped modes are closed，以实际断言为判据。 / Check the observable outcome for “preview and unshipped modes are closed” in communication p1.py."""
        self.assert_rejected(lambda profile: profile.__setitem__("packageMode", "production"))
        self.assert_rejected(lambda profile: profile.__setitem__("apiMode", "stable"))

    def test_test_listing_parser_keeps_data_rows_and_rejects_headers(self):
        """核对拒绝条件（test listing parser keeps data rows and rejects headers），避免无效输入被计为成功。 / Exercise the negative case “test listing parser keeps data rows and rejects headers” and check rejection."""
        listing = "header\n  ExactCase\n  CountAndByteLimitsAreInclusive\n  DataCase (True)\n  Count 3\n测试发现摘要\n"
        self.assertEqual(P1.parse_discovered_tests(listing), ["ExactCase", "CountAndByteLimitsAreInclusive", "DataCase (True)"])

    def test_discovered_test_count_is_exact_and_required_cases_cannot_disappear(self):
        """核对拒绝条件（discovered test count is exact and required cases cannot disappear），避免无效输入被计为成功。 / Exercise the negative case “discovered test count is exact and required cases cannot disappear” and check rejection."""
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
        """验证 communication p1.py 场景下的 test summary requires balanced zero skip evidence，以实际断言为判据。 / Check the observable outcome for “test summary requires balanced zero skip evidence” in communication p1.py."""
        summary = P1.parse_test_summary("total: 452\nfailed: 0\nsucceeded: 452\nskipped: 0\n")
        self.assertEqual(summary, {"total": 452, "failed": 0, "succeeded": 452, "skipped": 0})
        with self.assertRaises(ValueError):
            P1.parse_test_summary("total: 452\nfailed: 0\nsucceeded: 423\nskipped: 0\n")
        with self.assertRaises(ValueError):
            P1.parse_test_summary("total: 452\nfailed: 0\nsucceeded: 452\n")


if __name__ == "__main__":
    unittest.main()
