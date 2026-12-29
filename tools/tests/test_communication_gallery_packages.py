# ============================================================================
# 文件名称 / File Name   : test_communication_gallery_packages.py
# 项目/模块 / Module      : tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-11
# 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
#                          2026-12-21 Codex 核对桥接符号中的生成文件 / Validate generated bridge documents
#                          2026-12-21 Codex 覆盖桌面启动文件缺失及架构错误 / Test missing files and launcher mismatches
#                          2026-12-29 Codex 验证实窗观察器清单和路径替换拒绝 / Verify linked observers and reject path substitutions
# 功能说明 / Description : 检查可选桥接包缺失或证据不全时验证器能否拒绝通过。
#                          Fail-closed checks for the optional DFUI bridge preview package verifier.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
# 生成时间 / Generated   : 2026-12-11
# 核心职责 / Core Duty   : 用独立用例检查期望结果和失败路径。
#                          Check expected results and failure paths in isolated cases.
# 关键约束 / Constraints : 失败样本必须触发对应拒绝条件，不能通过跳过断言获得成功。
#                          Negative cases must reach the intended rejection without skipping assertions.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""检查可选桥接包缺失或证据不全时验证器能否拒绝通过。 / Fail-closed checks for the optional DFUI bridge preview package verifier.
"""
import copy
import importlib.util
import json
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest import mock
import xml.etree.ElementTree as ET
import zipfile

SPEC = importlib.util.spec_from_file_location("communication_gallery_packages", Path(__file__).parents[1] / "Verify-CommunicationGalleryPackages.py")
VERIFIER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(VERIFIER)


class CommunicationGalleryPackageTests(unittest.TestCase):
    """汇集 communication gallery packages.py 的成功条件和回归用例。 / Groups regression cases for communication gallery packages.py."""
    def setUp(self):
        """在执行断言前准备测试上下文，避免沿用上一个场景的结果。 / Prepare the test context before evaluating assertions against the fixture."""
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.commit = "a" * 40
        self.version = "0.0.0-sdkpreview.gaaaaaaaaaaaa.n00000001"

    @staticmethod
    def nuspec(identity, version, target="net10.0", dependencies=None, symbols=False, commit=None):
        """为 test communication gallery packages.py 处理 nuspec，结果仅对应当前输入。 / Handle nuspec for the current test communication gallery packages.py inputs.

        Args:
            identity: nuspec 调用所用的 identity。 / Identity supplied by the caller.
            version: nuspec 调用所用的 version。 / Version supplied by the caller.
            target: 本次处理的路径或来源标识。 / Path or source identity for this operation.
            dependencies: nuspec 调用所用的 dependencies。 / Dependencies supplied by the caller.
            symbols: nuspec 调用所用的 symbols。 / Symbols supplied by the caller.
            commit: nuspec 调用所用的 commit。 / Commit supplied by the caller.

        Returns:
            nuspec 针对本次输入的结果。 / Result of nuspec for this input.
        """
        root = ET.Element("package"); meta = ET.SubElement(root, "metadata")
        ET.SubElement(meta, "id").text = identity; ET.SubElement(meta, "version").text = version
        ET.SubElement(meta, "license", type="expression").text = "MIT"
        ET.SubElement(meta, "repository", type="git", url="https://github.com/leng125172-code/WinUI_DFUI", commit=commit or "a" * 40)
        group = ET.SubElement(ET.SubElement(meta, "dependencies"), "group", targetFramework=target)
        for key, value in (dependencies or {}).items(): ET.SubElement(group, "dependency", id=key, version=value)
        if symbols: ET.SubElement(ET.SubElement(meta, "packageTypes"), "packageType", name="SymbolsPackage")
        return ET.tostring(root)

    def archive(self, path, identity, version, *, symbols=False, target="net10.0", dependencies=None, payload=b"fixture"):
        """为 test communication gallery packages.py 处理 archive，结果仅对应当前输入。 / Handle archive for the current test communication gallery packages.py inputs.

        Args:
            path: 本次处理的路径或来源标识。 / Path or source identity for this operation.
            identity: archive 调用所用的 identity。 / Identity supplied by the caller.
            version: archive 调用所用的 version。 / Version supplied by the caller.
            symbols: archive 调用所用的 symbols。 / Symbols supplied by the caller.
            target: 本次处理的路径或来源标识。 / Path or source identity for this operation.
            dependencies: archive 调用所用的 dependencies。 / Dependencies supplied by the caller.
            payload: 待处理的原始输入，不能预先视作已通过。 / Original input whose validity must not be assumed.

        Returns:
            archive 针对本次输入的结果。 / Result of archive for this input.
        """
        with zipfile.ZipFile(path, "w") as archive:
            archive.writestr(identity + ".nuspec", self.nuspec(identity, version, target, dependencies, symbols, self.commit))
            archive.writestr(f"lib/{target}/{identity}." + ("pdb" if symbols else "dll"), payload)
        return path

    def portable_evidence(self):
        """为 test communication gallery packages.py 处理 portable evidence，结果仅对应当前输入。 / Handle portable evidence for the current test communication gallery packages.py inputs.

        Returns:
            portable_evidence 针对本次输入的结果。 / Result of portable evidence for this input.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        evidence = self.root / "communication"; feed = evidence / "feed"; feed.mkdir(parents=True)
        packages = []
        for identity in VERIFIER.PORTABLE_IDS:
            regular = self.archive(feed / f"{identity}.{self.version}.nupkg", identity, self.version)
            symbols = self.archive(feed / f"{identity}.{self.version}.snupkg", identity, self.version, symbols=True, payload=b"BSJBsymbols")
            packages.append({"id": identity, "version": self.version, "file": regular.name, "symbolFile": symbols.name,
                             "sha256": VERIFIER.digest(regular.read_bytes()), "symbolSha256": VERIFIER.digest(symbols.read_bytes()),
                             "sha512": VERIFIER.sha512(regular.read_bytes()), "repositoryCommit": self.commit})
        report = {"result": "PASS", "scope": "local_sdk_preview_packages_not_release_or_field_acceptance",
                  "sourceCommit": self.commit, "sourceCommitBaseline": self.commit, "worktreeDirty": False,
                  "committedInputBytesVerified": True, "packageBuildMode": "actual_sdk_project_pack",
                  "explicitSdkPreviewPack": True, "packages": packages}
        (evidence / "report.json").write_text(json.dumps(report), encoding="utf-8")
        return evidence, report

    def test_portable_input_requires_all_four_clean_actual_project_previews(self):
        """验证 communication gallery packages.py 场景下的 portable input requires all four clean actual project previews，以实际断言为判据。 / Check the observable outcome for “portable input requires all four clean actual project previews” in communication gallery packages.py.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        evidence, report = self.portable_evidence()
        version, packages, report_sha256 = VERIFIER.verify_portable_evidence(evidence, self.commit)
        self.assertEqual(version, self.version); self.assertEqual(len(packages), 4)
        self.assertEqual(report_sha256, VERIFIER.digest((evidence / "report.json").read_bytes()))
        for change, pattern in (({"worktreeDirty": True}, "clean committed"),
                                ({"packageBuildMode": "metadata_only_validation_wrapper"}, "clean committed"),
                                ({"sourceCommit": "b" * 40}, "source commit")):
            changed = copy.deepcopy(report); changed.update(change)
            (evidence / "report.json").write_text(json.dumps(changed), encoding="utf-8")
            with self.subTest(change=change), self.assertRaisesRegex(ValueError, pattern):
                VERIFIER.verify_portable_evidence(evidence, self.commit)

    def test_portable_input_rejects_missing_or_tampered_package_bytes(self):
        """核对拒绝条件（portable input rejects missing or tampered package bytes），避免无效输入被计为成功。 / Exercise the negative case “portable input rejects missing or tampered package bytes” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        evidence, report = self.portable_evidence()
        path = evidence / "feed" / report["packages"][0]["file"]
        path.write_bytes(b"tampered")
        with self.assertRaisesRegex(ValueError, "differ from report hashes"):
            VERIFIER.verify_portable_evidence(evidence, self.commit)

    def test_verified_receipt_bytes_cannot_change_before_internal_snapshot(self):
        """核对拒绝条件（verified receipt bytes cannot change before internal snapshot），避免无效输入被计为成功。 / Exercise the negative case “verified receipt bytes cannot change before internal snapshot” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        evidence, _ = self.portable_evidence()
        _, packages, _ = VERIFIER.verify_portable_evidence(evidence, self.commit)
        item = packages[0]; source = evidence / "feed" / item["file"]
        specification = {"source": source, "file": item["file"], "id": item["id"], "version": item["version"],
                         "sha256": item["sha256"], "sha512": item["sha512"]}
        source.write_bytes(b"changed-after-review")
        with self.assertRaisesRegex(ValueError, "changed after receipt verification"):
            VERIFIER.snapshot_verified_archives(self.root / "snapshot", [specification], "Communication preview")

    def stable_feed(self):
        """为 test communication gallery packages.py 处理 stable feed，结果仅对应当前输入。 / Handle stable feed for the current test communication gallery packages.py inputs.

        Returns:
            stable_feed 针对本次输入的结果。 / Result of stable feed for this input.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        feed = self.root / "stable"; feed.mkdir()
        libraries = [VERIFIER.CORE, "WinUI.DFUI.Controls", "WinUI.DFUI.Storage.Sqlite",
                     "WinUI.DFUI.Storage.Sqlite.SqlCipher", "WinUI.DFUI.Diagnostics"]
        identities = libraries + ["WinUI.DFUI.Fonts.NotoSansSC", "WinUI.DFUI.Templates"]
        paths = []
        for identity in identities:
            paths.append(self.archive(feed / f"{identity}.{VERIFIER.CORE_VERSION}.nupkg", identity, VERIFIER.CORE_VERSION))
        for identity in libraries:
            paths.append(self.archive(feed / f"{identity}.{VERIFIER.CORE_VERSION}.snupkg", identity,
                                      VERIFIER.CORE_VERSION, symbols=True, payload=b"BSJBsymbols"))
        entries = [{"name": path.name, "sha256": VERIFIER.digest(path.read_bytes()), "bytes": path.stat().st_size}
                   for path in sorted(paths, key=lambda item: item.name)]
        report = {"Result": "PASS", "Version": VERIFIER.CORE_VERSION, "NuGetPackages": 7,
                  "SymbolPackages": 5, "RepositoryCommit": self.commit, "RepositoryCommitVerified": True,
                  "ApiPromotionVerified": False, "Files": entries}
        (feed / "package-verification.json").write_text(json.dumps(report), encoding="utf-8")
        (feed / "SHA256SUMS.txt").write_text("".join(item["sha256"] + "  " + item["name"] + "\n" for item in entries), encoding="utf-8")
        return feed, report

    def test_stable_feed_requires_prior_exact_release_verification(self):
        """验证 communication gallery packages.py 场景下的 stable feed requires prior exact release verification，以实际断言为判据。 / Check the observable outcome for “stable feed requires prior exact release verification” in communication gallery packages.py.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        feed, report = self.stable_feed()
        core, evidence = VERIFIER.verify_stable_feed(feed, self.commit)
        self.assertEqual(core["id"], VERIFIER.CORE)
        self.assertEqual(evidence["packageCount"], 12)
        path = feed / report["Files"][0]["name"]
        path.write_bytes(b"tampered")
        with self.assertRaisesRegex(ValueError, "prior verification receipt"):
            VERIFIER.verify_stable_feed(feed, self.commit)

    def bridge_package(self, *, extra=None, dependencies=None, commit=None, assembly=b"bridge-assembly"):
        """为 test communication gallery packages.py 处理 bridge package，结果仅对应当前输入。 / Handle bridge package for the current test communication gallery packages.py inputs.

        Args:
            extra: bridge_package 调用所用的 extra。 / Extra supplied by the caller.
            dependencies: bridge_package 调用所用的 dependencies。 / Dependencies supplied by the caller.
            commit: bridge_package 调用所用的 commit。 / Commit supplied by the caller.
            assembly: bridge_package 调用所用的 assembly。 / Assembly supplied by the caller.

        Returns:
            bridge_package 针对本次输入的结果。 / Result of bridge package for this input.
        """
        source_link = json.dumps({"documents": {"/_/*": "https://raw.githubusercontent.com/leng125172-code/WinUI_DFUI/" + self.commit + "/*"}})
        symbols = b"BSJB" + source_link.encode()
        expected = {VERIFIER.CORE: "[2.2.0]", "WinUI.DFUI.Communication": "[" + self.version + "]",
                    "WinUI.DFUI.Communication.Abstractions": "[" + self.version + "]"}
        regular = self.root / "bridge.nupkg"; symbol_path = self.root / "bridge.snupkg"
        for path, is_symbols in ((regular, False), (symbol_path, True)):
            with zipfile.ZipFile(path, "w") as archive:
                archive.writestr(VERIFIER.BRIDGE + ".nuspec", self.nuspec(VERIFIER.BRIDGE, self.version, VERIFIER.TFM,
                                 dependencies if dependencies is not None else expected, is_symbols, commit or self.commit))
                archive.writestr(f"lib/{VERIFIER.TFM}/{VERIFIER.BRIDGE}." + ("pdb" if is_symbols else "dll"), symbols if is_symbols else assembly)
                if not is_symbols:
                    archive.writestr("LICENSE", (VERIFIER.ROOT / "LICENSE").read_bytes())
                if extra and ((extra[0] == "symbols") == is_symbols): archive.writestr(extra[1], b"unexpected")
        return regular, symbol_path, assembly, symbols, source_link

    def test_bridge_package_requires_exact_windows_dependencies_and_build_bytes(self):
        """验证 communication gallery packages.py 场景下的 bridge package requires exact windows dependencies and build bytes，以实际断言为判据。 / Check the observable outcome for “bridge package requires exact windows dependencies and build bytes” in communication gallery packages.py."""
        args = self.bridge_package()
        result = VERIFIER.verify_bridge_package(*args[:2], self.version, self.commit, *args[2:])
        self.assertEqual(result["dependencies"][VERIFIER.CORE], "[2.2.0]")
        wrong = {VERIFIER.CORE: "2.2.0", "WinUI.DFUI.Communication": "[" + self.version + "]",
                 "WinUI.DFUI.Communication.Abstractions": "[" + self.version + "]"}
        args = self.bridge_package(dependencies=wrong)
        with self.assertRaisesRegex(ValueError, "exact dependency"):
            VERIFIER.verify_bridge_package(*args[:2], self.version, self.commit, *args[2:])

    def test_bridge_package_rejects_source_vendor_and_foreign_sourcelink(self):
        """核对拒绝条件（bridge package rejects source vendor and foreign sourcelink），避免无效输入被计为成功。 / Exercise the negative case “bridge package rejects source vendor and foreign sourcelink” and check rejection."""
        args = self.bridge_package(extra=('regular', 'src/hidden.cs'))
        with self.assertRaisesRegex(ValueError, "unexpected or source"):
            VERIFIER.verify_bridge_package(*args[:2], self.version, self.commit, *args[2:])
        args = self.bridge_package(assembly=b"HslCommunication vendor reference")
        with self.assertRaisesRegex(ValueError, "vendor reference"):
            VERIFIER.verify_bridge_package(*args[:2], self.version, self.commit, *args[2:])
        args = self.bridge_package()
        with self.assertRaisesRegex(ValueError, "SourceLink"):
            VERIFIER.verify_bridge_package(*args[:2], self.version, self.commit, args[2], args[3],
                                           json.dumps({"documents": {"/_/*": "file:///private/*"}}))

    def test_consumer_assets_require_only_real_exact_packages_in_isolated_cache(self):
        """验证 communication gallery packages.py 场景下的 consumer assets require only real exact packages in isolated cache，以实际断言为判据。 / Check the observable outcome for “consumer assets require only real exact packages in isolated cache” in communication gallery packages.py.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        cache = self.root / "cache"; expected = {}
        libraries = {}
        for identity, version in ((VERIFIER.BRIDGE, self.version), (VERIFIER.CORE, VERIFIER.CORE_VERSION),
                                  ("WinUI.DFUI.Communication", self.version), ("WinUI.DFUI.Communication.Abstractions", self.version)):
            raw = (identity + version).encode(); checksum = VERIFIER.sha512(raw); expected[identity] = (version, checksum)
            directory = cache / identity.lower() / version.lower(); directory.mkdir(parents=True)
            filename = identity.lower() + "." + version.lower() + ".nupkg"
            (directory / filename).write_bytes(raw); (directory / (filename + ".sha512")).write_text(checksum, encoding="utf-8")
            libraries[identity + "/" + version] = {"type": "package", "sha512": checksum}
        assets = {"packageFolders": {str(cache): {}}, "libraries": libraries, "project": {"frameworks": {VERIFIER.PROJECT_TFM: {}}}}
        VERIFIER.verify_consumer_assets(assets, cache, expected)
        changed = copy.deepcopy(assets); changed["libraries"][VERIFIER.BRIDGE + "/" + self.version]["type"] = "project"
        with self.assertRaisesRegex(ValueError, "ProjectReference"):
            VERIFIER.verify_consumer_assets(changed, cache, expected)
        with self.assertRaisesRegex(ValueError, "isolated"):
            VERIFIER.verify_consumer_assets(assets, self.root / "other", expected)

    def test_evidence_output_rejects_parent_segments_existing_paths_and_linked_ancestors(self):
        """核对拒绝条件（evidence output rejects parent segments existing paths and linked ancestors），避免无效输入被计为成功。 / Exercise the negative case “evidence output rejects parent segments existing paths and linked ancestors” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        artifacts = self.root / "artifacts"; artifacts.mkdir()
        valid = VERIFIER.validate_output_path(artifacts / "fresh", artifacts)
        self.assertEqual(valid, (artifacts / "fresh").absolute())
        with self.assertRaisesRegex(ValueError, "parent segment"):
            VERIFIER.validate_output_path(artifacts / ".." / "escape", artifacts)
        existing = artifacts / "existing"; existing.mkdir()
        with self.assertRaisesRegex(ValueError, "fresh direct child"):
            VERIFIER.validate_output_path(existing, artifacts)
        real = self.root / "real-artifacts"; real.mkdir(); linked = self.root / "linked-artifacts"
        linked.symlink_to(real, target_is_directory=True)
        with self.assertRaisesRegex(ValueError, "reparse point"):
            VERIFIER.validate_output_path(linked / "fresh", linked)

    def test_generated_config_has_only_local_mapped_sources(self):
        """验证 communication gallery packages.py 场景下的 generated config has only local mapped sources，以实际断言为判据。 / Check the observable outcome for “generated config has only local mapped sources” in communication gallery packages.py.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        feeds = [self.root / name for name in ("bridge", "communication", "stable", "external")]
        for feed in feeds: feed.mkdir()
        config = self.root / "NuGet.config"
        VERIFIER.create_config(config, *feeds)
        root = ET.parse(config).getroot()
        sources = {node.get("key"): node.get("value") for node in root.findall("./packageSources/add")}
        self.assertEqual(set(sources), {"bridge", "communication", "stable", "external"})
        self.assertTrue(all(not value.startswith("http") for value in sources.values()))
        external = root.find("./packageSourceMapping/packageSource[@key='external']/package")
        self.assertIsNotNone(external); self.assertEqual(external.get("pattern"), "*")

    def test_isolated_bridge_consumer_explicitly_pins_reviewed_windows_sdk_reference(self):
        """验证 communication gallery packages.py 场景下的 isolated bridge consumer explicitly pins reviewed windows sdk reference，以实际断言为判据。 / Check the observable outcome for “isolated bridge consumer explicitly pins reviewed windows sdk reference” in communication gallery packages.py."""
        project = self.root / "BridgePackageConsumer.csproj"
        VERIFIER.create_bridge_consumer_project(project, self.version, "win-x64")
        root = ET.parse(project)
        self.assertEqual(root.findtext(".//TargetFramework"), VERIFIER.PROJECT_TFM)
        self.assertEqual(root.findtext(".//WindowsSdkPackageVersion"), VERIFIER.WINDOWS_SDK_PACKAGE_VERSION)
        self.assertEqual(root.findtext(".//RuntimeIdentifier"), "win-x64")
        self.assertEqual(root.findtext(".//ImplicitUsings"), "enable")
        bridge = root.find(f".//PackageReference[@Include='{VERIFIER.BRIDGE}']")
        self.assertIsNotNone(bridge)
        self.assertEqual(bridge.get("Version"), f"[{self.version}]")

    def test_pdb_probe_declares_all_bcl_namespaces_without_implicit_usings(self):
        """验证 communication gallery packages.py 场景下的 pdb probe declares all bcl namespaces without implicit usings，以实际断言为判据。 / Check the observable outcome for “pdb probe declares all bcl namespaces without implicit usings” in communication gallery packages.py."""
        for namespace in ("System", "System.Collections.Generic", "System.IO", "System.Linq",
                          "System.Reflection.Metadata", "System.Text.Json"):
            self.assertIn("using " + namespace + ";", VERIFIER.PDB_PROBE)
        verifier_source = (VERIFIER.ROOT / "tools" / "Verify-CommunicationGalleryPackages.py").read_text(
            encoding="utf-8-sig")
        self.assertIn("<Nullable>enable</Nullable><ImplicitUsings>disable</ImplicitUsings>", verifier_source)
    def test_bridge_generated_documents_bind_exact_paths_and_bytes(self):
        """核对两种 SDK 映射和缺失输入。 / Verify both SDK mappings and missing-file rejection."""
        with tempfile.TemporaryDirectory() as temp, mock.patch.object(VERIFIER, "ROOT", Path(temp).resolve()):
            build = VERIFIER.ROOT / "artifacts" / "bridge" / "build"
            obj = build / "obj" / VERIFIER.BRIDGE / "release"
            obj.mkdir(parents=True)
            names = ["WinUI.DFUI.Communication.DfuiBridge.GlobalUsings.g.cs",
                     "WinUI.DFUI.Communication.DfuiBridge.AssemblyInfo.cs",
                     ".NETCoreApp,Version=v10.0.AssemblyAttributes.cs"]
            for name in names:
                (obj / name).write_bytes(name.encode("utf-8"))
            (obj / "Unrelated.cs").touch()
            evidence = VERIFIER.generated_bridge_documents(build)
            self.assertEqual(evidence["GeneratedRoots"], [
                "/_/artifacts/bridge/build/obj/WinUI.DFUI.Communication.DfuiBridge/release/",
                "/_1/obj/WinUI.DFUI.Communication.DfuiBridge/release/"])
            self.assertEqual(evidence["GeneratedChecksums"],
                             {name: VERIFIER.digest(name.encode("utf-8")) for name in names})
            (obj / names[0]).unlink()
            with self.assertRaisesRegex(ValueError, "Missing or linked"):
                VERIFIER.generated_bridge_documents(build)
            with self.assertRaisesRegex(ValueError, "Unexpected bridge build"):
                VERIFIER.generated_bridge_documents(VERIFIER.ROOT / "bridge" / "build")

    def test_pdb_source_manifest_uses_only_committed_bridge_sources(self):
        """验证 communication gallery packages.py 场景下的 pdb source manifest uses only committed bridge sources，以实际断言为判据。 / Check the observable outcome for “pdb source manifest uses only committed bridge sources” in communication gallery packages.py.

        Side effects:
            运行外部进程。 / Starts an external process.
        """
        commit = subprocess.check_output(
            ["git", "rev-parse", "HEAD"], cwd=VERIFIER.ROOT, text=True, encoding="utf-8").strip()
        sources = VERIFIER.committed_bridge_source_checksums(commit)
        self.assertTrue(sources)
        self.assertTrue(all(path.startswith("/_/src/WinUI.DFUI.Communication.DfuiBridge/")
                            and "/obj/" not in path and "/bin/" not in path
                            for path in sources))

    def test_desktop_runtime_requires_apphost(self):
        """框架依赖的桌面应用也要生成 EXE。 / Framework-dependent desktop apps still need launchers."""
        self.assertEqual(VERIFIER.DESKTOP_RUNTIME_PROPERTIES,
                         ["-p:SelfContained=false", "-p:UseAppHost=true",
                          "-p:WindowsAppSDKSelfContained=false",
                          "-p:EnableRuntimePackDownload=false"])
        source = (VERIFIER.ROOT / "tools" / "Verify-CommunicationGalleryPackages.py").read_text(encoding="utf-8-sig")
        self.assertEqual(source.count("*DESKTOP_RUNTIME_PROPERTIES"), 2)

    def test_published_libraries_are_bound_to_packages(self):
        """拒绝还原后替换包、修改发布 DLL 或增加同名候选。 / Reject swapped packages, changed DLLs and ambiguous targets."""
        identity = "WinUI.DFUI.Core"
        directory = self.root / identity.lower() / "2.2.0"
        directory.mkdir(parents=True)
        archive = directory / "winui.dfui.core.2.2.0.nupkg"
        dll = self.root / (identity + ".dll")
        dll.write_bytes(b"reviewed")
        with zipfile.ZipFile(archive, "w") as package:
            package.writestr("lib/net10.0/" + dll.name, dll.read_bytes())
        record = {"version": "2.2.0", "sha256": VERIFIER.digest(archive.read_bytes())}
        items = {identity: record, "WinUI.DFUI.Fonts.NotoSansSC": {}}
        self.assertEqual(VERIFIER.verify_published_libraries(self.root, self.root, items),
                         {dll.name: VERIFIER.digest(dll.read_bytes())})
        dll.write_bytes(b"changed")
        with self.assertRaisesRegex(ValueError, "Published DLL"):
            VERIFIER.verify_published_libraries(self.root, self.root, items)
        with zipfile.ZipFile(archive, "a") as package:
            package.writestr("lib/net9.0/" + dll.name, b"changed")
        with self.assertRaisesRegex(ValueError, "Changed package"):
            VERIFIER.verify_published_libraries(self.root, self.root, items)
        record["sha256"] = VERIFIER.digest(archive.read_bytes())
        with self.assertRaisesRegex(ValueError, "Expected one"):
            VERIFIER.verify_published_libraries(self.root, self.root, items)

    def test_desktop_launch_files_and_architecture(self):
        """以合成头部检查两种架构的拒绝路径。 / Exercise rejection paths with synthetic headers for both targets."""
        app = "WinUI.DFUI.Demo"
        exe = self.root / (app + ".exe")
        for suffix in (".dll", ".pri", ".deps.json", ".runtimeconfig.json"):
            (self.root / (app + suffix)).write_bytes(b"fixture")
        for rid, other, machine in (("win-x64", "win-arm64", 0x8664), ("win-arm64", "win-x64", 0xAA64)):
            header = bytearray(256)
            header[:2] = b"MZ"
            header[60] = 128
            header[128:134] = b"PE\0\0" + machine.to_bytes(2, "little")
            header[152:154] = b"\x0b\x02"
            header[220] = 2
            good = header + (app + ".dll\0").encode()
            exe.write_bytes(good)
            hashes = VERIFIER.verify_desktop_publish(self.root, app, rid)
            self.assertEqual(hashes[exe.name], VERIFIER.digest(good))
            with self.assertRaisesRegex(ValueError, "Windows GUI"):
                VERIFIER.verify_desktop_publish(self.root, app, other)
            for name in hashes:
                path = self.root / name
                saved = path.read_bytes()
                path.unlink()
                with self.assertRaisesRegex(ValueError, "Missing"):
                    VERIFIER.verify_desktop_publish(self.root, app, rid)
                path.write_bytes(saved)
            for bad in (b"MZ", header + b"Other.dll\0", good[:220] + b"\x03" + good[221:]):
                exe.write_bytes(bad)
                with self.assertRaises(ValueError):
                    VERIFIER.verify_desktop_publish(self.root, app, rid)

    def test_package_consumer_counts_accepted_gap_as_an_accepted_trend_point(self):
        """验证 communication gallery packages.py 场景下的 package consumer counts accepted gap as an accepted trend point，以实际断言为判据。 / Check the observable outcome for “package consumer counts accepted gap as an accepted trend point” in communication gallery packages.py."""
        source = (VERIFIER.ROOT / "tools" / "Verify-CommunicationGalleryPackages.py").read_text(encoding="utf-8-sig")
        self.assertIn("observation.TrendAccepted == 2 && observation.TrendGaps == 1", source)
        self.assertIn('runtime_report.get("TrendAccepted") == 2 and runtime_report.get("TrendGaps") == 1', source)

    def test_committed_external_manifest_covers_bridge_and_gallery_restore_inputs(self):
        """验证 communication gallery packages.py 场景下的 committed external manifest covers bridge and gallery restore inputs，以实际断言为判据。 / Check the observable outcome for “committed external manifest covers bridge and gallery restore inputs” in communication gallery packages.py."""
        manifest = json.loads((VERIFIER.ROOT / "tools" / "communication-gallery-external-packages.json").read_text(encoding="utf-8-sig"))
        packages = {(item["id"], item["version"]): item for item in manifest["packages"]}
        required = {
            ("Microsoft.CodeAnalysis.PublicApiAnalyzers", "5.6.0"),
            ("Microsoft.Windows.SDK.BuildTools", "10.0.26100.4654"),
            ("Microsoft.Windows.SDK.BuildTools", "10.0.28000.2957"),
            ("Microsoft.Windows.SDK.NET.Ref", VERIFIER.WINDOWS_SDK_PACKAGE_VERSION),
        }
        self.assertTrue(required.issubset(packages))
        self.assertEqual(len(packages), 60)
        self.assertEqual(sum(item["size"] for item in packages.values()), 448849851)

    def test_external_feed_is_provisioned_only_from_committed_hashes(self):
        """验证 communication gallery packages.py 场景下的 external feed is provisioned only from committed hashes，以实际断言为判据。 / Check the observable outcome for “external feed is provisioned only from committed hashes” in communication gallery packages.py.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        cache = self.root / "nuget-cache"; identity = "Example.Package"; version = "1.2.3"
        path = cache / identity.lower() / version / f"{identity.lower()}.{version}.nupkg"; path.parent.mkdir(parents=True)
        self.archive(path, identity, version)
        manifest = self.root / "external.json"
        manifest.write_text(json.dumps({"schema": 1, "source": "nuget-v3-flat-container", "platforms": ["win-x64", "win-arm64"],
            "packages": [{"id": identity, "version": version, "sha256": VERIFIER.digest(path.read_bytes()), "size": path.stat().st_size}]}), encoding="utf-8")
        with mock.patch.dict("os.environ", {"NUGET_PACKAGES": str(cache)}):
            evidence = VERIFIER.provision_external_feed(manifest, self.root / "external-feed")
        self.assertEqual(evidence["packageCount"], 1)
        changed = json.loads(manifest.read_text(encoding="utf-8")); changed["packages"][0]["sha256"] = "0" * 64
        manifest.write_text(json.dumps(changed), encoding="utf-8")
        with mock.patch.dict("os.environ", {"NUGET_PACKAGES": str(cache)}), self.assertRaisesRegex(ValueError, "committed manifest"):
            VERIFIER.provision_external_feed(manifest, self.root / "external-feed-tampered")

    def test_gallery_assets_require_reviewed_feed_bytes_and_no_project_references(self):
        """验证 communication gallery packages.py 场景下的 gallery assets require reviewed feed bytes and no project references，以实际断言为判据。 / Check the observable outcome for “gallery assets require reviewed feed bytes and no project references” in communication gallery packages.py.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        feed = self.root / "gallery-feed"; feed.mkdir(); cache = self.root / "gallery-cache"
        identities = {
            VERIFIER.CORE: VERIFIER.CORE_VERSION,
            VERIFIER.BRIDGE: self.version,
            "WinUI.DFUI.Communication": self.version,
            "WinUI.DFUI.Communication.Abstractions": self.version,
            "WinUI.DFUI.Communication.Simulator": self.version,
        }
        libraries = {}
        for identity, version in identities.items():
            package = self.archive(feed / f"{identity}.{version}.nupkg", identity, version)
            checksum = VERIFIER.sha512(package.read_bytes())
            content_hash = VERIFIER.sha512(("content:" + identity + ":" + version).encode())
            directory = cache / identity.lower() / version.lower(); directory.mkdir(parents=True)
            filename = identity.lower() + "." + version.lower() + ".nupkg"
            (directory / filename).write_bytes(package.read_bytes())
            (directory / (filename + ".sha512")).write_text(checksum, encoding="utf-8")
            (directory / ".nupkg.metadata").write_text(json.dumps({"version": 2, "contentHash": content_hash,
                                                                     "source": str(feed)}), encoding="utf-8")
            libraries[identity + "/" + version] = {"type": "package", "sha512": content_hash}
        assets = {"packageFolders": {str(cache): {}}, "libraries": libraries}
        packages = VERIFIER.feed_package_index(feed)
        own = VERIFIER.verify_gallery_assets(assets, cache, packages, self.version)
        self.assertEqual(set(own), set(identities))
        changed = copy.deepcopy(assets); changed["libraries"][VERIFIER.BRIDGE + "/" + self.version]["type"] = "project"
        with self.assertRaisesRegex(ValueError, "ProjectReference"):
            VERIFIER.verify_gallery_assets(changed, cache, packages, self.version)
        metadata_path = cache / VERIFIER.CORE.lower() / VERIFIER.CORE_VERSION / ".nupkg.metadata"
        metadata = json.loads(metadata_path.read_text(encoding="utf-8")); metadata["source"] = str(self.root / "unreviewed")
        metadata_path.write_text(json.dumps(metadata), encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "content provenance"):
            VERIFIER.verify_gallery_assets(assets, cache, packages, self.version)
        metadata["source"] = str(feed); metadata_path.write_text(json.dumps(metadata), encoding="utf-8")
        (cache / VERIFIER.CORE.lower() / VERIFIER.CORE_VERSION /
         (VERIFIER.CORE.lower() + "." + VERIFIER.CORE_VERSION + ".nupkg")).write_bytes(b"tampered")
        with self.assertRaisesRegex(ValueError, "cached package bytes"):
            VERIFIER.verify_gallery_assets(assets, cache, packages, self.version)

    def test_demo_observers_are_committed_package_inputs(self):
        """五个观察器都必须来自当前提交。 / Bind all five observers to the checked-out commit."""
        paths = VERIFIER.demo_acceptance_inputs(VERIFIER.ROOT)
        self.assertEqual(len(paths), 5)
        self.assertEqual(set(paths), set((VERIFIER.ROOT / "tests" / "WinUI.DFUI.DemoAcceptance").glob("*.cs")))
        # 即使本机未启用 CRLF 转换，也要检查 Windows 检出规则。
        # Check the Windows checkout policy even on hosts without automatic CRLF conversion.
        for path in paths:
            attr = subprocess.check_output(["git", "check-attr", "eol", "--", path.relative_to(VERIFIER.ROOT).as_posix()],
                                           cwd=VERIFIER.ROOT)
            self.assertTrue(attr.rstrip().endswith(b": eol: lf"), path.name)
        VERIFIER.verify_committed_inputs(paths, "HEAD")

    def test_demo_observer_link_rejects_substitution_or_omission(self):
        """保留链接显示名时也要拒绝改源、改条件或漏编。 / Reject source, condition and omission changes even with the same display name."""
        name = "CommunicationUiLoadObserver.cs"
        original = VERIFIER.ROOT / "src" / "WinUI.DFUI.Demo" / "WinUI.DFUI.Demo.csproj"
        project = self.root / original.relative_to(VERIFIER.ROOT)
        project.parent.mkdir(parents=True)
        for path in VERIFIER.demo_acceptance_inputs(VERIFIER.ROOT):
            target = self.root / path.relative_to(VERIFIER.ROOT)
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(path.read_bytes())
        for key, value in (("Include", name), ("Condition", "false"), ("Link", "CachedThemeObserver.cs")):
            with self.subTest(key=key):
                tree = ET.parse(original)
                tree.find(f'.//Compile[@Link="{name}"]').set(key, value)
                tree.write(project, encoding="utf-8")
                with self.assertRaisesRegex(ValueError, "Demo acceptance observer"):
                    VERIFIER.demo_acceptance_inputs(self.root)
        project.write_bytes(original.read_bytes())
        (self.root / "tests" / "WinUI.DFUI.DemoAcceptance" / name).unlink()
        with self.assertRaisesRegex(ValueError, "Demo acceptance observer path"):
            VERIFIER.demo_acceptance_inputs(self.root)

    def test_demo_source_is_explicit_opt_in_cold_read_only_and_audit_gated(self):
        """验证 communication gallery packages.py 场景下的 demo source is explicit opt in cold read only and audit gated，以实际断言为判据。 / Check the observable outcome for “demo source is explicit opt in cold read only and audit gated” in communication gallery packages.py."""
        safety = VERIFIER.verify_demo_opt_in_source()
        self.assertEqual(safety, {"autoConnect": False, "writesEnabled": False, "mandatoryAuditAdmission": True,
                                  "managedMemoryOnly": True, "fieldAccepted": False})

    def test_project_remains_non_packable_and_uses_separate_bridge_opt_in(self):
        """验证 communication gallery packages.py 场景下的 project remains non packable and uses separate bridge opt in，以实际断言为判据。 / Check the observable outcome for “project remains non packable and uses separate bridge opt in” in communication gallery packages.py."""
        project = ET.parse(VERIFIER.ROOT / "src" / VERIFIER.BRIDGE / (VERIFIER.BRIDGE + ".csproj"))
        self.assertEqual(project.findtext(".//IsPackable"), "false")
        imports = [(node.get("Project"), node.get("Condition")) for node in project.findall(".//Import")]
        self.assertIn(("../../tools/CommunicationBridgePreview.props", None), imports)
        self.assertIn(("../../tools/CommunicationApi.targets", "'$(DfuiCommunicationBridgePreviewPack)' != 'true'"), imports)
        preview = ET.parse(VERIFIER.ROOT / "tools" / "CommunicationBridgePreview.props")
        outputs = preview.find(".//PropertyGroup[@Condition=\"'$(DfuiCommunicationBridgePreviewPack)' == 'true'\"]/DefaultAllowedOutputExtensionsInPackageBuildOutputFolder")
        self.assertIsNotNone(outputs)
        self.assertEqual(outputs.text, ".dll")
        errors = {node.get("Condition"): node.get("Text") for node in preview.findall(".//Error")}
        self.assertIn("'$(DefaultAllowedOutputExtensionsInPackageBuildOutputFolder)' != '.dll'", errors)


if __name__ == "__main__":
    unittest.main()
