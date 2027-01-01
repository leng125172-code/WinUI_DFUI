#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : verify.py
# 项目/模块 / Module      : WinUI.DFUI / Communication CI 7b535b2
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-01
# 修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
# 功能说明 / Description : 逐份复核 7b535b2 的公开通讯预览包和 Windows 运行回执。
#                          Verify public communication previews and Windows runtime receipts for 7b535b2.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-01
# 核心职责 / Core Duty   : 区分实际消费、交叉发布、模板模块与原生首窗证据。
#                          Separate real consumption, cross-publishing, template modules and native first windows.
# 关键约束 / Constraints : 只读指定公开归档，不联网、不解包到磁盘、不执行产物。
#                          Read public archives only. No network, extraction to disk or execution of artifacts.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""离线复算三次 CI 的指定原件。 / Recompute selected evidence from three CI runs offline."""

import argparse
from base64 import b64encode
from contextlib import ExitStack
from hashlib import file_digest, sha256, sha512
from io import BytesIO
import json
from pathlib import Path
import re
from xml.etree import ElementTree
from zipfile import ZipFile

COMMIT = "7b535b23ffd10105c8965f35aa2abf2e7e3547ed"
RUNS = {"312": 53152561903, "747": 53152561954, "748": 53152625835}
VERSION = "0.0.0-sdkpreview.g7b535b23ffd1."
CORE = "WinUI.DFUI.Communication"
IDS = tuple(CORE + part for part in (".Abstractions", "", ".Simulator", ".TestKit"))
BRIDGE = CORE + ".DfuiBridge"
VARIANTS = {"app-communication", "workbench-communication"}
PIN = "81002605be7253e8abed8bd270e26f17db6ab2eff210232da22020f546bb8e1c"


def require(condition, reason):
    """拒绝任一不符，优化模式同样抛出异常。 / Raise ValueError on a mismatch even in optimized mode."""
    if not condition:
        raise ValueError(reason)


def match(record, **expected):
    """比较有类型的预期字段，拒绝布尔值冒充计数。 / Compare typed fields. Reject booleans as counts."""
    for key, wanted in expected.items():
        require(json.dumps(record[key], sort_keys=True) == json.dumps(wanted, sort_keys=True), key)


def digest(data):
    """返回输入字节的 SHA-256。 / Return SHA-256 for the input bytes."""
    return sha256(data).hexdigest()


def read(z, name):
    """读取指定 JSON 成员，缺失即失败。 / Read a required JSON member or fail."""
    return json.loads(z.read(name))


def load(cache, catalog, stack):
    """按 GitHub 回执读取 17 个原件，返回由调用方管理的只读归档。
    Open 17 archives under the caller's exit stack. Reject invalid identities or bytes before reading members.
    """
    archives = {}
    for number, run in RUNS.items():
        folder = cache / number
        manifest = json.loads((folder / "source.json").read_bytes())
        require(len(manifest) == len(catalog[number]), "inventory")
        for item in manifest:
            name = item["name"]
            row = catalog[number][name]
            match(item["workflow_run"], id=run, head_sha=COMMIT, repository_id=1478592151,
                  head_repository_id=1478592151)
            match(item, id=row["artifact"], size_in_bytes=row["bytes"], digest="sha256:" + row["sha256"])
            # [AI-Note] 只读取摘要中登记的完整 ZIP，校验后继续使用同一文件句柄。
            # [AI-Note] Read only listed complete ZIPs. Reuse the verified file handle.
            path = folder / (name + ".zip")
            require(path.is_file() and not path.is_symlink() and path.stat().st_size == row["bytes"], "file")
            stream = stack.enter_context(path.open("rb"))
            require(file_digest(stream, "sha256").hexdigest() == row["sha256"], "archive digest")
            stream.seek(0)
            z = stack.enter_context(ZipFile(stream))
            key = number + "/" + name
            require(key not in archives and len(set(z.namelist())) == len(z.namelist()) and z.testzip() is None,
                    "duplicate member or CRC")
            archives[key] = z
    require(len(archives) == 17, "archive count")
    return archives


def package(z, item, version):
    """核对包与符号包的标识、依赖、程序集和 PDB，返回文件摘要。
    Check package and symbol identity, dependencies, assembly and PDB. Return digests.
    """
    name = item["id"]
    match(item, version=version, repositoryCommit=COMMIT)
    outputs = {}
    for ext, key, archive_key, payload, payload_key in (
            ("nupkg", "file", "sha256", "dll", "assemblySha256"),
            ("snupkg", "symbolFile", "symbolSha256", "pdb", "pdbSha256")):
        filename = f"{name}.{version}.{ext}"
        require(item[key] == filename, "package name")
        entries = [k for k in z.namelist() if k.endswith("/" + filename)]
        require(len(entries) == 1, "package file")
        data = z.read(entries[0])
        outputs[ext] = digest(data)
        require(outputs[ext] == item[archive_key], "package digest")
        if ext == "nupkg":
            require(b64encode(sha512(data).digest()).decode("ascii") == item["sha512"], "restore digest")
        with ZipFile(BytesIO(data)) as nuget:
            meta = ElementTree.fromstring(nuget.read(name + ".nuspec")).find("{*}metadata")
            require(meta.findtext("{*}id") == name and meta.findtext("{*}version") == version and
                    meta.find("{*}repository").get("commit") == COMMIT and nuget.testzip() is None, "nuspec")
            if ext == "nupkg":
                deps = {n.get("id"): n.get("version") for n in meta.findall(".//{*}dependency")}
                require(deps == item["dependencies"], "dependencies")
            tfm = "net10.0-windows10.0.26100" if name == BRIDGE else "net10.0"
            outputs[payload] = digest(nuget.read(f"lib/{tfm}/{name}.{payload}"))
            require(outputs[payload] == item[payload_key], "package member")
    return outputs


def assets(z, member, count, expected=None):
    """从还原记录返回包清单，拒绝项目引用、非包项或摘要偏差。
    Return the restored library map. Reject project references, non-package dependencies or digest drift.
    """
    data = z.read(member)
    project = json.loads(data)
    libraries = project["libraries"]
    require((expected is None or digest(data) == expected) and len(libraries) == count and
            all(n["type"] == "package" for n in libraries.values()) and
            all(not p.get("projectReferences") for p in project["project"]["restore"]["frameworks"].values()),
            "restore")
    return libraries


def cycles(z, prefix, report, arch):
    """从两台 Host 的逐轮记录重算停机、在途终止和会话释放。 / Recount both Hosts' stops, aborts and releases per cycle."""
    match(report, Result="PASS", ProcessArchitecture=arch, RequestedCycles=20, RecordedCycles=20,
          CompletedCycles=20, HostsPerCycle=2, DevicesPerHost=20, PointsPerDevice=100, ResourcesReleased=True,
          ReleaseStateUnknown=False, CommandsBalanced=True, HeldWriteCycles=10, stoppedEarly=False, Failure=None)
    match(read(z, prefix + "progress.json"), State="Completed", Result="PASS", CompletedCycles=20)
    rows = [json.loads(line) for line in z.read(prefix + "cycles.jsonl").splitlines()]
    totals = dict(CreatedSessions=0, DisposedSessions=0, Accepted=0, Acknowledged=0, Indeterminate=0)
    require(len(rows) == 20, "cycle count")
    for i, row in enumerate(rows, 1):
        match(row, Cycle=i, Isolated=True, UntilAbort=i % 2 == 0, QuietAfterDispose=True, Failure=None)
        for host in ("A", "B"):
            held = row["UntilAbort"] and host == "A"
            writes = 21 if host == "B" or held else 20
            value = row[host]
            match(value, Released=True, Failure=None, ActiveOperations=0, CreatedSessions=20, DisposedSessions=20,
                  HeldOwnershipVerified=held, StopWaitOutcome="Canceled" if held else "NotRequested",
                  Accepted=writes, Acknowledged=writes - int(held), Indeterminate=int(held))
            require(len(value["Counts"]) == 11 and all(type(n) is int and n == 0 for n in value["Counts"].values()),
                    "remaining work")
            for key in totals:
                totals[key] += value[key]
    match(report, **{k if k.endswith("Sessions") else k + "Commands": n for k, n in totals.items()})
    return totals


def short_load(z, prefix, report, arch):
    """只计模拟短测。核对采样、五条指令和释放，不计长稳资格。
    Count simulation only. Check samples, five commands and release. Exclude endurance qualification.
    """
    match(report, Result="PASS", Mode="software_simulation_only_no_vendor_or_field", RequestedSeconds=5,
          ProcessArchitecture=arch, Devices=20, PointsPerDevice=100, NominalPollIntervalMilliseconds=100,
          ResourcesReleased=True, SubscriptionAccountingBalanced=True, FinalLeases=0, ResourceRows=6,
          AcceptedCommands=5, AcknowledgedCommands=5, CommandReceipts=5,
          EightHourResourceQualification="NOT_RUN_DURATION_BELOW_8H_OR_INCOMPLETE")
    match(read(z, prefix + "progress.json"), State="Completed", Result="PASS", ActualSeconds=report["ActualSeconds"])
    match(report["FinalIo"], Active=0, Waiting=0)
    match(report["FinalCommandCapacity"], Outstanding=0, OutstandingBytes=0)
    match(report["FinalSampleHub"], Closed=True, Streams=0, Subscriptions=0, ReservedBufferBytes=0)
    commands = [json.loads(line) for line in z.read(prefix + "command-receipts.jsonl").splitlines()]
    samples = [json.loads(line) for line in z.read(prefix + "resources.jsonl").splitlines()]
    require(5 <= report["ActualSeconds"] < 6 and len(samples) == 6 and
            len({c["OperationId"] for c in commands}) == len(commands) == 5 and
            all(c["Stage"] == "Acknowledged" for c in commands), "command receipts")
    match(samples[-1], CommandsAccepted=5, CommandsAcknowledged=5, Receipts=5)
    return dict(runtime=report["DotnetVersion"], seconds=report["ActualSeconds"], acknowledged=len(commands))


def consumer(z, arch, token, prefix):
    """将消费者报告关联到本轮四个包、合同测试和独立进程输出。
    Bind the consumer report to four same-run packages, contract tests and separate process outputs.
    """
    report = read(z, prefix + "report.json")
    match(report, result="PASS", sourceCommit=COMMIT, sourceCommitBaseline=COMMIT, worktreeDirty=False,
          executionPlatform="win-" + arch.lower(), packageBuildMode="actual_sdk_project_pack",
          freshSdkContractRunnerExecuted=True, committedInputBytesVerified=True, explicitSdkPreviewPack=True,
          stableApiPromoted=False, defaultProductionPackagingUnchanged=True)
    contract = z.read(prefix + "logs/sdk-contract-tests.log").decode("utf-8-sig")
    counts = {k: int(n) for k, n in re.findall(r"\b(total|failed|succeeded|skipped):\s*(\d+)", contract)}
    match(report, sdkContractTests=counts)
    match(counts, total=544, succeeded=544, skipped=0, failed=0)
    build = z.read(prefix + "logs/strict-source-build.log").decode("utf-8-sig")
    require(re.findall(r"\d+ (?:Warning|Error)\(s\)", build) == ["0 Warning(s)", "0 Error(s)"], "strict build")
    for k, suffix in {"consumer": "runtime-", "shortLoad": "load/", "lifecycle": "lifecycle/",
                      "pdbSourceChecksums": "pdb-"}.items():
        match(report, **{k: read(z, prefix + suffix + "report.json")})
    match(report["pdbSourceChecksums"], Result="PASS", SourceCommit=COMMIT, ProcessArchitecture=arch)
    checked = report["pdbSourceChecksums"]["Packages"]
    require({p["Id"] for p in checked} == set(IDS) and all(p["Failure"] is None for p in checked) and
            sum(p["TrackedDocuments"] for p in checked) == 160, "PDB documents")
    negative = read(z, prefix + "pdb-negative-report.json")
    match(negative, Result="FAIL", SourceCommit=COMMIT, ProcessArchitecture=arch)
    require([p["Failure"] for p in negative["Packages"]] == ["CommittedSourceChecksumMismatch", None, None, None],
            "PDB counterexample")
    live = report["consumer"]
    match(live, Result="PASS", Mode="software_simulation_only", ProcessArchitecture=arch, OsArchitecture=arch,
          Generation=2, Writes=3, ResourcesReleased=True, ColdRegistration=True, OldOperationNotReplayed=True,
          QueryGenerationChecked=True, OptionalFailureIsolated=True)
    require(len(live["ReleasedCounts"]) == 6 and not any(live["ReleasedCounts"].values()), "release")
    version = VERSION + token
    packages = {p["id"]: package(z, p, version) for p in report["packages"]}
    require(len(packages) == len(live["Assemblies"]) == 4 and set(packages) == set(IDS), "portable set")
    modules = {p["File"]: p for p in live["Assemblies"]}
    # [AI-Note] 312 只保留运行回执和包，另两份保留还原清单与发布 DLL。
    # [AI-Note] Run 312 retained the receipts and packages. The other two also retained assets and published DLLs.
    if not prefix:
        restored = assets(z, "consumer/obj/project.assets.json", 32)
    for item in report["packages"]:
        name = item["id"]
        file = name + ".dll"
        match(modules[file], Sha256=packages[name]["dll"], LoadedFromApplicationDirectory=True,
              InformationalVersion=version + "+" + COMMIT)
        if not prefix:
            match(restored[name + "/" + version], sha512=item["sha512"])
            require(digest(z.read("publish/" + file)) == packages[name]["dll"], "published library")
    return dict(token=token, arch=arch, sdk=report["sdkVersion"], contracts=counts["succeeded"], writes=live["Writes"],
                trackedPdbDocuments=sum(p["TrackedDocuments"] for p in checked),
                load=short_load(z, prefix + "load/", report["shortLoad"], arch),
                cycles=cycles(z, prefix + "lifecycle/", report["lifecycle"], arch),
                publishedDllsChecked=0 if prefix else 4, packages=packages)


def image(data, arch):
    """核验原生启动文件的 PE 机器类型，返回内容摘要。 / Validate native PE machine type and return its digest."""
    offset = int.from_bytes(data[60:64], "little")
    machine = {"X64": b"\x64\x86", "Arm64": b"\x64\xaa"}[arch]
    require(data[:2] == b"MZ" and offset >= 64 and data[offset:offset+6] == b"PE\0\0" + machine, "machine")
    return digest(data)


def bridge(z, core_zip, core):
    """核对桥接消费者及两个发布命令的独立还原，返回同一令牌下的包身份。
    Check bridge execution and both desktop restores. Return identities for the same preview token.
    """
    report = read(z, "report.json")
    token, arch = core["token"], core["arch"]
    match(report, result="PASS", sourceCommit=COMMIT, portablePreviewVersion=VERSION + token, sdkVersion=core["sdk"],
          productionPackagingUnchanged=True, stableApiPromoted=False)
    match(report["communicationEvidence"], reportSha256=digest(core_zip.read("report.json")), packageCount=4)
    for step in ("bridge", "consumer"):
        log = z.read("logs/" + step + "-build.log").decode("utf-8-sig")
        require(re.findall(r"\d+ (?:Warning|Error)\(s\)", log) == ["0 Warning(s)", "0 Error(s)"], "bridge build")
    match(report["stableCore"], id="WinUI.DFUI.Core", version="2.2.0")
    match(report["bridgePackage"], id=BRIDGE)
    match(report, pdbSourceChecksums=read(z, "pdb-report.json"))
    match(report["pdbSourceChecksums"], Result="PASS", TrackedDocuments=24, Failure=None)
    bundle = package(z, report["bridgePackage"], VERSION + token)
    expected = core["packages"] | {BRIDGE: bundle}
    runtime = read(z, "consumer-runtime.json")
    match(runtime, Result="PASS", ProcessArchitecture=arch, SamplesObserved=2, TrendAccepted=2, TrendGaps=1,
          AlarmApplied=1, TrendPoints=2, AlarmEntries=1)
    match(report["consumer"], mode="package_only_observability_runtime", runtime=runtime)
    match(report["demo"], autoConnect=False, writesEnabled=False, fieldAccepted=False)
    for key in ("consumer", "demo", "gallery"):
        entry = report[key]
        app = "WinUI.DFUI." + key.title()
        is_app = key != "consumer"
        path = key + "-build/obj/" + app if is_app else "consumer/obj"
        match(entry, projectReferenceCount=0, verifiedPackageCount=66 if is_app else 40)
        packages = assets(z, path + "/project.assets.json", entry["verifiedPackageCount"], entry["assetsSha256"])
        match(packages[BRIDGE + "/" + VERSION + token], sha512=report["bridgePackage"]["sha512"])
        if is_app:
            match(entry, runtimeIdentifier="win-" + arch.lower())
            for ext in (".exe", ".dll"):
                data = z.read(key + "-publish/" + app + ext)
                value = image(data, arch) if ext == ".exe" else digest(data)
                require(value == entry["startupSha256"][app + ext], "desktop startup")
            for name in (CORE, IDS[0], IDS[2], BRIDGE):
                match(entry["ownPackages"][name], version=VERSION + token, sha256=expected[name]["nupkg"])
                require(entry["librarySha256"][name + ".dll"] == expected[name]["dll"], "preview binding")
    return dict(token=token, core220ReportSha256=report["stableCore"]["sha256"], package=bundle,
                console=runtime, desktop="publish_only")


def matrix(z, folder, platform, token):
    """逐个检查模板资产与包，返回十项发布记录。 / Verify template assets and package bindings. Return all ten builds."""
    report = read(z, folder + "verification.json")
    match(report, Result="PASS", Platform=platform, PackageVersion="2.2.0", CommunicationPackageVersion=VERSION+token,
          IndependentProjectCount=10, CommunicationProjectCount=2, LocalMappedFeeds=True, FreshPackageCaches=True)
    entries = {item["Variant"]: item for item in report["Variants"]}
    require(len(entries) == len(report["Variants"]) == 10 and
            {k for k, v in entries.items() if v["Communication"]} == VARIANTS, "template set")
    for name, row in entries.items():
        libraries = assets(z, folder + name + "-assets.json", row["VerifiedPackageCount"], row["AssetsSHA256"])
        for item in row["PackageChecks"]:
            match(libraries[item["Package"]], sha512=item["SHA512"])
            match(item, RuntimeMatched=True)
        actual = {k for k in libraries if k.startswith(CORE)}
        expected = {key + "/" + VERSION + token for key in (CORE, IDS[0], BRIDGE)}
        require(actual == (expected if name in VARIANTS else set()), "template dependencies")
    return entries


def templates(z, prefix, arch, token, expected):
    """区分原生控制台模块与交叉发布。只返回实际进程的通讯程序集摘要。
    Distinguish console probes from cross-published images. Return only modules loaded by the process.
    """
    report = read(z, prefix + "native-template.json")
    observed = read(z, prefix + "native-observations.json")
    platform = "ARM64" if arch == "Arm64" else "x64"
    match(report, result="PASS", sourceCommit=COMMIT, platform=platform, previewVersion=VERSION+token,
          scope="generated_communication_modules_only", winuiLaunched=False, runtime=observed,
          templateSha256=read(z, prefix + "verification.json")["TemplateSHA256"])
    match(observed, windows=True, process=arch, os=arch)
    require(len(observed["modules"]) == 2 and {m["variant"] for m in observed["modules"]} == VARIANTS, "modules")
    for row in observed["modules"]:
        match(row, state="Disabled", devices=0, EnableConnections=False, EnablePolling=False,
              EnableWrites=False, released=True)
    assets(z, prefix + "native-assets.json", 40)
    rows = matrix(z, prefix, platform, token)
    for variant, row in rows.items():
        require(row["AssemblySHA256"] in report["desktopPublish"][variant].values(), "template assembly")
        if variant in VARIANTS:
            for check in row["PackageChecks"]:
                name = check["Package"].split("/")[0]
                if name.startswith(CORE):
                    require(check["AssemblySHA256"] == observed["loaded"][name], "module hash")
    if prefix:
        matrix(z, "ARM64/", "ARM64", token)
    # [AI-Note] 748 的 x64 模板另有令牌，不能借用 ARM64 包或 747 的包作为原件。
    # [AI-Note] The x64 templates in 748 have a separate token. Never substitute ARM64 or run 747 packages.
    if expected:
        for name, value in expected.items():
            require(value["dll"] == observed["loaded"][name] and
                    value["nupkg"] == report["packages"][name]["sha256"], "template package")
    return dict(token=token, process=arch, template=report["templateSha256"], loaded=observed["loaded"],
                checkedAgainstPackages=bool(expected), nativeBuilds=len(rows), crossBuilds=10 if prefix else 0)


def windows(z, bridge_zip, modules):
    """检查独立的首窗事件和释放，仅返回构建号及状态。 / Match first-window events and release. Omit process identities."""
    report = read(z, "native-windows.json")
    console = read(z, "native-template.json")
    match(report, result="PASS", sourceCommit=COMMIT, winuiLaunched=True, bridgeIdentityOnly=True, platform="ARM64",
          previewVersion=VERSION + modules["token"], scope="generated_winui_first_windows",
          consoleSha256=digest(z.read("native-template.json")), bridgeReportSha256=digest(bridge_zip.read("report.json")),
          templateSha256=modules["template"])
    require(set(report["windows"]) == VARIANTS, "native window set")
    ids, result = set(), {}
    for key, proof in sorted(report["windows"].items()):
        ready, closed = (read(z, f"windows/{key}/{state}.json") for state in ("ready", "closed"))
        match(proof, ready=ready, closed=closed, visibleOnInputDesktop=True, exitCode=0, moduleSha256=console["sources"][key])
        match(ready, process="Arm64", os="Arm64", rootLoaded=True, hostStarted=True, devices=0, state="Disabled",
              EnableConnections=False, EnablePolling=False, EnableWrites=False, EnablePublishing=False,
              EnableMessages=False, EnableQueries=False)
        match(closed, run=ready["run"], pid=ready["pid"], hwnd=ready["hwnd"], hostStopped=True, disposed=True,
              completed=True, released=True)
        require(ready["run"] not in ids and min(ready[k] for k in ("width", "height", "pid", "hwnd")) > 0, "window")
        ids.add(ready["run"])
        for name, value in modules["loaded"].items():
            require(ready["loaded"][name + ".dll"] == value, "window assembly")
        result[key] = dict(build=ready["build"], state=ready["state"], devices=ready["devices"], released=closed["released"])
    return result


def api(z, prefix, arch):
    """检查 API 基线及十种越界修改的拒绝日志。 / Check the API baseline and ten rejected changes."""
    report = read(z, prefix + "report.json")
    match(report, Result="PASS", SourceCommit=COMMIT, Architecture=arch, WorktreeDirty=False)
    cases = report["Cases"]
    require(len({c["case"] for c in cases}) == len(cases) == 11, "API scenarios")
    match(cases[0], case="baseline", exitCode=0)
    for row in cases[1:]:
        log = z.read(prefix + row["case"] + ".log").decode("utf-8-sig")
        require(row["exitCode"] == 1 and row["expectedDiagnostic"] in log, "missing rejection")
    require(set(report["Declarations"]) == set(IDS), "API projects")
    return dict(architecture=arch, rejected=len(cases)-1,
                unshipped=sum(n["Unshipped"] for n in report["Declarations"].values()))


def trx(z, suite, count):
    """逐条匹配 TRX 定义和结果，禁止仅按总数判定。 / Match every TRX result to a definition before counting passes."""
    members = [p for p in z.namelist() if p.endswith(".trx") and suite in p.lower()]
    require(len(members) == 1, "TRX selection")
    body = z.read(members[0])
    root = ElementTree.fromstring(body)
    summary = root.find("{*}ResultSummary")
    entries = root.findall(".//{*}UnitTestResult")
    tests = root.findall(".//{*}UnitTest")
    ids = {r.get("testId") for r in entries}
    require(summary.get("outcome") == "Completed" and len(entries) == len(tests) == len(ids) == count and
            None not in ids and ids == {r.get("id") for r in tests} and
            all(r.get("outcome") == "Passed" for r in entries), "TRX results")
    match(summary.find("{*}Counters").attrib, total=str(count), executed=str(count), passed=str(count), failed="0")
    return dict(passed=len(entries), sha256=digest(body))


def storage(z, member):
    """重算存储专项轮数及审计行数。 / Count storage rounds and cumulative audit records separately."""
    report = read(z, member)
    match(report, Result="PASS", Rounds=12, TelemetryWritten=49440, AuditRows=192, DroppedTelemetry=0)
    require([(r["Round"], r["AuditRows"]) for r in report["Samples"]] ==
            [(i, i*16) for i in range(1, 13)], "storage samples")
    return dict(rounds=len(report["Samples"]), written=report["TelemetryWritten"], audit=report["AuditRows"])


def arm(probes, runtime, cross):
    """核对原生进程的六份启动文件和交叉发布的十份模板映像。后者只核验文件。
    Validate six native binaries and ten cross-published template images. Count no window runs from those images.
    """
    report = read(runtime, "verification.json")
    match(report, platform="Windows ARM64", hostingTestsPassed=557)
    images = {"hostingAppHost": "hosting/WinUI.DFUI.HostingTests.exe", "plaintextProvider": "hosting/e_sqlite3.dll",
              "sqlCipherAppHost": "sqlcipher/WinUI.DFUI.SqlCipherSmoke.exe",
              "encryptedProvider": "sqlcipher/e_sqlcipher.dll", "runtimeTaskAppHost": "runtime-tasks/WinUI.DFUI.RuntimeTaskSmoke.exe",
              "storageSoakAppHost": "storage-soak/WinUI.DFUI.StorageSoakSmoke.exe"}
    for key, name in images.items():
        require(image(probes.read("arm64-" + name), "Arm64") == report[key + "Sha256"], "native binary")
    for suite in ("runtime-tasks", "storage-soak", "sqlcipher"):
        log = runtime.read(suite + ".log").decode("utf-8-sig").splitlines()
        require("DFUI runtime OS=Arm64 Process=Arm64 RID=win-arm64" in log and any(s.startswith("PASS ") for s in log)
                and not runtime.read(suite + ".stderr.log"), "native smoke")
    require(runtime.read("storage-soak.json") == runtime.read("storage-soak-results/result.json"), "storage copy")
    require(probes.read("arm64-template/verification.json") == cross.read("ARM64/verification.json"), "matrix copy")
    compiled = {item["Variant"]: item for item in read(cross, "ARM64/verification.json")["Variants"]}
    require(len(report["templateApplications"]) == 10, "image count")
    for row in report["templateApplications"]:
        name = row["variant"]
        path = "arm64-template/images/" + name
        match(row, appHostSha256=image(probes.read(path + ".exe"), "Arm64"),
              assemblySha256=digest(probes.read(path + ".dll")))
        require(row["assemblySha256"] == compiled.pop(name)["AssemblySHA256"], "cross assembly")
    return dict(nativeImages=len(images), crossTemplatePairs=len(report["templateApplications"]),
                storage=storage(runtime, "storage-soak.json"))


def source(zips, root, consumers):
    """对照指定源码快照逐字节重算输入。其他检出版本若发生变化则拒绝。
    Check individual source bytes from the specified snapshot. Reject drift on newer checkouts.
    """
    config = (".gitattributes", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props",
              "tools/CommunicationApi.targets", "tools/CommunicationPreview.props", "tools/LibraryAnalyzers.globalconfig",
              "docs/communication/SDK_PREVIEW_PACKAGE.md", "LICENSE", "assets/PackageIcon.png")
    inputs = {name: (root / name).read_bytes() for name in config}
    for project in IDS:
        folder = root / "src" / project
        for path in folder.rglob("*"):
            if (path.suffix in (".cs", ".csproj") or path.name in ("PublicAPI.Shipped.txt", "PublicAPI.Unshipped.txt")) \
                    and not {"bin", "obj"}.intersection(path.relative_to(folder).parts):
                inputs[path.relative_to(root).as_posix()] = path.read_bytes()
    fingerprint = digest(b"".join(k.encode() + b"\0" + inputs[k] for k in sorted(inputs)))
    for key in consumers:
        report = read(zips[key], "packages/report.json" if key.startswith("312/") else "report.json")
        match(report, librarySourceFingerprint=fingerprint, globalJsonSha256=digest((root / "global.json").read_bytes()))
        files = report["consumerSources"]
        assembled = b""
        for row in files:
            content = (root / row["path"]).read_bytes()
            require(digest(content) == row["sha256"], "consumer source")
            assembled += row["path"].encode() + b"\0" + content
        require(len(files) == 4 and digest(assembled) == report["consumerSourceFingerprint"], "consumer fingerprint")
    for key in ("747/communication-gallery-package-consumer-x64", "748/windows-arm64-gallery-package"):
        report = read(zips[key], "report.json")
        files = report["committedSourceInputs"]
        require(len(files) == 284 and all(digest((root / r["path"]).read_bytes()) == r["sha256"] for r in files),
                "bridge source")
        combined = b"".join(r["path"].encode() + b"\0" + r["sha256"].encode() for r in files)
        require(digest(combined) == report["committedSourceFingerprint"], "bridge fingerprint")
    probes = read(zips["748/windows-native-arm64-template-verification"], "native-windows.json")["probeSha256"]
    # [AI-Note] 只有这四份探针按 Windows 检出字节核对。保留源码及归档原件。
    # [AI-Note] Apply Windows checkout line endings only to these four probe inputs. Leave both originals untouched.
    crlf = {"tools/Verify-TemplateWindows.py", "tools/Verify-TemplateRuntime.py",
            "tools/template-window-probe/TemplateWindowProbe.cs", "tools/template-window-probe/TemplateWindow.targets"}
    require(len(probes) == 6 and crlf.issubset(probes), "window probe set")
    for path, value in probes.items():
        data = (root / path).read_bytes()
        if path in crlf:
            data = data.replace(b"\r\n", b"\n").replace(b"\n", b"\r\n")
        require(digest(data) == value, "window probe source")
    return len(inputs)


def review(zips):
    """按工作流及令牌独立核对回执，返回脱敏摘要。 / Check each run and token separately. Return public measurements only."""
    batches = {"312/communication-current-x64": ("X64", "n16967392"),
               "312/communication-current-ARM64": ("Arm64", "n2bc68fae"),
               "747/communication-package-consumer-x64": ("X64", "n695a4412"),
               "748/communication-package-consumer-arm64": ("Arm64", "nd4dd9132")}
    previews = {k: consumer(zips[k], arch, token, "packages/" if k.startswith("312/") else "")
                for k, (arch, token) in batches.items()}
    guards = {k: api(zips[k], "api/", k.rsplit("-", 1)[1]) for k in batches if k.startswith("312/")}
    tests, bridges, modules = {}, {}, {}
    native = zips["748/windows-native-arm64-template-verification"]
    for run, target in (("747", "communication-gallery-package-consumer-x64"), ("748", "windows-arm64-gallery-package")):
        guards[run + "/x64"] = api(zips[run + "/communication-api-guards-x64"], "", "x64")
        results = zips[run + "/windows-x64-test-results"]
        tests[run + "/x64"] = dict(bridge=trx(results, "bridge", 86), hosting=trx(results, "hosting", 557))
        key = next(k for k in batches if k.startswith(run + "/"))
        core = previews[key]
        pair = bridges[run] = bridge(zips[run + "/" + target], zips[key], core)
        hashes = {name: core["packages"][name] for name in (CORE, IDS[0])} | {BRIDGE: pair["package"]}
        if run == "747":
            modules["747/x64"] = templates(zips["747/windows-template-verification"], "x64/", "X64", core["token"], hashes)
        else:
            modules["748/ARM64"] = templates(native, "", "Arm64", core["token"], hashes)
    cross = zips["748/windows-template-verification"]
    modules["748/x64"] = templates(cross, "x64/", "X64", "n5b57f016", {})
    runtime = zips["748/windows-arm64-runtime-results"]
    tests["748/ARM64"] = dict(bridge=trx(zips["748/windows-arm64-bridge-test-results"], "bridge", 86),
                              hosting=trx(runtime, "hosting", 557))
    return dict(consumers=previews, api=guards, tests=tests, bridge=bridges, templates=modules,
                windows=windows(native, zips["748/windows-arm64-gallery-package"], modules["748/ARM64"]),
                arm64=arm(zips["748/windows-arm64-probes"], runtime, cross),
                x64Storage747=storage(zips["747/windows-x64-storage-soak"], "result.json"))


def main():
    """命令行接收只读缓存和可选源码目录。任一偏差退出非零。
    Accept a read-only cache and an optional source directory. Exit nonzero on missing or mismatched evidence.
    """
    parser = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    parser.add_argument("cache", type=Path)
    parser.add_argument("--source", type=Path)
    args = parser.parse_args()
    content = Path(__file__).with_name("receipt.json").read_bytes()
    require(digest(content) == PIN, "receipt")
    receipt = json.loads(content)
    match(receipt, commit=COMMIT, runs=RUNS, previewPrefix=VERSION)
    with ExitStack() as stack:
        zips = load(args.cache, receipt["archives"], stack)
        observed = review(zips)
        match(receipt, observed=observed)
        if args.source:
            print("verified source inputs", source(zips, args.source, observed["consumers"]))
        print("verified archives", len(zips), COMMIT)


if __name__ == "__main__":
    main()
