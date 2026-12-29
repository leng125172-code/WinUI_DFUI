#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Verify-TemplateWindows.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-29
# 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
# 功能说明 / Description : 在 Windows 交互桌面依次启动两个从本地包新建的模板项目。
#                          Launch both freshly generated template projects on the interactive Windows desktop.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2026-12-29
# 核心职责 / Core Duty   : 核对窗口归属、宿主禁用状态、资源释放及实际运行的程序包。
#                          Check window ownership, disabled host state, resource release and package provenance.
# 关键约束 / Constraints : 仿真、未加载窗口、进程失败、回执缺失或来源不一致均拒收。
#                          Reject emulation, missing Loaded events, failed processes and absent or mixed receipts.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""在模板控制台验收后运行实窗检查。 / Run interactive window checks after the template console gate."""

import argparse
import ctypes
from ctypes import wintypes
import importlib.util
import json
import math
import os
from pathlib import Path
import shutil
import subprocess
import sys
import time
import uuid

TOOLS = Path(__file__).resolve().parent
HOOKS = TOOLS / "template-window-probe"
SPEC = importlib.util.spec_from_file_location("template_runtime", TOOLS / "Verify-TemplateRuntime.py")
CONSOLE = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(CONSOLE)
BRIDGE = CONSOLE.BRIDGE
require = BRIDGE.require
digest = BRIDGE.digest
LIBRARIES = (BRIDGE.CORE, "WinUI.DFUI.Controls", *CONSOLE.ASSEMBLIES)
ARCH = {"x64": "X64", "ARM64": "Arm64"}
SWITCHES = ("EnableConnections", "EnablePolling", "EnableWrites", "EnableQueries", "EnableMessages", "EnablePublishing")


def read_observation(path: Path) -> dict:
    """读取单次观察值，拒绝重复字段。 / Read one observation, rejecting repeated fields.

    Args:
        path: 本次进程的回执路径。 / Receipt path for this process.
    Returns:
        已解析对象。 / Parsed object.
    Raises:
        ValueError: 数据缺失、过大或格式错误。 / Missing, oversized or malformed data.
    """
    def unique(pairs):
        """重复键会覆盖先前的故障。 / A duplicate key could overwrite a recorded fault."""
        require(len(dict(pairs)) == len(pairs), "Repeated observation field.")
        return dict(pairs)

    require(path.is_file() and not path.is_symlink() and path.stat().st_size <= 8192, "Invalid observation file.")
    value = json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=unique)
    require(type(value) is dict, "Expected a single observation.")
    return value


def verify_ready(row: dict, run: str, pid: int, app: str, platform: str, hashes: dict) -> None:
    """把首窗绑定到启动进程及其发布目录。 / Bind the first window to the launched process and its publish.

    Args:
        row: 进程观察结果。 / In-process observation.
        run: 本轮随机标识。 / Per-run nonce.
        pid: 实际子进程编号。 / Child process ID.
        app: 模板项目名。 / Generated project name.
        platform: 要求的本机架构。 / Required native architecture.
        hashes: 来自发布目录和包的摘要。 / Publish and package hashes.
    Raises:
        ValueError: 窗口、宿主或运行时程序集不匹配。 / Window, host or runtime image mismatch.
    """
    require(set(row) == {"run", "pid", "hwnd", "window", "os", "process", "build", "width", "height", "rootLoaded",
                         "hostStarted", "state", "devices", "loaded", *SWITCHES}, "Incomplete window receipt.")
    require(row["run"] == run and type(row["pid"]) is int and row["pid"] == pid and
            type(row["hwnd"]) is int and 0 < row["hwnd"] < 2**63 and row["window"] == app + ".MainWindow",
            "Window identity differs.")
    require(row["os"] == row["process"] == ARCH[platform] and type(row["build"]) is int and row["build"] >= 22000,
            "Native Windows build or architecture differs.")
    require(row["rootLoaded"] is True and all(type(row[k]) in (int, float) and math.isfinite(row[k]) and row[k] > 0
                                               for k in ("width", "height")), "Invalid root layout.")
    require(row["hostStarted"] is True and row["state"] == "Disabled" and type(row["devices"]) is int and
            row["devices"] == 0 and all(row[k] is False for k in SWITCHES), "Unexpected host state.")
    require(set(hashes) == {name + ".dll" for name in (app, *LIBRARIES)} and row["loaded"] == hashes,
            "Loaded assemblies differ from the published packages.")


def verify_closed(closed: dict, ready: dict, exit_code: int) -> None:
    """核对真实退出和释放，禁止用进程消失代替停机。 / Require graceful shutdown as well as process exit.

    Args:
        closed: 主窗口 Closed 回调结果。 / Primary window Closed observation.
        ready: 首窗加载记录。 / Loaded receipt.
        exit_code: 父进程取得的退出码。 / Exit status observed by the parent.
    Raises:
        ValueError: 进程失败或未证明同一窗口完成释放。 / Failed exit or unconfirmed cleanup of the same window.
    """
    flags = ("hostStopped", "disposed", "completed", "released")
    require(type(exit_code) is int and exit_code == 0 and set(closed) == {"run", "pid", "hwnd", *flags} and
            all(type(closed[k]) is type(ready[k]) and closed[k] == ready[k] for k in ("run", "pid", "hwnd")) and
            all(closed[k] is True for k in flags), "Exit or resource release not confirmed.")


def check_desktop(hwnd: int | None = None, pid: int | None = None) -> None:
    """从当前输入桌面确认目标顶层窗口。 / Confirm a top-level window on the current input desktop.

    Args:
        hwnd: 省略时仅做桌面预检。 / Omit for desktop preflight only.
        pid: 本轮应用进程。 / This application's process.
    Raises:
        ValueError: 无可用交互桌面、窗口被隐藏或进程不符。 / No input desktop, hidden window or wrong owner.
    """
    require(sys.platform == "win32" and ctypes.sizeof(ctypes.c_void_p) == 8, "Requires an interactive 64-bit Windows host.")
    session = wintypes.DWORD()
    require(ctypes.WinDLL("kernel32").ProcessIdToSessionId(os.getpid(), ctypes.byref(session)) and session.value > 0,
            "Session zero cannot supply interactive evidence.")
    user = ctypes.WinDLL("user32", use_last_error=True)
    user.OpenInputDesktop.argtypes = [wintypes.DWORD, wintypes.BOOL, wintypes.DWORD]
    user.OpenInputDesktop.restype = wintypes.HANDLE
    user.CloseDesktop.argtypes = [wintypes.HANDLE]
    desktop = user.OpenInputDesktop(0, False, 0x0041)
    require(desktop, "An unlocked interactive desktop is required. No window test was accepted.")
    try:
        if hwnd is None:
            return
        # [AI-Note] 仅进程自报的窗口句柄无法排除服务桌面和隐藏窗口。只比较句柄，不采集其他窗口信息。
        # [AI-Note] An in-process handle alone cannot exclude hidden or service desktops. Collect no other window details.
        callback = ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
        found = False

        @callback
        def match(candidate, _):
            """只匹配本轮句柄。 / Match only the expected handle."""
            nonlocal found
            found |= candidate == hwnd
            return True

        user.EnumDesktopWindows.argtypes = [wintypes.HANDLE, callback, wintypes.LPARAM]
        user.GetWindowThreadProcessId.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.DWORD)]
        user.IsWindowVisible.argtypes = user.IsIconic.argtypes = [wintypes.HWND]
        owner = wintypes.DWORD()
        require(user.EnumDesktopWindows(desktop, match, 0) and found and
                user.GetWindowThreadProcessId(hwnd, ctypes.byref(owner)) and owner.value == pid and
                user.IsWindowVisible(hwnd) and not user.IsIconic(hwnd), "Expected a visible first window on the input desktop.")
    finally:
        user.CloseDesktop(desktop)


def launch(folder: Path, app: str, platform: str, hashes: dict, evidence: Path) -> dict:
    """限时运行一个 GUI 子进程。 / Run one bounded GUI child process.

    Args:
        folder: 完整发布目录。 / Complete publish directory.
        app: 宿主可执行文件基名。 / Application basename.
        platform: 本机目标架构。 / Native target.
        hashes: 要求加载的应用和库。 / Required application and library hashes.
        evidence: 新建的进程回执目录。 / Fresh process receipt directory.
    Returns:
        已交叉核验的窗口和关机记录。 / Cross-checked window and shutdown records.
    Raises:
        ValueError: 提前退出、未加载、错误映像或资源未释放。 / Early exit, unloaded root, wrong image or leaked resources.
    Side effects:
        启动单个发布的应用，异常时仅结束本次子进程。 / Start one published app and terminate only that child on error.
    """
    evidence.mkdir()
    nonce = uuid.uuid4().hex
    env = dict(os.environ, DFUI_WINDOW_EVIDENCE=str(evidence), DFUI_WINDOW_RUN=nonce)
    child = subprocess.Popen([str(folder / (app + ".exe"))], cwd=folder, env=env)
    try:
        deadline = time.monotonic() + 60
        while not (evidence / "ready.json").exists():
            require(child.poll() is None, "Template exited before Loaded and host readiness.")
            require(time.monotonic() < deadline, "Timed out awaiting the first window.")
            time.sleep(0.05)
        row = read_observation(evidence / "ready.json")
        verify_ready(row, nonce, child.pid, app, platform, hashes)
        require(row["build"] == sys.getwindowsversion().build, "Child and parent Windows builds differ.")
        check_desktop(row["hwnd"], child.pid)
        (evidence / (nonce + ".close")).touch(exist_ok=False)
        code = child.wait(timeout=20)
        closed = read_observation(evidence / "closed.json")
        verify_closed(closed, row, code)
        return {"ready": row, "visibleOnInputDesktop": True, "closed": closed, "exitCode": code}
    finally:
        if child.poll() is None:
            child.kill()
            child.wait(timeout=10)


def prepare_hooks(project: Path, hooks: Path) -> dict:
    """只给验收编译项加观察调用。 / Insert observation calls into acceptance-only compile items.

    Args:
        project: 新建项目所在目录。 / Freshly generated project directory.
        hooks: 单独存放编译副本的目录。 / Separate directory for instrumented copies.
    Returns:
        模板代码原件和观察副本的摘要。 / Original and instrumented source hashes.
    Raises:
        ValueError: 插入点有歧义或已改变。 / An insertion point changed or became ambiguous.
    Side effects:
        在 hooks 生成两个代码副本及两个探针输入。 / Write two copies and two probe inputs in hooks.
    """
    hooks.mkdir()
    substitutions = {
        "App.xaml.cs": [
            ("_lifecycle = new DfuiHostLifecycle(builder.Build(), this);",
             "_lifecycle = new DfuiHostLifecycle(builder.Build(), this);\n        TemplateWindowProbe.CheckDisabled(_lifecycle);"),
            ("onWindowStarted: (window, token) => window.StartAsync(token),",
             "onWindowStarted: (window, token) => TemplateWindowProbe.ObserveAsync(_lifecycle, window, token, window.StartAsync),")],
        "MainWindow.xaml.cs": [
            ("InitializeComponent();", "InitializeComponent();\n        TemplateWindowProbe.Attach(this);")]}
    original = {}
    for name, replacements in substitutions.items():
        raw = (project / name).read_bytes()
        original[name] = digest(raw)
        for old, new in replacements:
            require(raw.count(old.encode()) == 1, "Missing or ambiguous observation point in " + name)
            raw = raw.replace(old.encode(), new.encode())
        (hooks / name).write_bytes(raw)
    for name in ("TemplateWindowProbe.cs", "TemplateWindow.targets"):
        shutil.copyfile(HOOKS / name, hooks / name)
    return {"original": original, "compiled": {p.name: digest(p.read_bytes()) for p in sorted(hooks.iterdir())}}


def reviewed_feeds(evidence: Path, bridge: dict, commit: str, work: Path) -> dict:
    """按同次包验收记录重建离线包索引。 / Rebuild the offline package index from this job's receipts.

    Args:
        evidence: 本机桥接发布回执目录。 / Native bridge evidence folder.
        bridge: 桥接报告。 / Bridge report.
        commit: 工作区提交。 / Checkout commit.
        work: 本次窗口验收目录。 / Current window verification folder.
    Returns:
        按名称和版本索引的已核验包。 / Verified package entries by identity and version.
    Raises:
        ValueError: 版本、包内容、来源或依赖与已验收内容不同。 / Different version, package bytes, source or dependencies.
    Side effects:
        仅用四个本地目录生成新还原配置。 / Generate a restore configuration with just four local directories.
    """
    version, previews, fingerprint = BRIDGE.verify_portable_evidence(
        evidence.parent / ("communication-package-" + bridge["platform"].lower()), commit)
    _, stable = BRIDGE.verify_stable_feed(evidence.parent / "nuget", commit)
    package = bridge["bridgePackage"]
    require(version == bridge["portablePreviewVersion"] == package["version"] and
            package["repositoryCommit"] == commit and package["id"] == BRIDGE.BRIDGE and
            bridge["communicationEvidence"]["reportSha256"] == fingerprint and
            stable["packages"] == bridge["stableFeedReview"]["packages"], "Mixed package receipts.")
    manifest = TOOLS / "communication-gallery-external-packages.json"
    external = bridge["externalPackages"]
    require(digest(manifest.read_bytes()) == external["manifestSha256"] and
            [{key: row[key] for key in ("id", "version", "sha256", "size")} for row in external["packages"]] ==
            BRIDGE.load_json(manifest)["packages"], "External package lock differs.")
    sources = {"feed": [package], "communication-feed": previews,
               "stable-feed": stable["packages"], "external-feed": external["packages"]}
    entries = [{**item, "path": evidence / folder / item["file"]}
               for folder, items in sources.items() for item in items]
    folders = [evidence / folder for folder in sources]
    index = BRIDGE.feed_package_index(*folders, expected=BRIDGE.expected_package_index(entries))
    config = work / "NuGet.config"
    BRIDGE.create_config(config, *folders)
    require(digest(config.read_bytes()) == bridge["nugetConfigSha256"], "Offline restore configuration differs.")
    return index


def build_window(work: Path, variant: str, platform: str, console: dict, feeds: dict, expected: dict) -> dict:
    """独立还原、发布和运行一个新项目。 / Restore, publish and run one fresh project.

    Args:
        work: 本次隔离工作目录。 / Fresh workspace.
        variant: 通讯模板变体。 / Communication template variant.
        platform: 本机架构。 / Native architecture.
        console: 已通过的控制台回执。 / Passed console receipt.
        feeds: 核验过的四个本地源。 / Four verified local sources.
        expected: 原始模板发布的包身份和运行时摘要。 / Baseline package and runtime fingerprints.
    Returns:
        实窗和包验收记录。 / GUI and package evidence.
    Raises:
        ValueError: 不能确认真实的包消费、原生启动或关窗。 / Unverified package consumption, native startup or shutdown.
    Side effects:
        向独立目录生成源码、构建日志和发布物，启动一个窗口。 / Generate isolated sources, logs and images and launch one window.
    """
    case = work / variant
    case.mkdir()
    project, cache, output, hooks = (case / name for name in ("src", "cache", "publish", "hooks"))
    app = "Template_" + variant.replace("-", "_")
    template = CONSOLE.VARIANTS[variant]
    version = console["previewVersion"]
    rid = "win-" + platform.lower()
    require(expected["Name"] == app and expected["Namespace"] == app and expected["Template"] == template,
            "Wrong generated template identity.")
    args = ["dotnet", "new", template, "-n", app, "-o", str(project), "--debug:custom-hive", str(work / "hive"),
            "--no-update-check", "--with-communication", "--communication-version", version]
    if template == "dfui-workbench":
        args += ["--with-auth", "true"]
    env = dict(os.environ, NUGET_PACKAGES=str(cache))
    BRIDGE.run(args, case / "generate.log", cwd=case, env=env)
    module = digest((project / "Communication" / "CommunicationModule.cs").read_bytes())
    require(console["sources"][variant] == module, "Communication module changed after its console check.")
    sources = prepare_hooks(project, hooks)
    csproj = project / (app + ".csproj")
    props = ["-p:Platform=" + platform, "-p:WindowsSdkPackageVersion=" + BRIDGE.WINDOWS_SDK_PACKAGE_VERSION,
             "-p:EnableRuntimePackDownload=false", "-p:SelfContained=false", "-p:DfuiVerifyTemplateWindow=true",
             "-p:DfuiTemplateName=" + app, "-p:CustomAfterMicrosoftCommonTargets=" + str(hooks / "TemplateWindow.targets"),
             "-warnaserror"]
    BRIDGE.run(["dotnet", "restore", str(csproj), "--configfile", str(work / "NuGet.config"),
                "--packages", str(cache), "--runtime", rid, "-p:NuGetAudit=false", *props],
               case / "restore.log", cwd=project, env=env)
    assets_path = project / "obj" / "project.assets.json"
    assets = BRIDGE.load_json(assets_path)
    baseline = work.parent / variant / "obj" / "project.assets.json"
    require(digest(baseline.read_bytes()) == expected["AssetsSHA256"] and
            BRIDGE.load_json(baseline)["libraries"] == assets["libraries"],
            "Restored packages differ from the generated project.")
    packages = BRIDGE.verify_assets_against_feeds(assets, cache, feeds, app)
    own = {key: value for key, value in packages.items() if key.lower().startswith("winui.dfui.")}
    require(set(own) == set(LIBRARIES) and len(packages) == expected["VerifiedPackageCount"] and
            all(row["version"] == (version if name in CONSOLE.ASSEMBLIES else BRIDGE.CORE_VERSION)
                for name, row in own.items()), "Template dependency graph differs.")
    BRIDGE.run(["dotnet", "publish", str(csproj), "-c", "Release", "--no-restore", "-r", rid,
                "-o", str(output), *props], case / "publish.log", cwd=project, env=env)
    startup = BRIDGE.verify_desktop_publish(output, app, rid)
    libraries = BRIDGE.verify_published_libraries(output, cache, own)
    checks = [{"Package": name + "/" + own[name]["version"],
               "SHA512": feeds[name.lower(), own[name]["version"].lower()]["sha512"],
               "AssemblySHA256": libraries[name + ".dll"], "RuntimeMatched": True} for name in LIBRARIES]
    require(expected["PackageChecks"] == checks and all(c["RuntimeMatched"] is True for c in expected["PackageChecks"]) and
            all(libraries[name + ".dll"] == console["runtime"]["loaded"][name] for name in CONSOLE.ASSEMBLIES),
            "Instrumented libraries differ from the default template or console.")
    observed = launch(output, app, platform, {**libraries, app + ".dll": startup[app + ".dll"]}, case / "events")
    return {"template": template, "projectSha256": digest(csproj.read_bytes()), "moduleSha256": module,
            "sources": sources, "assetsSha256": digest(assets_path.read_bytes()), "packages": packages,
            "packageChecks": checks, "startupSha256": startup, **observed}


def execute(root: Path, platform: str) -> None:
    """将实窗结果与相同平台、提交和版本的模板验收绑定。 / Bind window results to one template run, commit and platform.

    Args:
        root: Verify-TemplateRuntime.py 已通过的独立目录。 / Isolated root that passed Verify-TemplateRuntime.py.
        platform: x64 或 ARM64。 / x64 or ARM64.
    Raises:
        ValueError: 缺少桌面或同次输入，或任一模板未通过。 / Missing desktop or matching inputs, or a failed template.
    Side effects:
        仅在两个新窗口都退出后写入成功回执。 / Write success evidence only after both new windows exit.
    """
    check_desktop()
    windows = sys.getwindowsversion()
    require(windows.build >= 22000 and (platform != "x64" or windows.product_type == 1),
            "x64 requires Windows 11 client. ARM64 requires a compatible native desktop.")
    report = BRIDGE.load_json(root / "verification.json")
    console = BRIDGE.load_json(root / "native-template.json")
    evidence = BRIDGE.ROOT / "artifacts" / ("communication-gallery-package-" + platform.lower())
    bridge = BRIDGE.load_json(evidence / "report.json")
    commit = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=BRIDGE.ROOT, text=True).strip()
    inputs = [Path(__file__).resolve(), Path(CONSOLE.__file__), Path(BRIDGE.__file__),
              HOOKS / "TemplateWindowProbe.cs", HOOKS / "TemplateWindow.targets",
              TOOLS / "communication-gallery-external-packages.json"]
    paths = [path.relative_to(BRIDGE.ROOT).as_posix() for path in inputs]
    require(not subprocess.check_output(["git", "status", "--porcelain", "--untracked-files=all", "--", *paths],
                                        cwd=BRIDGE.ROOT), "Window acceptance source differs from the checkout.")
    CONSOLE.verify_inputs(report, bridge, platform, commit)
    require(console["sourceCommit"] == commit and console["platform"] == platform and console["result"] == "PASS" and
            console["scope"] == "generated_communication_modules_only" and console["winuiLaunched"] is False and
            console["previewVersion"] == bridge["portablePreviewVersion"] and
            console["templateSha256"] == report["TemplateSHA256"], "Mismatched module-only receipt.")
    matrix = {row["Variant"]: row for row in report["Variants"] if row["Variant"] in CONSOLE.VARIANTS}
    CONSOLE.verify_runtime(console["runtime"], platform, {
        variant: {name: digest((root / (variant + "-publish") / (name + ".dll")).read_bytes())
                  for name in CONSOLE.ASSEMBLIES} for variant in matrix})
    require(not (root / "native-windows.json").exists(), "Preserve previous window evidence.")
    require(not any((parent / name).exists() for parent in (root, *root.parents)
                    for name in ("Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props")),
            "Template projects must not inherit other build settings.")
    work = root / "windows"
    work.mkdir()
    feeds = reviewed_feeds(evidence, bridge, commit, work)
    template = feeds["winui.dfui.templates", BRIDGE.CORE_VERSION]
    require(template["sha256"] == report["TemplateSHA256"], "Template package differs.")
    hive = ["--debug:custom-hive", str(work / "hive")]
    BRIDGE.run(["dotnet", "new", "install", str(template["path"]), *hive], work / "install.log", cwd=work)
    try:
        rows = {variant: build_window(work, variant, platform, console, feeds, matrix[variant])
                for variant in CONSOLE.VARIANTS}
    finally:
        BRIDGE.run(["dotnet", "new", "uninstall", "WinUI.DFUI.Templates", *hive], work / "uninstall.log", cwd=work)
    result = {"result": "PASS", "sourceCommit": commit, "platform": platform, "scope": "generated_winui_first_windows",
              "probeSha256": {key: digest(path.read_bytes()) for key, path in zip(paths, inputs)},
              "winuiLaunched": True, "bridgeIdentityOnly": True, "templateSha256": template["sha256"],
              "packageVersion": BRIDGE.CORE_VERSION, "previewVersion": console["previewVersion"],
              "consoleSha256": digest((root / "native-template.json").read_bytes()),
              "bridgeReportSha256": digest((evidence / "report.json").read_bytes()), "windows": rows}
    with (root / "native-windows.json").open("x", encoding="utf-8") as stream:
        json.dump(result, stream, indent=2, allow_nan=False)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, required=True)
    parser.add_argument("--platform", choices=tuple(ARCH), required=True)
    args = parser.parse_args()
    execute(args.root.resolve(strict=True), args.platform)
