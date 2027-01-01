#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Run-CommunicationReadExample.py
# 项目/模块 / Module      : Communication.ReadConsole
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-02
# 修改记录 / History     : 2027-01-02 Codex 初始创建 / Initial creation
#                          2027-01-02 Codex 分别核对首条和后续序号 / Check first and subsequent sequence numbers
#                          2027-01-02 Codex 区分包架构、进程架构、读数和释放错误 / Separate package, process, count and release failures
# 功能说明 / Description : 从本地预览包还原并运行五次只读采样
#                          Restore the local preview and read five simulated samples
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-02
# 核心职责 / Core Duty   : 在空目录中核对还原图、程序集、读数和停机结果
#                          Check the restore graph, assemblies, readings and shutdown in a fresh directory
# 关键约束 / Constraints : 只用已核验的本地包和空缓存，禁止工程引用和现场访问
#                          Use a verified local feed and an empty cache, without project references or field access
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================

"""从独立目录运行只读示例。 / Run the read-only example outside the source tree."""

import argparse
from datetime import datetime
import json
import os
from pathlib import Path
import re
import runpy
import shutil
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
SAMPLE = ROOT / "samples" / "Communication.ReadConsole"
PROJECT = SAMPLE.name + ".csproj"
CHECKS = runpy.run_path(str(ROOT / "tools" / "Verify-CommunicationPackages.py"))
require = CHECKS["require"]
load_json = CHECKS["load_json"]
digest = CHECKS["digest"]
EXPECTED = {"WinUI.DFUI.Communication" + suffix for suffix in ("", ".Abstractions", ".Simulator")}


def stage_feed(receipt: Path, report: dict, feed: Path) -> list[dict]:
    """只提供示例使用的三个预览包及本次还原的外部依赖。 / Stage the three SDK packages with their offline dependencies.

    Args:
        receipt: 已验收的包目录。 / Directory containing the package receipt.
        report: 包文件及摘要清单。 / Inventory of package files and hashes.
        feed: 新建的本地源。 / Fresh local source.
    Returns:
        同版本的三个包记录。 / Three records from one version.
    """
    require(report["result"] == "PASS" and report["explicitSdkPreviewPack"] is True and
            report["committedInputBytesVerified"] is True, "A verified SDK preview is required.")
    packages = [row for row in report["packages"] if row["id"] in EXPECTED]
    require(len(packages) == 3 and {row["id"] for row in packages} == EXPECTED and
            len({row["version"] for row in packages}) == 1, "Missing, duplicate or mixed SDK packages.")
    feed.mkdir()
    for item in packages:
        filename = item["id"] + "." + item["version"] + ".nupkg"
        require(item["file"] == filename and re.fullmatch(r"[A-Za-z0-9.-]+", filename) is not None and
                item["repositoryCommit"] == report["sourceCommit"], "Unexpected SDK package identity.")
        raw = (receipt / "feed" / filename).read_bytes()
        require(digest(raw) == item["sha256"] and CHECKS["sha512"](raw) == item["sha512"], "Changed SDK package.")
        (feed / filename).write_bytes(raw)
    # [AI-Note] 不带入测试套件或旧版 DFUI。 / Keep TestKit and older DFUI builds out of the source.
    for archive in (receipt / "cache").glob("*/*/*.nupkg"):
        if not archive.name.lower().startswith("winui.dfui."):
            shutil.copyfile(archive, feed / archive.name)
    return packages


def verify_lines(lines: list[str], architecture: str) -> None:
    """核对五次采样与释放标记。 / Check the five samples and the release marker.

    Args:
        lines: 示例的标准输出。 / Standard output from the example.
        architecture: 本次验证的目标架构。 / Expected native process architecture.
    """
    require(architecture.upper() in {"X64", "ARM64"}, "Unsupported package architecture.")
    require(bool(lines), "Missing process architecture.")
    require(lines[0] == "Simulator " + architecture.upper(),
            f"Process architecture mismatch. Expected {architecture.upper()}, received {lines[0][:40]!r}.")
    require(lines[-1] == "Released", "Missing final release marker.")
    require(len(lines) == 7, f"Expected five samples, received {len(lines) - 2}.")
    previous = None
    last_sequence = -1
    for line in lines[1:6]:
        timestamp, point, quality, value, token = line.split()
        require(re.fullmatch(r"seq=(?:0|[1-9][0-9]*)", token) is not None, "Malformed sample sequence.")
        sequence = int(token[4:])
        require(last_sequence < sequence <= 2**63 - 1, "Invalid sample order.")
        last_sequence = sequence
        require(point == "count" and quality == "Good" and value.isdecimal(), "Invalid counter reading.")
        instant = datetime.fromisoformat(timestamp)
        require(instant.tzinfo is not None and (previous is None or instant > previous), "Invalid receive time.")
        previous = instant
    require(len({line.split()[3] for line in lines[1:6]}) > 1, "The counter never advanced.")


def execute(receipt: Path, work: Path, platform: str | None = None) -> dict:
    """还原、发布并执行示例，检查实际发布的 DLL。 / Restore, publish and execute the example and check its DLLs.

    Args:
        receipt: 本地打包结果。 / Local packaging output.
        work: 与源码树分离的临时目录。 / Temporary directory outside the checkout.
        platform: 作业指定的架构，本地省略时按回执核对。 / Job target. Locally default to the receipt.
    Returns:
        可归档的程序、包和示例输出摘要。 / Source, package and console evidence for archival.
    """
    report = load_json(receipt / "report.json")
    require(platform is None or report["platform"] == platform, "The SDK receipt belongs to a different CI target.")
    feed, cache, publish = work / "feed", work / "packages", work / "out"
    packages = stage_feed(receipt, report, feed)
    version = packages[0]["version"]
    sources = {name: (SAMPLE / name).read_bytes() for name in (PROJECT, "Program.cs")}
    for name, raw in sources.items():
        (work / name).write_bytes(raw)
    config = work / "NuGet.Config"
    config.write_text("<configuration><packageSources><clear/></packageSources></configuration>", encoding="utf-8")
    env = dict(os.environ, DOTNET_CLI_HOME=str(work / "home"), NUGET_PACKAGES=str(cache),
               DOTNET_NOLOGO="1", DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE="1")
    common = ["-p:DfuiSdkVersion=" + version, "-p:Configuration=Release", "-warnaserror"]
    subprocess.run(["dotnet", "restore", PROJECT, "--configfile", str(config), "--source", str(feed),
                    "--no-http-cache", *common], cwd=work, env=env, check=True, timeout=180)
    assets = load_json(work / "obj" / "project.assets.json")
    CHECKS["verify_assets"](assets, packages, cache)
    require(set(assets["project"]["frameworks"]["net10.0"]["dependencies"]) == EXPECTED, "Unexpected direct dependency.")
    subprocess.run(["dotnet", "publish", PROJECT, "--no-restore", "--output", str(publish),
                    "--disable-build-servers", *common], cwd=work, env=env, check=True, timeout=180)
    for package in packages:
        require(digest((publish / (package["id"] + ".dll")).read_bytes()) == package["assemblySha256"],
                "The published assembly does not match the package.")
    app = publish / (SAMPLE.name + ".dll")
    result = subprocess.run(["dotnet", str(app)], cwd=publish, env=env, check=True, timeout=40,
                            stdout=subprocess.PIPE, text=True, encoding="utf-8")
    lines = result.stdout.splitlines()
    verify_lines(lines, report["platform"])
    return {"scope": "simulator_only", "sourceCommit": report["sourceCommit"], "platform": report["platform"],
            "version": version, "sources": {name: digest(raw) for name, raw in sources.items()},
            "application": digest(app.read_bytes()), "archives": {row["id"]: row["sha256"] for row in packages},
            "libraries": len(assets["libraries"]), "lines": lines, "result": "PASS"}


def main() -> None:
    """在包目录外生成新的执行记录。 / Write a fresh execution record outside the package receipt."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--receipt", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--platform", choices=("x64", "ARM64"))
    args = parser.parse_args()
    receipt, output = args.receipt.resolve(), args.output.resolve()
    require(not output.is_relative_to(receipt) and not output.exists(), "Choose a new output outside the receipt.")
    with tempfile.TemporaryDirectory(prefix="dfread-") as folder:
        work = Path(folder).resolve()
        require(not work.is_relative_to(ROOT), "Use a temporary directory outside the repository.")
        record = execute(receipt, work, args.platform)
    output.parent.mkdir(parents=True, exist_ok=True)
    with output.open("x", encoding="utf-8") as stream:
        json.dump(record, stream, indent=2)
        stream.write("\n")
    print("\n".join(record["lines"]))


if __name__ == "__main__":
    main()
