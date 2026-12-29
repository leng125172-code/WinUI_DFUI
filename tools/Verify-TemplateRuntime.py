#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Verify-TemplateRuntime.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-29
# 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
#                          2026-12-29 Codex 把还原缓存移出 WinUI 项目目录 / Restore packages outside the WinUI project
# 功能说明 / Description : 用本机控制台核对两个模板生成的通讯模块与发布文件。
#                          Check generated communication modules against native template publish outputs.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2026-12-29
# 核心职责 / Core Duty   : 复用桥接包的本地源及独立消费者，逐项核对启动、退出和程序集。
#                          Reuse the bridge feeds and independent consumer for startup, shutdown and assembly checks.
# 关键约束 / Constraints : 交叉构建和仿真不计入本机结果。此检查不启动应用窗口。
#                          Exclude cross-builds and emulation from native evidence. Launch no application window.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""验证模板生成的注册代码。失败时不写成功报告。 / Verify generated registrations and write a report only on success."""

import argparse
import importlib.util
import json
import os
from pathlib import Path
import shutil
import subprocess

TOOLS = Path(__file__).resolve().parent
SPEC = importlib.util.spec_from_file_location("bridge_packages", TOOLS / "Verify-CommunicationGalleryPackages.py")
BRIDGE = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(BRIDGE)
require = BRIDGE.require
VARIANTS = {"app-communication": "dfui-app", "workbench-communication": "dfui-workbench"}
BASELINE = {"app-default", "app-sqlite", "app-hmi", "app-full", "workbench-default", "workbench-full",
            "workbench-noauth", "workbench-noauth-full"}
ASSEMBLIES = ("WinUI.DFUI.Communication.Abstractions", "WinUI.DFUI.Communication", BRIDGE.BRIDGE)


def verify_inputs(report: dict, bridge: dict, platform: str, commit: str) -> None:
    """核对同一提交、目标架构和模板选项。 / Require one commit, target and template matrix.

    Args:
        report: 模板构建回执。 / Template build receipt.
        bridge: 本机包消费回执。 / Native package receipt.
        platform: 作业架构。 / Job architecture.
        commit: 本次检出的提交。 / Checked-out commit.
    Raises:
        ValueError: 版本不符、交叉构建或模板缺失。 / Mixed versions, a cross-build or missing templates.
    """
    require(bridge["result"] == report["Result"] == "PASS" and bridge["sourceCommit"] == commit and
            bridge["platform"] == report["Platform"] == platform and
            report["CommunicationPackageVersion"] == bridge["portablePreviewVersion"] and
            report["PackageVersion"] == BRIDGE.CORE_VERSION, "Mixed template and bridge evidence.")
    rows = report["Variants"]
    require(len(rows) == 10 and {row["Variant"] for row in rows} == BASELINE | set(VARIANTS) and
            all(row["Platform"] == platform and row["Communication"] is (row["Variant"] in VARIANTS) for row in rows),
            "Expected both opt-in templates and the eight existing variants.")


def verify_runtime(runtime: dict, platform: str, published: dict) -> None:
    """拒绝仿真、模板漏测及运行程序集不符。 / Reject emulation, missing templates and different loaded assemblies.

    Args:
        runtime: 控制台实测结果。 / Console observations.
        platform: 本次作业要求的架构。 / Required job architecture.
        published: 两个发布目录中三个通讯程序集的摘要。 / Hashes of three communication assemblies per publish.
    Raises:
        ValueError: 运行结果不符合本次发布。 / Runtime evidence differs from the current build.
    """
    expected = {"x64": "X64", "ARM64": "Arm64"}[platform]
    require(runtime.get("windows") is True and runtime.get("os") == runtime.get("process") == expected,
            "Native Windows OS and process architectures must both match " + platform)
    rows = runtime.get("modules", [])
    require(len(rows) == 2 and {row["variant"] for row in rows} == set(published) == set(VARIANTS),
            "Both generated modules must execute exactly once.")
    for row in rows:
        require(row.get("state") == "Disabled" and type(row.get("devices")) is int and row["devices"] == 0 and
                row.get("released") is True and
                all(row.get(key) is False for key in ("EnableConnections", "EnablePolling", "EnableWrites")),
                "Unexpected communication lifecycle for " + row["variant"])
        hashes = published[row["variant"]]
        require(set(hashes) == set(ASSEMBLIES) and runtime.get("loaded") == hashes,
                "Loaded assemblies differ from the generated application: " + row["variant"])


def prepare_probe(work: Path, cache: Path) -> None:
    """为本次还原创建两个独立的空目录。 / Make fresh sibling directories for this restore.

    Args:
        work: 模板探针源码目录。 / Source directory for the template probe.
        cache: 本次还原的包目录。 / Package cache for this restore.
    Raises:
        ValueError: 目录重合或互相包含。 / The directories coincide or overlap.
        OSError: 目录已存在或无法创建。 / A directory already exists or cannot be created.
    Side effects:
        在验收输出下创建目录。 / Create directories under the verification output.
    """
    # [AI-Note] WinUI 会递归收集项目下的 XAML。MSIX 包内的属性页只能由构建工具读取。
    # [AI-Note] WinUI globs XAML recursively. MSIX property pages belong to the build tools.
    source, packages = work.resolve(), cache.resolve()
    require(source != packages and source.parent == packages.parent, "Use separate sibling directories for source and packages.")
    work.mkdir()
    cache.mkdir()


def execute(root: Path, platform: str) -> None:
    """读取同一作业的模板和桥接回执，在新目录还原并运行无窗口消费者。 / Restore a fresh console from this job's receipts.

    Args:
        root: Verify-Templates.ps1 的本次输出目录。 / Current Verify-Templates.ps1 output directory.
        platform: 要求的本机架构。 / Required native architecture.
    Raises:
        ValueError: 来源、构建或运行检查失败。 / Package provenance, build or runtime checks failed.
        OSError: 已有输出或缺少输入。 / Reused output or missing input.
    Side effects:
        在 root 中写入缓存、日志和回执。 / Write caches, logs and receipts under root.
    """
    evidence = BRIDGE.ROOT / "artifacts" / ("communication-gallery-package-" + platform.lower())
    bridge = BRIDGE.load_json(evidence / "report.json")
    report = BRIDGE.load_json(root / "verification.json")
    commit = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=BRIDGE.ROOT, text=True, encoding="utf-8").strip()
    version = bridge["portablePreviewVersion"]
    verify_inputs(report, bridge, platform, commit)
    feeds = BRIDGE.feed_package_index(*(evidence / name for name in ("feed", "communication-feed", "stable-feed", "external-feed")))
    require(report["TemplateSHA256"] == feeds["winui.dfui.templates", BRIDGE.CORE_VERSION]["sha256"],
            "Installed template differs from the verified stable package.")
    work = root / "native-probe"
    cache = root / "native-cache"
    prepare_probe(work, cache)
    rid = "win-" + platform.lower()
    published, sources, startup = {}, {}, {}
    for row in report["Variants"]:
        variant = row["Variant"]
        directory = root / (variant + "-publish")
        startup[variant] = BRIDGE.verify_desktop_publish(directory, row["Name"], rid)
        require(row["Platform"] == platform and startup[variant][row["Name"] + ".dll"] == row["AssemblySHA256"],
                "Template image changed after publish: " + variant)
        if variant not in VARIANTS:
            require(not list(directory.glob("WinUI.DFUI.Communication*.dll")), "Unexpected communication in " + variant)
            continue
        require(row["Template"] == VARIANTS[variant], "Wrong communication template " + variant)
        source = root / variant / "Communication" / "CommunicationModule.cs"
        sources[variant] = BRIDGE.digest(shutil.copyfile(source, work / (variant + ".cs")).read_bytes())
        published[variant] = {name: BRIDGE.digest((directory / (name + ".dll")).read_bytes()) for name in ASSEMBLIES}

    # [AI-Note] 只编译生成的通讯模块，不复制 App 入口或 XAML。单独还原后比对运行时加载的三个 DLL。
    # [AI-Note] Compile only generated modules without App or XAML. Match three loaded DLLs after a separate restore.
    project = work / "TemplateProbe.csproj"
    BRIDGE.create_bridge_consumer_project(project, version, rid)
    shutil.copyfile(TOOLS / "template-communication-probe" / "Program.cs", work / "Program.cs")
    env = dict(os.environ, NUGET_PACKAGES=str(cache))
    BRIDGE.run(["dotnet", "restore", str(project), "--configfile", str(evidence / "NuGet.config"),
                "--packages", str(cache), "-p:NuGetAudit=false", "-warnaserror"], root / "native-restore.log", cwd=work, env=env)
    assets = BRIDGE.load_json(shutil.copyfile(work / "obj" / "project.assets.json", root / "native-assets.json"))
    versions = {BRIDGE.CORE: BRIDGE.CORE_VERSION, **dict.fromkeys(ASSEMBLIES, version)}
    BRIDGE.verify_consumer_assets(assets, cache, {
        name: (value, feeds[name.lower(), value.lower()]["sha512"]) for name, value in versions.items()
    })
    packages = BRIDGE.verify_assets_against_feeds(assets, cache, feeds, "Template console")
    BRIDGE.run(["dotnet", "build", str(project), "--no-restore", "-c", "Release", "-warnaserror"],
               root / "native-build.log", cwd=work, env=env)
    receipt = root / "native-observations.json"
    BRIDGE.run(["dotnet", "run", "--project", str(project), "--no-build", "-c", "Release", "--", str(receipt)],
               root / "native-run.log", cwd=work, env=env)
    runtime = BRIDGE.load_json(receipt)
    verify_runtime(runtime, platform, published)
    result = {"result": "PASS", "sourceCommit": commit, "platform": platform, "previewVersion": version,
              "scope": "generated_communication_modules_only", "winuiLaunched": False,
              "templateSha256": report["TemplateSHA256"], "sources": sources, "packages": packages,
              "desktopPublish": startup, "runtime": runtime}
    with (root / "native-template.json").open("x", encoding="utf-8") as output:
        json.dump(result, output, indent=2)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", required=True, type=Path)
    parser.add_argument("--platform", required=True, choices=("x64", "ARM64"))
    args = parser.parse_args()
    execute(args.root.resolve(strict=True), args.platform)
