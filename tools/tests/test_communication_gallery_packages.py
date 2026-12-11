"""Fail-closed checks for the optional DFUI bridge preview package verifier."""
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
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.commit = "a" * 40
        self.version = "0.0.0-sdkpreview.gaaaaaaaaaaaa.n00000001"

    @staticmethod
    def nuspec(identity, version, target="net10.0", dependencies=None, symbols=False, commit=None):
        root = ET.Element("package"); meta = ET.SubElement(root, "metadata")
        ET.SubElement(meta, "id").text = identity; ET.SubElement(meta, "version").text = version
        ET.SubElement(meta, "license", type="expression").text = "MIT"
        ET.SubElement(meta, "repository", type="git", url="https://github.com/leng125172-code/WinUI_DFUI", commit=commit or "a" * 40)
        group = ET.SubElement(ET.SubElement(meta, "dependencies"), "group", targetFramework=target)
        for key, value in (dependencies or {}).items(): ET.SubElement(group, "dependency", id=key, version=value)
        if symbols: ET.SubElement(ET.SubElement(meta, "packageTypes"), "packageType", name="SymbolsPackage")
        return ET.tostring(root)

    def archive(self, path, identity, version, *, symbols=False, target="net10.0", dependencies=None, payload=b"fixture"):
        with zipfile.ZipFile(path, "w") as archive:
            archive.writestr(identity + ".nuspec", self.nuspec(identity, version, target, dependencies, symbols, self.commit))
            archive.writestr(f"lib/{target}/{identity}." + ("pdb" if symbols else "dll"), payload)
        return path

    def portable_evidence(self):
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
        evidence, report = self.portable_evidence()
        path = evidence / "feed" / report["packages"][0]["file"]
        path.write_bytes(b"tampered")
        with self.assertRaisesRegex(ValueError, "differ from report hashes"):
            VERIFIER.verify_portable_evidence(evidence, self.commit)

    def test_verified_receipt_bytes_cannot_change_before_internal_snapshot(self):
        evidence, _ = self.portable_evidence()
        _, packages, _ = VERIFIER.verify_portable_evidence(evidence, self.commit)
        item = packages[0]; source = evidence / "feed" / item["file"]
        specification = {"source": source, "file": item["file"], "id": item["id"], "version": item["version"],
                         "sha256": item["sha256"], "sha512": item["sha512"]}
        source.write_bytes(b"changed-after-review")
        with self.assertRaisesRegex(ValueError, "changed after receipt verification"):
            VERIFIER.snapshot_verified_archives(self.root / "snapshot", [specification], "Communication preview")

    def stable_feed(self):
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
        feed, report = self.stable_feed()
        core, evidence = VERIFIER.verify_stable_feed(feed, self.commit)
        self.assertEqual(core["id"], VERIFIER.CORE)
        self.assertEqual(evidence["packageCount"], 12)
        path = feed / report["Files"][0]["name"]
        path.write_bytes(b"tampered")
        with self.assertRaisesRegex(ValueError, "prior verification receipt"):
            VERIFIER.verify_stable_feed(feed, self.commit)

    def bridge_package(self, *, extra=None, dependencies=None, commit=None, assembly=b"bridge-assembly"):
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
        args = self.bridge_package()
        result = VERIFIER.verify_bridge_package(*args[:2], self.version, self.commit, *args[2:])
        self.assertEqual(result["dependencies"][VERIFIER.CORE], "[2.2.0]")
        wrong = {VERIFIER.CORE: "2.2.0", "WinUI.DFUI.Communication": "[" + self.version + "]",
                 "WinUI.DFUI.Communication.Abstractions": "[" + self.version + "]"}
        args = self.bridge_package(dependencies=wrong)
        with self.assertRaisesRegex(ValueError, "exact dependency"):
            VERIFIER.verify_bridge_package(*args[:2], self.version, self.commit, *args[2:])

    def test_bridge_package_rejects_source_vendor_and_foreign_sourcelink(self):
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
        for namespace in ("System", "System.Collections.Generic", "System.IO", "System.Linq",
                          "System.Reflection.Metadata", "System.Text.Json"):
            self.assertIn("using " + namespace + ";", VERIFIER.PDB_PROBE)
        verifier_source = (VERIFIER.ROOT / "tools" / "Verify-CommunicationGalleryPackages.py").read_text(
            encoding="utf-8-sig")
        self.assertIn("<Nullable>enable</Nullable><ImplicitUsings>disable</ImplicitUsings>", verifier_source)
        self.assertIn('const string generatedRoot = "/_1/obj/WinUI.DFUI.Communication.DfuiBridge/release/";',
                      VERIFIER.PDB_PROBE)

    def test_pdb_source_manifest_uses_only_committed_bridge_sources(self):
        commit = subprocess.check_output(
            ["git", "rev-parse", "HEAD"], cwd=VERIFIER.ROOT, text=True, encoding="utf-8").strip()
        sources = VERIFIER.committed_bridge_source_checksums(commit)
        self.assertTrue(sources)
        self.assertTrue(all(path.startswith("/_/src/WinUI.DFUI.Communication.DfuiBridge/")
                            and "/obj/" not in path and "/bin/" not in path
                            for path in sources))

    def test_gallery_and_demo_runtime_publish_disable_dotnet_and_windows_app_sdk_self_containment(self):
        self.assertEqual(VERIFIER.PORTABLE_RUNTIME_PROPERTIES,
                         ["-p:SelfContained=false", "-p:UseAppHost=false",
                          "-p:WindowsAppSDKSelfContained=false",
                          "-p:EnableRuntimePackDownload=false"])
        source = (VERIFIER.ROOT / "tools" / "Verify-CommunicationGalleryPackages.py").read_text(encoding="utf-8-sig")
        self.assertEqual(source.count("*PORTABLE_RUNTIME_PROPERTIES"), 2)

    def test_package_consumer_counts_accepted_gap_as_an_accepted_trend_point(self):
        source = (VERIFIER.ROOT / "tools" / "Verify-CommunicationGalleryPackages.py").read_text(encoding="utf-8-sig")
        self.assertIn("observation.TrendAccepted == 2 && observation.TrendGaps == 1", source)
        self.assertIn('runtime_report.get("TrendAccepted") == 2 and runtime_report.get("TrendGaps") == 1', source)

    def test_committed_external_manifest_covers_bridge_and_gallery_restore_inputs(self):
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

    def test_demo_source_is_explicit_opt_in_cold_read_only_and_audit_gated(self):
        safety = VERIFIER.verify_demo_opt_in_source()
        self.assertEqual(safety, {"autoConnect": False, "writesEnabled": False, "mandatoryAuditAdmission": True,
                                  "managedMemoryOnly": True, "fieldAccepted": False})

    def test_project_remains_non_packable_and_uses_separate_bridge_opt_in(self):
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
