#!/usr/bin/env python3
"""Pack and consume the optional DFUI communication bridge from verified package inputs."""
from __future__ import annotations

import argparse
import base64
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import stat
import subprocess
import sys
import uuid
import xml.etree.ElementTree as ET
from urllib.request import urlopen
import zipfile

ROOT = Path(__file__).resolve().parents[1]
BRIDGE = "WinUI.DFUI.Communication.DfuiBridge"
PORTABLE_IDS = (
    "WinUI.DFUI.Communication.Abstractions",
    "WinUI.DFUI.Communication",
    "WinUI.DFUI.Communication.Simulator",
    "WinUI.DFUI.Communication.TestKit",
)
CORE = "WinUI.DFUI.Core"
CORE_VERSION = "2.1.0"
TFM = "net10.0-windows10.0.26100"


def require(condition: bool, message: str) -> None:
    if not condition:
        raise ValueError(message)


def digest(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def sha512(data: bytes) -> str:
    return base64.b64encode(hashlib.sha512(data).digest()).decode("ascii")


def load_json(path: Path) -> dict:
    return json.loads(path.read_text(encoding="utf-8-sig"))


def metadata(path: Path, identity: str) -> ET.Element:
    with zipfile.ZipFile(path) as archive:
        node = ET.fromstring(archive.read(identity + ".nuspec")).find("{*}metadata")
    require(node is not None, "Missing package metadata: " + identity)
    return node  # type: ignore[return-value]


def node_text(parent: ET.Element, name: str) -> str:
    node = parent.find("{*}" + name)
    require(node is not None and node.text is not None, "Missing NuGet metadata: " + name)
    return node.text  # type: ignore[union-attr,return-value]


def verify_archive_identity(path: Path, identity: str, version: str) -> None:
    require(path.is_file(), "Missing package archive: " + path.name)
    info = metadata(path, identity)
    require(node_text(info, "id") == identity and node_text(info, "version") == version,
            "Package identity/version differs: " + path.name)


def verify_portable_evidence(evidence: Path, commit: str) -> tuple[str, list[dict]]:
    report_path = evidence / "report.json"
    feed = evidence / "feed"
    require(report_path.is_file() and feed.is_dir(), "Communication evidence requires report.json and feed/.")
    report = load_json(report_path)
    require(report.get("result") == "PASS" and report.get("scope") == "local_sdk_preview_packages_not_release_or_field_acceptance",
            "Communication input is not passed SDK-preview evidence.")
    require(report.get("sourceCommit") == commit and report.get("sourceCommitBaseline") == commit,
            "Communication evidence source commit differs from the bridge source commit.")
    require(report.get("worktreeDirty") is False and report.get("committedInputBytesVerified") is True and
            report.get("packageBuildMode") == "actual_sdk_project_pack" and report.get("explicitSdkPreviewPack") is True,
            "Communication evidence lacks clean committed actual-project provenance.")
    packages = report.get("packages", [])
    require(len(packages) == 4 and {p.get("id") for p in packages} == set(PORTABLE_IDS),
            "Communication evidence must retain exactly the four portable previews.")
    versions = {p.get("version") for p in packages}
    require(len(versions) == 1, "Portable communication preview versions differ.")
    version = next(iter(versions))
    require(isinstance(version, str) and re.fullmatch(r"0\.0\.0-sdkpreview\.g[0-9a-f]{12}\.n[0-9a-f]{8}", version) is not None and
            version.startswith("0.0.0-sdkpreview.g" + commit[:12] + ".n"),
            "Portable communication preview version is not bound to the source commit.")
    for package in packages:
        require(package.get("repositoryCommit") == commit, "Portable package repository commit differs.")
        regular = feed / str(package.get("file")); symbols = feed / str(package.get("symbolFile"))
        require(digest(regular.read_bytes()) == package.get("sha256") and digest(symbols.read_bytes()) == package.get("symbolSha256"),
                "Portable package bytes differ from report hashes.")
        verify_archive_identity(regular, package["id"], version)
        verify_archive_identity(symbols, package["id"], version)
    require(len(list(feed.glob("*.nupkg"))) == 4 and len(list(feed.glob("*.snupkg"))) == 4,
            "Portable feed must contain exactly four nupkg and four snupkg files.")
    return version, packages


def verify_stable_core(stable_feed: Path) -> dict:
    path = stable_feed / f"{CORE}.{CORE_VERSION}.nupkg"
    verify_archive_identity(path, CORE, CORE_VERSION)
    raw = path.read_bytes()
    return {"id": CORE, "version": CORE_VERSION, "file": path.name, "sha256": digest(raw), "sha512": sha512(raw)}


def dependencies(info: ET.Element) -> tuple[str, dict[str, str]]:
    groups = info.findall("{*}dependencies/{*}group")
    require(len(groups) == 1, "Bridge package must contain one dependency group.")
    nodes = groups[0].findall("{*}dependency")
    values = {node.get("id"): node.get("version") for node in nodes}
    require(len(values) == len(nodes), "Bridge package contains duplicate dependencies.")
    return groups[0].get("targetFramework", ""), values  # type: ignore[return-value]


def verify_bridge_package(path: Path, symbols_path: Path, version: str, commit: str, assembly: bytes,
                          symbols: bytes, source_link: str) -> dict:
    require(json.loads(source_link) == {"documents": {"/_/*":
            "https://raw.githubusercontent.com/leng125172-code/WinUI_DFUI/" + commit + "/*"}},
            "Bridge SourceLink does not point exclusively to the public source commit.")
    require(symbols[:4] == b"BSJB" and source_link.encode("utf-8") in symbols,
            "Bridge PDB is not portable or lacks the checked SourceLink map.")
    expected_dependencies = {
        CORE: "[2.1.0]",
        "WinUI.DFUI.Communication": "[" + version + "]",
        "WinUI.DFUI.Communication.Abstractions": "[" + version + "]",
    }
    for archive_path, symbol_archive in ((path, False), (symbols_path, True)):
        with zipfile.ZipFile(archive_path) as archive:
            names = archive.namelist()
            allowed = {BRIDGE + ".nuspec", "[Content_Types].xml", "_rels/.rels",
                       f"lib/{TFM}/{BRIDGE}." + ("pdb" if symbol_archive else "dll")}
            if not symbol_archive:
                allowed.add("icon.png")
            require(len(names) == len(set(names)) and all(name in allowed or re.fullmatch(
                    r"package/services/metadata/core-properties/[A-Za-z0-9]+\.psmdcp", name) for name in names),
                    "Bridge package contains an unexpected or source file.")
            require(not any(b"hslcommunication" in archive.read(name).lower() for name in names if not name.endswith("/")),
                    "Bridge package contains a vendor reference.")
            info = ET.fromstring(archive.read(BRIDGE + ".nuspec")).find("{*}metadata")
            require(info is not None and node_text(info, "id") == BRIDGE and node_text(info, "version") == version,
                    "Bridge package identity/version differs.")
            repository = info.find("{*}repository")
            require(repository is not None and repository.get("type") == "git" and repository.get("commit") == commit and
                    repository.get("url", "").removesuffix(".git") == "https://github.com/leng125172-code/WinUI_DFUI",
                    "Bridge package repository provenance differs.")
            framework, actual_dependencies = dependencies(info)
            require(framework == TFM and actual_dependencies == expected_dependencies,
                    "Bridge package target framework or exact dependency set differs.")
            if symbol_archive:
                require(archive.read(f"lib/{TFM}/{BRIDGE}.pdb") == symbols,
                        "Bridge symbol package PDB differs from the strict build.")
                require(info.find("{*}packageTypes/{*}packageType[@name='SymbolsPackage']") is not None,
                        "Bridge symbol package type differs.")
            else:
                require(archive.read(f"lib/{TFM}/{BRIDGE}.dll") == assembly,
                        "Bridge package DLL differs from the strict build.")
                license_node = info.find("{*}license")
                require(license_node is not None and license_node.get("type") == "expression" and
                        license_node.text == "AGPL-3.0-only", "Bridge own-code license differs.")
    raw = path.read_bytes(); symbol_raw = symbols_path.read_bytes()
    return {"id": BRIDGE, "version": version, "file": path.name, "sha256": digest(raw), "sha512": sha512(raw),
            "symbolFile": symbols_path.name, "symbolSha256": digest(symbol_raw), "assemblySha256": digest(assembly),
            "pdbSha256": digest(symbols), "repositoryCommit": commit, "dependencies": expected_dependencies,
            "sourceLinkDocuments": json.loads(source_link)["documents"]}


def verify_consumer_assets(assets: dict, cache: Path, expected: dict[str, tuple[str, str]]) -> None:
    folders = list(assets.get("packageFolders", {}))
    require(len(folders) == 1 and Path(folders[0]).resolve() == cache.resolve(),
            "Bridge consumer did not use only the isolated package cache.")
    libraries = assets.get("libraries", {})
    require(not any(value.get("type") == "project" for value in libraries.values()),
            "Bridge consumer contains a ProjectReference.")
    require(set(assets.get("project", {}).get("frameworks", {})) == {TFM},
            "Bridge consumer target framework differs.")
    own = {key.split("/")[0]: key.split("/", 1)[1] for key in libraries if key.lower().startswith("winui.dfui.")}
    require(own == {identity: version for identity, (version, _) in expected.items()},
            "Bridge consumer own-package graph or versions differ.")
    for identity, (version, expected_sha512) in expected.items():
        key = identity + "/" + version
        require(libraries.get(key, {}).get("type") == "package", "Bridge consumer did not resolve a real package: " + key)
        directory = cache / identity.lower() / version.lower()
        filename = identity.lower() + "." + version.lower() + ".nupkg"
        archive = directory / filename
        require(libraries[key].get("sha512", "").removeprefix("sha512-") == expected_sha512 and
                (directory / (filename + ".sha512")).read_text(encoding="utf-8-sig").strip() == expected_sha512 and
                sha512(archive.read_bytes()) == expected_sha512, "Bridge consumer cached package hash differs: " + key)


def feed_package_index(*feeds: Path) -> dict[tuple[str, str], dict]:
    result: dict[tuple[str, str], dict] = {}
    for feed in feeds:
        for path in feed.glob("*.nupkg"):
            with zipfile.ZipFile(path) as archive:
                nuspecs = [name for name in archive.namelist() if name.count("/") == 0 and name.endswith(".nuspec")]
                require(len(nuspecs) == 1, "Package must contain one root nuspec: " + path.name)
                info = ET.fromstring(archive.read(nuspecs[0])).find("{*}metadata")
            require(info is not None, "Package metadata is missing: " + path.name)
            identity = node_text(info, "id"); version = node_text(info, "version"); raw = path.read_bytes()
            key = (identity.lower(), version.lower())
            require(key not in result, "Duplicate package identity across Gallery feeds: " + identity + "/" + version)
            result[key] = {"id": identity, "version": version, "path": path, "sha256": digest(raw), "sha512": sha512(raw)}
    return result


def verify_assets_against_feeds(assets: dict, cache: Path, packages: dict[tuple[str, str], dict], label: str) -> dict:
    folders = list(assets.get("packageFolders", {}))
    require(len(folders) == 1 and Path(folders[0]).resolve() == cache.resolve(),
            label + " did not use only the fresh package cache.")
    libraries = assets.get("libraries", {})
    require(not any(value.get("type") == "project" for value in libraries.values()),
            label + " contains a ProjectReference.")
    verified = {}
    for key, value in libraries.items():
        if value.get("type") != "package":
            continue
        identity, version = key.split("/", 1)
        package = packages.get((identity.lower(), version.lower()))
        require(package is not None, label + " resolved a package outside the committed/local feeds: " + key)
        directory = cache / identity.lower() / version.lower(); filename = identity.lower() + "." + version.lower() + ".nupkg"
        archive = directory / filename; raw = archive.read_bytes() if archive.is_file() else b""
        require(raw and digest(raw) == package["sha256"] and sha512(raw) == package["sha512"] and
                value.get("sha512", "").removeprefix("sha512-") == package["sha512"] and
                (directory / (filename + ".sha512")).read_text(encoding="utf-8-sig").strip() == package["sha512"],
                label + " cached package bytes differ from the reviewed feed: " + key)
        verified[identity] = {"version": version, "sha256": package["sha256"], "feedFile": package["path"].name}
    return verified


def verify_gallery_assets(assets: dict, cache: Path, packages: dict[tuple[str, str], dict], preview_version: str) -> dict:
    verified = verify_assets_against_feeds(assets, cache, packages, "Gallery package publish")
    own = {identity: item for identity, item in verified.items() if identity.lower().startswith("winui.dfui.")}
    required = {CORE: CORE_VERSION, BRIDGE: preview_version,
                "WinUI.DFUI.Communication": preview_version,
                "WinUI.DFUI.Communication.Abstractions": preview_version,
                "WinUI.DFUI.Communication.Simulator": preview_version}
    require(all(own.get(identity, {}).get("version") == version for identity, version in required.items()),
            "Gallery did not resolve the required exact communication/Core package graph.")
    return own


def isolated_directory(path: Path) -> None:
    path.mkdir(parents=True, exist_ok=False)
    for name in ("Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props"):
        (path / name).write_text("<Project />\n", encoding="utf-8")


def write_xml(path: Path, root: ET.Element) -> None:
    ET.indent(root)
    ET.ElementTree(root).write(path, encoding="utf-8", xml_declaration=True)


def run(args: list[str], log: Path, *, cwd: Path = ROOT, env: dict | None = None) -> str:
    log.parent.mkdir(parents=True, exist_ok=True)
    with log.open("w", encoding="utf-8") as stream:
        result = subprocess.run(args, cwd=cwd, env=env, stdout=stream, stderr=subprocess.STDOUT, timeout=300, check=False)
    output = log.read_text(encoding="utf-8-sig")
    if result.returncode != 0:
        tail = output[-8000:].strip()
        raise ValueError("Command failed; inspect " + str(log) + ("\n" + tail if tail else ""))
    return output


def verify_committed_inputs(paths: list[Path], commit: str) -> None:
    for path in paths:
        relative = str(path.relative_to(ROOT)).replace("\\", "/")
        require(path.read_bytes() == subprocess.check_output(["git", "show", commit + ":" + relative], cwd=ROOT),
                "Bridge input differs from committed bytes: " + relative)


def provision_external_feed(manifest_path: Path, feed: Path) -> dict:
    manifest = load_json(manifest_path)
    require(manifest.get("schema") == 1 and manifest.get("source") == "nuget-v3-flat-container" and
            manifest.get("platforms") == ["win-x64", "win-arm64"], "External package manifest identity differs.")
    packages = manifest.get("packages", [])
    require(isinstance(packages, list) and 1 <= len(packages) <= 256, "External package manifest count is invalid.")
    feed.mkdir()
    cache_roots = []
    if os.environ.get("NUGET_PACKAGES"):
        cache_roots.append(Path(os.environ["NUGET_PACKAGES"]))
    cache_roots.append(Path.home() / ".nuget" / "packages")
    seen = set(); evidence = []
    for item in packages:
        identity = item.get("id"); version = item.get("version"); expected_hash = item.get("sha256"); expected_size = item.get("size")
        require(isinstance(identity, str) and re.fullmatch(r"[A-Za-z0-9_.-]+", identity) is not None and
                isinstance(version, str) and re.fullmatch(r"[0-9A-Za-z_.-]+", version) is not None and
                isinstance(expected_hash, str) and re.fullmatch(r"[0-9a-f]{64}", expected_hash) is not None and
                isinstance(expected_size, int) and expected_size > 0, "External package manifest entry is invalid.")
        key = (identity.lower(), version.lower())
        require(key not in seen, "External package manifest contains a duplicate identity/version.")
        seen.add(key)
        filename = identity.lower() + "." + version.lower() + ".nupkg"
        source = None
        for root in cache_roots:
            candidate = root / identity.lower() / version.lower() / filename
            if candidate.is_file():
                source = candidate
                break
        if source is not None:
            raw = source.read_bytes(); acquisition = "verified-local-cache"
        else:
            url = "https://api.nuget.org/v3-flatcontainer/" + identity.lower() + "/" + version.lower() + "/" + filename
            with urlopen(url, timeout=300) as response:
                raw = response.read()
            acquisition = "verified-flat-container-download"
        require(len(raw) == expected_size and digest(raw) == expected_hash,
                "External package bytes differ from the committed manifest: " + identity + "/" + version)
        destination = feed / filename
        destination.write_bytes(raw)
        verify_archive_identity(destination, identity, version)
        evidence.append({"id": identity, "version": version, "sha256": expected_hash,
                         "size": expected_size, "file": filename, "acquisition": acquisition})
    require(len(list(feed.glob("*.nupkg"))) == len(packages), "External offline feed package count differs.")
    return {"manifestSha256": digest(manifest_path.read_bytes()), "packageCount": len(evidence),
            "totalBytes": sum(item["size"] for item in evidence), "packages": evidence}


def create_config(path: Path, bridge_feed: Path, communication_feed: Path, stable_feed: Path, external_feed: Path) -> None:
    root = ET.Element("configuration"); sources = ET.SubElement(root, "packageSources"); ET.SubElement(sources, "clear")
    for key, value in (("bridge", bridge_feed), ("communication", communication_feed),
                       ("stable", stable_feed), ("external", external_feed)):
        ET.SubElement(sources, "add", key=key, value=str(value.resolve()))
    mapping = ET.SubElement(root, "packageSourceMapping")
    for key, patterns in (("bridge", (BRIDGE,)), ("communication", PORTABLE_IDS),
                          ("stable", ("WinUI.DFUI.*",)), ("external", ("*",))):
        source = ET.SubElement(mapping, "packageSource", key=key)
        for pattern in patterns: ET.SubElement(source, "package", pattern=pattern)
    write_xml(path, root)


PDB_PROBE = r'''using System.Reflection.Metadata;
using System.Text.Json;
var input = JsonSerializer.Deserialize<Input>(await File.ReadAllTextAsync(args[0]))!;
using var file = File.OpenRead(input.PdbPath);
using var provider = MetadataReaderProvider.FromPortablePdbStream(file);
var reader = provider.GetMetadataReader(); var seen = new HashSet<string>(StringComparer.Ordinal); var tracked = 0; string? failure = null;
foreach (var handle in reader.Documents) {
  var document = reader.GetDocument(handle); var name = reader.GetString(document.Name);
  if (!seen.Add(name)) { failure = "DuplicateDocument"; break; }
  if (input.SourceChecksums.TryGetValue(name, out var expected)) {
    var actual = Convert.ToHexString(reader.GetBlobBytes(document.Hash)).ToLowerInvariant();
    if (reader.GetGuid(document.HashAlgorithm) != new Guid("8829d00f-11b8-4213-878b-770e8597ac16") || actual != expected) { failure = "CommittedSourceChecksumMismatch"; break; }
    tracked++;
  } else {
    var fileName = name.Split('/').Last();
    var allowed = new[] { "WinUI.DFUI.Communication.DfuiBridge.GlobalUsings.g.cs", "WinUI.DFUI.Communication.DfuiBridge.AssemblyInfo.cs", ".NETCoreApp,Version=v10.0.AssemblyAttributes.cs" };
    if (!name.StartsWith("/_/", StringComparison.Ordinal) || !name.Contains("/obj/WinUI.DFUI.Communication.DfuiBridge/", StringComparison.Ordinal) || !allowed.Contains(fileName, StringComparer.Ordinal)) { failure = "UnexpectedDocument"; break; }
  }
}
if (tracked == 0 || tracked != input.SourceChecksums.Count) failure ??= "IncompleteTrackedDocuments";
await File.WriteAllTextAsync(args[1], JsonSerializer.Serialize(new { Result = failure is null ? "PASS" : "FAIL", TrackedDocuments = tracked, Failure = failure }, new JsonSerializerOptions { WriteIndented = true }));
if (failure is not null) Environment.ExitCode = 1;
internal sealed record Input(string PdbPath, Dictionary<string,string> SourceChecksums);
'''


def is_reparse_point(path: Path) -> bool:
    if path.is_symlink() or hasattr(path, "is_junction") and path.is_junction():
        return True
    if os.name == "nt" and path.exists():
        return bool(path.stat(follow_symlinks=False).st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT)
    return False


def validate_output_path(raw: Path, artifacts_root: Path | None = None) -> Path:
    require(".." not in raw.parts, "Output path must not contain a parent segment.")
    artifacts = (artifacts_root or ROOT / "artifacts").absolute()
    candidate = raw.absolute()
    require(candidate.name not in ("", ".", "..") and candidate.parent == artifacts,
            "Output must be a fresh direct child of repository artifacts/.")
    require(artifacts.is_dir() and not candidate.exists() and not candidate.is_symlink(),
            "Output must be a fresh direct child of repository artifacts/.")
    for ancestor in (artifacts, *artifacts.parents):
        require(not is_reparse_point(ancestor), "Evidence output ancestor must not be a symlink, junction, or reparse point.")
    return candidate


def execute(output: Path, communication_evidence: Path, stable_feed: Path, platform: str) -> dict:
    output = validate_output_path(output)
    communication_evidence = communication_evidence.resolve()
    stable_feed = stable_feed.resolve()
    commit = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True, encoding="utf-8").strip()
    require(not subprocess.check_output(["git", "status", "--porcelain"], cwd=ROOT),
            "Bridge preview evidence requires a clean committed worktree.")
    version, portable = verify_portable_evidence(communication_evidence.resolve(), commit)
    core = verify_stable_core(stable_feed.resolve())
    project = ROOT / "src" / BRIDGE / (BRIDGE + ".csproj")
    project_xml = ET.parse(project)
    require(project_xml.findtext(".//IsPackable") == "false", "Bridge must remain non-packable by default.")
    inputs = [ROOT / name for name in (".gitattributes", "global.json", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props",
              "tools/CommunicationApi.targets", "tools/CommunicationBridgePreview.props", "tools/LibraryAnalyzers.globalconfig",
              "tools/Verify-CommunicationGalleryPackages.py", "tools/tests/test_communication_gallery_packages.py",
              "tools/communication-gallery-external-packages.json",
              "LICENSE", "assets/PackageIcon.png")]
    inputs.extend(path for path in (ROOT / "src" / BRIDGE).rglob("*") if path.is_file() and
                  path.suffix in (".cs", ".csproj", ".txt") and not {"bin", "obj"}.intersection(path.parts))
    verify_committed_inputs(inputs, commit)
    source_inputs = [{"path": str(path.relative_to(ROOT)).replace("\\", "/"), "sha256": digest(path.read_bytes())}
                     for path in sorted(inputs)]
    source_fingerprint = digest(b"".join(item["path"].encode("utf-8") + b"\0" + item["sha256"].encode("ascii")
                                        for item in source_inputs))

    output.mkdir(parents=True)
    feed = output / "feed"; feed.mkdir(); build = output / "build"; cache = output / "cache"; logs = output / "logs"
    external_feed = output / "external-feed"
    external_evidence = provision_external_feed(ROOT / "tools" / "communication-gallery-external-packages.json", external_feed)
    config = output / "NuGet.config"; create_config(config, feed, communication_evidence / "feed", stable_feed, external_feed)
    properties = ["-p:Platform=" + platform, "-p:EnableWindowsTargeting=true", "-p:DfuiCommunicationBridgePreviewPack=true",
                  "-p:DfuiCommunicationBridgePreviewVersion=" + version, "-p:RepositoryCommit=" + commit,
                  "-p:SourceRevisionId=" + commit]
    env = dict(os.environ, NUGET_PACKAGES=str(cache))
    run(["dotnet", "restore", str(project), "--configfile", str(config), "--packages", str(cache),
         "--artifacts-path", str(build), "--force-evaluate", *properties, "-warnaserror"], logs / "bridge-restore.log", env=env)
    reviewed_packages = feed_package_index(communication_evidence / "feed", stable_feed, external_feed)
    bridge_assets_paths = list((build / "obj" / BRIDGE).rglob("project.assets.json"))
    require(len(bridge_assets_paths) == 1, "Expected exactly one fresh bridge assets file.")
    bridge_restore_packages = verify_assets_against_feeds(load_json(bridge_assets_paths[0]), cache, reviewed_packages,
                                                          "Bridge preview build")
    run(["dotnet", "build", str(project), "-c", "Release", "--no-restore", "--artifacts-path", str(build),
         *properties, "-warnaserror"], logs / "bridge-build.log", env=env)
    assemblies = list((build / "bin" / BRIDGE).rglob(BRIDGE + ".dll"))
    require(len(assemblies) == 1, "Expected exactly one fresh bridge assembly.")
    assembly_path = assemblies[0]; symbols_path = assembly_path.with_suffix(".pdb")
    run(["dotnet", "pack", str(project), "-c", "Release", "--no-build", "--no-restore", "--artifacts-path", str(build),
         "-o", str(feed), *properties, "-warnaserror"], logs / "bridge-pack.log", env=env)
    links = list((build / "obj" / BRIDGE).rglob(BRIDGE + ".sourcelink.json"))
    require(len(links) == 1, "Expected exactly one bridge SourceLink map.")
    package = verify_bridge_package(feed / f"{BRIDGE}.{version}.nupkg", feed / f"{BRIDGE}.{version}.snupkg", version, commit,
                                    assembly_path.read_bytes(), symbols_path.read_bytes(), links[0].read_text(encoding="utf-8-sig"))
    require(len(list(feed.glob("*.nupkg"))) == 1 and len(list(feed.glob("*.snupkg"))) == 1,
            "Bridge feed must contain exactly one nupkg and one snupkg.")
    reviewed_packages = feed_package_index(feed, communication_evidence / "feed", stable_feed, external_feed)

    consumer = output / "consumer"; isolated_directory(consumer)
    consumer_project = ET.Element("Project", Sdk="Microsoft.NET.Sdk"); props = ET.SubElement(consumer_project, "PropertyGroup")
    for name, value in (("TargetFramework", "net10.0-windows10.0.26100.0"), ("EnableWindowsTargeting", "true"),
                        ("OutputType", "Exe"), ("ManagePackageVersionsCentrally", "false"),
                        ("TreatWarningsAsErrors", "true"), ("Nullable", "enable")):
        ET.SubElement(props, name).text = value
    refs = ET.SubElement(consumer_project, "ItemGroup")
    ET.SubElement(refs, "PackageReference", Include=BRIDGE, Version="[" + version + "]")
    ET.SubElement(refs, "PackageReference", Include="Microsoft.Extensions.Hosting", Version="10.0.15")
    write_xml(consumer / "BridgePackageConsumer.csproj", consumer_project)
    consumer_source = r'''using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Trends;

var services = new ServiceCollection();
services.AddDfuiCommunicationObservability(options =>
{
    options.QualityDebounceObservations = 1;
    options.Points.Add(new DfuiCommunicationPointObservationBinding("package-sim", "temperature", CommunicationValueKind.Float64,
        new DfuiTrendDefinition("package.temperature", "Package temperature", "C"),
        [new DfuiCommunicationQualityAlarmBinding(CommunicationQuality.Bad,
            new DfuiAlarmDefinition("package.temperature.bad", "Package quality bad", "Package consumer"))]));
});
await using var provider = services.BuildServiceProvider();
var bridge = provider.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
var session = new CommunicationSessionId("package-sim", 1, Guid.NewGuid());
var received = DateTimeOffset.UtcNow;
bridge.ApplySamples(new CommunicationSampleBatch(session,
    [new CommunicationSample(session, "temperature", 1, CommunicationQuality.Good, CommunicationValue.FromFloat64(42.5), received)]));
bridge.ApplySamples(new CommunicationSampleBatch(session,
    [new CommunicationSample(session, "temperature", 2, CommunicationQuality.Bad, null, received.AddMilliseconds(1))]));
var observation = bridge.GetSnapshot();
var trend = provider.GetRequiredService<IDfuiTrendStore>().ReadRecent("package.temperature", TimeSpan.FromMinutes(1));
var alarms = provider.GetRequiredService<IDfuiAlarmService>().Read();
var passed = observation.SamplesObserved == 2 && observation.TrendAccepted == 1 && observation.TrendGaps == 1 &&
    observation.AlarmApplied == 1 && trend.Points.Count == 2 && trend.Points[0].Value == 42.5 && trend.Points[1].Value is null &&
    alarms.Entries.Count == 1 && alarms.Entries[0].IsActive;
var report = new { Result = passed ? "PASS" : "FAIL", ProcessArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
    observation.SamplesObserved, observation.TrendAccepted, observation.TrendGaps, observation.AlarmApplied,
    TrendPoints = trend.Points.Count, AlarmEntries = alarms.Entries.Count };
await File.WriteAllTextAsync(args[0], JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
if (!passed) Environment.ExitCode = 1;
'''
    (consumer / "Program.cs").write_text(consumer_source, encoding="utf-8")
    run(["dotnet", "restore", str(consumer / "BridgePackageConsumer.csproj"), "--configfile", str(config), "--packages", str(cache),
         "--force-evaluate", "-warnaserror"], logs / "consumer-restore.log", cwd=consumer, env=env)
    run(["dotnet", "build", str(consumer / "BridgePackageConsumer.csproj"), "-c", "Release", "--no-restore", "-warnaserror"],
        logs / "consumer-build.log", cwd=consumer, env=env)
    runtime_report_path = output / "consumer-runtime.json"
    run(["dotnet", "run", "--project", str(consumer / "BridgePackageConsumer.csproj"), "-c", "Release", "--no-build", "--",
         str(runtime_report_path)], logs / "consumer-runtime.log", cwd=consumer, env=env)
    runtime_report = load_json(runtime_report_path)
    require(runtime_report.get("Result") == "PASS" and runtime_report.get("SamplesObserved") == 2 and
            runtime_report.get("TrendAccepted") == 1 and runtime_report.get("TrendGaps") == 1 and
            runtime_report.get("AlarmApplied") == 1 and runtime_report.get("TrendPoints") == 2 and
            runtime_report.get("AlarmEntries") == 1, "Package-only bridge runtime interaction failed.")
    require(runtime_report.get("ProcessArchitecture", "").lower() == platform.lower(),
            "Package-only bridge consumer did not execute on the requested native architecture.")
    expected = {BRIDGE: (version, package["sha512"]), CORE: (CORE_VERSION, core["sha512"])}
    for item in portable:
        if item["id"] in ("WinUI.DFUI.Communication", "WinUI.DFUI.Communication.Abstractions"):
            expected[item["id"]] = (version, item["sha512"])
    assets = load_json(consumer / "obj/project.assets.json"); verify_consumer_assets(assets, cache, expected)
    consumer_packages = verify_assets_against_feeds(assets, cache, reviewed_packages, "Bridge package consumer")

    gallery_project = ROOT / "src" / "WinUI.DFUI.Gallery" / "WinUI.DFUI.Gallery.csproj"
    gallery_build = output / "gallery-build"; gallery_publish = output / "gallery-publish"
    runtime_identifier = "win-arm64" if platform == "ARM64" else "win-x64"
    gallery_properties = ["-p:Platform=" + platform, "-p:DfuiFromPackage=true",
                          "-p:DfuiCommunicationPreviewVersion=" + version]
    run(["dotnet", "restore", str(gallery_project), "--configfile", str(config), "--packages", str(cache),
         "--artifacts-path", str(gallery_build), "--runtime", runtime_identifier, "--force-evaluate",
         *gallery_properties, "-warnaserror"], logs / "gallery-restore.log", env=env)
    run(["dotnet", "publish", str(gallery_project), "-c", "Release", "--no-restore", "--self-contained", "false",
         "--artifacts-path", str(gallery_build), "--runtime", runtime_identifier, "-o", str(gallery_publish),
         *gallery_properties, "-warnaserror"], logs / "gallery-publish.log", env=env)
    gallery_assets_paths = list((gallery_build / "obj" / "WinUI.DFUI.Gallery").rglob("project.assets.json"))
    require(len(gallery_assets_paths) == 1, "Expected exactly one fresh Gallery assets file.")
    gallery_packages = verify_gallery_assets(load_json(gallery_assets_paths[0]), cache, reviewed_packages, version)
    required_gallery_files = ["WinUI.DFUI.Gallery.dll", "WinUI.DFUI.Communication.DfuiBridge.dll",
                              "WinUI.DFUI.Communication.dll", "WinUI.DFUI.Communication.Abstractions.dll",
                              "WinUI.DFUI.Communication.Simulator.dll"]
    require(all((gallery_publish / name).is_file() for name in required_gallery_files),
            "Gallery publish is missing a required package assembly.")
    require(not any("hsl" in path.name.lower() for path in gallery_publish.rglob("*") if path.is_file()),
            "Gallery package publish contains a prohibited vendor-named file.")

    probe = output / "pdb-probe"; isolated_directory(probe)
    (probe / "PdbProbe.csproj").write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType><TreatWarningsAsErrors>true</TreatWarningsAsErrors></PropertyGroup></Project>\n', encoding="utf-8")
    (probe / "Program.cs").write_text(PDB_PROBE, encoding="utf-8")
    sources = {}
    for source in (ROOT / "src" / BRIDGE).rglob("*.cs"):
        relative = str(source.relative_to(ROOT)).replace("\\", "/")
        sources["/_/" + relative] = digest(subprocess.check_output(["git", "show", commit + ":" + relative], cwd=ROOT))
    manifest = output / "pdb-inputs.json"
    manifest.write_text(json.dumps({"PdbPath": str(symbols_path), "SourceChecksums": sources}), encoding="utf-8")
    run(["dotnet", "run", "--project", str(probe / "PdbProbe.csproj"), "-c", "Release", "--", str(manifest),
         str(output / "pdb-report.json")], logs / "pdb-probe.log", cwd=probe, env=env)
    pdb_report = load_json(output / "pdb-report.json")
    require(pdb_report.get("Result") == "PASS" and pdb_report.get("TrackedDocuments") == len(sources) and pdb_report.get("Failure") is None,
            "Bridge PDB document checksums do not match committed sources.")

    report = {"result": "PASS", "scope": "optional_dfui_bridge_sdk_preview_not_release_or_field_acceptance",
              "sourceCommit": commit, "platform": platform, "sdkVersion": subprocess.check_output(["dotnet", "--version"], text=True, encoding="utf-8").strip(),
              "defaultBridgePackable": False, "portablePreviewVersion": version,
              "communicationEvidence": {"path": str(communication_evidence.resolve()), "reportSha256": digest((communication_evidence / "report.json").read_bytes()),
                                        "packageCount": len(portable)},
              "stableCore": core, "externalPackages": external_evidence,
              "bridgePackage": package, "bridgeRestorePackages": bridge_restore_packages,
              "pdbSourceChecksums": pdb_report,
              "committedSourceInputs": source_inputs, "committedSourceFingerprint": source_fingerprint,
              "pdbProbeSourceSha256": digest(PDB_PROBE.encode("utf-8")),
              "consumer": {"mode": "package_only_observability_runtime", "projectReferenceCount": 0,
                           "ownPackages": {key: value[0] for key, value in expected.items()},
                           "projectSha256": digest((consumer / "BridgePackageConsumer.csproj").read_bytes()),
                           "sourceSha256": digest((consumer / "Program.cs").read_bytes()),
                           "assetsSha256": digest((consumer / "obj/project.assets.json").read_bytes()),
                           "runtime": runtime_report, "verifiedPackageCount": len(consumer_packages),
                           "verifiedPackageFingerprint": digest(json.dumps(consumer_packages, sort_keys=True).encode("utf-8"))},
              "gallery": {"mode": "package_only_publish", "runtimeIdentifier": runtime_identifier,
                          "projectReferenceCount": 0, "ownPackages": gallery_packages,
                          "verifiedPackageCount": sum(1 for item in load_json(gallery_assets_paths[0]).get("libraries", {}).values() if item.get("type") == "package"),
                          "assetsSha256": digest(gallery_assets_paths[0].read_bytes()),
                          "publishFiles": required_gallery_files},
              "nugetConfigSha256": digest(config.read_bytes()),
              "productionPackagingUnchanged": True, "stableApiPromoted": False}
    (output / "report.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    return report


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--communication-evidence", required=True, type=Path)
    parser.add_argument("--stable-feed", required=True, type=Path)
    parser.add_argument("--platform", choices=("x64", "ARM64"), default="x64")
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    suffix = datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%SZ") + "-" + uuid.uuid4().hex[:8]
    output = args.output or ROOT / "artifacts" / ("communication-gallery-package-" + args.platform.lower() + "-" + suffix)
    try:
        report = execute(output, args.communication_evidence, args.stable_feed, args.platform)
    except (ValueError, OSError, subprocess.SubprocessError, KeyError, zipfile.BadZipFile, ET.ParseError) as error:
        print("FAIL_COMMUNICATION_GALLERY_PACKAGE " + str(error), file=sys.stderr)
        raise SystemExit(1) from error
    print(json.dumps({"result": report["result"], "package": report["bridgePackage"]["id"], "report": str(output / "report.json")}))


if __name__ == "__main__":
    main()
