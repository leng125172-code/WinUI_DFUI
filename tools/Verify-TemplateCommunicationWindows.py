#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Verify-TemplateCommunicationWindows.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-01
# 修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
# 功能说明 / Description : 复核七套模板的生成、发布和 Win11 首屏记录。
#                          Verify generation, publication and first-window receipts for seven templates.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-01
# 核心职责 / Core Duty   : 关联命令、依赖图、发布目录、进程和截图。
#                          Link command records, dependency graphs, published bytes, processes and screenshots.
# 关键约束 / Constraints : 区分发布、加载和实际连接。只读离线记录，不执行归档中的程序。
#                          Distinguish publication, module loading and connections. Read archives offline without executing their code.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""核对公开摘要，或与受控原件交叉复核。 / Check the public summary or replay the private lab receipts."""

from __future__ import annotations

import argparse
from datetime import datetime
from io import BytesIO
from pathlib import Path
import re
import runpy
import tarfile
from xml.etree import ElementTree
from zipfile import BadZipFile, ZipFile


# 两种实窗回执共用严格 JSON、摘要与 PNG 检查。 / Share JSON, digest and PNG checks between the two window reports.
UTIL = runpy.run_path(str(Path(__file__).with_name("Verify-GalleryCommunicationWindows.py")))
check, unique, read, digest, canonical, check_png = (UTIL[key] for key in
                                                   ("check", "unique", "read", "digest", "canonical", "check_png"))
RECEIPT = Path(__file__).resolve().parents[1] / "docs/communication/evidence/templates-3d807e7/windows.json"
REV = "3d807e7b31d470fe307971678e240d809849c995"
CI = 53131719910
PREVIEW = "0.0.0-sdkpreview.g3d807e7b31d4.n857e8882"
SDK = "10.0.402"
PIN = "fac79efe96fefcd5d932b8f95bee933e528c75902d20343eb6b3b31448da9a9b"
WINDOWS = "4fc4b29518f06018a36ea9a79a7d87c4a0ee86b7ecf0c325de2eccf6afa25b09"
TEMPLATES = "abeb4e1ee41755a940a5f7ebe68165fec0763cc8bddec3008d49a19e8d0a64fd"
SOURCE = "808af8e116652725aeb28031390703f744fc8b0ea6d99a4fd478111e478e4de2"
PARTS = ["libraries", "targets", "projectFileDependencyGroups"]
VARIANTS = ("app-default", "app-demo-auth", "app-communication", "workbench-default",
            "workbench-noauth", "workbench-communication", "workbench-noauth-communication")
REFERENCE = {"app-demo-auth": "app-default", "workbench-noauth-communication": "workbench-communication"}
BASE = {"WinUI.DFUI.Core.dll", "WinUI.DFUI.Controls.dll"}
HOST = {"WinUI.DFUI.Communication.dll", "WinUI.DFUI.Communication.Abstractions.dll"}
BRIDGE = "WinUI.DFUI.Communication.DfuiBridge.dll"
SDK_REF = "Microsoft.Windows.SDK.NET.Ref/10.0.26100.57"
TEMPLATE = "WinUI.DFUI.Templates.2.2.0.nupkg"


def fingerprint(value):
    """对结构字段排序，与原图校验算法保持一致。 / Match the original graph checks with sorted JSON keys."""
    return digest(canonical(value))


def source_inputs(meta):
    """核对生成输入、传输包和依赖清单的关联。 / Link the generated inputs, transferred archive and package catalog."""
    folder = meta / "handoff"
    manifest = (folder / "sources.json").read_bytes()
    catalog = (folder / "windows-inputs.json").read_bytes()
    files = (folder / "windows-sources.zip").read_bytes()
    sources, inputs = read(manifest), read(catalog)
    check(sources["ciRun"] == CI and sources["commit"] == REV and sources["version"] == PREVIEW
          and sources["templateSha256"] == TEMPLATES and sources["archiveSha256"] == digest(files) == SOURCE
          and inputs["sourcesSha256"] == digest(manifest), "source identity")
    check(set(sources["options"]) == set(inputs["appIds"]) == set(VARIANTS)
          and len(set(inputs["appIds"].values())) == 7, "application ids")
    with ZipFile(BytesIO(files)) as archive:
        content = unique((m.filename, archive.read(m)) for m in archive.infolist() if not m.is_dir())
    check(len(content) == 122 and {k: digest(v) for k, v in content.items()} == sources["files"], "generated files")
    return sources["options"], inputs, content, digest(catalog)


def stages(root, names, windows=False):
    """校验同一主机内命令先后次序、日志及退出码。 / Validate command order on each host, logs and exit codes."""
    trace, end = {}, None
    for name in names:
        data = read((root / (name + ".json")).read_bytes())
        log = (root / (name + ".log")).read_bytes()
        code = data["exit" if windows else "code"]
        start = datetime.fromisoformat(data["started"])
        finish = datetime.fromisoformat(data["ended" if windows else "finished"])
        check((not end or end <= start) and start < finish and type(code) is int and code == 0
              and data["sha256"] == digest(log), "command receipt")
        end = finish
        trace[name] = data["arguments" if windows else "args"], log.decode("utf-8-sig"), fingerprint(data)
    check(trace["version"][0] == ["--version"] and trace["version"][1].strip() == SDK, "SDK")
    return trace, end


def generated(meta, name, selection, content):
    """核对独立安装、可选开关及生成的实际注册。 / Verify isolated installation, options and generated registrations."""
    project = "Template_" + name.replace("-", "_")
    workbench, comm = name.startswith("workbench"), name.endswith("communication")
    template = "dfui-workbench" if workbench else "dfui-app"
    choices = ["--demo-auth"] if name == "app-demo-auth" else []
    if workbench and name != "workbench-default":
        choices += ["--with-auth", "false" if "noauth" in name else "true"]
    if comm:
        choices += ["--with-communication", "--communication-version", PREVIEW]
    check(selection["options"] == choices and selection["template"] == template and selection["project"] == project
          and selection["withCommunication"] is comm and selection["withAuth"] is ("noauth" not in name), "selection")
    trace, _ = stages(meta / "generation" / name / "records", ("version", "install", "generate"))
    install, log, _ = trace["install"]
    check(install[:2] == ["new", "install"] and Path(install[2]).name == TEMPLATE
          and install[3:4] == ["--debug:custom-hive"] and len(install) == 5 and Path(install[4]).parts[-2:] == (name, "hive")
          and "dfui-app" in log and "dfui-workbench" in log, "template install")
    args = trace["generate"][0]
    check(args[:5] == ["new", template, "-n", project, "-o"] and Path(args[5]).name == name and
          args[6:] == ["--debug:custom-hive", install[4], "--no-update-check", *choices], "template generate")
    app = content[f"{name}/App.xaml.cs"].decode("utf-8-sig")
    xml = ElementTree.fromstring(content[f"{name}/{project}.csproj"])
    refs = unique((r.attrib["Include"] + ".dll", r.attrib["Version"]) for r in xml.iter("PackageReference")
                  if r.attrib.get("Include", "").startswith("WinUI.DFUI.Communication"))
    module = content.get(f"{name}/Communication/CommunicationModule.cs")
    check((module is not None) is comm and ("builder.Services.AddTemplateCommunication();" in app) is comm
          and refs == ({k: f"[{PREVIEW}]" for k in HOST | {BRIDGE}} if comm else {}), "module references")
    if comm:
        flags = re.findall(rb"options\.Enable(\w+) = (\w+);", module)
        check(unique(flags) == {k: b"false" for k in (b"Connections", b"Polling", b"Writes")}, "disabled defaults")
    return fingerprint([row[2] for row in trace.values()])


def windows_stages(records):
    """保留严格编译、发布与分阶段日志约束。 / Require strict builds, publication and separate stage logs."""
    names = ("version", "restore", "build", "publish")
    required = {n + ext for n in names for ext in (".json", ".log")}
    required |= {"reclaimable.json", "result.json", "publish-files.json", "project.assets.json", "packages.json"}
    paths = list(records.iterdir())
    check({p.name for p in paths} == required and all(p.is_file() and not p.is_symlink() for p in paths), "records")
    trace, end = stages(records, names, windows=True)
    flags = {"-p:Platform=x64", "-p:Configuration=Release", "-warnaserror", "-p:SelfContained=false",
             "-p:WindowsSdkPackageVersion=10.0.26100.57", "-p:EnableRuntimePackDownload=false"}
    for stage in names[1:]:
        args, log, _ = trace[stage]
        check(args[0] == stage and flags.issubset(args) and ("--no-restore" in args) == (stage != "restore")
              and ("--no-build" in args) == (stage == "publish"), "Windows options")
        if stage == "build":
            check(re.findall(r"(?m)^\s*(\d+) (Warning|Error)\(s\)", log) == [("0", "Warning"), ("0", "Error")], "build")
    return fingerprint([row[2] for row in trace.values()]), end


def read_windows(batch):
    """每个目录只接受五个同一进程的窗口文件。 / Group exactly five artifacts per process."""
    raw = (batch / "sessions-7.tar").read_bytes()
    check(digest(raw) == WINDOWS, "window archive")
    with tarfile.open(fileobj=BytesIO(raw), mode="r:") as archive:
        files = unique((m.name, archive.extractfile(m).read()) for m in archive if m.isfile())
    grouped = {}
    for path, data in files.items():
        session, name = path.split("/")
        grouped.setdefault(session, {})[name] = data
    check(len(grouped) == 7 and all(set(row) == {"application.txt", "exit.txt", "loaded.json", "window.json", "window.png"}
                                    for row in grouped.values()), "window artifacts")
    return unique((read(row["loaded.json"])["variant"], row) for row in grouped.values())


def check_window(files, name, project, published, end):
    """按启动标记、进程号和摘要匹配首屏。 / Match the first window to its launch marker, PID and loaded bytes."""
    pid, variant, marker = files["application.txt"].decode("utf-8-sig").split()
    code, closed = files["exit.txt"].decode("utf-8-sig").split()
    loaded, ui = read(files["loaded.json"]), read(files["window.json"])
    start, opened, observed, stopped = map(datetime.fromisoformat, (loaded["start"], marker, loaded["utc"], closed))
    check(variant == loaded["variant"] == name and int(pid) == loaded["process"] == ui["pid"] > 0
          and loaded["session"] > 0 and end <= start <= opened < observed < stopped and code == "0", "process")
    check(loaded["responding"] is True and loaded["tcp"] == loaded["udp"] == 0, "snapshot")
    modules = loaded["loaded"]
    wanted = BASE | {project + ".exe", project + ".dll"}
    if name.endswith("communication"):
        wanted |= HOST
    check(modules == {k: published[k] for k in wanted}, "loaded DLL set")
    runtime = {k: v["sha256"] for k, v in loaded["runtime"].items()}
    check(runtime.keys() == {"Microsoft.UI.Xaml.dll", "coreclr.dll", "hostfxr.dll"}
          and all(re.fullmatch("[a-f0-9]{64}", v) for v in runtime.values()), "runtime hashes")
    check(ui["app_name"] == project + ".exe" and ui["elements_complete"] is True and ui["truncated"] is False
          and ui["total_element_count"] == ui["returned_element_count"] == ui["element_count"] and ui["window_id"] > 0,
          "window identity")
    w, h = ui["screenshot_width"], ui["screenshot_height"]
    check((w, h) == (ui["window_bounds"]["width"], ui["window_bounds"]["height"]), "frame mismatch")
    check_png(files["window.png"], w, h)
    ids = set(re.findall(r"\bid=([A-Za-z0-9_]+)", ui["tree_markdown"]))
    login = {"LoginAccountBox", "LoginPasswordBox", "LoginSubmitButton", "LoginAgreementCheck"}
    home = {"HomeIntro", "RunSampleTask", "HomeRoute", "MonitorRoute", "SettingsRoute"}
    if "noauth" in name:
        check(home <= ids and not login & ids, "workbench window")
        view = "Workbench"
    else:
        check(login <= ids and not home & ids, "login window")
        view = "Login"
    return dict(pid=int(pid), exitCode=int(code), view=view, pixels=[w, h], elements=ui["element_count"],
                tcp=loaded["tcp"], udp=loaded["udp"], loaded=sorted(modules), runtimeSha256=fingerprint(runtime),
                loadedSha256=fingerprint(modules), uiSha256=digest(files["window.json"]), pngSha256=digest(files["window.png"]))


def check_graph(records, inputs, name, ci):
    """比对 CI 的依赖图及本机还原包清单。 / Match CI graph sections and the restored package catalog."""
    raw = (records / "project.assets.json").read_bytes()
    graph = read(raw)
    baseline = REFERENCE.get(name, name)
    original = read(ci.read(f"x64/{baseline}-assets.json"))
    check(all(graph[k] == original[k] for k in PARTS), "x64 graph")
    wanted = inputs["graphs"]["on" if name.endswith("communication") else "off"]
    check(graph["libraries"].keys() == wanted.keys() and all(
        r["type"] == "package" and r["sha512"] == wanted[k] for k, r in graph["libraries"].items()), "restore")
    inventory = unique((r["id"] + "/" + r["version"], r) for r in inputs["packages"])
    packages = unique((row["id"], row) for row in read((records / "packages.json").read_bytes()))
    check(packages.keys() == wanted.keys() | {SDK_REF}, "package coverage")
    for key, package in packages.items():
        ref = inventory[key]
        check(package["sha256"] == ref["sha256"] and package["source"] == ref["folder"] and package["contentHash"]
              and (key == SDK_REF or package["contentHash"] == wanted[key]), "package identity")
    expected = {inventory[k]["id"] + ".dll": inventory[k]["assembly"] for k in wanted if "assembly" in inventory[k]}
    return (dict(baseline=baseline, graph=fingerprint({k: graph[k] for k in PARTS}), assets=digest(raw),
                 libraries=len(wanted)), expected)


def published_bytes(folder, records, expected):
    """逐项核对发布目录内容以及框架 DLL 来源。 / Compare the full published tree and origin of framework DLLs."""
    manifest = read((records / "publish-files.json").read_bytes())
    check(not folder.is_symlink() and folder.is_dir(), "publish directory")
    files = list(folder.rglob("*"))
    check(not any(item.is_symlink() for item in files), "publication link")
    check({item.relative_to(folder).as_posix(): digest(item.read_bytes()) for item in files if item.is_file()} == manifest,
          "published bytes")
    check(expected == {k: v for k, v in manifest.items()
                       if "/" not in k and k.startswith("WinUI.DFUI.") and k.endswith(".dll")}, "published DLLs")
    return manifest


def replay(batch, name, selection, inputs, generation, ci, files):
    """逐项核对发布回执与独立启动。 / Verify the publication record separately from the launch evidence."""
    folder = batch / name
    records = folder / "records"
    stages_sha, end = windows_stages(records)
    graph, expected = check_graph(records, inputs, name, ci)
    manifest = published_bytes(folder / "pub", records, expected)
    project = selection["project"]
    result = read((records / "result.json").read_bytes())
    # [AI-Note] 发布程序没有启动窗口，进程证据来自另一份归档。
    # [AI-Note] Publication did not start an app. Require an independent process record.
    check(result["result"] == "PASS" and result["run"] == CI and result["commit"] == REV
          and result["preview"] == PREVIEW and result["archive"] == SOURCE and result["sdk"] == SDK
          and result["variant"] == name and result["project"] == project and result["appId"] == inputs["appIds"][name]
          and result["communication"] is selection["withCommunication"] and result["launchPerformed"] is False
          and result["applicationSha256"] == manifest[project + ".dll"] and result["publishFiles"] == len(manifest)
          and result["rid"] == "win-x64" and result["platform"] == "x64" and result["configuration"] == "Release"
          and result["assets"] == graph["assets"] and result["libraries"] == graph["libraries"]
          and result["sdkDownloads"] == 1, "publication record")
    review = read((batch / (name + "-review.json")).read_bytes())
    check(review["rawWindows"] is True and review["checkedSections"] == PARTS and
          review["records"] == {name: dict(graph, windowsRecords=True, publishedBytesVerified=True, files=len(manifest))},
          "independent comparison")
    return dict(variant=name, communication=selection["withCommunication"], generationSha256=generation, **graph,
                stagesSha256=stages_sha, files=len(manifest), published=sorted(expected),
                publishedSha256=fingerprint(manifest), appDllSha256=manifest[project + ".dll"],
                appExeSha256=manifest[project + ".exe"], window=check_window(files, name, project, manifest, end))


def collect(lab):
    """读取离线交接目录与独立窗口归档，禁止执行归档内容。 / Read the handoff and window archives as data only."""
    meta, batch = lab / "templates745", lab / "win-templates-745"
    options, inputs, content, catalog = source_inputs(meta)
    windows = read_windows(batch)
    archive = (meta / "ci745/windows-template-verification.zip").read_bytes()
    check(digest(archive) == "7082d7baa4fc4cfd6e3ede4639881ab7615db15d23a0935ee1037636d9bb39e5", "CI archive")
    launcher = (batch / "TemplateLaunch745.cs").read_bytes()
    cases = re.findall(r'case "([a-z-]+)":\s+dll = "([a-f0-9]{64})"\s*;\s+exe = "([a-f0-9]{64})"\s*;',
                       launcher.decode("utf-8-sig"))
    targets = unique((name, (dll, exe)) for name, dll, exe in cases)
    check(targets.keys() == windows.keys() == set(VARIANTS), "launcher cases")
    rows = []
    with ZipFile(BytesIO(archive)) as ci:
        for name in VARIANTS:
            generation = generated(meta, name, options[name], content)
            row = replay(batch, name, options[name], inputs, generation, ci, windows[name])
            check(targets[name] == (row["appDllSha256"], row["appExeSha256"]), "launcher target")
            rows.append(row)
    return dict(commit=REV, ciRun=CI, preview=PREVIEW, sdk=SDK, configuration="Release", rid="win-x64",
                templateSha256=TEMPLATES, sourceSha256=SOURCE, catalogSha256=catalog, windowsSha256=WINDOWS,
                ciSha256=digest(archive), scriptSha256=digest((meta / "handoff/Invoke-Templates745-v2.ps1").read_bytes()),
                launcherSourceSha256=digest(launcher),
                signInTested=False, bridgeObserved=False, hardware=False, fieldWrites=False, variants=rows)


def validate(report):
    """检查公开摘要中的组合、差异和实际加载范围。 / Verify variants, module differences and observed load scope."""
    check(all(report[k] is False for k in ("signInTested", "bridgeObserved", "hardware", "fieldWrites")), "scope")
    check(report["commit"] == REV and report["ciRun"] == CI and report["preview"] == PREVIEW
          and report["sdk"] == SDK and report["rid"] == "win-x64" and report["configuration"] == "Release"
          and report["templateSha256"] == TEMPLATES and report["windowsSha256"] == WINDOWS
          and report["sourceSha256"] == SOURCE, "batch identity")
    rows = report["variants"]
    check(tuple(r["variant"] for r in rows) == VARIANTS, "variant set")
    check(len({r["window"]["runtimeSha256"] for r in rows}) == 1, "runtime identity")
    for key in ("pid", "uiSha256", "pngSha256", "loadedSha256"):
        check(len({r["window"][key] for r in rows}) == 7, "distinct observations")
    for key in ("generationSha256", "stagesSha256", "appDllSha256", "appExeSha256"):
        check(len({r[key] for r in rows}) == 7, "distinct builds")
    check(len({r["graph"] for r in rows}) == 2 and all(
        len({r["graph"] for r in rows if r["communication"] is option}) == 1 for option in (True, False)), "graphs")
    for row in rows:
        name = row["variant"]
        module = name.endswith("communication")
        workbench, direct = name.startswith("workbench"), "noauth" in name
        check(row["communication"] is module and row["baseline"] == REFERENCE.get(name, name), "options")
        check(row["libraries"] == (55 if module else 52) and row["files"] == 377 + int(workbench) + 3 * int(module),
              "publication sizes")
        check(row["published"] == sorted(BASE | HOST | {BRIDGE} if module else BASE), "published modules")
        window = row["window"]
        project = "Template_" + name.replace("-", "_")
        expected = BASE | {project + ".exe", project + ".dll"}
        check(window["loaded"] == sorted(expected | HOST if module else expected), "window modules")
        check(window["view"] == ("Workbench" if direct else "Login") and window["elements"] == (23 if direct else 25)
              and window["pixels"] == ([1186, 793] if workbench else [1086, 753]), "window controls")
        check(window["exitCode"] == window["tcp"] == window["udp"] == 0, "exit and socket snapshot")
    check(fingerprint(report) == PIN, "summary identity")


def main():
    """默认检查公开回执，实验室重放另需原件。 / Validate the public record by default, with optional private replay."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--lab", type=Path, help="两份实验室目录的上级目录 / parent of both lab directories")
    args = parser.parse_args()
    data = read(RECEIPT.read_bytes())
    validate(data)
    if args.lab:
        check(canonical(collect(args.lab)) == canonical(data), "raw replay")
    print("PASS", "lab replay" if args.lab else "summary only", "7 templates, 5 login windows, 2 direct workbenches")


if __name__ == "__main__":
    # [AI-Note] 公开日志不回显本机路径或原始数据。
    # [AI-Note] Keep machine paths and raw content out of public logs.
    try:
        main()
    except (ValueError, OSError, KeyError, TypeError, IndexError, BadZipFile, tarfile.TarError,
            ElementTree.ParseError) as exc:
        raise SystemExit(f"Template evidence rejected ({type(exc).__name__})") from None
