#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : Verify-GalleryCommunicationWindows.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-01
# 修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
#                          2027-01-01 Codex 复用同批 Demo 的发布核对 / Share publication checks with Demo from this batch
# 功能说明 / Description : 复核 Win11 Gallery 通讯模拟页的缩放、检索和断线记录。
#                          Check resize, search and disconnect observations on the Win11 Gallery simulation page.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-01
# 核心职责 / Core Duty   : 区分六个进程，按各自的源码、加载模块及截图重建脱敏摘要。
#                          Rebuild the public summary from source identities, loaded modules and screenshots for six processes.
# 关键约束 / Constraints : 仅在实验室读取原件，不导出界面原文、路径或系统日志。
#                          Read originals only in the lab. Never export UI text, local paths or event logs.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""复查归档或仅校验公开摘要。 / Replay archived observations or check the public summary alone."""

from __future__ import annotations

import argparse
from collections import Counter
from hashlib import sha256
from io import BytesIO
import json
from pathlib import Path
import re
from struct import unpack
from subprocess import PIPE, Popen
import tarfile
from zipfile import ZipFile
from zlib import crc32


ROOT = Path(__file__).resolve().parents[1]
RECEIPT = ROOT / "docs/communication/evidence/gallery-c519780/windows.json"
PIN = "c292ad1b4a3d21c8ca412330c31e11b452fff0ef0d5df24b312cc7c57921139b"
REVISION = "3d807e7b31d470fe307971678e240d809849c995"
VERSION = "0.0.0-sdkpreview.g3d807e7b31d4.n857e8882"
RUNS = {
    4804: (".", REVISION, 12),
    11108: ("g745a", "27aadd74969dd7e78f517f61b42b58971b78990e", 12),
    3464: ("g745b", "d1e4a933c85990ebf393b5f5ed28a2e6335dbf45", 28),
    9912: ("g745c", "1cd6d1e603fa711a5418113c2accd7818185cb5a", 28),
    6932: ("g745c", "1cd6d1e603fa711a5418113c2accd7818185cb5a", 74),
    4956: ("g745d", "c519780c64396e489d7c72961e64a4ef4f285a5b", 73),
}
CRASHED = (11108, 3464, 9912)
APP = "WinUI.DFUI.Gallery"
COLUMNS = ["snapshot", "widthPx", "elements", "language", "reads", "active", "recorded",
           "changes", "operation", "queryLength", "suggestions", "navigationItem"]


def check(ok, reason):
    """优化模式下也拒绝失配。 / Reject mismatches even under Python optimization."""
    if not ok:
        raise ValueError(reason)


def unique(entries):
    """拒绝同名记录覆盖。 / Reject duplicate names instead of replacing a record."""
    values = {}
    for key, value in entries:
        check(key not in values, "duplicate name")
        values[key] = value
    return values


def read(data):
    """接受原始 Windows 编码，拒绝二义性键。 / Accept Windows encodings and reject ambiguous keys."""
    return json.loads(data, object_pairs_hook=unique)


def digest(data):
    """保留原件字节，摘要采用小写。 / Hash original bytes and use lowercase hex."""
    return sha256(data).hexdigest()


def canonical(value):
    """按键排序，避免行尾差异。 / Sort object keys independent of line endings."""
    return json.dumps(value, allow_nan=False, separators=(",", ":"), sort_keys=True).encode("ascii")


def check_sources(root, manifest, revision):
    """将每个应用输入与提交和传输包分别核对。 / Check each app input against both Git and the transferred ZIP."""
    data = (root / "source.zip").read_bytes()
    check(digest(data) == manifest["sourceArchiveHash"], "source archive")
    inputs = unique((r["path"], r["sha256"]) for r in manifest["applicationInputs"])
    check(len(inputs) == 319, "application input count")
    # [AI-Note] 不解包，也不取用工作区当前文件。批量读取原提交，避免用修订后的源码验证旧结果。
    # [AI-Note] Read the pinned blobs directly. Avoid extracting files or comparing old runs to a later working tree.
    with ZipFile(BytesIO(data)) as archive, Popen(
        ["git", "cat-file", "--batch"], cwd=ROOT, stdin=PIPE, stdout=PIPE
    ) as git:
        files = unique((m.filename, m) for m in archive.infolist() if not m.is_dir())
        check(files.keys() == inputs.keys(), "source entries")
        for name, expected in inputs.items():
            check("\n" not in name and "\r" not in name, "source name")
            git.stdin.write(f"{revision}:{name}\n".encode())
            git.stdin.flush()
            header = git.stdout.readline().split()
            check(len(header) == 3 and header[1] == b"blob", "missing source")
            payload = git.stdout.read(int(header[2]))
            check(git.stdout.read(1) == b"\n" and digest(payload) == expected
                  and payload == archive.read(files[name]), "source bytes")
        git.stdin.close()
        check(git.wait() == 0, "git cat-file")
    return digest(data)


def check_build(root, revision, loaded, app="Gallery"):
    """交叉核对还原、发布和进程模块。 / Cross-check restored packages, published files and loaded modules."""
    manifest = read((root / "manifest.json").read_bytes())
    check(manifest["head"] == REVISION and manifest["preview"] == VERSION
          and manifest.get("applicationHead", manifest["head"]) == revision, "source revision")
    check(app in ("Gallery", "Demo"), "application")
    identity = "WinUI.DFUI." + app
    total, xbf = (134, 26) if app == "Gallery" else (123, 11)
    out = root / "batch01" / app
    for name in ("restore.log", "publish.log"):
        log = (out / name).read_bytes().decode("utf-16")
        check(log.strip() and not re.search(r"\b(?:warning|error)\b|警告|错误", log, re.I), "build log diagnostics")
    data = (out / "published.json").read_bytes()
    published = read(data)
    check(published["source"] == revision and published["runtime"] == "win-x64"
          and published["version"] == VERSION and published["release"] == "Release"
          and published["windowsRun"] == manifest["windowsRun"] == "53131719910", "publication")
    hashes = published["sha256"]
    check(published["app"] == app and len(hashes) == published["fileCount"] == total and published["xbfCount"] ==
          sum(f.lower().endswith(".xbf") for f in hashes) == xbf, "file counts")
    libraries = manifest[app.lower()]["librarySha256"]
    check(len(libraries) == 8 and len(loaded) == 10 and
          loaded == {**libraries, **{identity + ext: hashes[identity + ext] for ext in (".exe", ".dll")}}
          and all(hashes[name] == sha for name, sha in loaded.items()), "module hashes")
    assets = (out / "project.assets.json").read_bytes()
    packages = (out / "verified-packages.json").read_bytes()
    check(digest(assets) == published["assets"] and digest(packages) == published["packages"], "restore files")
    graph = read(assets)["libraries"]
    refs = unique((r["package"], r) for r in read(packages))
    check(len(graph) == len(refs) == 66 and graph.keys() == refs.keys()
          and all(g["type"] == "package" and refs[k]["contentHash"] == g["sha512"]
                  for k, g in graph.items()), "package-only restore")
    own = manifest[app.lower()]["ownPackages"]
    check(len(own) == 9 and Counter(v["version"] for v in own.values()) == {VERSION: 4, "2.2.0": 5}, "versions")
    for name, item in own.items():
        version = VERSION if name.startswith("WinUI.DFUI.Communication") else "2.2.0"
        check(version == item["version"] and refs[f"{name}/{version}"]["sha256"] == item["sha256"]
              == manifest["packages"][item["feedFile"]], "packages")
    return dict(sourceSha256=check_sources(root, manifest, revision), publishedSha256=digest(data),
                assetsSha256=digest(assets), packagesSha256=digest(packages), exeSha256=loaded[identity + ".exe"],
                dllSha256=loaded[identity + ".dll"], librariesSha256=digest(canonical(libraries)))


def check_png(data, width, height):
    """核对截图宽高和分块校验和。 / Check image dimensions and PNG chunk checksums."""
    check(data.startswith(b"\x89PNG\r\n\x1a\n"), "PNG signature")
    pos, pixels = 8, False
    while pos + 12 <= len(data):
        size, kind = unpack(">I4s", data[pos:pos+8])
        end = pos + size + 12
        check(end <= len(data) and crc32(data[pos+4:end-4]) == int.from_bytes(data[end-4:end], "big"), "PNG CRC")
        if pos == 8:
            check(kind == b"IHDR" and size == 13 and unpack(">II", data[16:24]) == (width, height), "PNG size")
        if kind == b"IEND":
            check(not size and pixels and end == len(data), "PNG end")
            return
        pixels |= kind == b"IDAT" and size > 0
        pos = end
    raise ValueError("incomplete PNG")


def frame(state):
    """按界面实际内容确定语言和状态。 / Identify language and state from controls rather than file names."""
    tree = state["tree_markdown"]
    row = [int(state["snapshot_id"][1:], 16), state["window_bounds"]["width"], state["returned_element_count"]]
    if "id=CommunicationReadCount " not in tree:
        return row + ["missing"] + [None] * 8

    def label(name):
        """只取指定自动化标识。 / Read only the named automation control."""
        values = re.findall(r'"([^"\n]+)" \[id=' + name + ' ', tree)
        check(len(values) == 1, "missing or ambiguous control")
        return values[0]

    state_lang = {"运行中": "zh", "Running": "en"}[label("CommunicationSupervisorState")]
    cn = label("Message").startswith("数据来自")
    lang = "zh" if cn else "en"
    if state_lang != lang:
        lang = "switching"
    check(label("Message") == ("数据来自本机模拟器；不连接现场设备，写入已关闭。" if cn else
          "Data comes from a local simulator. No field device is connected, and writes are disabled."), "simulator")
    labels = (["正在读取本机模拟数据；写入已关闭。", "已请求断开模拟连接。", "模拟设备已自动重连，温度采集已恢复。"] if cn else
              ["Reading local simulated data. Writes are disabled.", "Disconnect requested.",
               "Reconnected automatically. Temperature readings have resumed."])
    action = ["reading", "request", "recovered"][labels.index(label("CommunicationOperationStatus"))]
    count = int(label("CommunicationReadCount").replace(",", ""))
    alarms = [int(x) for x in re.findall("[0-9]+", label("AlarmSummary"))]
    check(len(alarms) == 3, "alarm counters")
    search = [line for line in tree.splitlines() if "id=TextBox " in line]
    check(len(search) == 1, "missing or ambiguous search box")
    query = re.search(r'value="([^"]*)" id=TextBox ', search[0])
    check(query or "value=" not in search[0], "unexpected search syntax")
    length = len(query[1]) if query else 0
    return row + [lang, count, *alarms, action, length, "id=SuggestionsList " in tree, "id=GalleryNav_communication " in tree]


def observations(files, pid):
    """将 UIA 树和同一帧截图配对，单列无法配对的记录。 / Pair UIA trees with screenshots and account for skipped records."""
    rows, omitted, images, windows = [], Counter(), set(), set()
    for name, payload in files.items():
        if not re.fullmatch(r"captures/gallery-(?!exit-).+\.json", name):
            continue
        # [AI-Note] 该次采集复用了文件名，不能证明树和图片同源。
        # [AI-Note] A reused file name cannot establish whether the tree and image came from one capture.
        if pid == 4956 and name.endswith("/gallery-active-a.json"):
            omitted["reused"] += 1
            continue
        body = read(payload)
        if "observation" in body:
            check(body["ok"] is True and body["observation"]["ok"] is True, "UIA operation")
            body = body["observation"]["state"]
        check(body["pid"] == pid and body["app_name"] == APP + ".exe", "capture process")
        windows.add(body["window_id"])
        if body["elements_complete"] is not True or body["truncated"] is not False:
            omitted["incomplete"] += 1
            continue
        png = files[name[:-4] + "png"]
        size = body["screenshot_width"], body["screenshot_height"]
        check_png(png, *size)
        if size != (body["window_bounds"]["width"], body["window_bounds"]["height"]):
            check(pid == 4956 and name.endswith("/gallery-final-722-query.json")
                  and size == (800, 835) and body["window_bounds"]["width"] == 722, "unexpected mismatch")
            omitted["sizeMismatch"] += 1
            continue
        images.add(digest(png))
        rows.append(frame(body))
    check(len(windows) == 1 and len(images) == len(rows) == len({r[0] for r in rows}) == RUNS[pid][2], "pairs")
    return sorted(rows), dict(omitted)


def crash(files, pid):
    """按故障进程号归属异常，保留缺少托管调用栈的情况。 / Match the faulting PID and keep missing managed details explicit."""
    data = files.get("captures/gallery-exit-events.json")
    check(bool(data) == (pid in CRASHED), "crash evidence")
    if not data:
        return None
    event = read(data)
    events = event if isinstance(event, list) else [event]
    # [AI-Note] Application Error 的事件记录器 PID 可能不同，故障进程号在消息正文里。
    # [AI-Note] The event provider may have a different PID. The message identifies the faulting process.
    message = next(e["message"] for e in events if e["provider"] == "Application Error" and e["id"] == 1000)
    check(APP + ".exe" in message and "Microsoft.UI.Xaml.dll" in message and "0xc000027b" in message.lower()
          and re.search(rf"\b0x{pid:x}\b", message, re.I), "fault module")
    if pid == 11108:
        managed = next(e["message"] for e in events if e["provider"] == ".NET Runtime" and e["pid"] == pid)
        check("0x80004005" in managed and "PaneDisplayMode" in managed, "managed stack")
    if pid == 9912:
        note = read(files["captures/gallery-exit-dotnet.json"])
        check(any("COMException" in line and "0x80004005" in line for line in note), "managed error excerpt")
    return "Microsoft.UI.Xaml.dll 0xc000027b"


def secondary(files, pid, build):
    """核对系统侧的独立控件采样。 / Cross-check separate Windows control observations."""
    reports = []
    for name in sorted(files):
        if not name.startswith("captures/sys-gallery-"):
            continue
        data = read(files[name])
        check(data["processId"] == pid and data["exeSha256"] == build["exeSha256"]
              and data["dllSha256"] == build["dllSha256"] and data["system"]["windowDpi"] == 96
              and data["system"]["build"] == "26300" and data["view"] == "Gallery", "system identity")
        controls = data["controls"]["CommunicationReadCount"]
        check(not controls or (len(controls) == 1 and controls[0]["visible"] is True), "control visibility")
        reports.append([data["clientPx"], int(controls[0]["label"].replace(",", "")) if controls else None])
    return sorted(reports)


def replay(lab, pid):
    """按进程读取只读归档，不向工作区解压。 / Read one immutable process archive without extracting files."""
    directory, revision, count = RUNS[pid]
    raw = (lab / f"evidence-{pid}-exit.tar").read_bytes()
    with tarfile.open(fileobj=BytesIO(raw), mode="r:") as archive:
        files = unique((m.name, archive.extractfile(m).read()) for m in archive if m.isfile() and
                       (m.name.startswith("captures/") or m.name.endswith(("/loaded.json", "/application.txt"))))
    [record] = [name for name in files if name.endswith("/loaded.json")]
    marker = files[record.removesuffix("loaded.json") + "application.txt"].decode("utf-8-sig").split()
    check(marker[:2] == [str(pid), "Gallery"], "process marker")
    loaded = read(files[record])
    build = check_build(lab / directory, revision, loaded)
    frames, omitted = observations(files, pid)
    return dict(pid=pid, revision=revision, archiveSha256=digest(raw), build=build, pairs=count, omitted=omitted,
                fault=crash(files, pid), clientReadings=secondary(files, pid, build),
                readFrames=sum(r[4] is not None and r[4] > 0 for r in frames), queries=sum(bool(r[9]) for r in frames),
                switching=sum(r[3] == "switching" for r in frames),
                openOnEmpty=sum(r[10] is True and not r[9] for r in frames), framesSha256=digest(canonical(frames)),
                frames=frames if pid in (4804, 4956) else [])


def collect(lab):
    """分别计算基线和各次复测。 / Compute baseline and retests independently."""
    return dict(version=VERSION, ciRun=53131719910, simulated=True, hardware=False, fieldWrites=False,
                columns=COLUMNS, runs=[replay(lab, pid) for pid in RUNS])


def check_cycles(frames, expected):
    """逐次核对请求、下一帧恢复和告警计数。 / Match each request to recovery in the next frame and alarm totals."""
    events = []
    for index, row in enumerate(frames):
        if row[8] != "request":
            continue
        check(index + 1 < len(frames), "missing recovery")
        later = frames[index + 1]
        n = len(events)
        check(row[5:8] == [0, n, n * 2] and later[5:9] == [0, n + 1, (n + 1) * 2, "recovered"]
              and later[3] == row[3] and later[4] > row[4], "recovery counters")
        events.append((row[3], row[4], later[4]))
    check(events == expected, "disconnect sequence")


def validate(data):
    """公开摘要能复核计数与异常，不代替原始屏幕。 / Recheck public counters and failures without inferring rendered appearance."""
    check(data["simulated"] is True and data["hardware"] is data["fieldWrites"] is False, "scope")
    check(data["version"] == VERSION and data["ciRun"] == 53131719910 and data["columns"] == COLUMNS, "schema")
    runs = data["runs"]
    check([r["pid"] for r in runs] == list(RUNS), "process order")
    check(len({r["archiveSha256"] for r in runs}) == 6 and
          len({r["build"]["packagesSha256"] for r in runs}) == len({r["build"]["librariesSha256"] for r in runs}) == 1,
          "archive or library identity")
    check(len({r["build"]["dllSha256"] for r in runs}) == 5 and runs[3]["build"] == runs[4]["build"], "retest binary")
    for r in runs:
        pid = r["pid"]
        check(r["revision"] == RUNS[pid][1] and r["pairs"] == RUNS[pid][2], "revision or pairs")
        check(r["fault"] == ("Microsoft.UI.Xaml.dll 0xc000027b" if pid in CRASHED else None), "fault")
    original, final = runs[0]["frames"], runs[-1]["frames"]
    check([(r[1], r[2]) for r in original if r[3] == "missing"] == [(438, 13), (700, 13), (438, 13)],
          "baseline omissions")
    check_cycles(original, [("zh", 163, 178), ("en", 221, 241)])
    check_cycles(final, [("en", 98, 100), ("zh", 329, 332), ("en", 692, 694), ("zh", 1016, 1019)])
    check(len(final) == 73 and all(r[3] in ("zh", "en") and r[4] > 0 for r in final), "reading coverage")
    check(all(a[0] < b[0] and a[4] < b[4] for a, b in zip(final, final[1:])), "counter order")
    check(all(r[11] is (r[1] >= 1102) for r in final), "navigation item exposure")
    check([r["openOnEmpty"] for r in runs] == [0, 0, 7, 7, 41, 0]
          and sum(r[10] for r in final) == 20 and all(r[9] or not r[10] for r in final), "suggestions")
    check({r[1] for r in final if r[10]} == {438, 700, 721, 722, 800, 901, 902, 1101, 1102, 1266}, "widths")
    check(final[-1][3:9] == ["zh", 1032, 0, 4, 8, "recovered"] and
          runs[-1]["clientReadings"] == [[436, 1581], [1264, 1551]], "final controls")
    check(digest(canonical(data)) == PIN, "archived summary identity")


def main():
    """默认离线检查，指定实验室目录时重放全部原件。 / Check the summary offline and replay originals only when requested."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--lab", type=Path, help="实验室归档根目录 / private lab archive root")
    args = parser.parse_args()
    report = read(RECEIPT.read_bytes())
    validate(report)
    if args.lab:
        # [AI-Note] 直接比对规范化字节，避免 JSON 布尔值与数字在 Python 里相等。
        # [AI-Note] Compare canonical bytes to distinguish JSON booleans from integers.
        check(canonical(collect(args.lab)) == canonical(report), "raw replay")
    print("PASS", "lab replay" if args.lab else "summary only", "6 runs, 3 historical crashes, 73 final UIA/PNG pairs")


if __name__ == "__main__":
    # [AI-Note] 实验室原件可能含本机目录，命令行仅返回异常类型。
    # [AI-Note] Do not print paths or raw values from the lab files on validation failure.
    try:
        main()
    except (ValueError, OSError, KeyError, StopIteration, TypeError, IndexError, tarfile.TarError) as exc:
        raise SystemExit(f"Gallery evidence rejected ({type(exc).__name__})") from None
