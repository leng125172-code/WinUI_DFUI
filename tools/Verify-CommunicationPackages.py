#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Verify-CommunicationPackages.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-08
# 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
#                          2026-12-21 Codex 统一跨平台源码摘要顺序 / Normalize source ordering across platforms
#                          2026-12-26 Codex 计入两项订阅回归，共 464 项 / Require 464 tests including both buffer regressions
#                          2026-12-27 Codex 纳入 23 项按需查询回归 / Require 23 on-demand query regressions
#                          2026-12-27 Codex 纳入五项操作编号去重回归 / Require five operation history regressions
#                          2026-12-27 Codex 纳入八项订阅生命周期回归 / Require eight subscription lifetime regressions
#                          2026-12-27 Codex 新增两项命令历史回归 / Require two command history regressions
#                          2026-12-27 Codex 新增七项轮询时限回归 / Require seven polling deadline regressions
#                          2026-12-27 Codex 新增四项批次点名回归 / Require four batch identity regressions
#                          2026-12-28 Codex 增加七项点值读取检查 / Require seven point value tests
#                          2026-12-28 Codex 增加三项模拟批次存活期回归 / Add three simulator batch lifetime tests
#                          2026-12-28 Codex 纳入四项分页去重回归 / Require four paged history regressions
#                          2026-12-29 Codex 增加两项采样时间回归 / Require two sample timestamp regressions
#                          2026-12-30 Codex 核对三项分发及一项停机回归 / Require three delivery tests and a shutdown test
#                          2027-01-01 Codex 计入两项轮询错峰回归 / Require both phase scheduling regressions
#                          2027-01-01 Codex 核对晚接入及执行前授权 / Check delayed connections and pre-dispatch permission
# 功能说明 / Description : 从本地编译结果生成验证包，供独立消费者还原，不上传包源。
#                          Local validation packages of real, strictly built own assemblies; never a release/push entry.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
# 生成时间 / Generated   : 2026-12-08
# 核心职责 / Core Duty   : 按指定输入核对执行结果，并向调用方报告差异。
#                          Evaluate results against the supplied inputs and report discrepancies.
# 关键约束 / Constraints : 仅对当前输入与运行环境作结论，错误不得被当作成功。
#                          Scope results to the supplied inputs and environment. Propagate failures.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""从本地编译结果生成验证包，供独立消费者还原，不上传包源。 / Local validation packages of real, strictly built own assemblies; never a release/push entry.
"""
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
import subprocess
import sys
import uuid
import xml.etree.ElementTree as ET
import zipfile

ROOT = Path(__file__).resolve().parents[1]
IDS = tuple("WinUI.DFUI." + name for name in (
    "Communication.Abstractions", "Communication", "Communication.Simulator", "Communication.TestKit"))
FORBIDDEN = ("microsoft.ui.xaml", "windowsdesktop", "windowsappsdk", "winforms", "hslcommunication",
             "winui.dfui.core", "winui.dfui.controls", "communitytoolkit.winui")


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


def text(parent: ET.Element, name: str) -> str:
    """为 Verify-CommunicationPackages.py 处理 text，结果仅对应当前输入。 / Handle text for the current Verify-CommunicationPackages.py inputs.

    Args:
        parent: text 调用所用的 parent。 / Parent supplied by the caller.
        name: text 调用所用的 name。 / Name supplied by the caller.

    Returns:
        text 针对本次输入的结果。 / Result of text for this input.
    """
    node = parent.find("{*}" + name)
    require(node is not None and node.text is not None, "Missing NuGet metadata: " + name)
    return node.text  # type: ignore[union-attr,return-value]


def verify_package(path: Path, identity: str, version: str, commit: str, assembly: bytes,
                   dependencies: dict[str, str], symbols: bytes) -> dict:
    """核对 Verify-CommunicationPackages.py 的输入约束，检查范围包括 verify package。 / Check Verify-CommunicationPackages.py invariants including verify package.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        identity: verify_package 调用所用的 identity。 / Identity supplied by the caller.
        version: verify_package 调用所用的 version。 / Version supplied by the caller.
        commit: verify_package 调用所用的 commit。 / Commit supplied by the caller.
        assembly: verify_package 调用所用的 assembly。 / Assembly supplied by the caller.
        dependencies: verify_package 调用所用的 dependencies。 / Dependencies supplied by the caller.
        symbols: verify_package 调用所用的 symbols。 / Symbols supplied by the caller.

    Returns:
        verify_package 针对本次输入的结果。 / Result of verify package for this input.
    """
    raw = path.read_bytes()
    with zipfile.ZipFile(path) as archive:
        names = archive.namelist()
        require(len(names) == len(set(names)), "Duplicate package archive entry.")
        allowed = {identity + ".nuspec", "lib/net10.0/" + identity + ".dll", "lib/net10.0/" + identity + ".pdb",
                   "README.md", "[Content_Types].xml", "_rels/.rels"}
        require(all(n in allowed or re.fullmatch(r"package/services/metadata/core-properties/[A-Za-z0-9]+\.psmdcp", n)
                    for n in names), "Package contains an unexpected file.")
        metadata = ET.fromstring(archive.read(identity + ".nuspec")).find("{*}metadata")
        require(metadata is not None, "Missing package metadata.")
        require(text(metadata, "id") == identity and text(metadata, "version") == version, "Wrong package identity/version.")
        license_node = metadata.find("{*}license")
        require(license_node is not None and license_node.get("type") == "expression" and license_node.text == "MIT", "Wrong own-code license.")
        repository = metadata.find("{*}repository")
        require(repository is not None and repository.get("commit") == commit and repository.get("type") == "git", "Wrong repository commit.")
        groups = metadata.findall("{*}dependencies/{*}group")
        require(len(groups) == 1 and groups[0].get("targetFramework") == "net10.0", "Wrong dependency target framework.")
        dependency_nodes = metadata.findall("{*}dependencies/{*}group/{*}dependency")
        actual_dependencies = {d.get("id"): d.get("version") for d in dependency_nodes}
        require(len(actual_dependencies) == len(dependency_nodes), "Duplicate package dependency.")
        require(actual_dependencies == dependencies, "Wrong package dependency set/ranges.")
        require(archive.read("lib/net10.0/" + identity + ".dll") == assembly, "Package DLL differs from strict build.")
        pdb = archive.read("lib/net10.0/" + identity + ".pdb")
        require(pdb[:4] == b"BSJB", "Expected a portable PDB.")
        require(pdb == symbols, "Package PDB differs from strict build.")
        require(b"LOCAL VALIDATION ONLY" in archive.read("README.md"), "Validation-only notice missing.")
    return {"id": identity, "version": version, "file": path.name, "sha256": digest(raw), "sha512": sha512(raw),
            "assemblySha256": digest(assembly), "pdbSha256": digest(symbols), "repositoryCommit": commit, "dependencies": dependencies}


def verify_assets(assets: dict, packages: list[dict], cache: Path) -> None:
    """核对 Verify-CommunicationPackages.py 的输入约束，检查范围包括 project, frameworks, id, version。 / Check Verify-CommunicationPackages.py invariants including project, frameworks, id, version.

    Args:
        assets: verify_assets 调用所用的 assets。 / Assets supplied by the caller.
        packages: verify_assets 调用所用的 packages。 / Packages supplied by the caller.
        cache: verify_assets 调用所用的 cache。 / Cache supplied by the caller.
    """
    folders = list(assets.get("packageFolders", {}))
    require(len(folders) == 1 and Path(folders[0]).resolve() == cache.resolve(), "Consumer did not use only the isolated cache.")
    libraries = assets.get("libraries", {})
    require(not any(v.get("type") == "project" for v in libraries.values()), "Consumer contains a ProjectReference.")
    require(not any(b in key.lower() for key in libraries for b in FORBIDDEN), "Consumer contains UI/vendor dependencies.")
    require(not any(key.lower().startswith("microsoft.codeanalysis.publicapianalyzers/") for key in libraries),
            "Consumer inherited a private API analyzer dependency.")
    require(set(assets["project"]["frameworks"]) == {"net10.0"}, "Consumer inherited a Windows framework.")
    require(all(set(f.get("frameworkReferences", {})) <= {"Microsoft.NETCore.App"}
                for f in assets["project"]["frameworks"].values()), "Consumer contains a desktop framework reference.")
    require(not any(".App.Runtime." in dependency.get("name", "")
                    for framework in assets["project"]["frameworks"].values()
                    for dependency in framework.get("downloadDependencies", [])), "Portable consumer unexpectedly requested platform runtime packs.")
    require({key.split("/")[0] for key in libraries if key.lower().startswith("winui.dfui.")} == {p["id"] for p in packages}, "Unexpected own-code package dependency.")
    for package in packages:
        key = package["id"] + "/" + package["version"]
        library = libraries.get(key, {})
        require(library.get("type") == "package", "Own library was not resolved as a real package: " + key)
        require(library.get("sha512", "").removeprefix("sha512-") == package["sha512"], "Assets content hash mismatch: " + key)
        directory = cache / package["id"].lower() / package["version"].lower()
        filename = package["id"].lower() + "." + package["version"].lower() + ".nupkg"
        require((directory / (filename + ".sha512")).read_text(encoding="utf-8-sig").strip() == package["sha512"], "Cache sidecar hash mismatch.")
        require(sha512((directory / filename).read_bytes()) == package["sha512"], "Cached archive differs from local feed.")


def verify_sdk_package(path: Path, symbols_path: Path, identity: str, version: str, commit: str,
                       assembly: bytes, symbols: bytes, dependencies: dict[str, str], source_link: str) -> dict:
    """核对 Verify-CommunicationPackages.py 的输入约束，检查范围包括 verify sdk package。 / Check Verify-CommunicationPackages.py invariants including verify sdk package.

    Check actual SDK nupkg/snupkg bytes, without rewriting their manifests.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        symbols_path: verify_sdk_package 调用所用的 symbols_path。 / Symbols path supplied by the caller.
        identity: verify_sdk_package 调用所用的 identity。 / Identity supplied by the caller.
        version: verify_sdk_package 调用所用的 version。 / Version supplied by the caller.
        commit: verify_sdk_package 调用所用的 commit。 / Commit supplied by the caller.
        assembly: verify_sdk_package 调用所用的 assembly。 / Assembly supplied by the caller.
        symbols: verify_sdk_package 调用所用的 symbols。 / Symbols supplied by the caller.
        dependencies: verify_sdk_package 调用所用的 dependencies。 / Dependencies supplied by the caller.
        source_link: verify_sdk_package 调用所用的 source_link。 / Source link supplied by the caller.

    Returns:
        verify_sdk_package 针对本次输入的结果。 / Result of verify sdk package for this input.
    """
    require(re.fullmatch(r"0\.0\.0-sdkpreview\.g[0-9a-f]{12}\.n[0-9a-f]{8}", version) is not None,
            "SDK preview version is not isolated from stable packages.")
    expected_link = {"/_/*": "https://raw.githubusercontent.com/leng125172-code/WinUI_DFUI/" + commit + "/*"}
    require(json.loads(source_link) == {"documents": expected_link}, "SourceLink does not map exclusively to the public source commit.")
    require(version.startswith("0.0.0-sdkpreview.g" + commit[:12] + ".n"), "SDK version source prefix differs.")
    require(symbols[:4] == b"BSJB" and source_link.encode("utf-8") in symbols, "PDB does not contain the checked SourceLink payload.")
    raw = path.read_bytes(); symbol_raw = symbols_path.read_bytes()
    for archive_path, is_symbols in ((path, False), (symbols_path, True)):
        with zipfile.ZipFile(archive_path) as archive:
            names = archive.namelist()
            allowed = {identity + ".nuspec", "[Content_Types].xml", "_rels/.rels",
                       "lib/net10.0/" + identity + (".pdb" if is_symbols else ".dll")}
            if not is_symbols: allowed.update(("README.md", "LICENSE", "icon.png"))
            require(len(names) == len(set(names)) and all(n in allowed or re.fullmatch(
                r"package/services/metadata/core-properties/[A-Za-z0-9]+\.psmdcp", n) for n in names), "SDK package contains unexpected files or source.")
            metadata = ET.fromstring(archive.read(identity + ".nuspec")).find("{*}metadata")
            require(metadata is not None and text(metadata, "id") == identity and text(metadata, "version") == version,
                    "SDK package identity/version differs.")
            repository = metadata.find("{*}repository")
            require(repository is not None and repository.get("commit") == commit and repository.get("type") == "git" and
                    repository.get("url", "").removesuffix(".git") == "https://github.com/leng125172-code/WinUI_DFUI", "SDK repository source differs.")
            groups = metadata.findall("{*}dependencies/{*}group")
            require(len(groups) == 1 and groups[0].get("targetFramework") == "net10.0", "SDK package has a desktop/wrong target framework.")
            nodes = groups[0].findall("{*}dependency")
            require(len(nodes) == len(dependencies) and {n.get("id"): n.get("version") for n in nodes} == dependencies,
                    "SDK package dependencies differ from the expected SDK lower bounds.")
            require("SDK PREVIEW ONLY" in text(metadata, "description"), "SDK preview notice missing.")
            if is_symbols:
                require(archive.read("lib/net10.0/" + identity + ".pdb") == symbols, "SDK symbol PDB differs from strict build.")
                require(metadata.find("{*}packageTypes/{*}packageType[@name='SymbolsPackage']") is not None, "Wrong SDK symbol package type.")
            else:
                require(archive.read("lib/net10.0/" + identity + ".dll") == assembly, "SDK DLL differs from strict build.")
                license_node = metadata.find("{*}license")
                require(license_node is not None and license_node.get("type") == "expression" and license_node.text == "MIT", "Wrong SDK own-code license.")
                require(text(metadata, "readme") == "README.md" and archive.read("README.md") == (ROOT / "docs/communication/SDK_PREVIEW_PACKAGE.md").read_bytes(), "SDK README differs.")
                require(archive.read("LICENSE") == (ROOT / "LICENSE").read_bytes() and
                        archive.read("icon.png") == (ROOT / "assets/PackageIcon.png").read_bytes(), "SDK license/icon differs.")
    return {"id": identity, "version": version, "file": path.name, "sha256": digest(raw), "sha512": sha512(raw),
            "assemblySha256": digest(assembly), "pdbSha256": digest(symbols), "repositoryCommit": commit, "dependencies": dependencies,
            "symbolFile": symbols_path.name, "symbolSha256": digest(symbol_raw), "sourceLinkDocuments": expected_link}


def pack_sdk_previews(output: Path, architecture: str, version: str, commit: str, binaries: dict, properties: list[str]) -> list[dict]:
    """为 Verify-CommunicationPackages.py 处理 pack sdk previews，结果仅对应当前输入。 / Handle pack sdk previews for the current Verify-CommunicationPackages.py inputs.

    Args:
        output: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        architecture: 用于区分不同运行环境的标识。 / Target identity separating runtime environments.
        version: pack_sdk_previews 调用所用的 version。 / Version supplied by the caller.
        commit: pack_sdk_previews 调用所用的 commit。 / Commit supplied by the caller.
        binaries: pack_sdk_previews 调用所用的 binaries。 / Binaries supplied by the caller.
        properties: pack_sdk_previews 调用所用的 properties。 / Properties supplied by the caller.

    Returns:
        pack_sdk_previews 针对本次输入的结果。 / Result of pack sdk previews for this input.
    """
    feed = output / "feed"; build = output / "build"; logs = output / "logs"
    central = ET.parse(ROOT / "Directory.Packages.props")
    hosting = next(n.get("Version") for n in central.findall(".//PackageVersion") if n.get("Include") == "Microsoft.Extensions.Hosting")
    require(hosting is not None and re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", hosting), "Hosting must have an explicit central version.")
    packages = []
    for identity in IDS:
        run(["dotnet", "pack", str(ROOT / "src" / identity / (identity + ".csproj")), "-c", "Release", "-p:Platform=" + architecture,
             "--artifacts-path", str(build), "--no-build", "--no-restore", "-o", str(feed), *properties, "-warnaserror"], logs / (identity + "-sdk-pack.log"))
        dependencies = {} if identity == IDS[0] else {IDS[0]: version}
        if identity == "WinUI.DFUI.Communication": dependencies["Microsoft.Extensions.Hosting"] = hosting
        links = list((build / "obj" / identity).rglob(identity + ".sourcelink.json"))
        require(len(links) == 1, "Expected exactly one SourceLink map for the SDK build.")
        packages.append(verify_sdk_package(feed / (identity + "." + version + ".nupkg"), feed / (identity + "." + version + ".snupkg"),
                        identity, version, commit, binaries[identity].read_bytes(), binaries[identity].with_suffix(".pdb").read_bytes(), dependencies,
                        links[0].read_text(encoding="utf-8-sig")))
    require(len(list(feed.glob("*.nupkg"))) == 4 and len(list(feed.glob("*.snupkg"))) == 4, "Expected exactly four SDK previews and four symbol packages.")
    return packages


def verify_runtime(report: dict, packages: list[dict], publish: Path, architecture: str, commit: str) -> None:
    """核对 Verify-CommunicationPackages.py 的输入约束，检查范围包括 Name, runtimeOptions, id, version。 / Check Verify-CommunicationPackages.py invariants including Name, runtimeOptions, id, version.

    Args:
        report: 待处理的原始输入，不能预先视作已通过。 / Original input whose validity must not be assumed.
        packages: verify_runtime 调用所用的 packages。 / Packages supplied by the caller.
        publish: verify_runtime 调用所用的 publish。 / Publish supplied by the caller.
        architecture: 用于区分不同运行环境的标识。 / Target identity separating runtime environments.
        commit: verify_runtime 调用所用的 commit。 / Commit supplied by the caller.
    """
    require(report.get("Result") == "PASS" and report.get("Mode") == "software_simulation_only", "Consumer did not pass software smoke.")
    require(report.get("ProcessArchitecture", "").lower() == architecture.lower(), "Wrong native runtime process architecture.")
    for name in ("ResourcesReleased", "ColdRegistration", "OptionalFailureIsolated", "OldOperationNotReplayed", "QueryGenerationChecked"):
        require(report.get(name) is True, "Consumer semantic evidence missing: " + name)
    require(report.get("Generation") == 2 and report.get("Writes") == 3, "Wrong reconnect/no-replay evidence.")
    counts = report.get("ReleasedCounts", {})
    require(set(counts) == {"IoActive", "OutstandingCommands", "Leases", "Streams", "Subscriptions", "ReservedBufferBytes"} and
            all(value == 0 for value in counts.values()), "Runtime resource counts did not return to zero.")
    assemblies = {a["Name"]: a for a in report.get("Assemblies", [])}
    require(set(assemblies) == set(IDS), "Wrong set of actually loaded own assemblies.")
    deps = load_json(publish / "CommunicationPackageConsumer.deps.json")
    require(deps.get("runtimeTarget", {}).get("name") == ".NETCoreApp,Version=v10.0", "Consumer is not the portable framework-dependent probe.")
    runtime_options = load_json(publish / "CommunicationPackageConsumer.runtimeconfig.json")["runtimeOptions"]
    frameworks = runtime_options.get("frameworks", [runtime_options.get("framework", {})])
    require(any(f.get("name") == "Microsoft.NETCore.App" for f in frameworks) and "includedFrameworks" not in runtime_options,
            "Consumer bundled a runtime instead of using the installed framework.")
    for package in packages:
        identity = package["id"]
        key = identity + "/" + package["version"]
        require(deps.get("libraries", {}).get(key, {}).get("type") == "package", "Published deps lost package provenance.")
        require(digest((publish / (identity + ".dll")).read_bytes()) == package["assemblySha256"], "Published DLL differs from package.")
        require(assemblies[identity]["Sha256"] == package["assemblySha256"], "Actually loaded DLL differs from package.")
        require(assemblies[identity].get("LoadedFromApplicationDirectory") is True, "Assembly loaded from outside the published application.")
        require(assemblies[identity].get("InformationalVersion", "").endswith("+" + commit), "Loaded DLL source revision differs.")


def verify_thread_observations(report: dict, rows: list[dict]) -> None:
    """核对 Verify-CommunicationPackages.py 的输入约束，检查范围包括 ProbeTasksTotal, Devices, Owner, Polling。 / Check Verify-CommunicationPackages.py invariants including ProbeTasksTotal, Devices, Owner, Polling.

    Args:
        report: 待处理的原始输入，不能预先视作已通过。 / Original input whose validity must not be assumed.
        rows: verify_thread_observations 调用所用的 rows。 / Rows supplied by the caller.
    """
    require(report.get("ThreadObservationSchemaVersion") == 1 and
            report.get("ThreadObservationScope") == "NON_ATOMIC_CONTEXT_NOT_OS_THREAD_ATTRIBUTION",
            "Thread observation scope/schema is missing or expanded.")
    fields = ("ProcessThreads", "PoolThreads", "PoolPending", "PoolCompleted", "AvailableWorkerCapacity", "MinimumWorkerCapacity",
              "MaximumWorkerCapacity", "AvailableIoCapacity", "MinimumIoCapacity", "MaximumIoCapacity", "ManagedEntries",
              "OwnedSessions", "Scopes", "Leases", "ActiveLifecycleCalls", "ActiveAbortCalls", "PollingLoopsStarted",
              "PollingReadsActive", "CommandLoopsStarted", "ProbeTasksTotal", "ProbeTasksIncomplete", "ProbeTasksSucceeded",
              "ProbeTasksFaulted", "ProbeTasksCancelled")
    def valid(observation):
        """为 Verify-CommunicationPackages.py 处理 valid，结果仅对应当前输入。 / Handle valid for the current Verify-CommunicationPackages.py inputs.

        Args:
            observation: valid 调用所用的 observation。 / Observation supplied by the caller.
        """
        require(isinstance(observation, dict) and all(type(observation.get(k)) is int and observation[k] >= 0 for k in fields),
                "Thread observation counters are missing/invalid.")
        require(all(type(observation.get(k)) is bool for k in ("SupervisorCompleted", "ResourcesReleased")),
                "Thread observation completion flags are invalid.")
        require(observation["ProbeTasksTotal"] == 3 and sum(observation[k] for k in
                ("ProbeTasksIncomplete", "ProbeTasksSucceeded", "ProbeTasksFaulted", "ProbeTasksCancelled")) == 3,
                "Probe task status accounting differs.")
        for kind in ("Worker", "Io"):
            maximum = observation["Maximum" + kind + "Capacity"]
            require(observation["Minimum" + kind + "Capacity"] <= maximum and observation["Available" + kind + "Capacity"] <= maximum,
                    "Thread pool capacity counters differ.")
    observations = []
    for row in rows:
        observation = row.get("ThreadObservation"); valid(observation); observations.append(observation)
        devices = row["Devices"]
        require(all(isinstance(d, dict) and type(d.get("HasScope")) is bool and type(d.get("HasLease")) is bool and
                all(d.get(k) is None or isinstance(d[k], dict) for k in ("Owner", "Polling", "Commands")) for d in devices),
                "Thread device snapshot shapes are invalid.")
        require(all((d.get("Owner") is None or type(d["Owner"].get("HasOwnedSession")) is bool and
                    all(type(d["Owner"].get(k)) is int and d["Owner"][k] >= 0 for k in ("ActiveLifecycleCalls", "ActiveAbortCalls"))) and
                    (d.get("Polling") is None or all(type(d["Polling"].get(k)) is bool for k in ("Started", "Reading"))) and
                    (d.get("Commands") is None or type(d["Commands"].get("Started")) is bool) for d in devices),
                "Thread owner/loop snapshot fields are invalid.")
        require(observation["ProcessThreads"] == row["Resource"].get("Threads") and observation["ManagedEntries"] == len(devices),
                "Thread observation does not match resource/session rows.")
        expected = {"OwnedSessions": sum((d.get("Owner") or {}).get("HasOwnedSession") is True for d in devices),
                    "Scopes": sum(d.get("HasScope") is True for d in devices), "Leases": sum(d.get("HasLease") is True for d in devices),
                    "ActiveLifecycleCalls": sum((d.get("Owner") or {}).get("ActiveLifecycleCalls", 0) for d in devices),
                    "ActiveAbortCalls": sum((d.get("Owner") or {}).get("ActiveAbortCalls", 0) for d in devices),
                    "PollingLoopsStarted": sum((d.get("Polling") or {}).get("Started") is True for d in devices),
                    "PollingReadsActive": sum((d.get("Polling") or {}).get("Reading") is True for d in devices),
                    "CommandLoopsStarted": sum((d.get("Commands") or {}).get("Started") is True for d in devices)}
        require(all(observation[k] == value for k, value in expected.items()), "Thread ownership counters differ from device snapshots.")
    require(observations and report.get("InitialThreadObservation") == observations[0] and
            report.get("LastThreadObservation") == observations[-1], "Thread observation summary differs from raw rows.")
    require(all(a["PoolCompleted"] <= b["PoolCompleted"] for a, b in zip(observations, observations[1:])),
            "Thread pool completed-work counter went backwards.")
    final = report.get("AfterTeardownThreadObservation"); valid(final)
    require(final["SupervisorCompleted"] is True and final["ResourcesReleased"] is True and final["ProbeTasksSucceeded"] == 3 and
            all(final[k] == 0 for k in ("OwnedSessions", "Scopes", "Leases", "ActiveLifecycleCalls", "ActiveAbortCalls", "PollingReadsActive",
                                       "ProbeTasksIncomplete", "ProbeTasksFaulted", "ProbeTasksCancelled")),
            "Thread ownership/workers did not finish after teardown.")


def verify_short_load(report: dict, output: Path, architecture: str, seconds: int) -> None:
    """核对 Verify-CommunicationPackages.py 的输入约束，检查范围包括 OperationId。 / Check Verify-CommunicationPackages.py invariants including OperationId.

    Args:
        report: 待处理的原始输入，不能预先视作已通过。 / Original input whose validity must not be assumed.
        output: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        architecture: 用于区分不同运行环境的标识。 / Target identity separating runtime environments.
        seconds: verify_short_load 调用所用的 seconds。 / Seconds supplied by the caller.
    """
    require(2 <= seconds <= 120 and report.get("RequestedSeconds") == seconds and
            report.get("ActualSeconds", 0) >= seconds and report.get("stoppedEarly") is False,
            "Short load duration is incomplete or differs from the request.")
    require(report.get("Result") == "PASS" and report.get("Failure") is None and
            report.get("Mode") == "software_simulation_only_no_vendor_or_field" and
            report.get("EightHourResourceQualification") == "NOT_RUN_DURATION_BELOW_8H_OR_INCOMPLETE",
            "Short load smoke is invalid or incorrectly claims long qualification.")
    require(report.get("ProcessArchitecture", "").lower() == architecture.lower(), "Wrong native load architecture.")
    require(report.get("Devices") == 20 and report.get("PointsPerDevice") == 100 and
            report.get("ResourcesReleased") is True and report.get("SubscriptionAccountingBalanced") is True and
            0 <= report.get("StopMilliseconds", -1) <= 10_000, "Wrong load topology or stop evidence.")
    zero_fields = {"FinalIo": ("Active", "Waiting"), "FinalCommandCapacity": ("Outstanding", "OutstandingBytes"),
                   "FinalSampleHub": ("Streams", "Points", "Subscriptions", "ReservedBufferBytes")}
    require(report.get("FinalLeases") == 0 and all(report.get(group, {}).get(field) == 0
            for group, fields in zero_fields.items() for field in fields), "Load resources did not return to zero.")
    subscriptions = report.get("SubscriptionStatistics", [])
    require(len(subscriptions) == 60 and all(s.get("Disposed") is True and s.get("BufferedSamples") == 0 and
            s.get("BufferedBytes") == 0 and s.get("Offered", -1) == s.get("Delivered", -2) + s.get("Coalesced", -2) + s.get("Dropped", -2)
            for s in subscriptions), "Load subscription accounting or disposal evidence differs.")
    with (output / "command-receipts.jsonl").open(encoding="utf-8-sig") as stream:
        receipts = [json.loads(line) for line in stream if line.strip()]
    count = len(receipts)
    require(count > 0 and len({r["OperationId"] for r in receipts}) == count and
            all(r.get("Stage") == "Acknowledged" for r in receipts) and
            all(report.get(field) == count for field in ("AcceptedCommands", "AcknowledgedCommands", "CommandReceipts")),
            "Command receipt file does not match accepted/acknowledged operations.")
    with (output / "resources.jsonl").open(encoding="utf-8-sig") as stream:
        rows = [json.loads(line) for line in stream if line.strip()]
    require(2 <= len(rows) == report.get("ResourceRows") and all(len(r.get("Subscriptions", [])) == 60 and
            len(r.get("Devices", [])) == 20 and r.get("Resource", {}).get("Subscriptions") == 60 for r in rows),
            "Resource observation file does not match the summary topology/count.")
    verify_thread_observations(report, rows)


def verify_lifecycle(report: dict, output: Path, architecture: str, cycles: int) -> None:
    """核对 Verify-CommunicationPackages.py 的输入约束，检查范围包括 Cycle。 / Check Verify-CommunicationPackages.py invariants including Cycle.

    Args:
        report: 待处理的原始输入，不能预先视作已通过。 / Original input whose validity must not be assumed.
        output: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        architecture: 用于区分不同运行环境的标识。 / Target identity separating runtime environments.
        cycles: verify_lifecycle 调用所用的 cycles。 / Cycles supplied by the caller.
    """
    require(2 <= cycles <= 500 and report.get("RequestedCycles") == cycles and report.get("CompletedCycles") == cycles and
            report.get("RecordedCycles") == cycles and report.get("stoppedEarly") is False and report.get("Failure") is None,
            "Lifecycle run is incomplete or failed.")
    require(report.get("Result") == "PASS" and report.get("Mode") == "software_simulation_only_no_vendor_or_field" and
            report.get("ProcessArchitecture", "").lower() == architecture.lower(), "Wrong lifecycle result/scope/native architecture.")
    require(report.get("HostsPerCycle") == 2 and report.get("DevicesPerHost") == 20 and report.get("PointsPerDevice") == 100 and
            report.get("StopGraceMilliseconds") == 100 and report.get("QuietObservationMillisecondsPerCycle", 0) >= 250,
            "Lifecycle topology or quiet observation differs.")
    require(report.get("ResourcesReleased") is True and report.get("CommandsBalanced") is True and report.get("ReleaseStateUnknown") is False and
            report.get("ProcessMemoryQualification") == "OBSERVATION_ONLY_NOT_EIGHT_HOUR_QUALIFICATION", "Lifecycle release or observation qualification is invalid.")
    with (output / "cycles.jsonl").open(encoding="utf-8-sig") as stream:
        rows = [json.loads(line) for line in stream if line.strip()]
    require(len(rows) == cycles and [r.get("Cycle") for r in rows] == list(range(1, cycles + 1)), "Lifecycle evidence rows are missing, duplicated or out of order.")
    totals = dict(CreatedSessions=0, DisposedSessions=0, AcceptedCommands=0, AcknowledgedCommands=0, IndeterminateCommands=0)
    resources = [report.get("InitialResource"), report.get("FinalResource")]
    for row in rows:
        held = row["Cycle"] % 2 == 0
        require(row.get("Failure") is None and row.get("UntilAbort") is held and row.get("Isolated") is True and row.get("QuietAfterDispose") is True,
                "Lifecycle isolation or held/quiet evidence is invalid.")
        resources.extend(row.get(field) for field in ("ReadyResource", "BusyResource", "Process"))
        for key in ("A", "B"):
            host = row.get(key, {}); expected_held = held and key == "A"
            require(host.get("Released") is True and host.get("Failure") is None and host.get("CreatedSessions") == 20 and host.get("DisposedSessions") == 20 and
                    host.get("ActiveOperations") == 0, "Lifecycle host did not release the exact created sessions.")
            counts = host.get("Counts", {})
            require(set(counts) == {"IoActive", "IoWaiting", "Commands", "CommandBytes", "Leases", "Streams", "Points", "PointIdentityBytes", "Subscriptions", "ReservedBytes", "ActiveSessions"} and
                    all(type(v) is int and v == 0 for v in counts.values()), "Lifecycle host resource counts are not zero.")
            require(0 <= host.get("StopMilliseconds", -1) <= 10_000 and 0 <= host.get("DisposeMilliseconds", -1) <= 15_000,
                    "Lifecycle actual stop/dispose budget exceeded.")
            ack = 20 if key == "A" else 21; unknown = 1 if expected_held else 0
            require(host.get("Accepted") == ack + unknown and host.get("Acknowledged") == ack and host.get("Indeterminate") == unknown and
                    host.get("Writes") == ack + unknown and host.get("AppliedWrites") == ack and host.get("HeldOwnershipVerified") is expected_held,
                    "Lifecycle command outcomes or held ownership differ.")
            require((host.get("Aborts", 0) >= 1 and host.get("StopWaitOutcome") in ("Canceled", "AlreadyCompletedAndReleased")) if expected_held
                    else host.get("StopWaitOutcome") == "NotRequested", "Lifecycle cancellation/abort evidence is invalid.")
            for target, source in (("CreatedSessions", "CreatedSessions"), ("DisposedSessions", "DisposedSessions"),
                                   ("AcceptedCommands", "Accepted"), ("AcknowledgedCommands", "Acknowledged"), ("IndeterminateCommands", "Indeterminate")):
                totals[target] += host[source]
    require(all(report.get(field) == value for field, value in totals.items()) and report.get("HeldWriteCycles") == cycles // 2,
            "Lifecycle summary does not match actual row totals.")
    require(all(isinstance(r, dict) and all(type(r.get(f)) is int and r[f] > 0 for f in ("WorkingSet", "PrivateBytes", "ManagedBytes", "Threads", "Handles"))
                for r in resources), "Lifecycle resource samples are absent or invalid.")
    require(all(report.get(target) == max(r[source] for r in resources) for target, source in
                (("ObservedPeakWorkingSet", "WorkingSet"), ("ObservedPeakThreads", "Threads"), ("ObservedPeakHandles", "Handles"))),
            "Lifecycle resource peak differs from observed samples.")


def isolated_directory(path: Path) -> None:
    """为 Verify-CommunicationPackages.py 处理 isolated directory，结果仅对应当前输入。 / Handle isolated directory for the current Verify-CommunicationPackages.py inputs.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
    """
    path.mkdir(parents=True, exist_ok=False)
    for name in ("Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props"):
        (path / name).write_text("<Project />\n", encoding="utf-8")


def write_xml(path: Path, root: ET.Element) -> None:
    """写入 Verify-CommunicationPackages.py 的输出，调用方负责选择目标路径。 / Persist the Verify-CommunicationPackages.py result at the caller-selected destination.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        root: 本次处理的路径或来源标识。 / Path or source identity for this operation.
    """
    ET.indent(root)
    ET.ElementTree(root).write(path, encoding="utf-8", xml_declaration=True)


def parse_test_summary(text_value: str) -> dict[str, int]:
    """为 Verify-CommunicationPackages.py 处理 parse test summary，结果仅对应当前输入。 / Handle parse test summary for the current Verify-CommunicationPackages.py inputs.

    Args:
        text_value: parse_test_summary 调用所用的 text_value。 / Text value supplied by the caller.

    Returns:
        parse_test_summary 针对本次输入的结果。 / Result of parse test summary for this input.
    """
    values = {}
    for name in ("total", "failed", "succeeded", "skipped"):
        match = re.search(r"^\s*" + name + r":\s*(\d+)\s*$", text_value, re.MULTILINE | re.IGNORECASE)
        require(match is not None, "SDK-preview test summary is missing: " + name)
        values[name] = int(match.group(1))
    require(values["total"] == values["succeeded"] + values["failed"] + values["skipped"],
            "SDK-preview test summary does not balance.")
    return values


def run(args: list[str], log: Path, *, cwd: Path = ROOT, env: dict | None = None) -> str:
    """执行指定子进程，依据进程退出状态判定是否可使用输出。 / Run a child process and use its exit status to interpret the output.

    Args:
        args: run 调用所用的 args。 / Args supplied by the caller.
        log: run 调用所用的 log。 / Log supplied by the caller.
        cwd: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        env: run 调用所用的 env。 / Env supplied by the caller.

    Returns:
        run 针对本次输入的结果。 / Result of run for this input.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        运行外部进程。 / Starts an external process.
    """
    log.parent.mkdir(parents=True, exist_ok=True)
    with log.open("w", encoding="utf-8") as stream:
        result = subprocess.run(args, cwd=cwd, env=env, stdout=stream, stderr=subprocess.STDOUT, timeout=300, check=False)
    text_value = log.read_text(encoding="utf-8-sig")
    require(result.returncode == 0, "Command failed; inspect " + str(log))
    return text_value


def library_source_fingerprint(root: Path, inputs: list[Path]) -> str:
    """按仓库相对路径汇总通讯库输入。 / Fingerprint communication inputs by repository-relative path.

    Args:
        root: 本次检出的仓库根目录。 / Checkout root for this run.
        inputs: 构建配置、源码及公开接口基线等实际输入。 / Build settings, sources and public API baselines.

    Returns:
        按区分大小写的路径顺序计算的 SHA-256。 / SHA-256 in case-sensitive path order.
    """
    # [AI-Note] Windows 的 Path 比较会折叠大小写。先统一分隔符，再按字符串排序，保留原文件字节。
    # [AI-Note] Windows Path comparisons fold case. Sort slash-normalized strings and retain file bytes.
    entries = [(path.relative_to(root).as_posix(), path) for path in inputs]
    return digest(b"".join(name.encode("utf-8") + b"\0" + path.read_bytes()
                           for name, path in sorted(entries, key=lambda entry: entry[0])))


def verify_committed_inputs(inputs: list[Path], commit: str) -> None:
    """核对 Verify-CommunicationPackages.py 的输入约束，检查范围包括 verify committed inputs。 / Check Verify-CommunicationPackages.py invariants including verify committed inputs.

    Args:
        inputs: verify_committed_inputs 调用所用的 inputs。 / Inputs supplied by the caller.
        commit: verify_committed_inputs 调用所用的 commit。 / Commit supplied by the caller.

    Side effects:
        运行外部进程。 / Starts an external process.
    """
    for path in inputs:
        relative = str(path.relative_to(ROOT)).replace("\\", "/")
        blob = subprocess.check_output(["git", "show", commit + ":" + relative], cwd=ROOT)
        require(path.read_bytes() == blob, "SDK input differs from committed bytes (check LF checkout): " + relative)


def execute(output: Path, architecture: str, load_seconds: int = 0, sdk_preview: bool = False, lifecycle_cycles: int = 0) -> dict:
    """执行指定子进程，依据进程退出状态判定是否可使用输出。 / Run a child process and use its exit status to interpret the output.

    Args:
        output: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        architecture: 用于区分不同运行环境的标识。 / Target identity separating runtime environments.
        load_seconds: execute 调用所用的 load_seconds。 / Load seconds supplied by the caller.
        sdk_preview: execute 调用所用的 sdk_preview。 / Sdk preview supplied by the caller.
        lifecycle_cycles: execute 调用所用的 lifecycle_cycles。 / Lifecycle cycles supplied by the caller.

    Returns:
        execute 针对本次输入的结果。 / Result of execute for this input.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        运行外部进程。 / Starts an external process.
    """
    require(load_seconds == 0 or 2 <= load_seconds <= 120, "Inline load verification must be 2..120 seconds.")
    require(lifecycle_cycles == 0 or 2 <= lifecycle_cycles <= 100, "Inline lifecycle verification must be 2..100 cycles.")
    commit = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True, encoding="utf-8").strip()
    dirty = bool(subprocess.check_output(["git", "status", "--porcelain"], cwd=ROOT))
    require(not sdk_preview or not dirty, "SDK previews require a clean committed worktree for SourceLink provenance.")
    version = ("0.0.0-sdkpreview.g" if sdk_preview else "0.0.0-local.g") + commit[:12] + ".n" + uuid.uuid4().hex[:8]
    output.mkdir(parents=True, exist_ok=False)
    feed = output / "feed"; feed.mkdir()
    build = output / "build"; logs = output / "logs"; cache = output / "cache"
    inputs = [ROOT / p for p in (".gitattributes", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props",
                               "tools/CommunicationApi.targets", "tools/CommunicationPreview.props", "tools/LibraryAnalyzers.globalconfig",
                               "docs/communication/SDK_PREVIEW_PACKAGE.md", "LICENSE", "assets/PackageIcon.png")]
    for identity in IDS:
        project = ET.parse(ROOT / "src" / identity / (identity + ".csproj"))
        require(project.findtext(".//IsPackable") == "false", "Validation entry is for non-packable prototypes; use the release gate for a production package.")
        inputs.extend(p for p in (ROOT / "src" / identity).rglob("*") if
                      (p.suffix in (".cs", ".csproj") or p.name in ("PublicAPI.Shipped.txt", "PublicAPI.Unshipped.txt")) and
                      not {"bin", "obj"}.intersection(p.relative_to(ROOT / "src" / identity).parts))
    fingerprint = library_source_fingerprint(ROOT, inputs)
    if sdk_preview: verify_committed_inputs(inputs, commit)
    consumer_inputs = sorted((ROOT / "tools/communication-package-consumer").glob("*.cs"))
    consumer_bytes = {str(p.relative_to(ROOT)).replace("\\", "/"): p.read_bytes() for p in consumer_inputs}
    consumer_fingerprint = digest(b"".join(name.encode("utf-8") + b"\0" + raw for name, raw in sorted(consumer_bytes.items())))
    if sdk_preview: verify_committed_inputs(consumer_inputs, commit)
    properties = ["-p:RepositoryCommit=" + commit, "-p:SourceRevisionId=" + commit]
    if sdk_preview: properties.extend(("-p:DfuiCommunicationPreviewPack=true", "-p:DfuiCommunicationPreviewVersion=" + version))
    run(["dotnet", "build", "tests/WinUI.DFUI.CommunicationTests", "-c", "Release", "-p:Platform=" + architecture,
         "--artifacts-path", str(build), *properties, "-warnaserror"], logs / "strict-source-build.log")
    binaries = {}
    for identity in IDS:
        candidates = list((build / "bin" / identity).rglob(identity + ".dll"))
        require(len(candidates) == 1, "Expected exactly one fresh built assembly: " + identity)
        binaries[identity] = candidates[0]
        assets = load_json(build / "obj" / identity / "project.assets.json")
        require(not any(b in key.lower() for key in assets["libraries"] for b in FORBIDDEN), "Source library dependency graph contains UI/vendor.")

    sdk_contract_tests = None
    if sdk_preview:
        runners = list((build / "bin" / "WinUI.DFUI.CommunicationTests").rglob("WinUI.DFUI.CommunicationTests.dll"))
        require(len(runners) == 1, "Expected one fresh SDK-preview contract runner.")
        test_env = dict(os.environ, DOTNET_CLI_UI_LANGUAGE="en-US")
        test_output = run(["dotnet", str(runners[0]), "--no-ansi", "--progress", "off", "--minimum-expected-tests", "544", "--timeout", "120s"],
                          logs / "sdk-contract-tests.log", env=test_env)
        sdk_contract_tests = parse_test_summary(test_output)
        require(sdk_contract_tests == {"total": 544, "failed": 0, "succeeded": 544, "skipped": 0},
                "SDK-preview contract tests must execute all 544 cases with zero failures and zero skips.")

    config = ET.Element("configuration"); sources = ET.SubElement(config, "packageSources"); ET.SubElement(sources, "clear")
    ET.SubElement(sources, "add", key="local", value=str(feed)); ET.SubElement(sources, "add", key="nuget.org", value="https://api.nuget.org/v3/index.json")
    mapping = ET.SubElement(config, "packageSourceMapping")
    local = ET.SubElement(mapping, "packageSource", key="local"); ET.SubElement(local, "package", pattern="WinUI.DFUI.Communication*")
    upstream = ET.SubElement(mapping, "packageSource", key="nuget.org"); ET.SubElement(upstream, "package", pattern="*")
    config_path = output / "NuGet.config"; write_xml(config_path, config)
    if sdk_preview:
        packages = pack_sdk_previews(output, architecture, version, commit, binaries, properties)
    else:
        pack = output / "pack"; isolated_directory(pack)
        (pack / "ValidationPack.csproj").write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><IsPackable>true</IsPackable><IncludeBuildOutput>false</IncludeBuildOutput><ManagePackageVersionsCentrally>false</ManagePackageVersionsCentrally></PropertyGroup></Project>\n', encoding="utf-8")
        (pack / "README.md").write_text("# LOCAL VALIDATION ONLY\n\nNot a published package or stable API release. Only original DFUI assemblies; no HSL/vendor implementation.\nOwn code: MIT. Repository: https://github.com/leng125172-code/WinUI_DFUI\nCommit: " + commit + "\n", encoding="utf-8")
        run(["dotnet", "restore", str(pack / "ValidationPack.csproj"), "--configfile", str(config_path), "--packages", str(output / "pack-cache"), "-warnaserror"], logs / "pack-restore.log")
        central = ET.parse(ROOT / "Directory.Packages.props")
        hosting_version = next(n.get("Version") for n in central.findall(".//PackageVersion") if n.get("Include") == "Microsoft.Extensions.Hosting")
        require(hosting_version is not None and re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", hosting_version), "Hosting version must be an explicit central version.")
        packages = []
        for identity in IDS:
            dependencies = {} if identity == IDS[0] else {IDS[0]: "[" + version + "]"}
            if identity == "WinUI.DFUI.Communication": dependencies["Microsoft.Extensions.Hosting"] = "[" + hosting_version + "]"
            root = ET.Element("package"); meta = ET.SubElement(root, "metadata")
            for name, value in (("id", identity), ("version", version), ("authors", "DFUI contributors"), ("description", "LOCAL VALIDATION ONLY: original DFUI communication assembly; not a stable release."), ("readme", "README.md")):
                ET.SubElement(meta, name).text = value
            ET.SubElement(meta, "license", type="expression").text = "MIT"
            ET.SubElement(meta, "repository", type="git", url="https://github.com/leng125172-code/WinUI_DFUI", commit=commit)
            group = ET.SubElement(ET.SubElement(meta, "dependencies"), "group", targetFramework="net10.0")
            for key, value in dependencies.items(): ET.SubElement(group, "dependency", id=key, version=value)
            files = ET.SubElement(root, "files")
            for extension in (".dll", ".pdb"):
                ET.SubElement(files, "file", src=str(binaries[identity].with_suffix(extension)), target="lib/net10.0/")
            ET.SubElement(files, "file", src=str(pack / "README.md"), target="README.md")
            spec = pack / (identity + ".nuspec"); write_xml(spec, root)
            run(["dotnet", "pack", str(pack / "ValidationPack.csproj"), "--no-build", "-c", "Release", "-o", str(feed), "-p:NuspecFile=" + str(spec), "-warnaserror"], logs / (identity + "-pack.log"))
            path = feed / (identity + "." + version + ".nupkg")
            packages.append(verify_package(path, identity, version, commit, binaries[identity].read_bytes(), dependencies,
                                           binaries[identity].with_suffix(".pdb").read_bytes()))
        require(len(list(feed.glob("*.nupkg"))) == 4, "Unexpected validation package count.")


    consumer = output / "consumer"; isolated_directory(consumer)
    project = ET.Element("Project", Sdk="Microsoft.NET.Sdk"); props = ET.SubElement(project, "PropertyGroup")
    for name, value in (("TargetFramework", "net10.0"), ("OutputType", "Exe"), ("SelfContained", "false"), ("UseAppHost", "false"), ("Nullable", "enable"), ("ImplicitUsings", "enable"), ("ManagePackageVersionsCentrally", "false"), ("TreatWarningsAsErrors", "true")):
        ET.SubElement(props, name).text = value
    references = ET.SubElement(project, "ItemGroup")
    for identity in (IDS if sdk_preview else IDS[1:]): ET.SubElement(references, "PackageReference", Include=identity, Version="[" + version + "]")
    project_path = consumer / "CommunicationPackageConsumer.csproj"; write_xml(project_path, project)
    shutil.copyfile(ROOT / "tools/communication-package-consumer/Program.cs", consumer / "Program.cs")
    shutil.copyfile(ROOT / "tools/communication-package-consumer/CommunicationLoadProbe.cs", consumer / "CommunicationLoadProbe.cs")
    shutil.copyfile(ROOT / "tools/communication-package-consumer/CommunicationLifecycleProbe.cs", consumer / "CommunicationLifecycleProbe.cs")
    shutil.copyfile(ROOT / "tools/communication-package-consumer/CommunicationPdbProbe.cs", consumer / "CommunicationPdbProbe.cs")
    runtime = ("win" if sys.platform == "win32" else "osx" if sys.platform == "darwin" else "linux") + "-" + architecture.lower()
    env = dict(os.environ, NUGET_PACKAGES=str(cache)); publish = output / "publish"
    run(["dotnet", "restore", str(project_path), "--configfile", str(config_path), "--packages", str(cache), "--force-evaluate", "-warnaserror"], logs / "consumer-restore.log", cwd=consumer, env=env)
    verify_assets(load_json(consumer / "obj/project.assets.json"), packages, cache)
    run(["dotnet", "publish", str(project_path), "-c", "Release", "--self-contained", "false", "--no-restore", "-o", str(publish), "-warnaserror"], logs / "consumer-publish.log", cwd=consumer, env=env)
    runtime_report = output / "runtime-report.json"
    run(["dotnet", str(publish / "CommunicationPackageConsumer.dll"), architecture, str(runtime_report)], logs / "consumer-runtime.log", cwd=publish, env=env)
    actual = load_json(runtime_report); verify_runtime(actual, packages, publish, architecture, commit)
    pdb_report = None
    if sdk_preview:
        pdb_inputs = []
        for identity in IDS:
            sources = {}
            for source in (ROOT / "src" / identity).rglob("*.cs"):
                if {"bin", "obj"}.intersection(source.relative_to(ROOT / "src" / identity).parts): continue
                relative = str(source.relative_to(ROOT)).replace("\\", "/")
                sources["/_/" + relative] = digest(subprocess.check_output(["git", "show", commit + ":" + relative], cwd=ROOT))
            pdb_inputs.append({"Id": identity, "PdbPath": str(binaries[identity].with_suffix(".pdb")), "SourceChecksums": sources})
        manifest = output / "pdb-inputs.json"; manifest.write_text(json.dumps({"SourceCommit": commit, "Packages": pdb_inputs}), encoding="utf-8")
        result_path = output / "pdb-report.json"
        run(["dotnet", str(publish / "CommunicationPackageConsumer.dll"), "pdb-check", architecture, str(manifest), str(result_path)], logs / "consumer-pdb.log", cwd=publish, env=env)
        pdb_report = load_json(result_path)
        require(pdb_report.get("Result") == "PASS" and pdb_report.get("SourceCommit") == commit and
                pdb_report.get("ProcessArchitecture", "").lower() == architecture.lower() and
                {p.get("Id") for p in pdb_report.get("Packages", [])} == set(IDS) and
                all(p.get("Failure") is None and p.get("TrackedDocuments", 0) > 0 for p in pdb_report["Packages"]), "PDB document checksums did not match committed sources.")
        negative_inputs = json.loads(json.dumps(pdb_inputs))
        checksum_key = next(iter(negative_inputs[0]["SourceChecksums"]))
        negative_inputs[0]["SourceChecksums"][checksum_key] = "0" * 64
        negative_manifest = output / "pdb-negative-inputs.json"
        negative_manifest.write_text(json.dumps({"SourceCommit": commit, "Packages": negative_inputs}), encoding="utf-8")
        negative_report = output / "pdb-negative-report.json"
        with (logs / "consumer-pdb-negative.log").open("w", encoding="utf-8") as stream:
            negative = subprocess.run(["dotnet", str(publish / "CommunicationPackageConsumer.dll"), "pdb-check", architecture,
                str(negative_manifest), str(negative_report)], cwd=publish, env=env, stdout=stream, stderr=subprocess.STDOUT, timeout=60)
        evidence = load_json(negative_report)
        require(negative.returncode == 1 and evidence.get("Result") == "FAIL" and any(
                p.get("Failure") == "CommittedSourceChecksumMismatch" for p in evidence.get("Packages", [])), "PDB inspector failed to reject a forged committed-source checksum.")
    load_report = None
    if load_seconds:
        load_output = output / "load"; load_output.mkdir()
        run(["dotnet", str(publish / "CommunicationPackageConsumer.dll"), "load", architecture, str(load_seconds), str(load_output)],
            logs / "consumer-load.log", cwd=publish, env=env)
        load_report = load_json(load_output / "report.json")
        verify_short_load(load_report, load_output, architecture, load_seconds)
    lifecycle_report = None
    if lifecycle_cycles:
        cycle_output = output / "lifecycle"
        run(["dotnet", str(publish / "CommunicationPackageConsumer.dll"), "cycles", architecture, str(lifecycle_cycles), str(cycle_output)],
            logs / "consumer-lifecycle.log", cwd=publish, env=env)
        lifecycle_report = load_json(cycle_output / "report.json")
        verify_lifecycle(lifecycle_report, cycle_output, architecture, lifecycle_cycles)
    sdk = subprocess.check_output(["dotnet", "--version"], cwd=ROOT, text=True, encoding="utf-8").strip()
    report = {"result": "PASS", "scope": "local_sdk_preview_packages_not_release_or_field_acceptance" if sdk_preview else "local_validation_packages_not_release_or_field_acceptance", "sourceCommit": commit,
              "sourceCommitBaseline": commit, "sdkVersion": sdk,
              "globalJsonSha256": digest((ROOT / "global.json").read_bytes()) if (ROOT / "global.json").exists() else None,
              "worktreeDirty": dirty, "librarySourceFingerprint": fingerprint, "librarySourceOrder": "relative-posix-ordinal-v1",
              "platform": architecture, "executionPlatform": runtime,
              "publishMode": "portable_framework_dependent",
              "packageBuildMode": "actual_sdk_project_pack" if sdk_preview else "metadata_only_validation_wrapper",
              "freshSdkContractRunnerExecuted": sdk_preview,
              "sdkContractTests": sdk_contract_tests,
              "dependencyPolicy": "SDK minimum bounds; consumer pins all four packages exactly" if sdk_preview else "exact validation-wrapper bounds",
              "shortLoad": load_report,
              "lifecycle": lifecycle_report,
              "pdbSourceChecksums": pdb_report,
              "defaultProductionPackagingUnchanged": True, "stableApiPromoted": False,
              "explicitSdkPreviewPack": sdk_preview, "packages": packages, "consumer": actual}
    report["committedInputBytesVerified"] = sdk_preview
    require(all((ROOT / name).read_bytes() == raw for name, raw in consumer_bytes.items()), "Consumer source changed during verification.")
    report["consumerSourceFingerprint"] = consumer_fingerprint
    report["consumerSources"] = [{"path": name, "sha256": digest(raw)} for name, raw in sorted(consumer_bytes.items())]
    (output / "report.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    return report


def main() -> None:
    """执行 Verify-CommunicationPackages.py 入口流程，汇总本次运行的输出和失败状态。 / Drive Verify-CommunicationPackages.py and report the outcome of this invocation.

    Raises:
        SystemExit: 输入或执行状态违反本步骤的约束。 / An input or runtime condition prevents this step from completing.

    Side effects:
        运行外部进程。 / Starts an external process.
    """
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--platform", choices=("x64", "ARM64"), default="x64")
    parser.add_argument("--output", type=Path)
    parser.add_argument("--load-seconds", type=int, default=0)
    parser.add_argument("--sdk-preview", action="store_true", help="Pack the four actual SDK projects with an explicit isolated preview identity; never push.")
    parser.add_argument("--lifecycle-cycles", type=int, default=0, help="Run 2..100 real-time double-Host create/start/stop/dispose cycles from the actual packages.")
    args = parser.parse_args()
    suffix = datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%SZ") + "-" + uuid.uuid4().hex[:8]
    output = (args.output or ROOT / "artifacts" / ("communication-package-" + args.platform.lower() + "-" + suffix)).resolve()
    try:
        result = execute(output, args.platform, args.load_seconds, args.sdk_preview, args.lifecycle_cycles)
    except (ValueError, OSError, subprocess.SubprocessError, KeyError, zipfile.BadZipFile) as error:
        print("FAIL_COMMUNICATION_PACKAGE_CONSUMER " + str(error), file=sys.stderr)
        raise SystemExit(1) from error
    print(json.dumps({"result": result["result"], "mode": result["scope"], "packages": len(result["packages"]),
                      "architecture": result["consumer"]["ProcessArchitecture"], "report": str(output / "report.json")}))


if __name__ == "__main__":
    main()
