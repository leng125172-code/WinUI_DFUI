# ============================================================================
# 文件名称 / File Name   : test_communication_packages.py
# 项目/模块 / Module      : tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-08
# 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
#                          2026-12-21 Codex 对照 Windows 和 Linux 路径顺序 / Compare Windows and Linux path ordering
#                          2026-12-27 Codex 核对重连后的查询代次 / Require query generation evidence after reconnect
# 功能说明 / Description : 用不合格的包记录检验拒绝条件，实际还原由独立消费者完成。
#                          Negative evidence checks, not simulated replacements for the real NuGet consumer.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
# 生成时间 / Generated   : 2026-12-08
# 核心职责 / Core Duty   : 用独立用例检查期望结果和失败路径。
#                          Check expected results and failure paths in isolated cases.
# 关键约束 / Constraints : 失败样本必须触发对应拒绝条件，不能通过跳过断言获得成功。
#                          Negative cases must reach the intended rejection without skipping assertions.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""用不合格的包记录检验拒绝条件，实际还原由独立消费者完成。 / Negative evidence checks, not simulated replacements for the real NuGet consumer.
"""
import copy
import importlib.util
import json
from pathlib import Path, PurePosixPath, PureWindowsPath
import subprocess
import tempfile
import unittest
from unittest import mock
import xml.etree.ElementTree as ET
import zipfile

SPEC = importlib.util.spec_from_file_location("communication_packages", Path(__file__).parents[1] / "Verify-CommunicationPackages.py")
VERIFIER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(VERIFIER)


class CommunicationPackageEvidenceTests(unittest.TestCase):
    """核对真实包报告的来源、依赖和运行指标。 / Check package provenance, dependencies and runtime metrics."""

    def test_source_order_is_independent_of_filesystem_path_comparison(self):
        """同一批文件在两种路径语义下应保留相同的大小写、换行和顺序。 / Retain case, line endings and order on both platforms."""
        files = {"src/a.cs": b"a\r\n", "src/Z.cs": b"Z\n", "src/Z/Extra.cs": b"bytes"}
        expected = VERIFIER.digest(b"src/Z.cs\0Z\nsrc/Z/Extra.cs\0bytessrc/a.cs\0a\r\n")
        for kind, checkout in ((PureWindowsPath, "C:/build"), (PurePosixPath, "/tmp/build")):
            root = kind(checkout)
            paths = sorted(root / name for name in files)
            with self.subTest(platform=kind.__name__), mock.patch.object(
                    kind, "read_bytes", lambda p: files[p.relative_to(root).as_posix()], create=True):
                self.assertEqual(expected, VERIFIER.library_source_fingerprint(root, paths))
                self.assertNotEqual(expected, VERIFIER.library_source_fingerprint(root, paths[:-1]))

    def setUp(self):
        """在执行断言前准备测试上下文，避免沿用上一个场景的结果。 / Prepare the test context before evaluating assertions against the fixture."""
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.commit = "a" * 40
        self.version = "0.0.0-local.fixture"

    def package(self, extra=None):
        """为 test communication packages.py 处理 package，结果仅对应当前输入。 / Handle package for the current test communication packages.py inputs.

        Args:
            extra: package 调用所用的 extra。 / Extra supplied by the caller.

        Returns:
            package 针对本次输入的结果。 / Result of package for this input.
        """
        identity = VERIFIER.IDS[0]
        root = ET.Element("package"); meta = ET.SubElement(root, "metadata")
        ET.SubElement(meta, "id").text = identity
        ET.SubElement(meta, "version").text = self.version
        ET.SubElement(meta, "license", type="expression").text = "MIT"
        ET.SubElement(meta, "repository", type="git", commit=self.commit)
        ET.SubElement(ET.SubElement(meta, "dependencies"), "group", targetFramework="net10.0")
        path = self.root / "fixture.nupkg"
        with zipfile.ZipFile(path, "w") as archive:
            archive.writestr(identity + ".nuspec", ET.tostring(root))
            archive.writestr("lib/net10.0/" + identity + ".dll", b"own-unit-fixture-not-a-runtime-assembly")
            archive.writestr("lib/net10.0/" + identity + ".pdb", b"BSJBunit-fixture")
            archive.writestr("README.md", b"LOCAL VALIDATION ONLY")
            if extra: archive.writestr(extra, b"unexpected")
        return path

    def test_package_requires_exact_strict_build_bytes(self):
        """验证 communication packages.py 场景下的 package requires exact strict build bytes，以实际断言为判据。 / Check the observable outcome for “package requires exact strict build bytes” in communication packages.py."""
        with self.assertRaisesRegex(ValueError, "differs from strict build"):
            VERIFIER.verify_package(self.package(), VERIFIER.IDS[0], self.version, self.commit, b"different-build", {}, b"BSJBunit-fixture")

    def test_package_rejects_extra_files_even_when_dll_matches(self):
        """核对拒绝条件（package rejects extra files even when dll matches），避免无效输入被计为成功。 / Exercise the negative case “package rejects extra files even when dll matches” and check rejection."""
        with self.assertRaisesRegex(ValueError, "unexpected file"):
            VERIFIER.verify_package(self.package("src/hidden.cs"), VERIFIER.IDS[0], self.version, self.commit, b"own-unit-fixture-not-a-runtime-assembly", {}, b"BSJBunit-fixture")

    def test_package_rejects_wrong_repository_or_dependency_provenance(self):
        """核对拒绝条件（package rejects wrong repository or dependency provenance），避免无效输入被计为成功。 / Exercise the negative case “package rejects wrong repository or dependency provenance” and check rejection."""
        for commit, dependencies in (("b" * 40, {}), (self.commit, {"Unexpected": "[1.0.0]"})):
            with self.subTest(commit=commit, dependencies=dependencies), self.assertRaises(ValueError):
                VERIFIER.verify_package(self.package(), VERIFIER.IDS[0], self.version, commit, b"own-unit-fixture-not-a-runtime-assembly", dependencies, b"BSJBunit-fixture")

    def test_pdb_must_match_build_not_only_portable_format_header(self):
        """核对拒绝条件（pdb must match build not only portable format header），避免无效输入被计为成功。 / Exercise the negative case “pdb must match build not only portable format header” and check rejection."""
        with self.assertRaisesRegex(ValueError, "PDB differs from strict build"):
            VERIFIER.verify_package(self.package(), VERIFIER.IDS[0], self.version, self.commit,
                                    b"own-unit-fixture-not-a-runtime-assembly", {}, b"BSJBanother-build")

    def assets(self):
        """为 test communication packages.py 处理 assets，结果仅对应当前输入。 / Handle assets for the current test communication packages.py inputs.

        Returns:
            assets 针对本次输入的结果。 / Result of assets for this input.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        path = self.package(); raw = path.read_bytes(); identity = VERIFIER.IDS[0]
        package = {"id": identity, "version": self.version, "sha512": VERIFIER.sha512(raw)}
        cache = self.root / "cache"; directory = cache / identity.lower() / self.version
        directory.mkdir(parents=True)
        filename = identity.lower() + "." + self.version + ".nupkg"
        (directory / filename).write_bytes(raw)
        (directory / (filename + ".sha512")).write_text(package["sha512"], encoding="utf-8")
        assets = {"packageFolders": {str(cache): {}}, "libraries": {identity + "/" + self.version: {"type": "package", "sha512": package["sha512"]}}, "project": {"frameworks": {"net10.0": {}}}}
        return assets, package, cache, directory / filename

    def test_assets_reject_project_reference_or_wrong_cache(self):
        """核对拒绝条件（assets reject project reference or wrong cache），避免无效输入被计为成功。 / Exercise the negative case “assets reject project reference or wrong cache” and check rejection."""
        assets, package, cache, _ = self.assets()
        VERIFIER.verify_assets(assets, [package], cache)
        wrong = copy.deepcopy(assets); next(iter(wrong["libraries"].values()))["type"] = "project"
        with self.assertRaisesRegex(ValueError, "ProjectReference"):
            VERIFIER.verify_assets(wrong, [package], cache)
        with self.assertRaisesRegex(ValueError, "isolated cache"):
            VERIFIER.verify_assets(assets, [package], self.root / "other-cache")
        desktop = copy.deepcopy(assets); desktop["project"]["frameworks"]["net10.0"]["frameworkReferences"] = {"Microsoft.WindowsDesktop.App": {}}
        with self.assertRaisesRegex(ValueError, "desktop framework reference"):
            VERIFIER.verify_assets(desktop, [package], cache)

    def test_cache_archive_is_checked_independently_of_sidecar_hash(self):
        """验证 communication packages.py 场景下的 cache archive is checked independently of sidecar hash，以实际断言为判据。 / Check the observable outcome for “cache archive is checked independently of sidecar hash” in communication packages.py.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        assets, package, cache, archive = self.assets()
        archive.write_bytes(b"tampered-after-sidecar")
        with self.assertRaisesRegex(ValueError, "Cached archive differs"):
            VERIFIER.verify_assets(assets, [package], cache)

    def test_consumer_must_not_inherit_private_api_analyzers(self):
        """核对拒绝条件（consumer must not inherit private api analyzers），避免无效输入被计为成功。 / Exercise the negative case “consumer must not inherit private api analyzers” and check rejection."""
        assets, package, cache, _ = self.assets()
        assets["libraries"]["Microsoft.CodeAnalysis.PublicApiAnalyzers/5.6.0"] = {"type": "package"}
        with self.assertRaisesRegex(ValueError, "private API analyzer"):
            VERIFIER.verify_assets(assets, [package], cache)

    def runtime(self):
        """为 test communication packages.py 处理 runtime，结果仅对应当前输入。 / Handle runtime for the current test communication packages.py inputs.

        Returns:
            runtime 针对本次输入的结果。 / Result of runtime for this input.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        publish = self.root / "publish"; publish.mkdir()
        packages = []; loaded = []; libraries = {}
        for identity in VERIFIER.IDS:
            payload = identity.encode("ascii"); sha = VERIFIER.digest(payload)
            (publish / (identity + ".dll")).write_bytes(payload)
            packages.append({"id": identity, "version": self.version, "assemblySha256": sha})
            loaded.append({"Name": identity, "Sha256": sha, "InformationalVersion": "1.0.0+" + self.commit, "LoadedFromApplicationDirectory": True})
            libraries[identity + "/" + self.version] = {"type": "package"}
        (publish / "CommunicationPackageConsumer.deps.json").write_text(json.dumps({"libraries": libraries, "runtimeTarget": {"name": ".NETCoreApp,Version=v10.0"}}), encoding="utf-8")
        (publish / "CommunicationPackageConsumer.runtimeconfig.json").write_text(json.dumps({"runtimeOptions": {"framework": {"name": "Microsoft.NETCore.App", "version": "10.0.0"}}}), encoding="utf-8")
        report = {"Result": "PASS", "Mode": "software_simulation_only", "ProcessArchitecture": "X64", "Generation": 2, "Writes": 3,
                  "ResourcesReleased": True, "ReleasedCounts": {name: 0 for name in ("IoActive", "OutstandingCommands", "Leases", "Streams", "Subscriptions", "ReservedBufferBytes")},
                  "ColdRegistration": True, "OptionalFailureIsolated": True, "OldOperationNotReplayed": True,
                  "QueryGenerationChecked": True, "Assemblies": loaded}
        return report, packages, publish

    def test_query_generation_requires_explicit_confirmation(self):
        """查询代次必须明确核实，缺项、否定或数字均不能代替确认。
        Require explicit query generation confirmation. Reject missing, false and numeric evidence.
        """
        report, packages, publish = self.runtime()
        for value in (None, False, 1):
            invalid = report.copy()
            if value is None:
                del invalid["QueryGenerationChecked"]
            else:
                invalid["QueryGenerationChecked"] = value
            with self.subTest(value=value), self.assertRaisesRegex(ValueError, "QueryGenerationChecked"):
                VERIFIER.verify_runtime(invalid, packages, publish, "x64", self.commit)

    def test_runtime_requires_the_actual_process_architecture(self):
        """验证 communication packages.py 场景下的 runtime requires the actual process architecture，以实际断言为判据。 / Check the observable outcome for “runtime requires the actual process architecture” in communication packages.py."""
        report, packages, publish = self.runtime()
        with self.assertRaisesRegex(ValueError, "native runtime process architecture"):
            VERIFIER.verify_runtime(report, packages, publish, "ARM64", self.commit)

    def test_published_and_loaded_dlls_must_both_match_package(self):
        """验证 communication packages.py 场景下的 published and loaded dlls must both match package，以实际断言为判据。 / Check the observable outcome for “published and loaded dlls must both match package” in communication packages.py.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        report, packages, publish = self.runtime()
        VERIFIER.verify_runtime(report, packages, publish, "x64", self.commit)
        changed = copy.deepcopy(report); changed["Assemblies"][0]["Sha256"] = "wrong"
        with self.assertRaisesRegex(ValueError, "Actually loaded DLL"):
            VERIFIER.verify_runtime(changed, packages, publish, "x64", self.commit)
        (publish / (VERIFIER.IDS[0] + ".dll")).write_bytes(b"other-build")
        with self.assertRaisesRegex(ValueError, "Published DLL"):
            VERIFIER.verify_runtime(report, packages, publish, "x64", self.commit)

    def test_runtime_report_cannot_claim_another_source_revision(self):
        """核对拒绝条件（runtime report cannot claim another source revision），避免无效输入被计为成功。 / Exercise the negative case “runtime report cannot claim another source revision” and check rejection."""
        report, packages, publish = self.runtime()
        with self.assertRaisesRegex(ValueError, "source revision differs"):
            VERIFIER.verify_runtime(report, packages, publish, "x64", "b" * 40)

    def test_runtime_cannot_hide_outside_assembly_loading_or_resource_leaks(self):
        """核对拒绝条件（runtime cannot hide outside assembly loading or resource leaks），避免无效输入被计为成功。 / Exercise the negative case “runtime cannot hide outside assembly loading or resource leaks” and check rejection."""
        report, packages, publish = self.runtime()
        outside = copy.deepcopy(report); outside["Assemblies"][0]["LoadedFromApplicationDirectory"] = False
        with self.assertRaisesRegex(ValueError, "outside the published application"):
            VERIFIER.verify_runtime(outside, packages, publish, "x64", self.commit)
        report["ReleasedCounts"]["Leases"] = 1
        with self.assertRaisesRegex(ValueError, "resource counts"):
            VERIFIER.verify_runtime(report, packages, publish, "x64", self.commit)

    def test_portable_probe_does_not_hide_platform_runtime_downloads_or_bundles(self):
        """核对拒绝条件（portable probe does not hide platform runtime downloads or bundles），避免无效输入被计为成功。 / Exercise the negative case “portable probe does not hide platform runtime downloads or bundles” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        assets, package, cache, _ = self.assets()
        assets["project"]["frameworks"]["net10.0"]["downloadDependencies"] = [{"name": "Microsoft.NETCore.App.Runtime.win-x64"}]
        with self.assertRaisesRegex(ValueError, "platform runtime packs"):
            VERIFIER.verify_assets(assets, [package], cache)
        report, packages, publish = self.runtime()
        (publish / "CommunicationPackageConsumer.runtimeconfig.json").write_text(json.dumps({"runtimeOptions": {"includedFrameworks": [{"name": "Microsoft.NETCore.App"}]}}), encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "bundled a runtime"):
            VERIFIER.verify_runtime(report, packages, publish, "x64", self.commit)

    def load_evidence(self):
        """从输入读取结构化记录，后续核验仍需检查字段和来源。 / Decode the input record. Callers must still validate its fields and provenance.

        Returns:
            load_evidence 针对本次输入的结果。 / Result of load evidence for this input.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        receipt = {"OperationId": "fixture-operation-1", "Stage": "Acknowledged"}
        (self.root / "command-receipts.jsonl").write_text(json.dumps(receipt) + "\n", encoding="utf-8")
        observation = {"ProcessThreads": 12, "PoolThreads": 2, "PoolPending": 0, "PoolCompleted": 100,
                       "AvailableWorkerCapacity": 6, "MinimumWorkerCapacity": 1, "MaximumWorkerCapacity": 8,
                       "AvailableIoCapacity": 8, "MinimumIoCapacity": 1, "MaximumIoCapacity": 8,
                       "ManagedEntries": 20, "OwnedSessions": 20, "Scopes": 20, "Leases": 20, "ActiveLifecycleCalls": 0,
                       "ActiveAbortCalls": 0, "PollingLoopsStarted": 20, "PollingReadsActive": 0, "CommandLoopsStarted": 20,
                       "ProbeTasksTotal": 3, "ProbeTasksIncomplete": 3, "ProbeTasksSucceeded": 0, "ProbeTasksFaulted": 0,
                       "ProbeTasksCancelled": 0, "SupervisorCompleted": False, "ResourcesReleased": False}
        devices = [{"HasScope": True, "HasLease": True, "Owner": {"HasOwnedSession": True, "ActiveLifecycleCalls": 0, "ActiveAbortCalls": 0},
                    "Polling": {"Started": True, "Reading": False}, "Commands": {"Started": True}} for _ in range(20)]
        row = {"Subscriptions": [{}] * 60, "Devices": devices, "Resource": {"Subscriptions": 60, "Threads": 12}, "ThreadObservation": observation}
        (self.root / "resources.jsonl").write_text((json.dumps(row) + "\n") * 2, encoding="utf-8")
        final = dict(observation, OwnedSessions=0, Scopes=0, Leases=0, ProbeTasksIncomplete=0, ProbeTasksSucceeded=3,
                     SupervisorCompleted=True, ResourcesReleased=True)
        return {"RequestedSeconds": 5, "ActualSeconds": 5.01, "stoppedEarly": False, "Result": "PASS", "Failure": None,
                "Mode": "software_simulation_only_no_vendor_or_field", "EightHourResourceQualification": "NOT_RUN_DURATION_BELOW_8H_OR_INCOMPLETE",
                "ProcessArchitecture": "X64", "Devices": 20, "PointsPerDevice": 100, "ResourcesReleased": True,
                "SubscriptionAccountingBalanced": True, "StopMilliseconds": 1, "FinalLeases": 0,
                "FinalIo": {"Active": 0, "Waiting": 0}, "FinalCommandCapacity": {"Outstanding": 0, "OutstandingBytes": 0},
                "FinalSampleHub": {"Streams": 0, "Points": 0, "Subscriptions": 0, "ReservedBufferBytes": 0},
                "SubscriptionStatistics": [{"Disposed": True, "BufferedSamples": 0, "BufferedBytes": 0,
                                            "Offered": 10, "Delivered": 6, "Coalesced": 2, "Dropped": 2}] * 60,
                "AcceptedCommands": 1, "AcknowledgedCommands": 1, "CommandReceipts": 1, "ResourceRows": 2,
                "ThreadObservationSchemaVersion": 1, "ThreadObservationScope": "NON_ATOMIC_CONTEXT_NOT_OS_THREAD_ATTRIBUTION",
                "InitialThreadObservation": observation, "LastThreadObservation": observation, "AfterTeardownThreadObservation": final}

    def test_thread_context_cannot_be_omitted_or_claim_exact_attribution(self):
        """核对拒绝条件（thread context cannot be omitted or claim exact attribution），避免无效输入被计为成功。 / Exercise the negative case “thread context cannot be omitted or claim exact attribution” and check rejection."""
        report = self.load_evidence()
        for changed in ({"ThreadObservationSchemaVersion": None}, {"ThreadObservationScope": "EXACT_THREAD_ATTRIBUTION"}):
            with self.assertRaisesRegex(ValueError, "scope/schema"):
                VERIFIER.verify_short_load(dict(report, **changed), self.root, "x64", 5)

    def test_thread_summary_must_match_actual_observation_rows(self):
        """验证 communication packages.py 场景下的 thread summary must match actual observation rows，以实际断言为判据。 / Check the observable outcome for “thread summary must match actual observation rows” in communication packages.py."""
        report = self.load_evidence(); report["InitialThreadObservation"]["PoolThreads"] = 3
        with self.assertRaisesRegex(ValueError, "summary differs"):
            VERIFIER.verify_short_load(report, self.root, "x64", 5)

    def test_thread_task_and_session_release_cannot_be_hidden(self):
        """核对拒绝条件（thread task and session release cannot be hidden），避免无效输入被计为成功。 / Exercise the negative case “thread task and session release cannot be hidden” and check rejection."""
        for field, value in (("ProbeTasksIncomplete", 1), ("OwnedSessions", 1), ("SupervisorCompleted", False)):
            report = self.load_evidence(); report["AfterTeardownThreadObservation"][field] = value
            with self.assertRaises(ValueError):VERIFIER.verify_short_load(report, self.root, "x64", 5)

    def test_raw_thread_context_requires_real_counter_types_and_owner_consistency(self):
        """验证 communication packages.py 场景下的 raw thread context requires real counter types and owner consistency，以实际断言为判据。 / Check the observable outcome for “raw thread context requires real counter types and owner consistency” in communication packages.py.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        for field, value in (("PoolThreads", True), ("PoolPending", -1), ("OwnedSessions", 19), ("AvailableWorkerCapacity", 9)):
            report = self.load_evidence(); path = self.root / "resources.jsonl"
            rows = [json.loads(line) for line in path.read_text(encoding="utf-8").splitlines()]
            rows[0]["ThreadObservation"][field] = value
            path.write_text("".join(json.dumps(r)+"\n" for r in rows), encoding="utf-8")
            with self.assertRaises(ValueError):VERIFIER.verify_short_load(report, self.root, "x64", 5)

    def test_thread_pool_counter_cannot_go_backwards(self):
        """核对拒绝条件（thread pool counter cannot go backwards），避免无效输入被计为成功。 / Exercise the negative case “thread pool counter cannot go backwards” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        report = self.load_evidence(); path = self.root / "resources.jsonl"
        rows = [json.loads(line) for line in path.read_text(encoding="utf-8").splitlines()]
        rows[1]["ThreadObservation"]["PoolCompleted"] = 99
        path.write_text("".join(json.dumps(r)+"\n" for r in rows), encoding="utf-8")
        report["LastThreadObservation"] = rows[1]["ThreadObservation"]
        with self.assertRaisesRegex(ValueError, "went backwards"):
            VERIFIER.verify_short_load(report, self.root, "x64", 5)

    def test_short_load_cannot_claim_long_duration_or_native_architecture(self):
        """核对拒绝条件（short load cannot claim long duration or native architecture），避免无效输入被计为成功。 / Exercise the negative case “short load cannot claim long duration or native architecture” and check rejection."""
        report = self.load_evidence()
        VERIFIER.verify_short_load(report, self.root, "x64", 5)
        for changed, pattern in (({"ActualSeconds": 4}, "duration"), ({"stoppedEarly": True}, "duration"),
                                 ({"EightHourResourceQualification": "PASS"}, "long qualification"),
                                 ({"ProcessArchitecture": "ARM64"}, "native load architecture")):
            with self.subTest(changed=changed), self.assertRaisesRegex(ValueError, pattern):
                VERIFIER.verify_short_load(dict(report, **changed), self.root, "x64", 5)

    def test_short_load_cannot_hide_resources_or_subscription_losses(self):
        """核对拒绝条件（short load cannot hide resources or subscription losses），避免无效输入被计为成功。 / Exercise the negative case “short load cannot hide resources or subscription losses” and check rejection."""
        report = self.load_evidence()
        report["FinalIo"]["Active"] = 1
        with self.assertRaisesRegex(ValueError, "resources"):
            VERIFIER.verify_short_load(report, self.root, "x64", 5)
        report["FinalIo"]["Active"] = 0
        report["SubscriptionStatistics"][0]["Dropped"] = 0
        with self.assertRaisesRegex(ValueError, "subscription accounting"):
            VERIFIER.verify_short_load(report, self.root, "x64", 5)

    def test_short_load_requires_actual_receipts_not_only_summary(self):
        """核对拒绝条件（short load requires actual receipts not only summary），避免无效输入被计为成功。 / Exercise the negative case “short load requires actual receipts not only summary” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        report = self.load_evidence()
        (self.root / "command-receipts.jsonl").write_text("", encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "receipt file"):
            VERIFIER.verify_short_load(report, self.root, "x64", 5)

    def test_short_load_rejects_duplicate_operation_receipts(self):
        """核对拒绝条件（short load rejects duplicate operation receipts），避免无效输入被计为成功。 / Exercise the negative case “short load rejects duplicate operation receipts” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        report = self.load_evidence()
        path = self.root / "command-receipts.jsonl"
        path.write_text(path.read_text(encoding="utf-8") * 2, encoding="utf-8")
        for field in ("AcceptedCommands", "AcknowledgedCommands", "CommandReceipts"):
            report[field] = 2
        with self.assertRaisesRegex(ValueError, "receipt file"):
            VERIFIER.verify_short_load(report, self.root, "x64", 5)

    def test_short_load_requires_resource_rows_not_only_summary(self):
        """核对拒绝条件（short load requires resource rows not only summary），避免无效输入被计为成功。 / Exercise the negative case “short load requires resource rows not only summary” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        report = self.load_evidence()
        (self.root / "resources.jsonl").write_text("", encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "Resource observation file"):
            VERIFIER.verify_short_load(report, self.root, "x64", 5)

    def sdk_package(self):
        """为 test communication packages.py 处理 sdk package，结果仅对应当前输入。 / Handle sdk package for the current test communication packages.py inputs.

        Returns:
            sdk_package 针对本次输入的结果。 / Result of sdk package for this input.
        """
        identity = VERIFIER.IDS[0]; version = "0.0.0-sdkpreview.gaaaaaaaaaaaa.n00000001"
        source_link = json.dumps({"documents": {"/_/*": "https://raw.githubusercontent.com/leng125172-code/WinUI_DFUI/" + self.commit + "/*"}})
        assembly = b"own-sdk-unit-assembly-not-a-runtime-dll"; symbols = b"BSJBunit-fixture" + source_link.encode("utf-8")
        path = self.root / "sdk.nupkg"; symbols_path = self.root / "sdk.snupkg"
        for archive_path, is_symbols in ((path, False), (symbols_path, True)):
            root = ET.Element("package"); meta = ET.SubElement(root, "metadata")
            for key, value in (("id", identity), ("version", version), ("description", "SDK PREVIEW ONLY"), ("readme", "README.md")):
                ET.SubElement(meta, key).text = value
            ET.SubElement(meta, "license", type="expression").text = "MIT"
            ET.SubElement(meta, "repository", type="git", commit=self.commit, url="https://github.com/leng125172-code/WinUI_DFUI")
            ET.SubElement(ET.SubElement(meta, "dependencies"), "group", targetFramework="net10.0")
            if is_symbols: ET.SubElement(ET.SubElement(meta, "packageTypes"), "packageType", name="SymbolsPackage")
            with zipfile.ZipFile(archive_path, "w") as archive:
                archive.writestr(identity + ".nuspec", ET.tostring(root))
                archive.writestr("lib/net10.0/" + identity + (".pdb" if is_symbols else ".dll"), symbols if is_symbols else assembly)
                if not is_symbols:
                    for name, source in (("README.md", "docs/communication/SDK_PREVIEW_PACKAGE.md"), ("LICENSE", "LICENSE"), ("icon.png", "assets/PackageIcon.png")):
                        archive.writestr(name, (VERIFIER.ROOT / source).read_bytes())
        return dict(path=path, symbols_path=symbols_path, identity=identity, version=version, commit=self.commit,
                    assembly=assembly, symbols=symbols, dependencies={}, source_link=source_link)

    def test_sdk_preview_rejects_dirty_source_before_creating_any_package_output(self):
        """核对拒绝条件（sdk preview rejects dirty source before creating any package output），避免无效输入被计为成功。 / Exercise the negative case “sdk preview rejects dirty source before creating any package output” and check rejection."""
        output = self.root / "not-created"
        with mock.patch.object(VERIFIER.subprocess, "check_output", side_effect=[self.commit + "\n", b" M changed.cs\n"]):
            with self.assertRaisesRegex(ValueError, "clean committed worktree"):
                VERIFIER.execute(output, "x64", sdk_preview=True)
        self.assertFalse(output.exists())

    def test_sdk_preview_rejects_stable_or_foreign_source_identity(self):
        """核对拒绝条件（sdk preview rejects stable or foreign source identity），避免无效输入被计为成功。 / Exercise the negative case “sdk preview rejects stable or foreign source identity” and check rejection."""
        args = self.sdk_package(); VERIFIER.verify_sdk_package(**args)
        with self.assertRaisesRegex(ValueError, "isolated from stable"):
            VERIFIER.verify_sdk_package(**dict(args, version="2.2.0"))
        with self.assertRaisesRegex(ValueError, "public source commit"):
            VERIFIER.verify_sdk_package(**dict(args, commit="b" * 40))
        with self.assertRaisesRegex(ValueError, "version source prefix"):
            VERIFIER.verify_sdk_package(**dict(args, version="0.0.0-sdkpreview.gbbbbbbbbbbbb.n00000001"))

    def test_sdk_preview_source_link_cannot_point_to_private_or_unrelated_source(self):
        """核对拒绝条件（sdk preview source link cannot point to private or unrelated source），避免无效输入被计为成功。 / Exercise the negative case “sdk preview source link cannot point to private or unrelated source” and check rejection."""
        args = self.sdk_package()
        for link in ("file:///private/source/*", "https://example.com/source/*"):
            with self.subTest(link=link), self.assertRaisesRegex(ValueError, "public source commit"):
                VERIFIER.verify_sdk_package(**dict(args, source_link=json.dumps({"documents": {"/_/*": link}})))

    def test_sdk_preview_rejects_source_files_in_regular_or_symbol_package(self):
        """核对拒绝条件（sdk preview rejects source files in regular or symbol package），避免无效输入被计为成功。 / Exercise the negative case “sdk preview rejects source files in regular or symbol package” and check rejection."""
        for key in ("path", "symbols_path"):
            args = self.sdk_package()
            with zipfile.ZipFile(args[key], "a") as archive: archive.writestr("src/unexpected.cs", b"not allowed")
            with self.subTest(key=key), self.assertRaisesRegex(ValueError, "unexpected files or source"):
                VERIFIER.verify_sdk_package(**args)

    def test_sdk_preview_symbols_must_match_strict_build(self):
        """验证 communication packages.py 场景下的 sdk preview symbols must match strict build，以实际断言为判据。 / Check the observable outcome for “sdk preview symbols must match strict build” in communication packages.py."""
        args = self.sdk_package()
        with self.assertRaisesRegex(ValueError, "symbol PDB differs"):
            VERIFIER.verify_sdk_package(**dict(args, symbols=args["symbols"] + b"changed-build"))

    def test_sdk_preview_rejects_dll_or_dependency_mismatch(self):
        """核对拒绝条件（sdk preview rejects dll or dependency mismatch），避免无效输入被计为成功。 / Exercise the negative case “sdk preview rejects dll or dependency mismatch” and check rejection."""
        args = self.sdk_package()
        with self.assertRaisesRegex(ValueError, "SDK DLL differs"):
            VERIFIER.verify_sdk_package(**dict(args, assembly=b"another-build"))
        with self.assertRaisesRegex(ValueError, "dependencies differ"):
            VERIFIER.verify_sdk_package(**dict(args, dependencies={"Unexpected.Driver": "1.0.0"}))

    def test_sdk_preview_requires_checked_source_link_payload_in_the_pdb(self):
        """验证 communication packages.py 场景下的 sdk preview requires checked source link payload in the pdb，以实际断言为判据。 / Check the observable outcome for “sdk preview requires checked source link payload in the pdb” in communication packages.py."""
        args = self.sdk_package()
        with self.assertRaisesRegex(ValueError, "PDB does not contain"):
            VERIFIER.verify_sdk_package(**dict(args, symbols=b"BSJBwithout-the-checked-map"))

    def lifecycle_evidence(self):
        """为 test communication packages.py 处理 lifecycle evidence，结果仅对应当前输入。 / Handle lifecycle evidence for the current test communication packages.py inputs.

        Returns:
            lifecycle_evidence 针对本次输入的结果。 / Result of lifecycle evidence for this input.
        """
        resource = dict(WorkingSet=100, PrivateBytes=100, ManagedBytes=100, Threads=2, Handles=3)
        rows = []
        for cycle in (1, 2):
            hosts = {}
            for key in ("A", "B"):
                held = cycle == 2 and key == "A"; ack = 20 if key == "A" else 21; unknown = int(held)
                hosts[key] = dict(Released=True, Failure=None, CreatedSessions=20, DisposedSessions=20, ActiveOperations=0,
                    Accepted=ack + unknown, Acknowledged=ack, Indeterminate=unknown, Writes=ack + unknown, AppliedWrites=ack,
                    StopMilliseconds=100 if held else 1, DisposeMilliseconds=1, HeldOwnershipVerified=held,
                    Aborts=unknown, StopWaitOutcome="Canceled" if held else "NotRequested",
                    Counts={f: 0 for f in ("IoActive", "IoWaiting", "Commands", "CommandBytes", "Leases", "Streams", "Points", "PointIdentityBytes", "Subscriptions", "ReservedBytes", "ActiveSessions")})
            rows.append(dict(Cycle=cycle, UntilAbort=cycle == 2, Isolated=True, QuietAfterDispose=True, Failure=None,
                             ReadyResource=resource, BusyResource=resource, Process=resource, **hosts))
        report = dict(Result="PASS", Mode="software_simulation_only_no_vendor_or_field", RequestedCycles=2, CompletedCycles=2, RecordedCycles=2,
            stoppedEarly=False, Failure=None, ProcessArchitecture="X64", HostsPerCycle=2, DevicesPerHost=20, PointsPerDevice=100,
            StopGraceMilliseconds=100, QuietObservationMillisecondsPerCycle=250, ResourcesReleased=True, CommandsBalanced=True, ReleaseStateUnknown=False,
            ProcessMemoryQualification="OBSERVATION_ONLY_NOT_EIGHT_HOUR_QUALIFICATION", CreatedSessions=80, DisposedSessions=80,
            AcceptedCommands=83, AcknowledgedCommands=82, IndeterminateCommands=1, HeldWriteCycles=1,
            InitialResource=resource, FinalResource=resource, ObservedPeakWorkingSet=100, ObservedPeakThreads=2, ObservedPeakHandles=3)
        self.write_cycles(rows)
        return report, rows

    def write_cycles(self, rows):
        """写入 test communication packages.py 的输出，调用方负责选择目标路径。 / Persist the test communication packages.py result at the caller-selected destination.

        Args:
            rows: write_cycles 调用所用的 rows。 / Rows supplied by the caller.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        (self.root / "cycles.jsonl").write_text("".join(json.dumps(row) + "\n" for row in rows), encoding="utf-8")

    def test_lifecycle_cannot_claim_incomplete_or_long_qualification(self):
        """核对拒绝条件（lifecycle cannot claim incomplete or long qualification），避免无效输入被计为成功。 / Exercise the negative case “lifecycle cannot claim incomplete or long qualification” and check rejection."""
        report, _ = self.lifecycle_evidence(); VERIFIER.verify_lifecycle(report, self.root, "x64", 2)
        for change, message in (({"CompletedCycles": 1}, "incomplete"), ({"stoppedEarly": True}, "incomplete"),
                                ({"ProcessMemoryQualification": "EIGHT_HOUR_PASS"}, "qualification")):
            with self.subTest(change=change), self.assertRaisesRegex(ValueError, message):
                VERIFIER.verify_lifecycle(dict(report, **change), self.root, "x64", 2)

    def test_lifecycle_requires_all_actual_cycles_in_order(self):
        """验证 communication packages.py 场景下的 lifecycle requires all actual cycles in order，以实际断言为判据。 / Check the observable outcome for “lifecycle requires all actual cycles in order” in communication packages.py."""
        report, rows = self.lifecycle_evidence(); self.write_cycles([rows[0], rows[0]])
        with self.assertRaisesRegex(ValueError, "missing, duplicated or out of order"):
            VERIFIER.verify_lifecycle(report, self.root, "x64", 2)

    def test_lifecycle_false_released_flag_cannot_hide_numeric_resources(self):
        """核对拒绝条件（lifecycle false released flag cannot hide numeric resources），避免无效输入被计为成功。 / Exercise the negative case “lifecycle false released flag cannot hide numeric resources” and check rejection."""
        report, rows = self.lifecycle_evidence(); rows[0]["A"]["Counts"]["Leases"] = 1; self.write_cycles(rows)
        with self.assertRaisesRegex(ValueError, "resource counts are not zero"):
            VERIFIER.verify_lifecycle(report, self.root, "x64", 2)

    def test_lifecycle_empty_session_set_is_not_successful_disposal(self):
        """核对拒绝条件（lifecycle empty session set is not successful disposal），避免无效输入被计为成功。 / Exercise the negative case “lifecycle empty session set is not successful disposal” and check rejection."""
        report, rows = self.lifecycle_evidence(); rows[0]["A"]["CreatedSessions"] = rows[0]["A"]["DisposedSessions"] = 0; self.write_cycles(rows)
        with self.assertRaisesRegex(ValueError, "exact created sessions"):
            VERIFIER.verify_lifecycle(report, self.root, "x64", 2)

    def test_lifecycle_sent_held_write_must_remain_indeterminate(self):
        """验证 communication packages.py 场景下的 lifecycle sent held write must remain indeterminate，以实际断言为判据。 / Check the observable outcome for “lifecycle sent held write must remain indeterminate” in communication packages.py."""
        report, rows = self.lifecycle_evidence(); rows[1]["A"]["Acknowledged"] += 1; rows[1]["A"]["Indeterminate"] = 0; self.write_cycles(rows)
        with self.assertRaisesRegex(ValueError, "command outcomes"):
            VERIFIER.verify_lifecycle(report, self.root, "x64", 2)

    def test_lifecycle_peak_requires_matching_observed_samples(self):
        """验证 communication packages.py 场景下的 lifecycle peak requires matching observed samples，以实际断言为判据。 / Check the observable outcome for “lifecycle peak requires matching observed samples” in communication packages.py."""
        report, _ = self.lifecycle_evidence(); report["ObservedPeakWorkingSet"] = 1
        with self.assertRaisesRegex(ValueError, "peak differs"):
            VERIFIER.verify_lifecycle(report, self.root, "x64", 2)

    def test_lifecycle_requires_actual_native_architecture(self):
        """验证 communication packages.py 场景下的 lifecycle requires actual native architecture，以实际断言为判据。 / Check the observable outcome for “lifecycle requires actual native architecture” in communication packages.py."""
        report, _ = self.lifecycle_evidence()
        with self.assertRaisesRegex(ValueError, "native architecture"):
            VERIFIER.verify_lifecycle(report, self.root, "ARM64", 2)

    def test_sdk_input_must_match_git_blob_not_only_clean_status(self):
        """核对拒绝条件（sdk input must match git blob not only clean status），避免无效输入被计为成功。 / Exercise the negative case “sdk input must match git blob not only clean status” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        path = self.root / "Example.cs"; path.write_bytes(b"first\r\nsecond\r\n")
        with mock.patch.object(VERIFIER, "ROOT", self.root), mock.patch.object(VERIFIER.subprocess, "check_output", return_value=b"first\nsecond\n"):
            with self.assertRaisesRegex(ValueError, "differs from committed bytes"):
                VERIFIER.verify_committed_inputs([path], self.commit)

    def test_sdk_input_accepts_exact_committed_bytes(self):
        """验证 communication packages.py 场景下的 sdk input accepts exact committed bytes，以实际断言为判据。 / Check the observable outcome for “sdk input accepts exact committed bytes” in communication packages.py.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        path = self.root / "Example.cs"; path.write_bytes(b"first\nsecond\n")
        with mock.patch.object(VERIFIER, "ROOT", self.root), mock.patch.object(VERIFIER.subprocess, "check_output", return_value=path.read_bytes()):
            VERIFIER.verify_committed_inputs([path], self.commit)

    def test_real_autocrlf_checkout_preserves_all_bound_consumer_sources(self):
        """验证 communication packages.py 场景下的 real autocrlf checkout preserves all bound consumer sources，以实际断言为判据。 / Check the observable outcome for “real autocrlf checkout preserves all bound consumer sources” in communication packages.py.

        Returns:
            test_real_autocrlf_checkout_preserves_all_bound_consumer_sources 针对本次输入的结果。 / Result of test real autocrlf checkout preserves all bound consumer sources for this input.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
            运行外部进程。 / Starts an external process.
        """
        origin = self.root / "origin"; origin.mkdir()
        empty_attributes = self.root / "empty-attributes"; empty_attributes.write_bytes(b"")
        def git(directory, *args):
            """按指定版本读取仓库信息，将历史输入与当前工作区分开。 / Read revision-specific data separately from working tree content.

            Args:
                directory: 本次处理的路径或来源标识。 / Path or source identity for this operation.
                args: git 调用所用的 args。 / Args supplied by the caller.

            Returns:
                git 针对本次输入的结果。 / Result of git for this input.

            Side effects:
                运行外部进程。 / Starts an external process.
            """
            return subprocess.run(["git", "-C", str(directory), "-c", "core.attributesFile=" + str(empty_attributes),
                                   "-c", "commit.gpgsign=false", *args], check=True, capture_output=True, text=True, encoding="utf-8")
        git(origin, "init", "--quiet")
        (origin / ".gitattributes").write_bytes((VERIFIER.ROOT / ".gitattributes").read_bytes())
        sources = list((VERIFIER.ROOT / "tools/communication-package-consumer").glob("*.cs"))
        self.assertGreaterEqual(len(sources), 4)
        for source in sources:
            target = origin / source.relative_to(VERIFIER.ROOT); target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(source.read_bytes())
        (origin / "uncovered.cs").write_bytes(b"first\nsecond\n")
        git(origin, "add", ".")
        git(origin, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "fixture")
        checkout = self.root / "checkout"
        subprocess.run(["git", "clone", "--quiet", "--no-local", "-c", "core.autocrlf=true",
                        "-c", "core.attributesFile=" + str(empty_attributes), str(origin), str(checkout)],
                       check=True, capture_output=True, text=True, encoding="utf-8")
        commit = git(checkout, "rev-parse", "HEAD").stdout.strip()
        paths = [checkout / source.relative_to(VERIFIER.ROOT) for source in sources]
        self.assertTrue(all(b"\r\n" not in path.read_bytes() for path in paths))
        with mock.patch.object(VERIFIER, "ROOT", checkout):
            VERIFIER.verify_committed_inputs(paths, commit)
            self.assertIn(b"\r\n", (checkout / "uncovered.cs").read_bytes())
            with self.assertRaisesRegex(ValueError, "differs from committed bytes"):
                VERIFIER.verify_committed_inputs([checkout / "uncovered.cs"], commit)

    def test_sdk_preview_contract_summary_requires_exact_zero_skip_execution(self):
        """验证 communication packages.py 场景下的 sdk preview contract summary requires exact zero skip execution，以实际断言为判据。 / Check the observable outcome for “sdk preview contract summary requires exact zero skip execution” in communication packages.py."""
        summary = VERIFIER.parse_test_summary("total: 408\nfailed: 0\nsucceeded: 408\nskipped: 0\n")
        self.assertEqual(summary, {"total": 408, "failed": 0, "succeeded": 408, "skipped": 0})
        for invalid in (
            "total: 408\nfailed: 0\nsucceeded: 407\nskipped: 1\n",
            "total: 408\nfailed: 1\nsucceeded: 407\nskipped: 0\n",
            "total: 408\nfailed: 0\nsucceeded: 408\n",
        ):
            with self.subTest(invalid=invalid), self.assertRaises(ValueError):
                parsed = VERIFIER.parse_test_summary(invalid)
                VERIFIER.require(parsed == {"total": 408, "failed": 0, "succeeded": 408, "skipped": 0}, "not exact")


if __name__ == "__main__":
    unittest.main()
