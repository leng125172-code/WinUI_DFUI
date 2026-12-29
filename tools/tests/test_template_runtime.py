# ============================================================================
# 文件名称 / File Name   : test_template_runtime.py
# 项目/模块 / Module      : tools/tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-29
# 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
#                          2026-12-29 Codex 覆盖嵌套缓存和旧输出 / Cover nested caches and stale output
# 功能说明 / Description : 验证模板运行检查能识别错误架构、漏测和程序集替换。
#                          Check rejection of wrong architectures, skipped modules and substituted binaries.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2026-12-29
# 核心职责 / Core Duty   : 每次只改变一项条件，验证拒绝原因。
#                          Change one condition per case and assert the reason for rejection.
# 关键约束 / Constraints : 使用内存样例，不能作为 Windows 执行证据。
#                          In-memory fixtures cannot serve as Windows runtime evidence.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""模板运行回执的独立负例。 / Independent negative checks for template runtime receipts."""

import copy
import importlib.util
from pathlib import Path
import tempfile
import unittest

SPEC = importlib.util.spec_from_file_location("template_runtime", Path(__file__).parents[1] / "Verify-TemplateRuntime.py")
CHECK = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(CHECK)


class TemplateRuntimeTests(unittest.TestCase):
    """保留完整基准回执，使单项错误可定位。 / Start with complete receipts so each failure is attributable."""

    def setUp(self):
        """为每次断言重新构造两项模板结果。 / Recreate independent template and console observations."""
        self.bridge = dict(result="PASS", sourceCommit="a" * 40, platform="ARM64", portablePreviewVersion="test-version")
        self.matrix = dict(Result="PASS", Platform="ARM64", CommunicationPackageVersion="test-version",
                           PackageVersion=CHECK.BRIDGE.CORE_VERSION, Variants=[
                               dict(Variant=key, Platform="ARM64", Communication=key in CHECK.VARIANTS)
                               for key in sorted(CHECK.BASELINE | set(CHECK.VARIANTS))])
        hashes = {name: str(i) * 64 for i, name in enumerate(CHECK.ASSEMBLIES)}
        self.published = {key: hashes.copy() for key in CHECK.VARIANTS}
        self.runtime = dict(windows=True, os="Arm64", process="Arm64", loaded=hashes, modules=[
            dict(variant=key, state="Disabled", devices=0, released=True,
                 EnableConnections=False, EnablePolling=False, EnableWrites=False) for key in self.published])

    def test_restore_does_not_add_build_rules_to_project(self):
        """模拟 MSIX 属性页，确认它不会进入项目。 / Exclude restored MSIX property pages from the project glob."""
        with tempfile.TemporaryDirectory() as directory:
            work, cache = Path(directory) / "native-probe", Path(directory) / "native-cache"
            CHECK.prepare_probe(work, cache)
            rules = cache / "build" / "Rules"
            rules.mkdir(parents=True)
            (rules / "MsixPackageDebugPropertyPage.xaml").touch()
            self.assertEqual([], list(work.rglob("*.xaml")))

    def test_rejects_nested_and_identical_paths(self):
        """目录重叠时禁止还原。 / Refuse a restore with overlapping paths."""
        with tempfile.TemporaryDirectory() as directory:
            work = Path(directory) / "source"
            for cache in (work, work / "cache", work.parent):
                with self.subTest(path=cache), self.assertRaisesRegex(ValueError, "sibling"):
                    CHECK.prepare_probe(work, cache)
            self.assertFalse(work.exists())

    def test_rejects_reused_output_or_cache(self):
        """上次构建残留的文件不能作为本次证据。 / Reject output left by a previous build."""
        for previous in ("native-probe", "native-cache"):
            with self.subTest(path=previous), tempfile.TemporaryDirectory() as directory:
                root = Path(directory)
                (root / previous).mkdir()
                with self.assertRaises(FileExistsError):
                    CHECK.prepare_probe(root / "native-probe", root / "native-cache")

    def test_accepts_both_native_architectures(self):
        """两个目标均需通过同一套检查。 / Both native targets must pass the same checks."""
        CHECK.verify_inputs(self.matrix, self.bridge, "ARM64", "a" * 40)
        CHECK.verify_runtime(self.runtime, "ARM64", self.published)
        CHECK.verify_runtime(dict(self.runtime, os="X64", process="X64"), "x64", self.published)

    def test_rejects_mixed_evidence(self):
        """拒绝错平台、旧提交和其他包版本。 / Reject a different target, commit or preview."""
        for key, change in (("platform", "x64"), ("sourceCommit", "b" * 40), ("portablePreviewVersion", "old")):
            with self.subTest(key=key), self.assertRaisesRegex(ValueError, "Mixed"):
                CHECK.verify_inputs(self.matrix, {**self.bridge, key: change}, "ARM64", "a" * 40)

    def test_rejects_incomplete_matrix_and_changed_options(self):
        """总数相同也可能缺少一个模板或错误启用通讯。 / A correct count can hide duplicates or an opt-in error."""
        for key, value in (("Variant", self.matrix["Variants"][1]["Variant"]), ("Platform", "x64"),
                           ("Communication", not self.matrix["Variants"][0]["Communication"])):
            bad = copy.deepcopy(self.matrix)
            bad["Variants"][0][key] = value
            with self.subTest(key=key), self.assertRaisesRegex(ValueError, "opt-in"):
                CHECK.verify_inputs(bad, self.bridge, "ARM64", "a" * 40)

    def test_rejects_emulation_and_non_windows(self):
        """进程和操作系统都必须符合要求。 / Check both process and OS identities."""
        for key, value in (("windows", False), ("os", "X64"), ("process", "X64")):
            with self.subTest(key=key), self.assertRaisesRegex(ValueError, "Native Windows"):
                CHECK.verify_runtime({**self.runtime, key: value}, "ARM64", self.published)

    def test_rejects_duplicate_module(self):
        """前一模板重复成功不能替代后一模板。 / A repeated first module cannot cover the second."""
        with self.assertRaisesRegex(ValueError, "exactly once"):
            CHECK.verify_runtime(dict(self.runtime, modules=self.runtime["modules"][:1] * 2), "ARM64", self.published)

    def test_rejects_enabled_io_and_incomplete_shutdown(self):
        """不能把启用设备或未确认退出当成默认停用。 / Require disabled I/O and confirmed shutdown."""
        for key, value in (("state", "Running"), ("devices", 1), ("released", False), ("EnablePolling", True),
                           ("EnableConnections", True), ("EnableWrites", True)):
            bad = copy.deepcopy(self.runtime)
            bad["modules"][1][key] = value
            with self.subTest(key=key), self.assertRaisesRegex(ValueError, "lifecycle"):
                CHECK.verify_runtime(bad, "ARM64", self.published)

    def test_rejects_different_published_or_missing_loaded_dll(self):
        """每份发布物都要与实际加载的全部通讯程序集匹配。 / Compare all loaded assemblies with each publish."""
        changed = copy.deepcopy(self.published)
        changed["workbench-communication"][CHECK.BRIDGE.BRIDGE] = "f" * 64
        with self.assertRaisesRegex(ValueError, "Loaded assemblies"):
            CHECK.verify_runtime(self.runtime, "ARM64", changed)
        self.runtime["loaded"].pop(CHECK.BRIDGE.BRIDGE)
        with self.assertRaisesRegex(ValueError, "Loaded assemblies"):
            CHECK.verify_runtime(self.runtime, "ARM64", self.published)
