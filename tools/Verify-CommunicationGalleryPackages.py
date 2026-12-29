#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Verify-CommunicationGalleryPackages.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-11
# 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
#                          2026-12-21 Codex 核对桥接符号中的生成文件 / Validate generated bridge documents
#                          2026-12-21 Codex 核对桌面启动程序和资源 / Verify desktop launchers and resources
#                          2026-12-29 Codex 在包验收摘要中包含 Demo 链接的实窗观察器 / Bind the linked Demo observers to the package evidence
# 功能说明 / Description : 用已核对的依赖打包可选桥接层，并在独立项目中还原验证。
#                          Pack and consume the optional DFUI communication bridge from verified package inputs.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
# 生成时间 / Generated   : 2026-12-11
# 核心职责 / Core Duty   : 按指定输入核对执行结果，并向调用方报告差异。
#                          Evaluate results against the supplied inputs and report discrepancies.
# 关键约束 / Constraints : 仅对当前输入与运行环境作结论，错误不得被当作成功。
#                          Scope results to the supplied inputs and environment. Propagate failures.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""用已核对的依赖打包可选桥接层，并在独立项目中还原验证。 / Pack and consume the optional DFUI communication bridge from verified package inputs.
"""
from __future__ import annotations

import argparse
import base64
from datetime import datetime, timezone
import hashlib
import io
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
CORE_VERSION = "2.2.0"
TFM = "net10.0-windows10.0.26100"
PROJECT_TFM = "net10.0-windows10.0.26100.0"
WINDOWS_SDK_PACKAGE_VERSION = "10.0.26100.57"
DESKTOP_RUNTIME_PROPERTIES = [
    "-p:SelfContained=false",
    "-p:UseAppHost=true",
    "-p:WindowsAppSDKSelfContained=false",
    "-p:EnableRuntimePackDownload=false",
]


def require(condition: bool, message: str) -> None:
    """将不满足的前置条件作为核验失败报告，阻止继续使用无效输入。 / Stop validation on a failed precondition instead of consuming invalid input.

    Args:
        condition: require 调用所用的 condition。 / Condition supplied by the caller.
        message: 失败或诊断时使用的说明。 / Context for diagnostics or failure reporting.

    Raises:
        ValueError: 输入或执行状态违反本步骤的约束。 / An input or runtime condition prevents this step from completing.
    """
    if not condition:
        raise ValueError(message)


def digest(data: bytes) -> str:
    """按原始字节计算内容摘要，比较前不能擅自转换编码或换行。 / Hash the original bytes without normalizing encoding or line endings.

    Args:
        data: 待处理的原始输入，不能预先视作已通过。 / Original input whose validity must not be assumed.

    Returns:
        供内容比对的摘要。 / Content digest for comparison.
    """
    return hashlib.sha256(data).hexdigest()


def sha512(data: bytes) -> str:
    """按原始字节计算内容摘要，比较前不能擅自转换编码或换行。 / Hash the original bytes without normalizing encoding or line endings.

    Args:
        data: 待处理的原始输入，不能预先视作已通过。 / Original input whose validity must not be assumed.

    Returns:
        供内容比对的摘要。 / Content digest for comparison.
    """
    return base64.b64encode(hashlib.sha512(data).digest()).decode("ascii")


def load_json(path: Path) -> dict:
    """从输入读取结构化记录，后续核验仍需检查字段和来源。 / Decode the input record. Callers must still validate its fields and provenance.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.

    Returns:
        反序列化后的记录。 / Decoded structured record.
    """
    return json.loads(path.read_text(encoding="utf-8-sig"))


def metadata(path: Path, identity: str) -> ET.Element:
    """为 Verify-CommunicationGalleryPackages.py 处理 metadata，结果仅对应当前输入。 / Handle metadata for the current Verify-CommunicationGalleryPackages.py inputs.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        identity: metadata 调用所用的 identity。 / Identity supplied by the caller.

    Returns:
        metadata 针对本次输入的结果。 / Result of metadata for this input.
    """
    with zipfile.ZipFile(path) as archive:
        node = ET.fromstring(archive.read(identity + ".nuspec")).find("{*}metadata")
    require(node is not None, "Missing package metadata: " + identity)
    return node  # type: ignore[return-value]


def node_text(parent: ET.Element, name: str) -> str:
    """为 Verify-CommunicationGalleryPackages.py 处理 node text，结果仅对应当前输入。 / Handle node text for the current Verify-CommunicationGalleryPackages.py inputs.

    Args:
        parent: node_text 调用所用的 parent。 / Parent supplied by the caller.
        name: node_text 调用所用的 name。 / Name supplied by the caller.

    Returns:
        node_text 针对本次输入的结果。 / Result of node text for this input.
    """
    node = parent.find("{*}" + name)
    require(node is not None and node.text is not None, "Missing NuGet metadata: " + name)
    return node.text  # type: ignore[union-attr,return-value]


def verify_archive_identity(path: Path, identity: str, version: str) -> None:
    """核对 Verify-CommunicationGalleryPackages.py 的输入约束，检查范围包括 verify archive identity。 / Check Verify-CommunicationGalleryPackages.py invariants including verify archive identity.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        identity: verify_archive_identity 调用所用的 identity。 / Identity supplied by the caller.
        version: verify_archive_identity 调用所用的 version。 / Version supplied by the caller.
    """
    require(path.is_file(), "Missing package archive: " + path.name)
    info = metadata(path, identity)
    require(node_text(info, "id") == identity and node_text(info, "version") == version,
            "Package identity/version differs: " + path.name)


def verify_archive_identity_bytes(raw: bytes, identity: str, version: str, label: str) -> None:
    """核对 Verify-CommunicationGalleryPackages.py 的输入约束，检查范围包括 verify archive identity bytes。 / Check Verify-CommunicationGalleryPackages.py invariants including verify archive identity bytes.

    Args:
        raw: verify_archive_identity_bytes 调用所用的 raw。 / Raw supplied by the caller.
        identity: verify_archive_identity_bytes 调用所用的 identity。 / Identity supplied by the caller.
        version: verify_archive_identity_bytes 调用所用的 version。 / Version supplied by the caller.
        label: 失败或诊断时使用的说明。 / Context for diagnostics or failure reporting.
    """
    with zipfile.ZipFile(io.BytesIO(raw)) as archive:
        nuspecs = [name for name in archive.namelist() if name.count("/") == 0 and name.endswith(".nuspec")]
        require(len(nuspecs) == 1, "Package must contain one root nuspec: " + label)
        info = ET.fromstring(archive.read(nuspecs[0])).find("{*}metadata")
    require(info is not None and node_text(info, "id") == identity and node_text(info, "version") == version,
            "Package identity/version differs: " + label)


def verify_portable_evidence(evidence: Path, commit: str) -> tuple[str, list[dict], str]:
    """核对 Verify-CommunicationGalleryPackages.py 的输入约束，检查范围包括 id。 / Check Verify-CommunicationGalleryPackages.py invariants including id.

    Args:
        evidence: verify_portable_evidence 调用所用的 evidence。 / Evidence supplied by the caller.
        commit: verify_portable_evidence 调用所用的 commit。 / Commit supplied by the caller.

    Returns:
        verify_portable_evidence 针对本次输入的结果。 / Result of verify portable evidence for this input.
    """
    report_path = evidence / "report.json"
    feed = evidence / "feed"
    require(report_path.is_file() and feed.is_dir(), "Communication evidence requires report.json and feed/.")
    report_raw = report_path.read_bytes()
    report = json.loads(report_raw.decode("utf-8-sig"))
    require(isinstance(report, dict), "Communication evidence report must be a JSON object.")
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
        regular_raw = regular.read_bytes(); symbols_raw = symbols.read_bytes()
        require(digest(regular_raw) == package.get("sha256") and sha512(regular_raw) == package.get("sha512") and
                digest(symbols_raw) == package.get("symbolSha256"),
                "Portable package bytes differ from report hashes.")
        verify_archive_identity_bytes(regular_raw, package["id"], version, regular.name)
        verify_archive_identity_bytes(symbols_raw, package["id"], version, symbols.name)
    require(len(list(feed.glob("*.nupkg"))) == 4 and len(list(feed.glob("*.snupkg"))) == 4,
            "Portable feed must contain exactly four nupkg and four snupkg files.")
    return version, packages, digest(report_raw)


def verify_stable_feed(stable_feed: Path, commit: str) -> tuple[dict, dict]:
    """核对 Verify-CommunicationGalleryPackages.py 的输入约束，检查范围包括 verify stable feed。 / Check Verify-CommunicationGalleryPackages.py invariants including verify stable feed.

    Args:
        stable_feed: verify_stable_feed 调用所用的 stable_feed。 / Stable feed supplied by the caller.
        commit: verify_stable_feed 调用所用的 commit。 / Commit supplied by the caller.

    Returns:
        verify_stable_feed 针对本次输入的结果。 / Result of verify stable feed for this input.
    """
    report_path = stable_feed / "package-verification.json"
    sums_path = stable_feed / "SHA256SUMS.txt"
    require(report_path.is_file() and sums_path.is_file(),
            "Stable feed lacks the prior release-package verification receipt.")
    report_raw = report_path.read_bytes(); sums_raw = sums_path.read_bytes()
    report = json.loads(report_raw.decode("utf-8-sig"))
    require(isinstance(report, dict), "Stable package verification receipt must be a JSON object.")
    require(report.get("Result") == "PASS" and report.get("Version") == CORE_VERSION and
            report.get("NuGetPackages") == 7 and report.get("SymbolPackages") == 5 and
            report.get("RepositoryCommit") == commit and report.get("RepositoryCommitVerified") is True,
            "Stable package verification receipt identity or provenance differs.")
    expected_ids = {CORE, "WinUI.DFUI.Controls", "WinUI.DFUI.Storage.Sqlite",
                    "WinUI.DFUI.Storage.Sqlite.SqlCipher", "WinUI.DFUI.Diagnostics",
                    "WinUI.DFUI.Fonts.NotoSansSC", "WinUI.DFUI.Templates"}
    files = report.get("Files")
    require(isinstance(files, list) and len(files) == 12, "Stable package verification file count differs.")
    expected_names = {item.get("name") for item in files}
    actual_names = {path.name for path in stable_feed.iterdir() if path.is_file() and
                    path.name.endswith((".nupkg", ".snupkg"))}
    require(None not in expected_names and expected_names == actual_names,
            "Stable feed archives differ from the prior verification receipt.")
    expected_sums = []
    regular_ids = set()
    package_evidence = []
    core = None
    for item in files:
        name = item.get("name"); expected_hash = item.get("sha256"); expected_size = item.get("bytes")
        require(isinstance(name, str) and Path(name).name == name and isinstance(expected_hash, str) and
                re.fullmatch(r"[0-9a-f]{64}", expected_hash) is not None and isinstance(expected_size, int),
                "Stable package verification entry is malformed.")
        path = stable_feed / name; raw = path.read_bytes()
        require(len(raw) == expected_size and digest(raw) == expected_hash,
                "Stable package bytes differ from the prior verification receipt: " + name)
        with zipfile.ZipFile(io.BytesIO(raw)) as archive:
            nuspecs = [entry for entry in archive.namelist() if entry.count("/") == 0 and entry.endswith(".nuspec")]
            require(len(nuspecs) == 1, "Stable package must contain one root nuspec: " + name)
            info = ET.fromstring(archive.read(nuspecs[0])).find("{*}metadata")
        require(info is not None, "Stable package metadata is missing: " + name)
        identity = node_text(info, "id"); version = node_text(info, "version")
        require(identity in expected_ids and version == CORE_VERSION,
                "Stable package identity/version differs from the reviewed set: " + name)
        if name.endswith(".nupkg"):
            regular_ids.add(identity)
        entry = {"id": identity, "version": version, "file": name, "sha256": expected_hash,
                 "size": expected_size, "sha512": sha512(raw)}
        package_evidence.append(entry)
        if identity == CORE and name.endswith(".nupkg"):
            core = entry
        expected_sums.append(expected_hash + "  " + name)
    require(regular_ids == expected_ids and core is not None,
            "Stable feed does not contain exactly the reviewed release package identities.")
    require(sums_raw.decode("utf-8-sig").splitlines() == expected_sums,
            "Stable feed checksum list differs from the verification receipt order.")
    return core, {"reportSha256": digest(report_raw), "checksumsSha256": digest(sums_raw),
                  "packageCount": 12, "packages": package_evidence}


def snapshot_verified_archives(destination: Path, specifications: list[dict], label: str) -> list[dict]:
    """为 Verify-CommunicationGalleryPackages.py 处理 snapshot verified archives，结果仅对应当前输入。 / Handle snapshot verified archives for the current Verify-CommunicationGalleryPackages.py inputs.

    Args:
        destination: snapshot_verified_archives 调用所用的 destination。 / Destination supplied by the caller.
        specifications: snapshot_verified_archives 调用所用的 specifications。 / Specifications supplied by the caller.
        label: 失败或诊断时使用的说明。 / Context for diagnostics or failure reporting.

    Returns:
        snapshot_verified_archives 针对本次输入的结果。 / Result of snapshot verified archives for this input.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
    """
    destination.mkdir()
    copied = []
    for specification in specifications:
        source = Path(specification["source"]); filename = specification["file"]
        require(Path(filename).name == filename, label + " archive name is not confined.")
        raw = source.read_bytes()
        require(digest(raw) == specification["sha256"] and
                (specification.get("size") is None or len(raw) == specification["size"]) and
                (specification.get("sha512") is None or sha512(raw) == specification["sha512"]),
                label + " archive changed after receipt verification: " + filename)
        target = destination / filename
        target.write_bytes(raw)
        require(digest(target.read_bytes()) == specification["sha256"],
                label + " snapshot write differs: " + filename)
        copied.append({"id": specification["id"], "version": specification["version"], "file": filename,
                       "sha256": specification["sha256"], "sha512": sha512(raw), "size": len(raw),
                       "path": target})
    require(len(list(destination.iterdir())) == len(specifications), label + " snapshot archive count differs.")
    return copied


def expected_package_index(entries: list[dict]) -> dict[tuple[str, str], dict]:
    """为 Verify-CommunicationGalleryPackages.py 处理 expected package index，结果仅对应当前输入。 / Handle expected package index for the current Verify-CommunicationGalleryPackages.py inputs.

    Args:
        entries: expected_package_index 调用所用的 entries。 / Entries supplied by the caller.

    Returns:
        expected_package_index 针对本次输入的结果。 / Result of expected package index for this input.
    """
    result = {}
    for entry in entries:
        if not entry["file"].endswith(".nupkg"):
            continue
        key = (entry["id"].lower(), entry["version"].lower())
        require(key not in result, "Duplicate verified package identity: " + entry["id"] + "/" + entry["version"])
        result[key] = entry
    return result


def dependencies(info: ET.Element) -> tuple[str, dict[str, str]]:
    """为 Verify-CommunicationGalleryPackages.py 处理 dependencies，结果仅对应当前输入。 / Handle dependencies for the current Verify-CommunicationGalleryPackages.py inputs.

    Args:
        info: dependencies 调用所用的 info。 / Info supplied by the caller.

    Returns:
        dependencies 针对本次输入的结果。 / Result of dependencies for this input.
    """
    groups = info.findall("{*}dependencies/{*}group")
    require(len(groups) == 1, "Bridge package must contain one dependency group.")
    nodes = groups[0].findall("{*}dependency")
    values = {node.get("id"): node.get("version") for node in nodes}
    require(len(values) == len(nodes), "Bridge package contains duplicate dependencies.")
    return groups[0].get("targetFramework", ""), values  # type: ignore[return-value]


def verify_bridge_package(path: Path, symbols_path: Path, version: str, commit: str, assembly: bytes,
                          symbols: bytes, source_link: str) -> dict:
    """核对 Verify-CommunicationGalleryPackages.py 的输入约束，检查范围包括 documents。 / Check Verify-CommunicationGalleryPackages.py invariants including documents.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        symbols_path: verify_bridge_package 调用所用的 symbols_path。 / Symbols path supplied by the caller.
        version: verify_bridge_package 调用所用的 version。 / Version supplied by the caller.
        commit: verify_bridge_package 调用所用的 commit。 / Commit supplied by the caller.
        assembly: verify_bridge_package 调用所用的 assembly。 / Assembly supplied by the caller.
        symbols: verify_bridge_package 调用所用的 symbols。 / Symbols supplied by the caller.
        source_link: verify_bridge_package 调用所用的 source_link。 / Source link supplied by the caller.

    Returns:
        verify_bridge_package 针对本次输入的结果。 / Result of verify bridge package for this input.
    """
    require(json.loads(source_link) == {"documents": {"/_/*":
            "https://raw.githubusercontent.com/leng125172-code/WinUI_DFUI/" + commit + "/*"}},
            "Bridge SourceLink does not point exclusively to the public source commit.")
    require(symbols[:4] == b"BSJB" and source_link.encode("utf-8") in symbols,
            "Bridge PDB is not portable or lacks the checked SourceLink map.")
    expected_dependencies = {
        CORE: "[2.2.0]",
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
                allowed.add("LICENSE")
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
                        license_node.text == "MIT", "Bridge own-code license differs.")
                require(archive.read("LICENSE") == (ROOT / "LICENSE").read_bytes(),
                        "Bridge MIT license notice differs.")
    raw = path.read_bytes(); symbol_raw = symbols_path.read_bytes()
    return {"id": BRIDGE, "version": version, "file": path.name, "sha256": digest(raw), "sha512": sha512(raw),
            "symbolFile": symbols_path.name, "symbolSha256": digest(symbol_raw), "assemblySha256": digest(assembly),
            "pdbSha256": digest(symbols), "repositoryCommit": commit, "dependencies": expected_dependencies,
            "sourceLinkDocuments": json.loads(source_link)["documents"]}


def verify_consumer_assets(assets: dict, cache: Path, expected: dict[str, tuple[str, str]]) -> None:
    """核对 Verify-CommunicationGalleryPackages.py 的输入约束，检查范围包括 verify consumer assets。 / Check Verify-CommunicationGalleryPackages.py invariants including verify consumer assets.

    Args:
        assets: verify_consumer_assets 调用所用的 assets。 / Assets supplied by the caller.
        cache: verify_consumer_assets 调用所用的 cache。 / Cache supplied by the caller.
        expected: 用于独立比对的预期值。 / Reference value used for comparison.
    """
    folders = list(assets.get("packageFolders", {}))
    require(len(folders) == 1 and Path(folders[0]).resolve() == cache.resolve(),
            "Bridge consumer did not use only the isolated package cache.")
    libraries = assets.get("libraries", {})
    require(not any(value.get("type") == "project" for value in libraries.values()),
            "Bridge consumer contains a ProjectReference.")
    require(set(assets.get("project", {}).get("frameworks", {})) == {PROJECT_TFM},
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


def feed_package_index(*feeds: Path, expected: dict[tuple[str, str], dict] | None = None) -> dict[tuple[str, str], dict]:
    """为 Verify-CommunicationGalleryPackages.py 处理 feed package index，结果仅对应当前输入。 / Handle feed package index for the current Verify-CommunicationGalleryPackages.py inputs.

    Args:
        expected: 用于独立比对的预期值。 / Reference value used for comparison.
        feeds: feed_package_index 调用所用的 feeds。 / Feeds supplied by the caller.

    Returns:
        feed_package_index 针对本次输入的结果。 / Result of feed package index for this input.
    """
    result: dict[tuple[str, str], dict] = {}
    for feed in feeds:
        for path in feed.glob("*.nupkg"):
            raw = path.read_bytes()
            with zipfile.ZipFile(io.BytesIO(raw)) as archive:
                nuspecs = [name for name in archive.namelist() if name.count("/") == 0 and name.endswith(".nuspec")]
                require(len(nuspecs) == 1, "Package must contain one root nuspec: " + path.name)
                info = ET.fromstring(archive.read(nuspecs[0])).find("{*}metadata")
            require(info is not None, "Package metadata is missing: " + path.name)
            identity = node_text(info, "id"); version = node_text(info, "version")
            key = (identity.lower(), version.lower())
            require(key not in result, "Duplicate package identity across Gallery feeds: " + identity + "/" + version)
            if expected is not None:
                reviewed = expected.get(key)
                require(reviewed is not None and path.resolve() == Path(reviewed["path"]).resolve() and
                        digest(raw) == reviewed["sha256"] and sha512(raw) == reviewed["sha512"],
                        "Package feed bytes differ from retained verified receipts: " + identity + "/" + version)
            result[key] = {"id": identity, "version": version, "path": path, "sha256": digest(raw), "sha512": sha512(raw)}
    if expected is not None:
        require(set(result) == set(expected), "Package feed identities differ from retained verified receipts.")
    return result


def verify_assets_against_feeds(assets: dict, cache: Path, packages: dict[tuple[str, str], dict], label: str) -> dict:
    """核对 Verify-CommunicationGalleryPackages.py 的输入约束，检查范围包括 sha256, sha512, path。 / Check Verify-CommunicationGalleryPackages.py invariants including sha256, sha512, path.

    Args:
        assets: verify_assets_against_feeds 调用所用的 assets。 / Assets supplied by the caller.
        cache: verify_assets_against_feeds 调用所用的 cache。 / Cache supplied by the caller.
        packages: verify_assets_against_feeds 调用所用的 packages。 / Packages supplied by the caller.
        label: 失败或诊断时使用的说明。 / Context for diagnostics or failure reporting.

    Returns:
        verify_assets_against_feeds 针对本次输入的结果。 / Result of verify assets against feeds for this input.
    """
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
        metadata_path = directory / ".nupkg.metadata"
        metadata = load_json(metadata_path) if metadata_path.is_file() else {}
        require(raw and digest(raw) == package["sha256"] and sha512(raw) == package["sha512"] and
                (directory / (filename + ".sha512")).read_text(encoding="utf-8-sig").strip() == package["sha512"] and
                metadata.get("version") == 2 and
                value.get("sha512", "").removeprefix("sha512-") == metadata.get("contentHash") and
                Path(str(metadata.get("source", ""))).resolve() == package["path"].parent.resolve(),
                label + " cached package bytes or NuGet content provenance differ from the reviewed feed: " + key)
        verified[identity] = {"version": version, "sha256": package["sha256"], "feedFile": package["path"].name}
    return verified


def verify_gallery_assets(assets: dict, cache: Path, packages: dict[tuple[str, str], dict], preview_version: str,
                          label: str = "Gallery") -> dict:
    """核对 Verify-CommunicationGalleryPackages.py 的输入约束，检查范围包括 verify gallery assets。 / Check Verify-CommunicationGalleryPackages.py invariants including verify gallery assets.

    Args:
        assets: verify_gallery_assets 调用所用的 assets。 / Assets supplied by the caller.
        cache: verify_gallery_assets 调用所用的 cache。 / Cache supplied by the caller.
        packages: verify_gallery_assets 调用所用的 packages。 / Packages supplied by the caller.
        preview_version: verify_gallery_assets 调用所用的 preview_version。 / Preview version supplied by the caller.
        label: 失败或诊断时使用的说明。 / Context for diagnostics or failure reporting.

    Returns:
        verify_gallery_assets 针对本次输入的结果。 / Result of verify gallery assets for this input.
    """
    verified = verify_assets_against_feeds(assets, cache, packages, label + " package publish")
    own = {identity: item for identity, item in verified.items() if identity.lower().startswith("winui.dfui.")}
    required = {CORE: CORE_VERSION, BRIDGE: preview_version,
                "WinUI.DFUI.Communication": preview_version,
                "WinUI.DFUI.Communication.Abstractions": preview_version,
                "WinUI.DFUI.Communication.Simulator": preview_version}
    require(all(own.get(identity, {}).get("version") == version for identity, version in required.items()),
            label + " did not resolve the required exact communication/Core package graph.")
    return own


def demo_acceptance_inputs(root: Path) -> list[Path]:
    """列出实窗验收构建从项目目录外链接的全部观察器。 / Resolve the linked observers compiled into the acceptance build.

    Args:
        root: 当前提交的工作树根目录。 / Root of the checked-out revision.

    Returns:
        经项目声明、条件和文件名核对的源码路径。 / Source paths checked against the project, conditions and file names.

    Raises:
        ValueError: 观察器有遗漏、重复或路径不符。 / An observer is missing, duplicated or linked from another path.
    """
    project = root / "src" / "WinUI.DFUI.Demo" / "WinUI.DFUI.Demo.csproj"
    source = root / "tests" / "WinUI.DFUI.DemoAcceptance"
    expected = {"CachedThemeObserver.cs", "SettingsRegressionObserver.cs",
                "CommunicationHeartbeatObserver.cs", "CommunicationPageLifetimeObserver.cs", "CommunicationUiLoadObserver.cs"}
    acceptance = "'$(DfuiDemoAcceptance)' == 'true'"
    communication = "'$(DfuiDemoCommunication)' == 'true'"
    paths = []
    tree = ET.parse(project)
    links = tree.findall(".//Compile[@Link]")
    declared = tree.findall(f'.//ItemGroup[@Condition="{acceptance}"]/Compile[@Link]')
    require(len(links) == len(expected) and links == declared and {link.get("Link") for link in links} == expected,
            "Demo acceptance observer links are missing, duplicated or outside the acceptance build.")
    for link in links:
        name = link.attrib["Link"]
        path = source / name
        # [AI-Note] 核对实际编译路径。仅核对 Link 会漏掉同名替换文件。
        # [AI-Note] A matching Link alone does not identify the file passed to the compiler.
        require(link.get("Include", "").replace("\\", "/") == "../../tests/WinUI.DFUI.DemoAcceptance/" + name and
                link.get("Condition") == (communication if name.startswith("Communication") else None) and
                path.is_file() and path.resolve() == root.resolve() / path.relative_to(root),
                "Demo acceptance observer path or condition differs: " + name)
        paths.append(path)
    return sorted(paths)


def verify_demo_opt_in_source() -> dict:
    """核对 Verify-CommunicationGalleryPackages.py 的输入约束，检查范围包括 verify demo opt in source。 / Check Verify-CommunicationGalleryPackages.py invariants including verify demo opt in source.

    Returns:
        verify_demo_opt_in_source 针对本次输入的结果。 / Result of verify demo opt in source for this input.
    """
    project_path = ROOT / "src" / "WinUI.DFUI.Demo" / "WinUI.DFUI.Demo.csproj"
    project = ET.parse(project_path)
    define = project.find(".//PropertyGroup[@Condition=\"'$(DfuiDemoCommunication)' == 'true'\"]/DefineConstants")
    require(define is not None and "DFUI_DEMO_COMMUNICATION" in (define.text or ""),
            "Demo communication compile symbol is not explicitly opt-in.")
    package_references = {node.get("Include"): (node.get("VersionOverride"), node.get("Condition"))
                          for node in project.findall(".//PackageReference")
                          if (node.get("Include") or "").startswith("WinUI.DFUI.Communication")}
    required = {"WinUI.DFUI.Communication.Abstractions", "WinUI.DFUI.Communication",
                "WinUI.DFUI.Communication.Simulator", BRIDGE}
    require(set(package_references) == required and all(version == "[$(DfuiCommunicationPreviewVersion)]" and
            condition is not None and "DfuiDemoCommunication" in condition and "DfuiFromPackage" in condition
            for version, condition in package_references.values()),
            "Demo communication package references are not exact, package-only, explicit opt-ins.")

    service_path = ROOT / "src" / "WinUI.DFUI.Demo" / "Communication" / "DemoCommunicationConnectionService.cs"
    page_path = ROOT / "src" / "WinUI.DFUI.Demo" / "Pages" / "CommunicationPage.xaml.cs"
    xaml_path = page_path.with_suffix("")
    service = service_path.read_text(encoding="utf-8-sig")
    page = page_path.read_text(encoding="utf-8-sig")
    xaml = xaml_path.read_text(encoding="utf-8-sig")
    require(re.search(r"public\s+DemoCommunicationConnectionService\s*\(\s*ILogger<DemoCommunicationConnectionService>\s+logger\s*\)\s*=>\s*_logger\s*=\s*logger\s*;", service) is not None,
            "Demo communication service constructor must remain cold.")
    require("allowWrites: false" in service and "options.EnableWrites = false" in service and
            "allowWrites: true" not in service and "options.EnableWrites = true" not in service and
            "CommunicationWrite" not in service,
            "Demo managed-memory profile must remain read-only.")
    require(service.count("internal async Task ConnectAsync") == 1 and "await StartCoreAsync(cancellationToken)" in service,
            "Demo connection must remain an explicit operation.")
    loaded = re.search(r"private\s+void\s+OnLoaded\s*\([^)]*\)\s*\{(?P<body>.*?)\n\s*\}", page, re.DOTALL)
    require(loaded is not None and "ConnectAsync" not in loaded.group("body") and
            page.count("_connection.ConnectAsync") == 1,
            "Demo page must not connect during construction or load.")
    audit_rejection = re.search(r"if\s*\(!RecordAudit\(action, detail\)\)\s*\{(?P<body>.*?)\n\s*\}",
                                page, re.DOTALL)
    require(audit_rejection is not None and
            'OperationStatus.Text = DemoText.Get("CommunicationAuditUnavailable")' in audit_rejection.group("body") and
            "return;" in audit_rejection.group("body"),
            "Demo connection admission must fail closed when mandatory audit is unavailable.")
    for language, wording in (("zh-CN", "未获准执行"), ("en-US", "not authorized")):
        catalog = ET.parse(ROOT / "src" / "WinUI.DFUI.Demo" / "Strings" / language / "Resources.resw")
        message = catalog.findtext(".//data[@name='CommunicationAuditUnavailable']/value") or ""
        require(wording in message, "Demo audit rejection message is missing for " + language + ".")
    for automation_id in ("DemoCommunicationConnect", "DemoCommunicationDisconnect", "DemoCommunicationReconnect",
                          "DemoCommunicationBoundaryNotice", "DemoCommunicationPageLifetimeNotice"):
        require(automation_id in xaml, "Demo communication page lost an explicit control or boundary notice: " + automation_id)
    return {"autoConnect": False, "writesEnabled": False, "mandatoryAuditAdmission": True,
            "managedMemoryOnly": True, "fieldAccepted": False}


def isolated_directory(path: Path) -> None:
    """为 Verify-CommunicationGalleryPackages.py 处理 isolated directory，结果仅对应当前输入。 / Handle isolated directory for the current Verify-CommunicationGalleryPackages.py inputs.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
    """
    path.mkdir(parents=True, exist_ok=False)
    for name in ("Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props"):
        (path / name).write_text("<Project />\n", encoding="utf-8")


def write_xml(path: Path, root: ET.Element) -> None:
    """写入 Verify-CommunicationGalleryPackages.py 的输出，调用方负责选择目标路径。 / Persist the Verify-CommunicationGalleryPackages.py result at the caller-selected destination.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        root: 本次处理的路径或来源标识。 / Path or source identity for this operation.
    """
    ET.indent(root)
    ET.ElementTree(root).write(path, encoding="utf-8", xml_declaration=True)


def create_bridge_consumer_project(path: Path, version: str, runtime_identifier: str) -> None:
    """为 Verify-CommunicationGalleryPackages.py 处理 create bridge consumer project，结果仅对应当前输入。 / Handle create bridge consumer project for the current Verify-CommunicationGalleryPackages.py inputs.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        version: create_bridge_consumer_project 调用所用的 version。 / Version supplied by the caller.
        runtime_identifier: create_bridge_consumer_project 调用所用的 runtime_identifier。 / Runtime identifier supplied by the caller.
    """
    project = ET.Element("Project", Sdk="Microsoft.NET.Sdk")
    props = ET.SubElement(project, "PropertyGroup")
    for name, value in (("TargetFramework", PROJECT_TFM), ("EnableWindowsTargeting", "true"),
                        ("WindowsSdkPackageVersion", WINDOWS_SDK_PACKAGE_VERSION), ("OutputType", "Exe"),
                        ("RuntimeIdentifier", runtime_identifier), ("ManagePackageVersionsCentrally", "false"),
                        ("TreatWarningsAsErrors", "true"), ("ImplicitUsings", "enable"),
                        ("Nullable", "enable")):
        ET.SubElement(props, name).text = value
    refs = ET.SubElement(project, "ItemGroup")
    ET.SubElement(refs, "PackageReference", Include=BRIDGE, Version="[" + version + "]")
    ET.SubElement(refs, "PackageReference", Include="Microsoft.Extensions.Hosting", Version="10.0.15")
    write_xml(path, project)


def run(args: list[str], log: Path, *, cwd: Path = ROOT, env: dict | None = None) -> str:
    """执行指定子进程，依据进程退出状态判定是否可使用输出。 / Run a child process and use its exit status to interpret the output.

    Args:
        args: run 调用所用的 args。 / Args supplied by the caller.
        log: run 调用所用的 log。 / Log supplied by the caller.
        cwd: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        env: run 调用所用的 env。 / Env supplied by the caller.

    Returns:
        run 针对本次输入的结果。 / Result of run for this input.

    Raises:
        ValueError: 输入或执行状态违反本步骤的约束。 / An input or runtime condition prevents this step from completing.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        运行外部进程。 / Starts an external process.
    """
    log.parent.mkdir(parents=True, exist_ok=True)
    with log.open("w", encoding="utf-8") as stream:
        result = subprocess.run(args, cwd=cwd, env=env, stdout=stream, stderr=subprocess.STDOUT, timeout=300, check=False)
    output = log.read_text(encoding="utf-8-sig")
    if result.returncode != 0:
        tail = output[-8000:].strip()
        raise ValueError("Command failed; inspect " + str(log) + ("\n" + tail if tail else ""))
    return output


def verify_committed_inputs(paths: list[Path], commit: str) -> None:
    """核对 Verify-CommunicationGalleryPackages.py 的输入约束，检查范围包括 verify committed inputs。 / Check Verify-CommunicationGalleryPackages.py invariants including verify committed inputs.

    Args:
        paths: verify_committed_inputs 调用所用的 paths。 / Paths supplied by the caller.
        commit: verify_committed_inputs 调用所用的 commit。 / Commit supplied by the caller.

    Side effects:
        运行外部进程。 / Starts an external process.
    """
    for path in paths:
        relative = str(path.relative_to(ROOT)).replace("\\", "/")
        require(path.read_bytes() == subprocess.check_output(["git", "show", commit + ":" + relative], cwd=ROOT),
                "Bridge input differs from committed bytes: " + relative)


def committed_bridge_source_checksums(commit: str) -> dict[str, str]:
    """为 Verify-CommunicationGalleryPackages.py 处理 committed bridge source checksums，结果仅对应当前输入。 / Handle committed bridge source checksums for the current Verify-CommunicationGalleryPackages.py inputs.

    Args:
        commit: committed_bridge_source_checksums 调用所用的 commit。 / Commit supplied by the caller.

    Returns:
        committed_bridge_source_checksums 针对本次输入的结果。 / Result of committed bridge source checksums for this input.

    Side effects:
        运行外部进程。 / Starts an external process.
    """
    prefix = "src/" + BRIDGE + "/"
    raw = subprocess.check_output(
        ["git", "ls-tree", "-r", "--name-only", "-z", commit, "--", prefix], cwd=ROOT)
    paths = sorted(entry.decode("utf-8") for entry in raw.split(b"\0") if entry and entry.endswith(b".cs"))
    require(paths and all(path.startswith(prefix) and "/obj/" not in path and "/bin/" not in path for path in paths),
            "Committed bridge source enumeration was empty or escaped the source tree.")
    return {"/_/" + path: digest(subprocess.check_output(["git", "show", commit + ":" + path], cwd=ROOT))
            for path in paths}


def provision_external_feed(manifest_path: Path, feed: Path) -> dict:
    """为 Verify-CommunicationGalleryPackages.py 处理 provision external feed，结果仅对应当前输入。 / Handle provision external feed for the current Verify-CommunicationGalleryPackages.py inputs.

    Args:
        manifest_path: provision_external_feed 调用所用的 manifest_path。 / Manifest path supplied by the caller.
        feed: provision_external_feed 调用所用的 feed。 / Feed supplied by the caller.

    Returns:
        provision_external_feed 针对本次输入的结果。 / Result of provision external feed for this input.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
    """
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
                         "sha512": sha512(raw), "size": expected_size, "file": filename, "acquisition": acquisition})
    require(len(list(feed.glob("*.nupkg"))) == len(packages), "External offline feed package count differs.")
    return {"manifestSha256": digest(manifest_path.read_bytes()), "packageCount": len(evidence),
            "totalBytes": sum(item["size"] for item in evidence), "packages": evidence}


def create_config(path: Path, bridge_feed: Path, communication_feed: Path, stable_feed: Path, external_feed: Path) -> None:
    """为 Verify-CommunicationGalleryPackages.py 处理 create config，结果仅对应当前输入。 / Handle create config for the current Verify-CommunicationGalleryPackages.py inputs.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        bridge_feed: create_config 调用所用的 bridge_feed。 / Bridge feed supplied by the caller.
        communication_feed: create_config 调用所用的 communication_feed。 / Communication feed supplied by the caller.
        stable_feed: create_config 调用所用的 stable_feed。 / Stable feed supplied by the caller.
        external_feed: create_config 调用所用的 external_feed。 / External feed supplied by the caller.
    """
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


def verify_published_libraries(folder: Path, cache: Path, packages: dict) -> dict:
    """逐项比对发布目录与已核验的 DFUI 包。 / Match published DFUI libraries to reviewed NuGet archives.

    Args:
        folder: 应用发布目录。 / Application publish directory.
        cache: 该应用独立还原使用的缓存。 / Isolated restore cache for this application.
        packages: 已核对来源的 DFUI 包清单。 / DFUI packages with verified provenance.
    Returns:
        实际发布的程序集摘要。 / SHA-256 per published library.
    Raises:
        ValueError: 包发生变化、程序集不唯一或发布字节不符。 / Changed archive, ambiguous DLL or mismatched output.
    """
    hashes = {}
    for identity, package in packages.items():
        # 字体包仅提供资源。 / The font package supplies resources only.
        if identity == "WinUI.DFUI.Fonts.NotoSansSC":
            continue
        key, version = identity.lower(), package["version"].lower()
        archive = cache / key / version / f"{key}.{version}.nupkg"
        raw = archive.read_bytes()
        require(digest(raw) == package["sha256"], "Changed package after restore: " + identity)
        name = identity + ".dll"
        with zipfile.ZipFile(io.BytesIO(raw)) as source:
            matches = [entry for entry in source.infolist()
                       if re.fullmatch(r"lib/[^/]+/" + re.escape(name), entry.filename)]
            require(len(matches) == 1, "Expected one runtime assembly: " + identity)
            expected = digest(source.read(matches[0]))
        target = folder / name
        require(target.is_file() and not target.is_symlink() and digest(target.read_bytes()) == expected,
                "Published DLL differs from package: " + name)
        hashes[name] = expected
    return hashes


def verify_desktop_publish(folder: Path, app: str, rid: str) -> dict:
    """核对 WinUI 启动程序、目标架构和应用资源。 / Check the WinUI launcher, architecture and resources.

    Args:
        folder: 本次发布目录。 / Fresh publish directory.
        app: 不含扩展名的应用程序集名。 / Application assembly name without an extension.
        rid: 发布目标。 / Target runtime identifier.
    Returns:
        启动所需文件的 SHA-256。 / SHA-256 of each required startup file.
    Raises:
        ValueError: 文件缺失、宿主与应用或目标平台不符。 / Missing file or mismatched app or platform.
    """
    machines = {"win-x64": 0x8664, "win-arm64": 0xAA64}
    require(rid in machines, "Unsupported desktop runtime: " + rid)
    hashes = {}
    for suffix in (".exe", ".dll", ".pri", ".deps.json", ".runtimeconfig.json"):
        path = folder / (app + suffix)
        require(path.is_file() and not path.is_symlink() and path.stat().st_size > 0,
                "Missing or invalid desktop file: " + path.name)
        data = path.read_bytes()
        hashes[path.name] = digest(data)
        if suffix != ".exe":
            continue
        # [AI-Note] 单独运行 DLL 会改变 WinUI 资源定位。检查 PE 头和宿主绑定，实际启动另行验收。
        # [AI-Note] DLL launch changes WinUI resource resolution. Check PE headers and binding separately from launch tests.
        pe = int.from_bytes(data[60:64], "little")
        require(data.startswith(b"MZ") and 64 <= pe <= len(data) - 94 and data[pe:pe + 4] == b"PE\0\0",
                "Invalid PE header: " + path.name)
        require(int.from_bytes(data[pe + 4:pe + 6], "little") == machines[rid] and
                data[pe + 24:pe + 26] == b"\x0b\x02" and data[pe + 92:pe + 94] == b"\x02\x00",
                "Expected a Windows GUI launcher for " + rid)
        require((app + ".dll\0").encode("utf-8") in data, "Launcher missing application DLL name: " + app)
    return hashes


def generated_bridge_documents(build: Path) -> dict:
    """按本次构建路径固定三个 SDK 生成文件。 / Pin the three SDK documents to this build.

    Args:
        build: 验证目录下的 build 子目录。 / Build directory under the verification output.
    Returns:
        两种 SDK 路径映射和各生成文件的 SHA-256。 / SDK path mappings and SHA-256 per generated input.
    Raises:
        ValueError: 路径不属于本次构建或缺失文件。 / Invalid build location or missing input.
    """
    artifacts = ROOT / "artifacts"
    require(build.parent.parent == artifacts and build.name == "build", "Unexpected bridge build location")
    directory = build / "obj" / BRIDGE / "release"
    require(directory.resolve() == directory, "Redirected bridge intermediate directory")
    names = (BRIDGE + ".GlobalUsings.g.cs", BRIDGE + ".AssemblyInfo.cs",
             ".NETCoreApp,Version=v10.0.AssemblyAttributes.cs")
    checksums = {}
    for name in names:
        path = directory / name
        require(path.is_file() and not path.is_symlink(), "Missing or linked generated document: " + name)
        checksums[name] = digest(path.read_bytes())
    # [AI-Note] SDK 可能映射仓库根或构建根，单个 PDB 内不允许两种路径混用。
    # [AI-Note] SDKs map either the repository or build root. Require a single mapping per PDB.
    return {"GeneratedRoots": ["/_/" + directory.relative_to(ROOT).as_posix() + "/",
                               "/_1/" + directory.relative_to(build).as_posix() + "/"],
            "GeneratedChecksums": checksums}


PDB_PROBE = r'''using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Text.Json;
var input = JsonSerializer.Deserialize<Input>(await File.ReadAllTextAsync(args[0]))!;
using var file = File.OpenRead(input.PdbPath);
using var provider = MetadataReaderProvider.FromPortablePdbStream(file);
var reader = provider.GetMetadataReader(); var seen = new HashSet<string>(StringComparer.Ordinal); var tracked = 0; string? failure = null;
string? generatedRoot = null;
var generated = new HashSet<string>(StringComparer.Ordinal);
foreach (var handle in reader.Documents) {
  var document = reader.GetDocument(handle); var name = reader.GetString(document.Name);
  if (!seen.Add(name)) { failure = "DuplicateDocument"; break; }
  if (input.SourceChecksums.TryGetValue(name, out var expected)) {
    var actual = Convert.ToHexString(reader.GetBlobBytes(document.Hash)).ToLowerInvariant();
    if (reader.GetGuid(document.HashAlgorithm) != new Guid("8829d00f-11b8-4213-878b-770e8597ac16") || actual != expected) { failure = "CommittedSourceChecksumMismatch"; break; }
    tracked++;
  } else {
    var fileName = name.Split('/').Last();
    // 同一文件不能从不同目录重复出现。 / Reject duplicate names across mapped roots.
    var root = name[..^fileName.Length];
    if (!input.GeneratedRoots.Contains(root, StringComparer.Ordinal) ||
        (generatedRoot is not null && root != generatedRoot) ||
        !input.GeneratedChecksums.TryGetValue(fileName, out var checksum) || !generated.Add(fileName))
    { failure = "UnexpectedDocument"; break; }
    generatedRoot = root;
    if (reader.GetGuid(document.HashAlgorithm) != new Guid("8829d00f-11b8-4213-878b-770e8597ac16") ||
        Convert.ToHexStringLower(reader.GetBlobBytes(document.Hash)) != checksum)
    { failure = "GeneratedChecksumMismatch"; break; }
  }
}
if (generated.Count != 3) failure ??= "IncompleteGeneratedDocuments";
if (tracked == 0 || tracked != input.SourceChecksums.Count) failure ??= "IncompleteTrackedDocuments";
await File.WriteAllTextAsync(args[1], JsonSerializer.Serialize(new { Result = failure is null ? "PASS" : "FAIL", TrackedDocuments = tracked, GeneratedDocuments = generated.Count, GeneratedRoot = generatedRoot, Failure = failure }, new JsonSerializerOptions { WriteIndented = true }));
if (failure is not null) Environment.ExitCode = 1;
internal sealed record Input(string PdbPath, Dictionary<string,string> SourceChecksums,
    string[] GeneratedRoots, Dictionary<string,string> GeneratedChecksums);
'''


def is_reparse_point(path: Path) -> bool:
    """为 Verify-CommunicationGalleryPackages.py 处理 is reparse point，结果仅对应当前输入。 / Handle is reparse point for the current Verify-CommunicationGalleryPackages.py inputs.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.

    Returns:
        is_reparse_point 针对本次输入的结果。 / Result of is reparse point for this input.
    """
    if path.is_symlink() or hasattr(path, "is_junction") and path.is_junction():
        return True
    if os.name == "nt" and path.exists():
        return bool(path.stat(follow_symlinks=False).st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT)
    return False


def validate_output_path(raw: Path, artifacts_root: Path | None = None) -> Path:
    """核对 Verify-CommunicationGalleryPackages.py 的输入约束，检查范围包括 validate output path。 / Check Verify-CommunicationGalleryPackages.py invariants including validate output path.

    Args:
        raw: validate_output_path 调用所用的 raw。 / Raw supplied by the caller.
        artifacts_root: validate_output_path 调用所用的 artifacts_root。 / Artifacts root supplied by the caller.

    Returns:
        validate_output_path 针对本次输入的结果。 / Result of validate output path for this input.
    """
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
    """执行指定子进程，依据进程退出状态判定是否可使用输出。 / Run a child process and use its exit status to interpret the output.

    Args:
        output: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        communication_evidence: execute 调用所用的 communication_evidence。 / Communication evidence supplied by the caller.
        stable_feed: execute 调用所用的 stable_feed。 / Stable feed supplied by the caller.
        platform: 用于区分不同运行环境的标识。 / Target identity separating runtime environments.

    Returns:
        execute 针对本次输入的结果。 / Result of execute for this input.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        运行外部进程。 / Starts an external process.
    """
    output = validate_output_path(output)
    communication_evidence = communication_evidence.resolve()
    stable_feed = stable_feed.resolve()
    commit = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True, encoding="utf-8").strip()
    require(not subprocess.check_output(["git", "status", "--porcelain"], cwd=ROOT),
            "Bridge preview evidence requires a clean committed worktree.")
    version, portable, communication_report_sha256 = verify_portable_evidence(communication_evidence.resolve(), commit)
    core, stable_evidence = verify_stable_feed(stable_feed.resolve(), commit)
    project = ROOT / "src" / BRIDGE / (BRIDGE + ".csproj")
    project_xml = ET.parse(project)
    require(project_xml.findtext(".//IsPackable") == "false", "Bridge must remain non-packable by default.")
    root_props = ET.parse(ROOT / "Directory.Build.props")
    require(root_props.findtext(".//WindowsSdkPackageVersion") == WINDOWS_SDK_PACKAGE_VERSION,
            "Communication package consumers must retain the reviewed Windows SDK reference package version.")
    inputs = [ROOT / name for name in (".gitattributes", "global.json", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props",
              "tools/CommunicationApi.targets", "tools/CommunicationBridgePreview.props", "tools/LibraryAnalyzers.globalconfig",
              "tools/Verify-CommunicationGalleryPackages.py", "tools/tests/test_communication_gallery_packages.py",
              "tools/communication-gallery-external-packages.json",
              "LICENSE", "assets/PackageIcon.png")]
    inputs.extend(path for path in (ROOT / "src" / BRIDGE).rglob("*") if path.is_file() and
                  path.suffix in (".cs", ".csproj", ".txt") and not {"bin", "obj"}.intersection(path.parts))
    for application in ("WinUI.DFUI.Gallery", "WinUI.DFUI.Demo"):
        inputs.extend(path for path in (ROOT / "src" / application).rglob("*") if path.is_file() and
                      not {"bin", "obj"}.intersection(path.parts))
    inputs.extend(demo_acceptance_inputs(ROOT))
    verify_committed_inputs(inputs, commit)
    demo_safety = verify_demo_opt_in_source()
    source_inputs = [{"path": str(path.relative_to(ROOT)).replace("\\", "/"), "sha256": digest(path.read_bytes())}
                     for path in sorted(inputs)]
    source_fingerprint = digest(b"".join(item["path"].encode("utf-8") + b"\0" + item["sha256"].encode("ascii")
                                        for item in source_inputs))

    output.mkdir(parents=True)
    feed = output / "feed"; feed.mkdir(); build = output / "build"; cache = output / "cache"; logs = output / "logs"
    communication_feed = output / "communication-feed"; stable_snapshot_feed = output / "stable-feed"
    portable_specifications = []
    for item in portable:
        portable_specifications.extend([
            {"source": communication_evidence / "feed" / item["file"], "file": item["file"],
             "id": item["id"], "version": item["version"], "sha256": item["sha256"], "sha512": item["sha512"]},
            {"source": communication_evidence / "feed" / item["symbolFile"], "file": item["symbolFile"],
             "id": item["id"], "version": item["version"], "sha256": item["symbolSha256"]},
        ])
    communication_snapshot = snapshot_verified_archives(communication_feed, portable_specifications, "Communication preview")
    stable_specifications = [{**item, "source": stable_feed / item["file"]} for item in stable_evidence["packages"]]
    stable_snapshot = snapshot_verified_archives(stable_snapshot_feed, stable_specifications, "Stable release")
    external_feed = output / "external-feed"
    external_evidence = provision_external_feed(ROOT / "tools" / "communication-gallery-external-packages.json", external_feed)
    external_snapshot = [{**item, "path": external_feed / item["file"]} for item in external_evidence["packages"]]
    retained_packages = expected_package_index(communication_snapshot + stable_snapshot + external_snapshot)
    config = output / "NuGet.config"; create_config(config, feed, communication_feed, stable_snapshot_feed, external_feed)
    properties = ["-p:Platform=" + platform, "-p:EnableWindowsTargeting=true", "-p:DfuiCommunicationBridgePreviewPack=true",
                  "-p:DfuiCommunicationBridgePreviewVersion=" + version, "-p:RepositoryCommit=" + commit,
                  "-p:SourceRevisionId=" + commit]
    env = dict(os.environ, NUGET_PACKAGES=str(cache))
    run(["dotnet", "restore", str(project), "--configfile", str(config), "--packages", str(cache),
         "--artifacts-path", str(build), "--force-evaluate", *properties, "-warnaserror"], logs / "bridge-restore.log", env=env)
    reviewed_packages = feed_package_index(communication_feed, stable_snapshot_feed, external_feed,
                                           expected=retained_packages)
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
    bridge_entry = {**package, "path": feed / package["file"], "size": (feed / package["file"]).stat().st_size}
    retained_packages = expected_package_index(communication_snapshot + stable_snapshot + external_snapshot + [bridge_entry])
    reviewed_packages = feed_package_index(feed, communication_feed, stable_snapshot_feed, external_feed,
                                           expected=retained_packages)

    runtime_identifier = "win-arm64" if platform == "ARM64" else "win-x64"
    consumer = output / "consumer"; isolated_directory(consumer)
    create_bridge_consumer_project(consumer / "BridgePackageConsumer.csproj", version, runtime_identifier)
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
var passed = observation.SamplesObserved == 2 && observation.TrendAccepted == 2 && observation.TrendGaps == 1 &&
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
            runtime_report.get("TrendAccepted") == 2 and runtime_report.get("TrendGaps") == 1 and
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
    gallery_properties = ["-p:Platform=" + platform, "-p:DfuiFromPackage=true",
                          "-p:DfuiCommunicationPreviewVersion=" + version, *DESKTOP_RUNTIME_PROPERTIES]
    run(["dotnet", "restore", str(gallery_project), "--configfile", str(config), "--packages", str(cache),
         "--artifacts-path", str(gallery_build), "--runtime", runtime_identifier, "--force-evaluate",
         *gallery_properties, "-warnaserror"], logs / "gallery-restore.log", env=env)
    run(["dotnet", "publish", str(gallery_project), "-c", "Release", "--no-restore", "--self-contained", "false",
         "--artifacts-path", str(gallery_build), "--runtime", runtime_identifier, "-o", str(gallery_publish),
         *gallery_properties, "-warnaserror"], logs / "gallery-publish.log", env=env)
    gallery_assets_paths = list((gallery_build / "obj" / "WinUI.DFUI.Gallery").rglob("project.assets.json"))
    require(len(gallery_assets_paths) == 1, "Expected exactly one fresh Gallery assets file.")
    gallery_packages = verify_gallery_assets(load_json(gallery_assets_paths[0]), cache, reviewed_packages, version)
    gallery_startup = verify_desktop_publish(gallery_publish, "WinUI.DFUI.Gallery", runtime_identifier)
    gallery_libraries = verify_published_libraries(gallery_publish, cache, gallery_packages)
    required_gallery_files = [*gallery_startup, "WinUI.DFUI.Communication.DfuiBridge.dll",
                              "WinUI.DFUI.Communication.dll", "WinUI.DFUI.Communication.Abstractions.dll",
                              "WinUI.DFUI.Communication.Simulator.dll"]
    require(all((gallery_publish / name).is_file() for name in required_gallery_files),
            "Gallery publish is missing a required package assembly.")
    require(not any("hsl" in path.name.lower() for path in gallery_publish.rglob("*") if path.is_file()),
            "Gallery package publish contains a prohibited vendor-named file.")

    demo_project = ROOT / "src" / "WinUI.DFUI.Demo" / "WinUI.DFUI.Demo.csproj"
    demo_cache = output / "demo-cache"; demo_build = output / "demo-build"; demo_publish = output / "demo-publish"
    demo_cache.mkdir()
    demo_env = dict(os.environ, NUGET_PACKAGES=str(demo_cache))
    demo_properties = ["-p:Platform=" + platform, "-p:DfuiFromPackage=true", "-p:DfuiDemoCommunication=true",
                       "-p:DfuiDemoAcceptance=true",
                       "-p:DfuiCommunicationPreviewVersion=" + version, *DESKTOP_RUNTIME_PROPERTIES]
    run(["dotnet", "restore", str(demo_project), "--configfile", str(config), "--packages", str(demo_cache),
         "--artifacts-path", str(demo_build), "--runtime", runtime_identifier, "--force-evaluate",
         *demo_properties, "-warnaserror"], logs / "demo-restore.log", env=demo_env)
    run(["dotnet", "publish", str(demo_project), "-c", "Release", "--no-restore", "--self-contained", "false",
         "--artifacts-path", str(demo_build), "--runtime", runtime_identifier, "-o", str(demo_publish),
         *demo_properties, "-warnaserror"], logs / "demo-publish.log", env=demo_env)
    demo_assets_paths = list((demo_build / "obj" / "WinUI.DFUI.Demo").rglob("project.assets.json"))
    require(len(demo_assets_paths) == 1, "Expected exactly one fresh Demo assets file.")
    demo_packages = verify_gallery_assets(load_json(demo_assets_paths[0]), demo_cache, reviewed_packages, version, "Demo")
    demo_startup = verify_desktop_publish(demo_publish, "WinUI.DFUI.Demo", runtime_identifier)
    demo_libraries = verify_published_libraries(demo_publish, demo_cache, demo_packages)
    required_demo_files = [*demo_startup, "WinUI.DFUI.Communication.DfuiBridge.dll",
                           "WinUI.DFUI.Communication.dll", "WinUI.DFUI.Communication.Abstractions.dll",
                           "WinUI.DFUI.Communication.Simulator.dll"]
    require(all((demo_publish / name).is_file() for name in required_demo_files),
            "Demo publish is missing a required package assembly.")
    require(not any("hsl" in path.name.lower() for path in demo_publish.rglob("*") if path.is_file()),
            "Demo package publish contains a prohibited vendor-named file.")

    probe = output / "pdb-probe"; isolated_directory(probe)
    (probe / "PdbProbe.csproj").write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType><Nullable>enable</Nullable><ImplicitUsings>disable</ImplicitUsings><TreatWarningsAsErrors>true</TreatWarningsAsErrors></PropertyGroup></Project>\n', encoding="utf-8")
    (probe / "Program.cs").write_text(PDB_PROBE, encoding="utf-8")
    sources = committed_bridge_source_checksums(commit)
    manifest = output / "pdb-inputs.json"
    manifest.write_text(json.dumps({"PdbPath": str(symbols_path), "SourceChecksums": sources,
                                    **generated_bridge_documents(build)}), encoding="utf-8")
    run(["dotnet", "run", "--project", str(probe / "PdbProbe.csproj"), "-c", "Release", "--", str(manifest),
         str(output / "pdb-report.json")], logs / "pdb-probe.log", cwd=probe, env=env)
    pdb_report = load_json(output / "pdb-report.json")
    require(pdb_report.get("Result") == "PASS" and pdb_report.get("TrackedDocuments") == len(sources) and
            pdb_report.get("GeneratedDocuments") == 3 and pdb_report.get("Failure") is None,
            "Bridge PDB document checksums do not match committed sources.")

    report = {"result": "PASS", "scope": "optional_dfui_bridge_sdk_preview_not_release_or_field_acceptance",
              "sourceCommit": commit, "platform": platform, "sdkVersion": subprocess.check_output(["dotnet", "--version"], text=True, encoding="utf-8").strip(),
              "defaultBridgePackable": False, "portablePreviewVersion": version,
              "communicationEvidence": {"path": str(communication_evidence.resolve()), "reportSha256": communication_report_sha256,
                                        "packageCount": len(portable),
                                        "snapshotFingerprint": digest(json.dumps([{key: value for key, value in item.items() if key != "path"}
                                                                                  for item in communication_snapshot], sort_keys=True).encode("utf-8"))},
              "stableCore": core, "stableFeedReview": {**stable_evidence,
                    "snapshotFingerprint": digest(json.dumps([{key: value for key, value in item.items() if key != "path"}
                                                               for item in stable_snapshot], sort_keys=True).encode("utf-8"))},
              "externalPackages": external_evidence,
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
                          "startupSha256": gallery_startup, "librarySha256": gallery_libraries,
                          "publishFiles": required_gallery_files},
              "demo": {"mode": "explicit_opt_in_package_only_publish", "runtimeIdentifier": runtime_identifier,
                       **demo_safety, "projectReferenceCount": 0, "ownPackages": demo_packages,
                       "verifiedPackageCount": sum(1 for item in load_json(demo_assets_paths[0]).get("libraries", {}).values() if item.get("type") == "package"),
                       "assetsSha256": digest(demo_assets_paths[0].read_bytes()),
                       "startupSha256": demo_startup, "librarySha256": demo_libraries,
                       "publishFiles": required_demo_files},
              "nugetConfigSha256": digest(config.read_bytes()),
              "productionPackagingUnchanged": True, "stableApiPromoted": False}
    (output / "report.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    return report


def main() -> None:
    """执行 Verify-CommunicationGalleryPackages.py 入口流程，汇总本次运行的输出和失败状态。 / Drive Verify-CommunicationGalleryPackages.py and report the outcome of this invocation.

    Raises:
        SystemExit: 输入或执行状态违反本步骤的约束。 / An input or runtime condition prevents this step from completing.

    Side effects:
        运行外部进程。 / Starts an external process.
    """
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
