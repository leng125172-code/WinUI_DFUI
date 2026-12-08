"""Negative evidence checks, not simulated replacements for the real NuGet consumer."""
import copy
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest
import xml.etree.ElementTree as ET
import zipfile

SPEC = importlib.util.spec_from_file_location("communication_packages", Path(__file__).parents[1] / "Verify-CommunicationPackages.py")
VERIFIER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(VERIFIER)


class CommunicationPackageEvidenceTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.commit = "a" * 40
        self.version = "0.0.0-local.fixture"

    def package(self, extra=None):
        identity = VERIFIER.IDS[0]
        root = ET.Element("package"); meta = ET.SubElement(root, "metadata")
        ET.SubElement(meta, "id").text = identity
        ET.SubElement(meta, "version").text = self.version
        ET.SubElement(meta, "license", type="expression").text = "AGPL-3.0-only"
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
        with self.assertRaisesRegex(ValueError, "differs from strict build"):
            VERIFIER.verify_package(self.package(), VERIFIER.IDS[0], self.version, self.commit, b"different-build", {}, b"BSJBunit-fixture")

    def test_package_rejects_extra_files_even_when_dll_matches(self):
        with self.assertRaisesRegex(ValueError, "unexpected file"):
            VERIFIER.verify_package(self.package("src/hidden.cs"), VERIFIER.IDS[0], self.version, self.commit, b"own-unit-fixture-not-a-runtime-assembly", {}, b"BSJBunit-fixture")

    def test_package_rejects_wrong_repository_or_dependency_provenance(self):
        for commit, dependencies in (("b" * 40, {}), (self.commit, {"Unexpected": "[1.0.0]"})):
            with self.subTest(commit=commit, dependencies=dependencies), self.assertRaises(ValueError):
                VERIFIER.verify_package(self.package(), VERIFIER.IDS[0], self.version, commit, b"own-unit-fixture-not-a-runtime-assembly", dependencies, b"BSJBunit-fixture")

    def test_pdb_must_match_build_not_only_portable_format_header(self):
        with self.assertRaisesRegex(ValueError, "PDB differs from strict build"):
            VERIFIER.verify_package(self.package(), VERIFIER.IDS[0], self.version, self.commit,
                                    b"own-unit-fixture-not-a-runtime-assembly", {}, b"BSJBanother-build")

    def assets(self):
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
        assets, package, cache, archive = self.assets()
        archive.write_bytes(b"tampered-after-sidecar")
        with self.assertRaisesRegex(ValueError, "Cached archive differs"):
            VERIFIER.verify_assets(assets, [package], cache)

    def runtime(self):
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
                  "ColdRegistration": True, "OptionalFailureIsolated": True, "OldOperationNotReplayed": True, "Assemblies": loaded}
        return report, packages, publish

    def test_runtime_requires_the_actual_process_architecture(self):
        report, packages, publish = self.runtime()
        with self.assertRaisesRegex(ValueError, "native runtime process architecture"):
            VERIFIER.verify_runtime(report, packages, publish, "ARM64", self.commit)

    def test_published_and_loaded_dlls_must_both_match_package(self):
        report, packages, publish = self.runtime()
        VERIFIER.verify_runtime(report, packages, publish, "x64", self.commit)
        changed = copy.deepcopy(report); changed["Assemblies"][0]["Sha256"] = "wrong"
        with self.assertRaisesRegex(ValueError, "Actually loaded DLL"):
            VERIFIER.verify_runtime(changed, packages, publish, "x64", self.commit)
        (publish / (VERIFIER.IDS[0] + ".dll")).write_bytes(b"other-build")
        with self.assertRaisesRegex(ValueError, "Published DLL"):
            VERIFIER.verify_runtime(report, packages, publish, "x64", self.commit)

    def test_runtime_report_cannot_claim_another_source_revision(self):
        report, packages, publish = self.runtime()
        with self.assertRaisesRegex(ValueError, "source revision differs"):
            VERIFIER.verify_runtime(report, packages, publish, "x64", "b" * 40)

    def test_runtime_cannot_hide_outside_assembly_loading_or_resource_leaks(self):
        report, packages, publish = self.runtime()
        outside = copy.deepcopy(report); outside["Assemblies"][0]["LoadedFromApplicationDirectory"] = False
        with self.assertRaisesRegex(ValueError, "outside the published application"):
            VERIFIER.verify_runtime(outside, packages, publish, "x64", self.commit)
        report["ReleasedCounts"]["Leases"] = 1
        with self.assertRaisesRegex(ValueError, "resource counts"):
            VERIFIER.verify_runtime(report, packages, publish, "x64", self.commit)

    def test_portable_probe_does_not_hide_platform_runtime_downloads_or_bundles(self):
        assets, package, cache, _ = self.assets()
        assets["project"]["frameworks"]["net10.0"]["downloadDependencies"] = [{"name": "Microsoft.NETCore.App.Runtime.win-x64"}]
        with self.assertRaisesRegex(ValueError, "platform runtime packs"):
            VERIFIER.verify_assets(assets, [package], cache)
        report, packages, publish = self.runtime()
        (publish / "CommunicationPackageConsumer.runtimeconfig.json").write_text(json.dumps({"runtimeOptions": {"includedFrameworks": [{"name": "Microsoft.NETCore.App"}]}}), encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "bundled a runtime"):
            VERIFIER.verify_runtime(report, packages, publish, "x64", self.commit)


if __name__ == "__main__":
    unittest.main()
