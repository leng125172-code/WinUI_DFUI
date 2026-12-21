#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Verify-CommunicationApi.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-08
# 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 在临时副本中修改接口，验证 API 基线能否识别签名变化。
#                          Prove API tracking rejects source drift in disposable copies of own communication code.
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
"""在临时副本中修改接口，验证 API 基线能否识别签名变化。 / Prove API tracking rejects source drift in disposable copies of own communication code.
"""
from __future__ import annotations

import argparse
from datetime import datetime, timezone
import json
from pathlib import Path
import shutil
import subprocess
import uuid
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
IDS = tuple("WinUI.DFUI." + name for name in (
    "Communication.Abstractions", "Communication", "Communication.Simulator", "Communication.TestKit"))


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


def verify(output: Path, architecture: str) -> dict:
    """核对 Verify-CommunicationApi.py 的输入约束，检查范围包括 Shipped, Unshipped。 / Check Verify-CommunicationApi.py invariants including Shipped, Unshipped.

    Args:
        output: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        architecture: 用于区分不同运行环境的标识。 / Target identity separating runtime environments.

    Returns:
        verify 针对本次输入的结果。 / Result of verify for this input.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        运行外部进程。 / Starts an external process.
    """
    output.mkdir(parents=True, exist_ok=False)
    clone = output / "source"; clone.mkdir()
    declarations = {}
    for name in ("Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props",
                 "tools/CommunicationApi.targets", "tools/CommunicationPreview.props", "tools/LibraryAnalyzers.globalconfig"):
        target = clone / name; target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(ROOT / name, target)
    target_xml = ET.parse(clone / "tools/CommunicationApi.targets")
    reference = target_xml.find(".//PackageReference[@Include='Microsoft.CodeAnalysis.PublicApiAnalyzers']")
    require(reference is not None and reference.get("PrivateAssets") == "all", "API analyzer must remain a private build dependency.")
    for identity in IDS:
        source = ROOT / "src" / identity; destination = clone / "src" / identity; destination.mkdir(parents=True)
        project = ET.parse(source / (identity + ".csproj"))
        require(project.findtext(".//IsPackable") == "false", "Prototype API gate must not silently enable production packaging.")
        require(any(n.get("Project", "").replace("\\", "/") == "../../tools/CommunicationApi.targets" for n in project.findall("Import")),
                "Communication project must import its API gate: " + identity)
        # [AI-Note] 保留模块子目录，避免同名文件互相覆盖或把构建生成物当作源码。
        # [AI-Note] Preserve relative paths and exclude build outputs from the independent API check.
        for file in source.rglob("*"):
            relative = file.relative_to(source)
            if any(part in ("bin", "obj") for part in relative.parts) or not file.is_file():
                continue
            if file.suffix in (".cs", ".csproj") or file.name in ("PublicAPI.Shipped.txt", "PublicAPI.Unshipped.txt"):
                target = destination / relative
                target.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(file, target)
        counts = {}
        for kind in ("Shipped", "Unshipped"):
            lines = (destination / ("PublicAPI." + kind + ".txt")).read_text(encoding="utf-8-sig").splitlines()
            require(lines and lines[0] == "#nullable enable", "Nullable API header missing.")
            counts[kind] = sum(bool(line.strip()) and not line.startswith("#") for line in lines)
        require(counts["Shipped"] == 0 and counts["Unshipped"] > 0, "Draft APIs must be fully recorded as Unshipped, not falsely promoted.")
        declarations[identity] = counts
    project = clone / "src" / IDS[0] / (IDS[0] + ".csproj")
    def build(case: str, expected: str | None = None, properties: tuple[str, ...] = ()) -> dict:
        """为 Verify-CommunicationApi.py 处理 build，结果仅对应当前输入。 / Handle build for the current Verify-CommunicationApi.py inputs.

        Args:
            case: build 调用所用的 case。 / Case supplied by the caller.
            expected: 用于独立比对的预期值。 / Reference value used for comparison.
            properties: build 调用所用的 properties。 / Properties supplied by the caller.

        Returns:
            build 针对本次输入的结果。 / Result of build for this input.

        Side effects:
            运行外部进程。 / Starts an external process.
        """
        log = output / (case + ".log")
        with log.open("w", encoding="utf-8") as stream:
            result = subprocess.run(["dotnet", "build", str(project), "-c", "Release", "-p:Platform=" + architecture,
                                     "-warnaserror", "-t:Rebuild", *properties], cwd=clone, stdout=stream, stderr=subprocess.STDOUT, timeout=120)
        text = log.read_text(encoding="utf-8-sig")
        require(result.returncode == 0 if expected is None else result.returncode != 0 and expected in text,
                "API guard case did not produce its required result: " + case + "; inspect " + str(log))
        return {"case": case, "expectedDiagnostic": expected, "exitCode": result.returncode}
    cases = [build("baseline")]
    directory = project.parent
    addition = directory / "UnlistedApi.cs"
    addition.write_text("namespace WinUI.DFUI.Communication.Abstractions; public sealed class UnlistedApi { }\n", encoding="utf-8")
    cases.append(build("unlisted-public-symbol", "RS0016")); addition.unlink()
    shipped = directory / "PublicAPI.Shipped.txt"; shipped_original = shipped.read_bytes()
    with shipped.open("a", encoding="utf-8") as stream:
        stream.write("WinUI.DFUI.Communication.Abstractions.NonexistentApi\n")
    cases.append(build("missing-declared-symbol", "RS0017")); shipped.write_bytes(shipped_original)
    unshipped = directory / "PublicAPI.Unshipped.txt"; unshipped_original = unshipped.read_bytes(); unshipped.unlink()
    cases.append(build("missing-baseline", "Communication API tracking requires both Shipped and Unshipped files"))
    unshipped.write_bytes(unshipped_original)
    preview = ("-p:DfuiCommunicationPreviewPack=true",)
    valid = (*preview, "-p:DfuiCommunicationPreviewVersion=0.0.0-sdkpreview.gaaaaaaaaaaaa.n00000001",
             "-p:RepositoryCommit=" + "a" * 40, "-p:SourceRevisionId=" + "a" * 40)
    cases.append(build("sdk-preview-missing-opt-in", "requires explicit DfuiCommunicationPreviewPack=true", ("-p:IsPackable=true",)))
    cases.append(build("sdk-preview-missing-version", "require an explicit unique", preview))
    cases.append(build("sdk-preview-stable-version", "require an explicit unique", (*preview, "-p:DfuiCommunicationPreviewVersion=2.2.0")))
    cases.append(build("sdk-preview-global-identity", "identity must not be overridden", (*valid, "-p:PackageVersion=2.2.0")))
    cases.append(build("sdk-preview-version-source-prefix", "version source prefix must match", (*valid, "-p:DfuiCommunicationPreviewVersion=0.0.0-sdkpreview.gbbbbbbbbbbbb.n00000001")))
    cases.append(build("sdk-preview-source-embedding", "must not include or embed source files", (*valid, "-p:IncludeSource=true")))
    cases.append(build("sdk-preview-missing-source-commit", "requires matching explicit RepositoryCommit", (*preview, "-p:DfuiCommunicationPreviewVersion=0.0.0-sdkpreview.gaaaaaaaaaaaa.n00000001", "-p:RepositoryCommit=", "-p:SourceRevisionId=")))
    report = {"Result": "PASS", "Scope": "own_communication_draft_api_tracking_not_release_or_field", "Architecture": architecture,
              "SourceCommit": subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True, encoding="utf-8").strip(),
              "WorktreeDirty": bool(subprocess.check_output(["git", "status", "--porcelain"], cwd=ROOT)),
              "Declarations": declarations, "Cases": cases}
    (output / "report.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    return report


def main() -> None:
    """执行 Verify-CommunicationApi.py 入口流程，汇总本次运行的输出和失败状态。 / Drive Verify-CommunicationApi.py and report the outcome of this invocation.

    Side effects:
        运行外部进程。 / Starts an external process.
    """
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--platform", choices=("x64", "ARM64"), default="x64")
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    output = args.output or ROOT / "artifacts" / ("communication-api-" + datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%SZ") + "-" + uuid.uuid4().hex[:8])
    try:
        result = verify(output.resolve(), args.platform)
    except (ValueError, OSError, subprocess.SubprocessError) as error:
        parser.exit(1, "FAIL_COMMUNICATION_API_GUARD " + str(error) + "\n")
    print(json.dumps({"Result": result["Result"], "Projects": len(result["Declarations"]), "Cases": len(result["Cases"]), "Report": str(output / "report.json")}))


if __name__ == "__main__":
    main()
